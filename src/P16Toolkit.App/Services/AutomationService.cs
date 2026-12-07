using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;
using P16Toolkit.Hardware;
using P16Toolkit.Models;

namespace P16Toolkit.Services;

public sealed class AutomationService : IDisposable
{
    private readonly DispatcherTimer _procTimer;
    private bool _lastAc;
    private string? _activeRuleId;
    private PowerCapProfile? _snapshotBeforeRule;

    public AutomationService()
    {
        _lastAc = WindowsPowerBridge.IsAcOnline();
        _procTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _procTimer.Tick += (_, _) => _ = EvaluateProcessRulesAsync();
    }

    public void Start()
    {
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        _procTimer.Start();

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
        if (rules.Count == 0 && _activeRuleId == null) return;

        var running = await Task.Run(() =>
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in Process.GetProcesses())
            {
                using (p)
                {
                    try { set.Add(p.ProcessName); } catch { }
                }
            }
            return set;
        });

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
        }
    }

    private static PowerCapProfile CaptureCurrentAsProfile()
    {
        var msr = ToolkitRuntime.Instance.PawnIo.ReadPowerInfo();
        var nv = ToolkitRuntime.Instance.Nvml.ReadTelemetry();
        var disp = DisplayAndSystemBridge.GetCurrentDisplayMode();
        return new PowerCapProfile
        {
            Name = L.T("Auto_GameRestored"),
            ClevoMode = (int)InsydeDchuBridge.GetPowerMode(),
            CpuPl1Watts = msr.Available && msr.CanWrite ? (int)Math.Round(msr.Pl1Watts) : null,
            CpuPl2Watts = msr.Available && msr.CanWrite ? (int)Math.Round(msr.Pl2Watts) : null,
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
