using System;
using System.Windows.Media;
using P16Toolkit.Hardware;
using P16Toolkit.Models;
using Color = System.Windows.Media.Color;

namespace P16Toolkit.Services;

public sealed class TelemetrySnapshot
{
    public PowerMode ClevoMode { get; set; } = PowerMode.Unknown;
    public int FanMode { get; set; } = -1;
    public GpuInfo? GpuMux { get; set; }
    public DgpuStatusSnapshot DgpuState { get; set; } = new();
    public SensorInfo ClevoSensors { get; set; } = new();
    public CpuMsrPowerInfo CpuMsr { get; set; } = new();
    public LiveHardwareTelemetry Lhm { get; set; } = new();
    public NvidiaTelemetry Nvidia { get; set; } = new();
    public BatteryHealthSnapshot Battery { get; set; } = new();
    public (int Width, int Height, int RefreshHz) DisplayMode { get; set; }
    public int WinBoostMode { get; set; }
    public int WinMaxCpuPct { get; set; }
    public int WinMaxFreqMhz { get; set; }
    public int WinEpp { get; set; }
}

public sealed class ToolkitRuntime : IDisposable
{
    public static ToolkitRuntime Instance { get; } = new();

    public PawnIoMsrBridge PawnIo { get; } = new();
    public NvidiaNvmlBridge Nvml { get; } = new();
    public LibreMonitorService Libre { get; } = new();
    public OsdService Osd { get; } = new();

    public event Action? StateChanged;

    private ToolkitRuntime() { }

    public TelemetrySnapshot CaptureSnapshot()
    {
        var mux = InsydeDchuBridge.GetGpu();
        var muxMode = mux?.Current ?? GpuMode.Unknown;
        var dgpu = DgpuPowerManager.GetStatus(muxMode);

        // CRITICAL: Only poll NVML when dGPU is active (D0) or DiscreteOnly so we NEVER wake up a sleeping GPU in Hybrid mode!
        NvidiaTelemetry nv;
        if (dgpu.State is DgpuSleepState.PoweredOff or DgpuSleepState.Disabled)
        {
            Nvml.ReleaseNvmlHandle();
            nv = new NvidiaTelemetry
            {
                Available = false,
                Name = "NVIDIA GeForce RTX 4060 Laptop GPU",
                StatusText = dgpu.StatusLabel
            };
        }
        else
        {
            nv = Nvml.ReadTelemetry();
        }

        return new TelemetrySnapshot
        {
            ClevoMode = InsydeDchuBridge.GetPowerMode(),
            FanMode = InsydeDchuBridge.GetFanMode(),
            GpuMux = mux,
            DgpuState = dgpu,
            ClevoSensors = InsydeDchuBridge.GetSensors(),
            CpuMsr = PawnIo.ReadPowerInfo(),
            Lhm = Libre.Sample(),
            Nvidia = nv,
            Battery = DisplayAndSystemBridge.ReadBattery(),
            DisplayMode = DisplayAndSystemBridge.GetCurrentDisplayMode(),
            WinBoostMode = WindowsPowerBridge.GetBoostMode(),
            WinMaxCpuPct = WindowsPowerBridge.GetMaxCpuStatePct(),
            WinMaxFreqMhz = WindowsPowerBridge.GetMaxCpuFreqMhz(),
            WinEpp = WindowsPowerBridge.GetEpp()
        };
    }

    public bool SetClevoPowerMode(PowerMode mode, bool showOsd = true)
    {
        bool ok = InsydeDchuBridge.SetPowerMode(mode);
        if (ok)
        {
            if (ConfigService.Current.EnforceCoresAwake)
                WindowsPowerBridge.SetAllCoresAwake(true);

            if (showOsd)
            {
                var accent = mode switch
                {
                    PowerMode.Quiet => Color.FromRgb(74, 222, 128),
                    PowerMode.PowerSaving => Color.FromRgb(45, 212, 191),
                    PowerMode.Performance => Color.FromRgb(251, 146, 60),
                    PowerMode.Entertainment => Color.FromRgb(167, 139, 250),
                    _ => Color.FromRgb(56, 189, 248)
                };
                Osd.Show(OsdCategory.PowerMode, "性能模式", InsydeDchuBridge.PowerModeName(mode).Replace("模式", ""), "\uE945", accent);
            }
            StateChanged?.Invoke();
        }
        return ok;
    }

    public bool SetFanMode(int mode, bool showOsd = true)
    {
        bool ok = InsydeDchuBridge.SetFanMode(mode);
        if (ok)
        {
            if (showOsd)
            {
                string label = mode switch
                {
                    InsydeDchuBridge.FanAuto => "自动温控",
                    InsydeDchuBridge.FanMax => "全速强冷",
                    InsydeDchuBridge.FanCustom => "自定义曲线",
                    _ => "已更新"
                };
                double? pct = mode == InsydeDchuBridge.FanMax ? 1.0 : null;
                Osd.Show(OsdCategory.FanMode, "风扇模式", label, "\uE9CA", null, pct);
            }
            StateChanged?.Invoke();
        }
        return ok;
    }

    public bool SetGpuPowerLimit(int watts, bool showOsd, out string msg)
    {
        bool ok = Nvml.SetPowerLimitWatts(watts, out msg);
        if (ok && showOsd)
        {
            Osd.Show(OsdCategory.PowerLimit, "RTX 4060 封顶", $"{watts} W", "\uEC4A", Color.FromRgb(76, 194, 255), Math.Clamp(watts / 140.0, 0, 1));
            StateChanged?.Invoke();
        }
        return ok;
    }

    public bool SetGpuClockCap(int maxMhz, bool showOsd, out string msg)
    {
        bool ok = Nvml.SetLockedClockMax(maxMhz, out msg);
        if (ok && showOsd)
        {
            string val = maxMhz <= 0 ? "已解锁" : $"{maxMhz} MHz";
            Osd.Show(OsdCategory.PowerLimit, "显卡锁频", val, "\uE945", Color.FromRgb(76, 194, 255), maxMhz <= 0 ? 1.0 : Math.Clamp(maxMhz / 2610.0, 0, 1));
            StateChanged?.Invoke();
        }
        return ok;
    }

    public bool SetCpuMsrLimits(double pl1, double pl2, double? tauSec, bool showOsd, out string msg)
    {
        bool ok = PawnIo.SetPackagePowerLimits(pl1, pl2, tauSec, clamp: true, out msg);
        if (ok && showOsd)
        {
            Osd.Show(OsdCategory.PowerLimit, "CPU 功耗墙", $"{pl1:F0}/{pl2:F0}W", "\uE950", Color.FromRgb(76, 194, 255), Math.Clamp(pl1 / 115.0, 0, 1));
            StateChanged?.Invoke();
        }
        return ok;
    }

    public bool SetRefreshRate(int hz, bool showOsd, out string msg)
    {
        bool ok = DisplayAndSystemBridge.SetRefreshRate(hz, out msg);
        if (ok && showOsd)
        {
            var rates = DisplayAndSystemBridge.GetSupportedRefreshRatesForCurrentResolution();
            double maxHz = rates.Count > 0 ? Math.Max(rates[^1], 60) : Math.Max(hz, 165);
            Osd.Show(OsdCategory.RefreshRate, "屏幕刷新率", $"{hz} Hz", "\uE7F4", Color.FromRgb(76, 194, 255), Math.Clamp(hz / maxHz, 0, 1));
            StateChanged?.Invoke();
        }
        return ok;
    }

    public string ApplyProfile(PowerCapProfile profile, bool showOsd = true)
    {
        var summary = new System.Collections.Generic.List<string>();

        if (profile.ClevoMode is >= 0 and <= 3)
        {
            if (InsydeDchuBridge.SetPowerMode((PowerMode)profile.ClevoMode))
                summary.Add(InsydeDchuBridge.PowerModeName((PowerMode)profile.ClevoMode));
        }

        if (profile.CpuPl1Watts.HasValue || profile.CpuPl2Watts.HasValue)
        {
            double pl1 = profile.CpuPl1Watts ?? 45;
            double pl2 = profile.CpuPl2Watts ?? Math.Max(pl1, 65);
            if (PawnIo.SetPackagePowerLimits(pl1, pl2, profile.CpuTauSeconds, clamp: true, out _))
                summary.Add($"CPU {pl1:F0}/{pl2:F0}W");
        }

        if (profile.WindowsBoostMode.HasValue) WindowsPowerBridge.SetBoostMode(profile.WindowsBoostMode.Value);
        if (profile.WindowsMaxCpuPct.HasValue) WindowsPowerBridge.SetMaxCpuStatePct(profile.WindowsMaxCpuPct.Value);
        if (profile.WindowsMaxFreqMhz.HasValue) WindowsPowerBridge.SetMaxCpuFreqMhz(profile.WindowsMaxFreqMhz.Value);
        if (profile.WindowsEpp.HasValue) WindowsPowerBridge.SetEpp(profile.WindowsEpp.Value);

        if (profile.GpuPowerLimitWatts.HasValue || profile.GpuMaxClockMhz.HasValue)
        {
            var muxMode = InsydeDchuBridge.GetGpu()?.Current ?? GpuMode.Unknown;
            var dgpu = DgpuPowerManager.GetStatus(muxMode);
            if (showOsd || dgpu.State is not (DgpuSleepState.PoweredOff or DgpuSleepState.Disabled))
            {
                if (profile.GpuPowerLimitWatts.HasValue && Nvml.SetPowerLimitWatts(profile.GpuPowerLimitWatts.Value, out _))
                    summary.Add($"GPU {profile.GpuPowerLimitWatts.Value}W");

                if (profile.GpuMaxClockMhz.HasValue)
                    Nvml.SetLockedClockMax(profile.GpuMaxClockMhz.Value, out _);
            }
        }

        if (profile.RefreshRateHz.HasValue && DisplayAndSystemBridge.SetRefreshRate(profile.RefreshRateHz.Value, out _))
            summary.Add($"{profile.RefreshRateHz.Value}Hz");

        if (profile.KeyboardBacklightOn.HasValue)
        {
            var kb = InsydeDchuBridge.GetKbLight();
            if (kb != null)
            {
                kb.On = profile.KeyboardBacklightOn.Value;
                InsydeDchuBridge.SetKbLight(kb);
            }
        }

        string detail = summary.Count > 0 ? string.Join(" · ", summary) : "配置已应用";
        if (showOsd) Osd.Show(OsdCategory.PowerLimit, profile.Name, detail);
        StateChanged?.Invoke();
        return detail;
    }

    public void ReleaseBackgroundResources()
    {
        Libre.Dispose();
        Nvml.ReleaseNvmlHandle();
    }

    public void Dispose()
    {
        Osd.Shutdown();
        Libre.Dispose();
        Nvml.Dispose();
        PawnIo.Dispose();
    }
}
