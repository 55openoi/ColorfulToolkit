using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using P16Toolkit.Hardware;
using P16Toolkit.Models;
using P16Toolkit.Services;
using Wpf.Ui.Controls;

namespace P16Toolkit.Views.Pages;

public partial class PowerControlPage : Page
{
    private static readonly System.Windows.Media.SolidColorBrush BrushCapActive = FreezeBrush(251, 191, 36);
    private static readonly System.Windows.Media.SolidColorBrush BrushCapNormal = FreezeBrush(147, 197, 253);

    private static System.Windows.Media.SolidColorBrush FreezeBrush(byte r, byte g, byte b)
    {
        var brush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private readonly DispatcherTimer _timer;
    private readonly PagePollingGuard _pollGuard;
    private bool _loading;

    public PowerControlPage()
    {
        InitializeComponent();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        _pollGuard = new PagePollingGuard(this, _timer);
        _timer.Tick += async (_, _) => await RefreshLiveAsync();

        Loaded += async (_, _) =>
        {
            _pollGuard.OnLoaded();
            await LoadInitialAsync();
            _pollGuard.StartTimerIfStillActive();
        };
        Unloaded += (_, _) => _pollGuard.StopAndDetach();
    }

    private async Task LoadInitialAsync()
    {
        if (!_pollGuard.CanPoll) return;
        _loading = true;
        try
        {
            var (nv, msr, plans, activeId, boost, maxPct, maxFreq, epp) = await Task.Run(() => (
                ToolkitRuntime.Instance.Nvml.ReadTelemetry(),
                ToolkitRuntime.Instance.PawnIo.ReadPowerInfo(),
                WindowsPowerBridge.GetPowerPlans(),
                WindowsPowerBridge.GetActivePlan(),
                WindowsPowerBridge.GetBoostMode(),
                WindowsPowerBridge.GetMaxCpuStatePct(),
                WindowsPowerBridge.GetMaxCpuFreqMhz(),
                WindowsPowerBridge.GetEpp()
            ));
            if (!_pollGuard.CanPoll) return;

            if (nv.Available && nv.MaxPowerLimitWatts > nv.MinPowerLimitWatts)
            {
                GpuWattSlider.Minimum = nv.MinPowerLimitWatts;
                GpuWattSlider.Maximum = nv.MaxPowerLimitWatts;
                GpuWattSlider.Value = Math.Clamp(nv.CurrentPowerLimitWatts, GpuWattSlider.Minimum, GpuWattSlider.Maximum);
            }

            GpuMaxFpsSlider.Value = nv.DriverMaxFps <= 0 ? 0 : Math.Clamp(nv.DriverMaxFps, 30, 240);
            int pMode = nv.DriverPowerMode >= 0 ? nv.DriverPowerMode : 5;
            foreach (ComboBoxItem item in GpuDrsPowerModeBox.Items)
            {
                if (item.Tag?.ToString() == pMode.ToString()) { GpuDrsPowerModeBox.SelectedItem = item; break; }
            }
            if (GpuDrsPowerModeBox.SelectedIndex < 0) GpuDrsPowerModeBox.SelectedIndex = 0;

            var dev = DeviceModelService.Current;
            CpuModelTitleText.Text = string.IsNullOrEmpty(dev.CpuName) ? L.T("Power_CpuTitleDefault") : L.F("Power_CpuTitleFmt", dev.CpuName);

            if (dev.IsIntelCpu && msr.Available)
            {
                CpuPl1Slider.Value = Math.Clamp(msr.Pl1Watts, CpuPl1Slider.Minimum, CpuPl1Slider.Maximum);
                CpuPl2Slider.Value = Math.Clamp(msr.Pl2Watts, CpuPl2Slider.Minimum, CpuPl2Slider.Maximum);
                CpuTauSlider.Value = Math.Clamp(msr.Tau1Seconds, CpuTauSlider.Minimum, CpuTauSlider.Maximum);
                ApplyCpuMsrBtn.IsEnabled = msr.CanWrite;
            }
            else if (!dev.IsIntelCpu)
            {
                ApplyCpuMsrBtn.IsEnabled = false;
            }

            PowerPlanBox.ItemsSource = plans;
            foreach (var p in plans)
            {
                if (p.Id == activeId) { PowerPlanBox.SelectedItem = p; break; }
            }

            foreach (ComboBoxItem item in BoostModeBox.Items)
            {
                if (item.Tag?.ToString() == boost.ToString()) { BoostModeBox.SelectedItem = item; break; }
            }

            WinMaxPctSlider.Value = Math.Clamp(maxPct, 30, 100);
            WinMaxFreqSlider.Value = maxFreq <= 0 ? 700 : Math.Clamp(maxFreq, 800, 6000);
            WinEppSlider.Value = Math.Clamp(epp, 0, 100);
            UpdateSliderLabels();
            await RefreshLiveAsync();
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task RefreshLiveAsync()
    {
        if (!_pollGuard.CanPoll) return;
        var (nv, msr, lhm, activeFreqCap) = await Task.Run(() => (
            ToolkitRuntime.Instance.Nvml.ReadTelemetry(),
            ToolkitRuntime.Instance.PawnIo.ReadPowerInfo(),
            ToolkitRuntime.Instance.Libre.Sample(allowOpen: true),
            WindowsPowerBridge.GetMaxCpuFreqMhz()
        ));
        if (!_pollGuard.CanPoll) return;

        if (nv.Available)
        {
            GpuStatusTitle.Text = nv.Name;
            string fpsInfo = nv.DriverMaxFps > 0 ? L.F("Power_GpuFpsSuffixFmt", nv.DriverMaxFps) : "";
            GpuLiveReadout.Text = L.F("Power_GpuLiveFmt", nv.TemperatureC, nv.PowerDrawWatts, nv.CurrentPowerLimitWatts, nv.GraphicsClockMHz, fpsInfo);
            GpuDetailText.Text = nv.StatusText + (nv.ActiveLockedClockCapMHz > 0 ? L.F("Power_GpuClockLockSuffixFmt", nv.ActiveLockedClockCapMHz) : "");
        }
        else
        {
            GpuLiveReadout.Text = L.T("Power_GpuDisconnected");
            GpuDetailText.Text = nv.StatusText;
        }

        if (!DeviceModelService.Current.IsIntelCpu)
        {
            CpuLiveReadout.Text = L.T("Power_CpuNonIntel");
            CpuMsrStatusText.Text = L.T("Power_CpuNonIntelDetail");
            ApplyCpuMsrBtn.IsEnabled = false;
        }
        else if (msr.Available)
        {
            CpuLiveReadout.Text = L.F("Power_CpuLiveFmt", msr.PackageTempC, msr.PackagePowerWatts, msr.Pl1Watts, msr.Pl2Watts);
            CpuMsrStatusText.Text = msr.StatusText;
            ApplyCpuMsrBtn.IsEnabled = msr.CanWrite;
        }
        else
        {
            CpuLiveReadout.Text = L.T("Power_MsrUnavailable");
            CpuMsrStatusText.Text = msr.StatusText;
        }

        if (lhm.CpuAvgClockMhz > 0)
        {
            WinLiveReadout.Text = activeFreqCap > 0
                ? L.F("Power_WinLiveClockCapFmt", lhm.CpuAvgClockMhz / 1000.0, WindowsPowerBridge.FormatFreqGhz(activeFreqCap))
                : L.F("Power_WinLiveClockNoCapFmt", lhm.CpuAvgClockMhz / 1000.0);
        }
        else
        {
            WinLiveReadout.Text = activeFreqCap > 0
                ? L.F("Power_WinLiveCapOnlyFmt", WindowsPowerBridge.FormatFreqGhz(activeFreqCap))
                : L.T("Power_WinLiveNoCapOnly");
        }
        WinLiveReadout.Foreground = activeFreqCap > 0 ? BrushCapActive : BrushCapNormal;
    }

    private void UpdateSliderLabels()
    {
        if (GpuMaxFpsText != null && GpuMaxFpsSlider != null) GpuMaxFpsText.Text = GpuMaxFpsSlider.Value < 30 ? L.T("Power_UnlimitedShort") : $"{GpuMaxFpsSlider.Value:F0} FPS";
        if (GpuWattValueText != null && GpuWattSlider != null) GpuWattValueText.Text = $"{GpuWattSlider.Value:F0} W";
        if (GpuClockValueText != null && GpuClockSlider != null) GpuClockValueText.Text = $"{GpuClockSlider.Value:F0} MHz";
        if (CpuPl1ValueText != null && CpuPl1Slider != null) CpuPl1ValueText.Text = $"{CpuPl1Slider.Value:F0} W";
        if (CpuPl2ValueText != null && CpuPl2Slider != null) CpuPl2ValueText.Text = $"{CpuPl2Slider.Value:F0} W";
        if (CpuTauValueText != null && CpuTauSlider != null) CpuTauValueText.Text = $"{CpuTauSlider.Value:F0} s";
        if (WinMaxPctText != null && WinMaxPctSlider != null) WinMaxPctText.Text = $"{WinMaxPctSlider.Value:F0}%";
        if (WinMaxFreqText != null && WinMaxFreqSlider != null) WinMaxFreqText.Text = WinMaxFreqSlider.Value < 800 ? L.T("Power_UnlimitedShort") : WindowsPowerBridge.FormatFreqGhz((int)Math.Round(WinMaxFreqSlider.Value));
        if (WinEppText != null && WinEppSlider != null) WinEppText.Text = $"{WinEppSlider.Value:F0}";
    }

    private void OnGpuFpsSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (GpuMaxFpsText != null) GpuMaxFpsText.Text = e.NewValue < 30 ? L.T("Power_UnlimitedShort") : $"{e.NewValue:F0} FPS"; }
    private void OnGpuWattSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (GpuWattValueText != null) GpuWattValueText.Text = $"{e.NewValue:F0} W"; }
    private void OnGpuClockSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (GpuClockValueText != null) GpuClockValueText.Text = $"{e.NewValue:F0} MHz"; }
    private void OnCpuSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (IsLoaded) UpdateSliderLabels(); }
    private void OnWinSlidersChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (IsLoaded) UpdateSliderLabels(); }

    private async void OnApplyGpuDriver(object sender, RoutedEventArgs e)
    {
        int fps = GpuMaxFpsSlider.Value < 30 ? 0 : (int)Math.Round(GpuMaxFpsSlider.Value);
        int pmode = GpuDrsPowerModeBox.SelectedItem is ComboBoxItem ci && int.TryParse(ci.Tag?.ToString(), out int pm) ? pm : 5;
        var (ok, msg) = await Task.Run(() =>
        {
            bool s = ToolkitRuntime.Instance.Nvml.SetDriverLimits(fps, pmode, out string m);
            return (s, m);
        });
        if (ok)
        {
            string valStr = fps == 0 ? L.T("Power_NoFps") : $"{fps} FPS";
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.GpuControl, L.F("Power_OsdDrvFmt", valStr), msg, "\uEC4A", null, fps == 0 ? 1.0 : Math.Clamp(fps / 240.0, 0.1, 1.0));
        }
        MainWindow.CurrentWindow?.Notify(L.T("Power_NotifyDrv"), msg, ok ? ControlAppearance.Success : ControlAppearance.Danger);
        await RefreshLiveAsync();
    }

    private async void OnGpuFpsPreset(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string tag } && int.TryParse(tag, out int fps))
        {
            GpuMaxFpsSlider.Value = fps;
            int pmode = GpuDrsPowerModeBox.SelectedItem is ComboBoxItem ci && int.TryParse(ci.Tag?.ToString(), out int pm) ? pm : 5;
            var (ok, msg) = await Task.Run(() =>
            {
                bool s = ToolkitRuntime.Instance.Nvml.SetDriverLimits(fps, pmode, out string m);
                return (s, m);
            });
            if (ok)
            {
                string valStr = fps == 0 ? L.T("Power_NoFps") : $"{fps} FPS";
                ToolkitRuntime.Instance.Osd.Show(OsdCategory.GpuControl, L.F("Power_OsdFpsFmt", valStr), msg, "\uEC4A", null, fps == 0 ? 1.0 : Math.Clamp(fps / 240.0, 0.1, 1.0));
            }
            MainWindow.CurrentWindow?.Notify(L.T("Power_NotifyFps"), msg, ok ? ControlAppearance.Success : ControlAppearance.Danger);
            await RefreshLiveAsync();
        }
    }

    private async void OnApplyGpuWatt(object sender, RoutedEventArgs e)
    {
        int w = (int)Math.Round(GpuWattSlider.Value);
        var (ok, msg) = await Task.Run(() =>
        {
            bool s = ToolkitRuntime.Instance.SetGpuPowerLimit(w, true, out string m);
            return (s, m);
        });
        MainWindow.CurrentWindow?.Notify(L.T("Power_NotifyGpuWatt"), msg, ok ? ControlAppearance.Success : ControlAppearance.Caution);
        await RefreshLiveAsync();
    }

    private async void OnApplyGpuClock(object sender, RoutedEventArgs e)
    {
        int mhz = (int)Math.Round(GpuClockSlider.Value);
        var (ok, msg) = await Task.Run(() =>
        {
            bool s = ToolkitRuntime.Instance.SetGpuClockCap(mhz, true, out string m);
            return (s, m);
        });
        MainWindow.CurrentWindow?.Notify(L.T("Power_NotifyGpuLock"), msg, ok ? ControlAppearance.Success : ControlAppearance.Caution);
        await RefreshLiveAsync();
    }

    private async void OnResetGpuClock(object sender, RoutedEventArgs e)
    {
        var (ok, msg) = await Task.Run(() =>
        {
            bool s = ToolkitRuntime.Instance.SetGpuClockCap(0, true, out string m);
            return (s, m);
        });
        MainWindow.CurrentWindow?.Notify(L.T("Power_NotifyGpuFreq"), msg, ok ? ControlAppearance.Info : ControlAppearance.Caution);
        await RefreshLiveAsync();
    }

    private async void OnResetVbiosDefaults(object sender, RoutedEventArgs e)
    {
        var (ok, msg, defWatt) = await Task.Run(() =>
        {
            bool clkOk = ToolkitRuntime.Instance.SetGpuClockCap(0, true, out string clkMsg);
            var nvml = ToolkitRuntime.Instance.Nvml.ReadTelemetry();
            double targetW = nvml.DefaultPowerLimitWatts > 0 ? nvml.DefaultPowerLimitWatts : 85;
            bool wattOk = true;
            string wattMsg = "";
            if (nvml.DefaultPowerLimitWatts > 0)
                wattOk = ToolkitRuntime.Instance.SetGpuPowerLimit((int)Math.Round(targetW), false, out wattMsg);

            string combined = string.IsNullOrWhiteSpace(wattMsg) ? clkMsg : $"{clkMsg} | {wattMsg}";
            return (clkOk || wattOk, combined, targetW);
        });

        GpuWattSlider.Value = Math.Clamp(defWatt, GpuWattSlider.Minimum, GpuWattSlider.Maximum);
        GpuClockSlider.Value = 1800;
        UpdateSliderLabels();

        MainWindow.CurrentWindow?.Notify(L.T("Power_VbiosTitle"), msg, ok ? ControlAppearance.Info : ControlAppearance.Caution);
        await RefreshLiveAsync();
    }

    private async void OnCpuPreset(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string tag })
        {
            var parts = tag.Split(',');
            if (parts.Length == 2 && double.TryParse(parts[0], out double p1) && double.TryParse(parts[1], out double p2))
            {
                CpuPl1Slider.Value = p1;
                CpuPl2Slider.Value = p2;
                double tau = CpuTauSlider.Value; // Capture UI value BEFORE Task.Run!
                var (ok, msg) = await Task.Run(() =>
                {
                    bool s = ToolkitRuntime.Instance.SetCpuMsrLimits(p1, p2, tau, true, out string m);
                    return (s, m);
                });
                MainWindow.CurrentWindow?.Notify(L.T("Power_NotifyCpuWall"), msg, ok ? ControlAppearance.Success : ControlAppearance.Caution);
                await RefreshLiveAsync();
            }
        }
    }

    private async void OnApplyCpuMsr(object sender, RoutedEventArgs e)
    {
        double p1 = Math.Round(CpuPl1Slider.Value);
        double p2 = Math.Max(p1, Math.Round(CpuPl2Slider.Value));
        double tau = Math.Round(CpuTauSlider.Value);
        var (ok, msg) = await Task.Run(() =>
        {
            bool s = ToolkitRuntime.Instance.SetCpuMsrLimits(p1, p2, tau, true, out string m);
            return (s, m);
        });
        MainWindow.CurrentWindow?.Notify(L.T("Power_NotifyCpuWall"), msg, ok ? ControlAppearance.Success : ControlAppearance.Caution);
        await RefreshLiveAsync();
    }

    private void OnSaveAsStartupProfile(object sender, RoutedEventArgs e)
    {
        var cfg = ConfigService.Current;
        cfg.ApplyPowerCapsOnStartup = true;
        cfg.StartupProfile = new PowerCapProfile
        {
            Name = L.T("Power_StartupProfileName"),
            CpuPl1Watts = (int)Math.Round(CpuPl1Slider.Value),
            CpuPl2Watts = (int)Math.Round(CpuPl2Slider.Value),
            CpuTauSeconds = (int)Math.Round(CpuTauSlider.Value),
            GpuPowerLimitWatts = (int)Math.Round(GpuWattSlider.Value),
            WindowsBoostMode = BoostModeBox.SelectedItem is ComboBoxItem ci && int.TryParse(ci.Tag?.ToString(), out int b) ? b : null,
            WindowsMaxCpuPct = (int)Math.Round(WinMaxPctSlider.Value),
            WindowsMaxFreqMhz = WinMaxFreqSlider.Value < 800 ? 0 : (int)Math.Round(WinMaxFreqSlider.Value),
            WindowsEpp = (int)Math.Round(WinEppSlider.Value)
        };
        ConfigService.Save();
        MainWindow.CurrentWindow?.Notify(L.T("Power_SavedTitle"), L.T("Power_SavedMsg"), ControlAppearance.Success);
    }

    private void OnPowerPlanChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (PowerPlanBox.SelectedItem is PowerPlanItem plan)
        {
            WindowsPowerBridge.SetActivePlan(plan.Id);
            MainWindow.CurrentWindow?.Notify(L.T("Power_PlanTitle"), L.F("Power_PlanSwitchedFmt", plan.Name), ControlAppearance.Info);
        }
    }

    private async void OnWinFreqPreset(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string tag } && int.TryParse(tag, out int mhz))
        {
            WinMaxFreqSlider.Value = mhz <= 0 ? 700 : Math.Clamp(mhz, 800, 6000);
            await ApplyWinMaxFreqCoreAsync(mhz <= 0 ? 0 : mhz);
        }
    }

    private async void OnApplyWinMaxFreq(object sender, RoutedEventArgs e)
    {
        int freq = WinMaxFreqSlider.Value < 800 ? 0 : (int)Math.Round(WinMaxFreqSlider.Value);
        await ApplyWinMaxFreqCoreAsync(freq);
    }

    private async Task ApplyWinMaxFreqCoreAsync(int freqMhz)
    {
        var (ok, msg) = await Task.Run(() =>
        {
            bool s = ToolkitRuntime.Instance.SetCpuMaxFreqMhz(freqMhz, showOsd: true, out string m);
            return (s, m);
        });
        MainWindow.CurrentWindow?.Notify(L.T("Power_NotifyCpuFreq"), msg, ok ? ControlAppearance.Success : ControlAppearance.Danger);
        await RefreshLiveAsync();
    }

    private async void OnApplyWinPower(object sender, RoutedEventArgs e)
    {
        int boost = BoostModeBox.SelectedItem is ComboBoxItem ci && int.TryParse(ci.Tag?.ToString(), out int b) ? b : 2;
        int pct = (int)Math.Round(WinMaxPctSlider.Value);
        int freq = WinMaxFreqSlider.Value < 800 ? 0 : (int)Math.Round(WinMaxFreqSlider.Value);
        int epp = (int)Math.Round(WinEppSlider.Value);

        await Task.Run(() =>
        {
            WindowsPowerBridge.SetBoostMode(boost);
            WindowsPowerBridge.SetMaxCpuStatePct(pct);
            WindowsPowerBridge.SetMaxCpuFreqMhz(freq);
            WindowsPowerBridge.SetEpp(epp);
        });
        int readFreq = await Task.Run(WindowsPowerBridge.GetMaxCpuFreqMhz);

        string freqStr = readFreq <= 0 ? L.T("Power_NoFreq") : WindowsPowerBridge.FormatFreqGhz(readFreq);
        ToolkitRuntime.Instance.Osd.Show(OsdCategory.PowerLimit, L.T("Power_OsdWinSys"), L.F("Power_OsdWinSysSubFmt", boost, pct, freqStr), "\uE950", null, pct / 100.0);
        MainWindow.CurrentWindow?.Notify(L.T("Power_NotifyWinTitle"), L.F("Power_NotifyWinSubFmt", boost, pct, freqStr, epp), ControlAppearance.Success);
        await RefreshLiveAsync();
    }

    private async void OnResetWinPower(object sender, RoutedEventArgs e)
    {
        _loading = true;
        BoostModeBox.SelectedIndex = 2;
        WinMaxPctSlider.Value = 100;
        WinMaxFreqSlider.Value = 700;
        WinEppSlider.Value = 50;
        UpdateSliderLabels();
        _loading = false;

        await Task.Run(() =>
        {
            WindowsPowerBridge.SetBoostMode(2);
            WindowsPowerBridge.SetMaxCpuStatePct(100);
            WindowsPowerBridge.SetMaxCpuFreqMhz(0);
            WindowsPowerBridge.SetEpp(50);
        });
        MainWindow.CurrentWindow?.Notify(L.T("Power_ResetTitle"), L.T("Power_ResetMsg"), ControlAppearance.Info);
        await RefreshLiveAsync();
    }
}
