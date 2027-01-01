using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using P16Toolkit.Hardware;
using P16Toolkit.Models;
using Application = System.Windows.Application;

namespace P16Toolkit.Services;

public sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyDown = 0x0104;
    private const int WmSysKeyUp = 0x0105;
    private const int VkCapital = 0x14;
    private const int VkNumLock = 0x90;
    private const int ClevoLaunchAppArg001Event = 149; // 0x95 emitted on Fn + Esc via Clevo DCHU OutLog
    private const int ClevoTouchpadArg001Event = 93;   // 0x5D emitted on Fn + F1 via Clevo DCHU OutLog
    private const int ClevoCameraOffArg001Event = 246; // 0xF6 emitted on Fn + F10 (Off)
    private const int ClevoCameraOnArg001Event = 247;  // 0xF7 emitted on Fn + F10 (On)

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] private static extern short GetKeyState(int nVirtKey);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? lpModuleName);

    private HwndSource? _source;
    private readonly List<int> _registeredIds = new();
    private readonly Dictionary<int, string> _idToAction = new();
    private readonly object _watcherGate = new();
    private LowLevelKeyboardProc? _lockKeyHookProc;
    private IntPtr _lockKeyHookHandle;
    private int _lockCheckQueued;
    private EventLogWatcher? _outLogWatcher;
    private EventLog? _fallbackOutLog;
    private readonly Dictionary<int, long> _lastFnTicksByCode = new();
    private long _lastFnRecordId = -1;
    private int _watcherInitScheduled;
    private bool _systemEventsHooked;
    private bool _lastCaps;
    private bool _lastNum;
    private bool _paused;
    private bool _disposed;

    public int LastRegisteredCount { get; private set; }
    public int LastFailedCount { get; private set; }
    public static bool IsHardwareFnEscAvailable
    {
        get
        {
            try { return EventLog.Exists("OutLog"); }
            catch { return false; }
        }
    }
    public static event Action? HotkeysChanged;
    public static event Action<int>? HardwareFnKeyPressed;

    private int _gpuPresetIdx;
    private int _cpuPresetIdx;
    private static readonly int[] GpuPresets = { 45, 85, 115 };
    private static readonly (int Pl1, int Pl2)[] CpuPresets = { (25, 35), (45, 65), (65, 95) };

    public HotkeyService()
    {
        _lastCaps = (GetKeyState(VkCapital) & 1) != 0;
        _lastNum = (GetKeyState(VkNumLock) & 1) != 0;
    }

    public void Start()
    {
        if (_source == null)
        {
            var p = new HwndSourceParameters("ColorfulToolkitHotkeySink") { Width = 0, Height = 0, WindowStyle = 0 };
            _source = new HwndSource(p);
            _source.AddHook(WndProc);
        }
        HookSystemEvents();
        StartHardwareFnEscListener();
        ReloadHotkeys();
        RefreshLockKeyMonitor();
    }

    private void HookSystemEvents()
    {
        if (_systemEventsHooked) return;
        _systemEventsHooked = true;
        try
        {
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            SystemEvents.SessionSwitch += OnSessionSwitch;
        }
        catch (Exception ex)
        {
            ConfigService.Log("SystemEvents hook failed: " + ex.Message);
        }
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (_disposed) return;
        if (e.Mode == PowerModes.Resume)
        {
            ConfigService.Log("[Hotkey] System resumed from sleep; re-arming Fn+Esc watcher and global hotkeys.");
            RestartFnEscAndHotkeys(checkRecentOutLog: true);
        }
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (_disposed) return;
        if (e.Reason is SessionSwitchReason.SessionUnlock or SessionSwitchReason.ConsoleConnect or SessionSwitchReason.RemoteConnect)
        {
            RestartFnEscAndHotkeys(checkRecentOutLog: true);
        }
    }

    private void RestartFnEscAndHotkeys(bool checkRecentOutLog)
    {
        Task.Run(() =>
        {
            if (_disposed) return;
            RecreateOutLogWatcher();
            if (checkRecentOutLog)
            {
                InspectRecentOutLogForMissedFnEsc();
            }
        });

        Application.Current?.Dispatcher.BeginInvoke(DispatcherPriority.Normal, () =>
        {
            if (!_disposed && !_paused)
            {
                ReloadHotkeys();
            }
        });
    }

    public void RefreshLockKeyMonitor()
    {
        if (_disposed) return;
        var osd = ConfigService.Current.Osd;
        bool wantHook = osd.Enabled && osd.ShowOnCapsNumLock;

        if (wantHook)
        {
            if (_lockKeyHookHandle == IntPtr.Zero)
            {
                _lastCaps = (GetKeyState(VkCapital) & 1) != 0;
                _lastNum = (GetKeyState(VkNumLock) & 1) != 0;
                _lockKeyHookProc ??= LockKeyHookProc;
                _lockKeyHookHandle = SetWindowsHookEx(WhKeyboardLl, _lockKeyHookProc, GetModuleHandle(null), 0);
            }
        }
        else if (_lockKeyHookHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_lockKeyHookHandle);
            _lockKeyHookHandle = IntPtr.Zero;
        }
    }

    private IntPtr LockKeyHookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            if (msg is WmKeyDown or WmKeyUp or WmSysKeyDown or WmSysKeyUp)
            {
                int vk = Marshal.ReadInt32(lParam);
                if (vk is VkCapital or VkNumLock && Interlocked.Exchange(ref _lockCheckQueued, 1) == 0)
                {
                    Application.Current?.Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
                    {
                        Interlocked.Exchange(ref _lockCheckQueued, 0);
                        if (!_disposed) CheckLockKeys();
                    });
                }
            }
        }
        return CallNextHookEx(_lockKeyHookHandle, nCode, wParam, lParam);
    }

    private void StartHardwareFnEscListener()
    {
        if (_disposed) return;
        if (!RecreateOutLogWatcher())
        {
            ScheduleOutLogRetry(attempt: 1);
        }
    }

    private bool RecreateOutLogWatcher()
    {
        lock (_watcherGate)
        {
            if (_disposed) return false;
            DisposeOutLogListenersLocked();

            if (!IsHardwareFnEscAvailable)
                return false;

            try
            {
                var query = new EventLogQuery("OutLog", PathType.LogName);
                var watcher = new EventLogWatcher(query);
                watcher.EventRecordWritten += OnOutLogWatcherRecordWritten;
                watcher.Enabled = true;
                _outLogWatcher = watcher;
                return true;
            }
            catch (Exception ex)
            {
                ConfigService.Log("EventLogWatcher init failed, falling back to EventLog: " + ex.Message);
            }

            try
            {
                var log = new EventLog("OutLog") { EnableRaisingEvents = true };
                log.EntryWritten += OnFallbackOutLogEntryWritten;
                _fallbackOutLog = log;
                return true;
            }
            catch (Exception ex2)
            {
                ConfigService.Log("OutLog fallback listener init failed: " + ex2.Message);
                return false;
            }
        }
    }

    private void DisposeOutLogListenersLocked()
    {
        if (_outLogWatcher != null)
        {
            try
            {
                _outLogWatcher.Enabled = false;
                _outLogWatcher.EventRecordWritten -= OnOutLogWatcherRecordWritten;
                _outLogWatcher.Dispose();
            }
            catch { }
            _outLogWatcher = null;
        }
        if (_fallbackOutLog != null)
        {
            try
            {
                _fallbackOutLog.EnableRaisingEvents = false;
                _fallbackOutLog.EntryWritten -= OnFallbackOutLogEntryWritten;
                _fallbackOutLog.Dispose();
            }
            catch { }
            _fallbackOutLog = null;
        }
    }

    private void ScheduleOutLogRetry(int attempt)
    {
        if (_disposed || attempt > 4) return;
        if (Interlocked.CompareExchange(ref _watcherInitScheduled, 1, 0) != 0) return;

        int delayMs = attempt switch { 1 => 2500, 2 => 5000, 3 => 10000, _ => 15000 };
        Task.Run(async () =>
        {
            try
            {
                await Task.Delay(delayMs);
                if (_disposed) return;
                bool ok = RecreateOutLogWatcher();
                if (!ok)
                {
                    Interlocked.Exchange(ref _watcherInitScheduled, 0);
                    ScheduleOutLogRetry(attempt + 1);
                    return;
                }
                Application.Current?.Dispatcher.BeginInvoke(() =>
                {
                    if (!_disposed && !_paused) ReloadHotkeys();
                });
            }
            finally
            {
                Interlocked.Exchange(ref _watcherInitScheduled, 0);
            }
        });
    }

    private void InspectRecentOutLogForMissedFnEsc()
    {
        try
        {
            if (!IsHardwareFnEscAvailable) return;
            var query = new EventLogQuery("OutLog", PathType.LogName) { ReverseDirection = true };
            using var reader = new EventLogReader(query);
            var cutoff = DateTime.UtcNow.AddSeconds(-3);
            for (int i = 0; i < 4; i++)
            {
                using var rec = reader.ReadEvent();
                if (rec == null) break;
                if (rec.TimeCreated.HasValue && rec.TimeCreated.Value.ToUniversalTime() < cutoff) break;
                string? rawText = ExtractEventText(rec);
                ProcessOutLogText(rawText, rec.RecordId, "Fn+Esc-Recovery");
            }
        }
        catch { }
    }

    private void OnOutLogWatcherRecordWritten(object? sender, EventRecordWrittenEventArgs e)
    {
        if (_disposed) return;
        if (e.EventException != null)
        {
            ConfigService.Log("EventLogWatcher error, scheduling reconnect: " + e.EventException.Message);
            ScheduleOutLogRetry(1);
            return;
        }

        try
        {
            using var rec = e.EventRecord;
            if (rec == null) return;
            string? msg = ExtractEventText(rec);
            ProcessOutLogText(msg, rec.RecordId, "Fn+Esc");
        }
        catch (Exception ex)
        {
            ConfigService.Log("OutLog watcher dispatch error: " + ex.Message);
        }
    }

    private void OnFallbackOutLogEntryWritten(object sender, EntryWrittenEventArgs e)
    {
        try
        {
            ProcessOutLogText(e.Entry?.Message, null, "Fn+Esc-Fallback");
        }
        catch (Exception ex)
        {
            ConfigService.Log("OutLog fallback dispatch error: " + ex.Message);
        }
    }

    private static string? ExtractEventText(EventRecord rec)
    {
        try
        {
            if (rec.Properties is { Count: > 0 })
            {
                var p = rec.Properties[0]?.Value?.ToString();
                if (!string.IsNullOrWhiteSpace(p)) return p;
            }
        }
        catch { }

        try
        {
            return rec.FormatDescription();
        }
        catch
        {
            return null;
        }
    }

    private void ProcessOutLogText(string? msg, long? recordId, string source)
    {
        if (string.IsNullOrEmpty(msg)) return;
        var span = msg.AsSpan().Trim();
        if (!span.StartsWith("Arg001^".AsSpan(), StringComparison.OrdinalIgnoreCase))
            return;

        if (!int.TryParse(span.Slice(7).Trim(), out int rawCode))
            return;

        int code = rawCode & 0xFF;
        int normCode;
        bool? hardwareToggleState = null;
        switch (code)
        {
            case ClevoLaunchAppArg001Event:
                normCode = ClevoLaunchAppArg001Event;
                break;
            case ClevoTouchpadArg001Event:
                normCode = ClevoTouchpadArg001Event;
                break;
            case ClevoCameraOffArg001Event:
                normCode = ClevoCameraOffArg001Event;
                hardwareToggleState = false;
                break;
            case ClevoCameraOnArg001Event:
                normCode = ClevoCameraOffArg001Event;
                hardwareToggleState = true;
                break;
            default:
                return;
        }

        lock (_watcherGate)
        {
            if (recordId.HasValue)
            {
                if (_lastFnRecordId == recordId.Value) return;
                _lastFnRecordId = recordId.Value;
            }

            long now = Environment.TickCount64;
            if (_lastFnTicksByCode.TryGetValue(code, out long prev) && now - prev < 350)
                return;
            _lastFnTicksByCode[code] = now;
        }

        var app = Application.Current;
        if (app == null) return;
        app.Dispatcher.InvokeAsync(() =>
        {
            if (_disposed) return;
            if (_paused)
            {
                HardwareFnKeyPressed?.Invoke(normCode);
                return;
            }

            var binding = ConfigService.Current.Hotkeys.Find(h => h.Enabled && h.EffectiveHardwareFnCode == normCode);
            if (binding != null)
            {
                ExecuteAction(binding.ActionId, source, hardwareToggleState, fromHardwareOutLog: true);
            }
        }, DispatcherPriority.Send);
    }

    public void ReloadHotkeys()
    {
        if (_source == null) return;
        IntPtr hwnd = _source.Handle;
        foreach (int id in _registeredIds) UnregisterHotKey(hwnd, id);
        _registeredIds.Clear();
        _idToAction.Clear();

        if (_paused) return;

        int nextId = 100;
        int ok = 0;
        int fail = 0;
        foreach (var hk in ConfigService.Current.Hotkeys)
        {
            if (!hk.Enabled) continue;
            if (hk.EffectiveHardwareFnCode > 0)
            {
                bool listenerReady;
                lock (_watcherGate)
                {
                    listenerReady = _outLogWatcher != null || _fallbackOutLog != null;
                }
                if (listenerReady) ok++;
                else
                {
                    fail++;
                    ConfigService.Log($"Hardware Fn+Esc unavailable for {hk.ActionId}: Clevo OutLog not present.");
                }
                continue;
            }

            if (hk.VirtualKey == 0) continue;
            if (RegisterHotKey(hwnd, nextId, (uint)(hk.Modifiers | 0x4000), (uint)hk.VirtualKey))
            {
                _registeredIds.Add(nextId);
                _idToAction[nextId] = hk.ActionId;
                ok++;
            }
            else
            {
                fail++;
                ConfigService.Log($"RegisterHotKey fail: {hk.ActionId} ({FormatBinding(hk)})");
            }
            nextId++;
        }
        LastRegisteredCount = ok;
        LastFailedCount = fail;
        HotkeysChanged?.Invoke();
    }

    public void PauseHotkeys(bool paused)
    {
        if (_paused == paused) return;
        _paused = paused;
        if (_source == null) return;
        if (paused)
        {
            foreach (int id in _registeredIds) UnregisterHotKey(_source.Handle, id);
            _registeredIds.Clear();
        }
        else
        {
            ReloadHotkeys();
        }
    }

    public static string GetShortcutDisplay(string actionId)
    {
        var hk = ConfigService.Current.Hotkeys.Find(x => string.Equals(x.ActionId, actionId, StringComparison.OrdinalIgnoreCase));
        if (hk == null || !hk.Enabled || (hk.EffectiveHardwareFnCode == 0 && hk.VirtualKey == 0)) return L.T("Set_Unbound");
        return FormatBinding(hk);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && !_paused)
        {
            int id = wParam.ToInt32();
            if (_idToAction.TryGetValue(id, out var actionId))
            {
                ExecuteAction(actionId, "WM_HOTKEY");
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    private void ExecuteAction(string actionId, string source = "Hotkey", bool? hardwareToggleState = null, bool fromHardwareOutLog = false)
    {
        var rt = ToolkitRuntime.Instance;
        switch (actionId)
        {
            case "ShowMainWindow":
                {
                    bool ok = (Application.Current as App)?.ShowOrActivateMainWindowImmediate() ?? false;
                    if (!ok)
                    {
                        ConfigService.Log($"[Hotkey] ShowMainWindow via {source} failed to verify visible window.");
                    }
                    break;
                }
            case "CyclePowerMode":
                {
                    var cur = InsydeDchuBridge.GetPowerMode();
                    var next = cur switch
                    {
                        PowerMode.Quiet => PowerMode.PowerSaving,
                        PowerMode.PowerSaving => PowerMode.Performance,
                        PowerMode.Performance => PowerMode.Entertainment,
                        _ => PowerMode.Quiet
                    };
                    rt.SetClevoPowerMode(next, showOsd: true);
                    break;
                }
            case "ToggleRefreshRate":
                {
                    var rates = DisplayAndSystemBridge.GetSupportedRefreshRatesForCurrentResolution();
                    if (rates.Count >= 2)
                    {
                        int cur = DisplayAndSystemBridge.GetCurrentDisplayMode().RefreshHz;
                        int minHz = rates[0];
                        int maxHz = rates[^1];
                        int target = cur >= maxHz ? minHz : maxHz;
                        rt.SetRefreshRate(target, showOsd: true, out _);
                    }
                    break;
                }
            case "CycleGpuCap":
                {
                    _gpuPresetIdx = (_gpuPresetIdx + 1) % GpuPresets.Length;
                    rt.SetGpuPowerLimit(GpuPresets[_gpuPresetIdx], showOsd: true, out _);
                    break;
                }
            case "CycleCpuCap":
                {
                    _cpuPresetIdx = (_cpuPresetIdx + 1) % CpuPresets.Length;
                    var (pl1, pl2) = CpuPresets[_cpuPresetIdx];
                    if (!rt.SetCpuMsrLimits(pl1, pl2, null, showOsd: true, out var msg))
                    {
                        // Fallback to Windows boost/state preset if MSR locked
                        int pct = pl1 <= 25 ? 85 : 100;
                        int boost = pl1 <= 25 ? 0 : 2;
                        WindowsPowerBridge.SetBoostMode(boost);
                        WindowsPowerBridge.SetMaxCpuStatePct(pct);
                        ToolkitRuntime.Instance.Osd.Show(OsdCategory.PowerLimit,
                            $"{L.T("Hk_CpuCapTitle")} · {(pl1 <= 25 ? L.T("Hk_CpuTierQuiet") : pl1 <= 45 ? L.T("Hk_CpuTierBalanced") : L.T("Hk_CpuTierFull"))}",
                            L.F("Hk_CpuLockSubFmt", boost, pct));
                        ConfigService.Log("CycleCpuCap MSR fallback: " + msg);
                    }
                    break;
                }
            case "ToggleMaxFan":
                {
                    int cur = InsydeDchuBridge.GetFanMode();
                    int next = cur == InsydeDchuBridge.FanMax ? InsydeDchuBridge.FanAuto : InsydeDchuBridge.FanMax;
                    rt.SetFanMode(next, showOsd: true);
                    break;
                }
            case "ToggleTouchpad":
                {
                    if (fromHardwareOutLog)
                    {
                        // FnKey/EC already toggled the touchpad before writing Arg001^93; read state and show OSD only.
                        _ = Task.Run(async () =>
                        {
                            await Task.Delay(80);
                            bool actual = DisplayAndSystemBridge.GetTouchpadEnabled() ?? true;
                            rt.Osd.Show(OsdCategory.Touchpad, L.T("Dash_Osd_Touchpad"), actual ? L.T("Dash_On") : L.T("Dash_Off"), "\uEFA5");
                        });
                    }
                    else
                    {
                        bool? cur = DisplayAndSystemBridge.GetTouchpadEnabled();
                        bool want = !(cur ?? true);
                        bool ok = DisplayAndSystemBridge.SetTouchpadEnabled(want, out string msg);
                        bool actual = DisplayAndSystemBridge.GetTouchpadEnabled() ?? want;
                        rt.Osd.Show(OsdCategory.Touchpad, L.T("Dash_Osd_Touchpad"), actual ? L.T("Dash_On") : L.T("Dash_Off"), "\uEFA5");
                        if (!ok) ConfigService.Log($"ToggleTouchpad via {source}: {msg}");
                    }
                    break;
                }
            case "ToggleCamera":
                {
                    if (fromHardwareOutLog && hardwareToggleState.HasValue)
                    {
                        bool actual = hardwareToggleState.Value;
                        rt.Osd.Show(OsdCategory.Camera, L.T("Dash_Osd_Camera"), actual ? L.T("Dash_On") : L.T("Dash_Off"), "\uE722");
                    }
                    else
                    {
                        bool want = hardwareToggleState ?? !InsydeDchuBridge.GetCamera();
                        InsydeDchuBridge.SetCamera(want);
                        rt.Osd.Show(OsdCategory.Camera, L.T("Dash_Osd_Camera"), want ? L.T("Dash_On") : L.T("Dash_Off"), "\uE722");
                    }
                    break;
                }
        }
    }

    private void CheckLockKeys()
    {
        bool caps = (GetKeyState(VkCapital) & 1) != 0;
        bool num = (GetKeyState(VkNumLock) & 1) != 0;

        if (caps != _lastCaps)
        {
            _lastCaps = caps;
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.LockKey, L.T("Hk_CapsTitle"), caps ? L.T("Hk_LockOn") : L.T("Hk_LockOff"), "\uE765");
        }
        if (num != _lastNum)
        {
            _lastNum = num;
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.LockKey, L.T("Hk_NumTitle"), num ? L.T("Hk_LockOn") : L.T("Hk_LockOff"), "\uE765");
        }
    }

    public static string FormatBinding(HotkeyBinding? hk)
    {
        if (hk == null) return L.T("Set_Unbound");
        return FormatBinding(hk.Modifiers, hk.VirtualKey, hk.EffectiveHardwareFnCode);
    }

    public static string FormatBinding(uint modifiers, uint vk, int hardwareFnCode = 0)
    {
        if (hardwareFnCode == ClevoLaunchAppArg001Event) return "Fn + Esc";
        if (hardwareFnCode == ClevoTouchpadArg001Event) return "Fn + F1";
        if (hardwareFnCode == ClevoCameraOffArg001Event || hardwareFnCode == ClevoCameraOnArg001Event) return "Fn + F10";
        if (vk == 0) return L.T("Set_Unbound");
        var parts = new List<string>();
        if ((modifiers & 2) != 0) parts.Add("Ctrl");
        if ((modifiers & 1) != 0) parts.Add("Alt");
        if ((modifiers & 4) != 0) parts.Add("Shift");
        if ((modifiers & 8) != 0) parts.Add("Win");
        parts.Add(FormatVirtualKey(vk));
        return string.Join(" + ", parts);
    }

    public static string FormatVirtualKey(uint vk)
    {
        if (vk >= 0x70 && vk <= 0x87) return $"F{vk - 0x6F}";
        if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
        if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
        var key = System.Windows.Input.KeyInterop.KeyFromVirtualKey((int)vk);
        return key switch
        {
            System.Windows.Input.Key.None => ((Keys)vk).ToString(),
            System.Windows.Input.Key.OemPlus => "=",
            System.Windows.Input.Key.OemMinus => "-",
            System.Windows.Input.Key.OemComma => ",",
            System.Windows.Input.Key.OemPeriod => ".",
            System.Windows.Input.Key.OemQuestion => "/",
            System.Windows.Input.Key.OemTilde => "`",
            System.Windows.Input.Key.OemOpenBrackets => "[",
            System.Windows.Input.Key.OemCloseBrackets => "]",
            System.Windows.Input.Key.OemPipe => "\\",
            System.Windows.Input.Key.OemSemicolon => ";",
            System.Windows.Input.Key.OemQuotes => "'",
            _ => key.ToString()
        };
    }

    public void Dispose()
    {
        _disposed = true;
        if (_systemEventsHooked)
        {
            _systemEventsHooked = false;
            try
            {
                SystemEvents.PowerModeChanged -= OnPowerModeChanged;
                SystemEvents.SessionSwitch -= OnSessionSwitch;
            }
            catch { }
        }
        if (_lockKeyHookHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_lockKeyHookHandle);
            _lockKeyHookHandle = IntPtr.Zero;
        }
        lock (_watcherGate)
        {
            DisposeOutLogListenersLocked();
        }
        if (_source != null)
        {
            foreach (int id in _registeredIds) UnregisterHotKey(_source.Handle, id);
            _registeredIds.Clear();
            _idToAction.Clear();
            _source.RemoveHook(WndProc);
            _source.Dispose();
            _source = null;
        }
    }
}
