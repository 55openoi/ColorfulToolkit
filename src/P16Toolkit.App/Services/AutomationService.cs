using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;
using P16Toolkit.Hardware;
using P16Toolkit.Models;

namespace P16Toolkit.Services;

public sealed class AutomationService : IDisposable
{
    private const uint Th32csSnapProcess = 0x00000002;
    private static readonly IntPtr InvalidHandleValue = new(-1);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private unsafe struct PROCESSENTRY32W
    {
        public uint dwSize;
        public uint cntUsage;
        public uint th32ProcessID;
        public UIntPtr th32DefaultHeapID;
        public uint th32ModuleID;
        public uint cntThreads;
        public uint th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        public fixed char szExeFile[260];
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool Process32FirstW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool Process32NextW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    private readonly DispatcherTimer _procTimer;
    private bool _lastAc;
    private string? _activeRuleId;
    private PowerCapProfile? _snapshotBeforeRule;

    public AutomationService()
    {
        _lastAc = WindowsPowerBridge.IsAcOnline();
        _procTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _procTimer.Tick += (_, _) => _ = EvaluateProcessRulesAsync();
    }

    public void Start()
    {
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        RefreshRulesState();

        var cfg = ConfigService.Current;
        if (cfg.ApplyPowerCapsOnStartup)
        {
            Task.Run(() => ToolkitRuntime.Instance.ApplyProfile(cfg.StartupProfile, showOsd: false));
        }
        else if (cfg.EnableAcDcAutomation)
        {
            var profile = _lastAc ? cfg.OnAcProfile : cfg.OnBatteryProfile;
            Task.Run(() => ToolkitRuntime.Instance.ApplyProfile(profile, showOsd: false));
        }
    }

    public void RefreshRulesState()
    {
        bool hasActiveRules = _activeRuleId != null
            || ConfigService.Current.ProcessRules.Any(r => r.Enabled && !string.IsNullOrWhiteSpace(r.ProcessNames));
        if (hasActiveRules)
        {
            if (!_procTimer.IsEnabled) _procTimer.Start();
        }
        else
        {
            _procTimer.Stop();
        }
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.StatusChange)
        {
            bool acNow = WindowsPowerBridge.IsAcOnline();
            if (acNow != _lastAc)
            {
                _lastAc = acNow;
                if (ConfigService.Current.EnableAcDcAutomation)
                {
                    var profile = acNow ? ConfigService.Current.OnAcProfile : ConfigService.Current.OnBatteryProfile;
                    Task.Run(() => ToolkitRuntime.Instance.ApplyProfile(profile, showOsd: true, OsdCategory.Automation));
                }
                else
                {
                    ToolkitRuntime.Instance.Osd.Show(OsdCategory.AcDc,
                        acNow ? L.T("Auto_AcConnected") : L.T("Auto_DcSwitched"),
                        acNow ? L.T("Auto_AcAdapterSub") : L.T("Auto_BatterySub"));
                }
            }
        }
        else if (e.Mode == PowerModes.Resume)
        {
            ToolkitRuntime.Instance.Nvml.ReleaseNvmlHandle();
            var cfg = ConfigService.Current;
            if (cfg.ApplyPowerCapsOnStartup)
            {
                Task.Run(() => ToolkitRuntime.Instance.ApplyProfile(cfg.StartupProfile, showOsd: false));
            }
        }
    }

    private async Task EvaluateProcessRulesAsync()
    {
        var rules = ConfigService.Current.ProcessRules.Where(r => r.Enabled && !string.IsNullOrWhiteSpace(r.ProcessNames)).ToList();
        if (rules.Count == 0 && _activeRuleId == null)
        {
            _procTimer.Stop();
            return;
        }

        var running = await Task.Run(SnapshotRunningProcessNames);

        ProcessAutomationRule? matched = null;
        foreach (var rule in rules)
        {
            var targets = rule.ProcessNames.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (targets.Any(t => running.Contains(t.Trim().Replace(".exe", "", StringComparison.OrdinalIgnoreCase))))
            {
                matched = rule;
                break;
            }
        }

        if (matched != null && _activeRuleId != matched.Id)
        {
            if (_activeRuleId == null && matched.RestoreOnExit)
                _snapshotBeforeRule = CaptureCurrentAsProfile();

            _activeRuleId = matched.Id;
            var p = new PowerCapProfile
            {
                Name = L.F("Auto_RulePrefix", matched.Name),
                ClevoMode = matched.ClevoMode,
                CpuPl1Watts = matched.CpuPl1Watts,
                CpuPl2Watts = matched.CpuPl2Watts,
                WindowsMaxFreqMhz = matched.WindowsMaxFreqMhz,
                GpuPowerLimitWatts = matched.GpuPowerLimitWatts,
                GpuMaxClockMhz = matched.GpuMaxClockMhz,
                RefreshRateHz = matched.RefreshRateHz
            };
            await Task.Run(() => ToolkitRuntime.Instance.ApplyProfile(p, showOsd: true, OsdCategory.Automation));
        }
        else if (matched == null && _activeRuleId != null)
        {
            _activeRuleId = null;
            if (_snapshotBeforeRule != null)
            {
                var restore = _snapshotBeforeRule;
                _snapshotBeforeRule = null;
                await Task.Run(() => ToolkitRuntime.Instance.ApplyProfile(restore, showOsd: true, OsdCategory.Automation));
            }
            RefreshRulesState();
        }
    }

    private static unsafe HashSet<string> SnapshotRunningProcessNames()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        IntPtr snap = CreateToolhelp32Snapshot(Th32csSnapProcess, 0);
        if (snap == IntPtr.Zero || snap == InvalidHandleValue) return set;
        try
        {
            var entry = new PROCESSENTRY32W { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32W>() };
            if (Process32FirstW(snap, ref entry))
            {
                do
                {
                    var nameSpan = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(entry.szExeFile);
                    if (nameSpan.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        nameSpan = nameSpan[..^4];
                    if (!nameSpan.IsEmpty)
                        set.Add(nameSpan.ToString());
                } while (Process32NextW(snap, ref entry));
            }
        }
        finally
        {
            CloseHandle(snap);
        }
        return set;
    }

    private static PowerCapProfile CaptureCurrentAsProfile()
    {
        var msr = ToolkitRuntime.Instance.PawnIo.ReadPowerInfo();
        var nv = ToolkitRuntime.Instance.Nvml.ReadTelemetry();
        var disp = DisplayAndSystemBridge.GetCurrentDisplayMode();
        int maxFreq = WindowsPowerBridge.GetMaxCpuFreqMhz();
        return new PowerCapProfile
        {
            Name = L.T("Auto_GameRestored"),
            ClevoMode = (int)InsydeDchuBridge.GetPowerMode(),
            CpuPl1Watts = msr.Available && msr.CanWrite ? (int)Math.Round(msr.Pl1Watts) : null,
            CpuPl2Watts = msr.Available && msr.CanWrite ? (int)Math.Round(msr.Pl2Watts) : null,
            WindowsMaxFreqMhz = maxFreq,
            GpuPowerLimitWatts = nv.Available ? (int)Math.Round(nv.CurrentPowerLimitWatts) : null,
            GpuMaxClockMhz = nv.Available ? nv.ActiveLockedClockCapMHz : null,
            RefreshRateHz = disp.RefreshHz > 0 ? disp.RefreshHz : null
        };
    }

    public void Dispose()
    {
        _procTimer.Stop();
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
    }
}
