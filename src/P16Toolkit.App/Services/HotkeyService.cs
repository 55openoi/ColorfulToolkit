using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Threading;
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
    private LowLevelKeyboardProc? _lockKeyHookProc;
    private IntPtr _lockKeyHookHandle;
    private int _lockCheckQueued;
    private EventLog? _outLog;
    private long _lastFnEscTickMs;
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
    public static event Action? HardwareFnEscPressed;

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
        StartHardwareFnEscListener();
        ReloadHotkeys();
        RefreshLockKeyMonitor();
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
        if (_outLog != null) return;
        try
        {
            if (EventLog.Exists("OutLog"))
            {
                _outLog = new EventLog("OutLog") { EnableRaisingEvents = true };
                _outLog.EntryWritten += OnOutLogEntryWritten;
            }
        }
        catch (Exception ex)
        {
            ConfigService.Log("OutLog listener init failed: " + ex.Message);
        }
    }

    private void OnOutLogEntryWritten(object sender, EntryWrittenEventArgs e)
    {
        try
        {
            string? msg = e.Entry?.Message;
            if (string.IsNullOrEmpty(msg) || !msg.StartsWith("Arg001^", StringComparison.OrdinalIgnoreCase))
                return;

            if (!int.TryParse(msg.AsSpan(7).Trim(), out int rawCode))
                return;

            if ((rawCode & 0xFF) != ClevoLaunchAppArg001Event)
                return;

            long now = Environment.TickCount64;
            long prev = Interlocked.Read(ref _lastFnEscTickMs);
            if (now - prev < 450)
                return;
            Interlocked.Exchange(ref _lastFnEscTickMs, now);

            Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                if (_paused)
                {
                    HardwareFnEscPressed?.Invoke();
                    return;
                }

                var binding = ConfigService.Current.Hotkeys.Find(h => h.Enabled && h.UseFnEsc);
                if (binding != null)
                {
                    ExecuteAction(binding.ActionId);
                }
            });
        }
        catch (Exception ex)
        {
            ConfigService.Log("OutLog event dispatch error: " + ex.Message);
        }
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
            if (hk.UseFnEsc)
            {
                if (_outLog != null) ok++;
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
        if (hk == null || !hk.Enabled || (!hk.UseFnEsc && hk.VirtualKey == 0)) return L.T("Set_Unbound");
        return FormatBinding(hk);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && !_paused)
        {
            int id = wParam.ToInt32();
            if (_idToAction.TryGetValue(id, out var actionId))
            {
                ExecuteAction(actionId);
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    private void ExecuteAction(string actionId)
    {
        var rt = ToolkitRuntime.Instance;
        switch (actionId)
        {
            case "ShowMainWindow":
                {
                    (Application.Current as App)?.ShowOrActivateMainWindow();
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
        return FormatBinding(hk.Modifiers, hk.VirtualKey, hk.UseFnEsc);
    }

    public static string FormatBinding(uint modifiers, uint vk, bool useFnEsc = false)
    {
        if (useFnEsc) return "Fn + Esc";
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
        if (_lockKeyHookHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_lockKeyHookHandle);
            _lockKeyHookHandle = IntPtr.Zero;
        }
        if (_outLog != null)
        {
            _outLog.EntryWritten -= OnOutLogEntryWritten;
            _outLog.EnableRaisingEvents = false;
            _outLog.Dispose();
            _outLog = null;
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
