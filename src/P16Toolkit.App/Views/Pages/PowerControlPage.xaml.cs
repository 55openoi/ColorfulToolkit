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
    private readonly DispatcherTimer _timer;
    private bool _loading;

    public PowerControlPage()
    {
        InitializeComponent();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        _timer.Tick += async (_, _) => await RefreshLiveAsync();

        Loaded += async (_, _) =>
        {
            await LoadInitialAsync();
            _timer.Start();
        };
        Unloaded += (_, _) => _timer.Stop();
    }

    private async Task LoadInitialAsync()
    {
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
            CpuModelTitleText.Text = string.IsNullOrEmpty(dev.CpuName) ? "处理器 PL1 / PL2 功耗控制" : $"{dev.CpuName} · PL1 / PL2 控制";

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
            WinMaxFreqSlider.Value = maxFreq == 0 ? 0 : Math.Clamp(maxFreq, 1000, 4500);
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
        var (nv, msr) = await Task.Run(() => (
            ToolkitRuntime.Instance.Nvml.ReadTelemetry(),
            ToolkitRuntime.Instance.PawnIo.ReadPowerInfo()
        ));

        if (nv.Available)
        {
            GpuStatusTitle.Text = nv.Name;
            string fpsInfo = nv.DriverMaxFps > 0 ? $" · 上限 {nv.DriverMaxFps} FPS" : "";
            GpuLiveReadout.Text = $"{nv.TemperatureC} °C · 实时 {nv.PowerDrawWatts:F1} W · 上限 {nv.CurrentPowerLimitWatts:F0} W · {nv.GraphicsClockMHz} MHz{fpsInfo}";
            GpuDetailText.Text = nv.StatusText + (nv.ActiveLockedClockCapMHz > 0 ? $" · 当前锁频 ≤ {nv.ActiveLockedClockCapMHz} MHz" : "");
        }
        else
        {
            GpuLiveReadout.Text = "未连接（可能处于休眠或核显模式）";
            GpuDetailText.Text = nv.StatusText;
        }

        if (!DeviceModelService.Current.IsIntelCpu)
        {
            CpuLiveReadout.Text = "非 Intel 平台（可用下方 Windows 调优）";
            CpuMsrStatusText.Text = "检测到非 Intel 处理器（如 AMD Ryzen）：Intel MSR 0x610 功耗墙不适用，请直接使用下方 Windows 睿频/最高频率/EPP 控温策略。";
            ApplyCpuMsrBtn.IsEnabled = false;
        }
        else if (msr.Available)
        {
            CpuLiveReadout.Text = $"{msr.PackageTempC:F0} °C · 封装功耗 {msr.PackagePowerWatts:F1} W · 当前 PL1={msr.Pl1Watts:F0}W / PL2={msr.Pl2Watts:F0}W";
            CpuMsrStatusText.Text = msr.StatusText;
            ApplyCpuMsrBtn.IsEnabled = msr.CanWrite;
        }
        else
        {
            CpuLiveReadout.Text = "MSR 不可用";
            CpuMsrStatusText.Text = msr.StatusText;
        }
    }

    private void UpdateSliderLabels()
    {
        if (GpuMaxFpsText != null && GpuMaxFpsSlider != null) GpuMaxFpsText.Text = GpuMaxFpsSlider.Value < 30 ? "不限制" : $"{GpuMaxFpsSlider.Value:F0} FPS";
        if (GpuWattValueText != null && GpuWattSlider != null) GpuWattValueText.Text = $"{GpuWattSlider.Value:F0} W";
        if (GpuClockValueText != null && GpuClockSlider != null) GpuClockValueText.Text = $"{GpuClockSlider.Value:F0} MHz";
        if (CpuPl1ValueText != null && CpuPl1Slider != null) CpuPl1ValueText.Text = $"{CpuPl1Slider.Value:F0} W";
        if (CpuPl2ValueText != null && CpuPl2Slider != null) CpuPl2ValueText.Text = $"{CpuPl2Slider.Value:F0} W";
        if (CpuTauValueText != null && CpuTauSlider != null) CpuTauValueText.Text = $"{CpuTauSlider.Value:F0} s";
        if (WinMaxPctText != null && WinMaxPctSlider != null) WinMaxPctText.Text = $"{WinMaxPctSlider.Value:F0}%";
        if (WinMaxFreqText != null && WinMaxFreqSlider != null) WinMaxFreqText.Text = WinMaxFreqSlider.Value < 100 ? "不限制" : $"{WinMaxFreqSlider.Value:F0} MHz";
        if (WinEppText != null && WinEppSlider != null) WinEppText.Text = $"{WinEppSlider.Value:F0}";
    }

    private void OnGpuFpsSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (GpuMaxFpsText != null) GpuMaxFpsText.Text = e.NewValue < 30 ? "不限制" : $"{e.NewValue:F0} FPS"; }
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
            string valStr = fps == 0 ? "不限帧" : $"{fps} FPS";
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.PowerLimit, $"显卡驱动策略 · {valStr}", msg, "\uEC4A", null, fps == 0 ? 1.0 : Math.Clamp(fps / 240.0, 0.1, 1.0));
        }
        MainWindow.CurrentWindow?.Notify("NVIDIA 驱动限功耗", msg, ok ? ControlAppearance.Success : ControlAppearance.Danger);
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
                string valStr = fps == 0 ? "不限帧" : $"{fps} FPS";
                ToolkitRuntime.Instance.Osd.Show(OsdCategory.PowerLimit, $"显卡帧率封顶 · {valStr}", msg, "\uEC4A", null, fps == 0 ? 1.0 : Math.Clamp(fps / 240.0, 0.1, 1.0));
            }
            MainWindow.CurrentWindow?.Notify("NVIDIA 帧率封顶", msg, ok ? ControlAppearance.Success : ControlAppearance.Danger);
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
        MainWindow.CurrentWindow?.Notify("显卡功耗限制", msg, ok ? ControlAppearance.Success : ControlAppearance.Caution);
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
        MainWindow.CurrentWindow?.Notify("显卡锁频", msg, ok ? ControlAppearance.Success : ControlAppearance.Caution);
        await RefreshLiveAsync();
    }

    private async void OnResetGpuClock(object sender, RoutedEventArgs e)
    {
        var (ok, msg) = await Task.Run(() =>
        {
            bool s = ToolkitRuntime.Instance.SetGpuClockCap(0, true, out string m);
            return (s, m);
        });
        MainWindow.CurrentWindow?.Notify("显卡频率", msg, ok ? ControlAppearance.Info : ControlAppearance.Caution);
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
                MainWindow.CurrentWindow?.Notify("CPU 功耗墙", msg, ok ? ControlAppearance.Success : ControlAppearance.Caution);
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
        MainWindow.CurrentWindow?.Notify("CPU 功耗墙", msg, ok ? ControlAppearance.Success : ControlAppearance.Caution);
        await RefreshLiveAsync();
    }

    private void OnSaveAsStartupProfile(object sender, RoutedEventArgs e)
    {
        var cfg = ConfigService.Current;
        cfg.ApplyPowerCapsOnStartup = true;
        cfg.StartupProfile = new PowerCapProfile
        {
            Name = "开机自动功耗限制",
            CpuPl1Watts = (int)Math.Round(CpuPl1Slider.Value),
            CpuPl2Watts = (int)Math.Round(CpuPl2Slider.Value),
            CpuTauSeconds = (int)Math.Round(CpuTauSlider.Value),
            GpuPowerLimitWatts = (int)Math.Round(GpuWattSlider.Value),
            WindowsBoostMode = BoostModeBox.SelectedItem is ComboBoxItem ci && int.TryParse(ci.Tag?.ToString(), out int b) ? b : null,
            WindowsMaxCpuPct = (int)Math.Round(WinMaxPctSlider.Value),
            WindowsMaxFreqMhz = (int)Math.Round(WinMaxFreqSlider.Value),
            WindowsEpp = (int)Math.Round(WinEppSlider.Value)
        };
        ConfigService.Save();
        MainWindow.CurrentWindow?.Notify("已保存配置", "下次开机与睡眠唤醒后将自动恢复当前 CPU/GPU 功耗限制。", ControlAppearance.Success);
    }

    private void OnPowerPlanChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (PowerPlanBox.SelectedItem is PowerPlanItem plan)
        {
            WindowsPowerBridge.SetActivePlan(plan.Id);
            MainWindow.CurrentWindow?.Notify("电源计划", $"已切换至 {plan.Name}", ControlAppearance.Info);
        }
    }

    private async void OnApplyWinPower(object sender, RoutedEventArgs e)
    {
        int boost = BoostModeBox.SelectedItem is ComboBoxItem ci && int.TryParse(ci.Tag?.ToString(), out int b) ? b : 2;
        int pct = (int)Math.Round(WinMaxPctSlider.Value);
        int freq = WinMaxFreqSlider.Value < 100 ? 0 : (int)Math.Round(WinMaxFreqSlider.Value);
        int epp = (int)Math.Round(WinEppSlider.Value);

        await Task.Run(() =>
        {
            WindowsPowerBridge.SetBoostMode(boost);
            WindowsPowerBridge.SetMaxCpuStatePct(pct);
            WindowsPowerBridge.SetMaxCpuFreqMhz(freq);
            WindowsPowerBridge.SetEpp(epp);
        });

        string freqStr = freq == 0 ? "不限频" : $"{freq} MHz";
        ToolkitRuntime.Instance.Osd.Show(OsdCategory.PowerLimit, "系统调度策略", $"睿频{boost} · 上限{pct}% · {freqStr}", "\uE950", null, pct / 100.0);
        MainWindow.CurrentWindow?.Notify("Windows 调度策略", $"已生效：睿频={boost}，上限={pct}%，{freqStr}，EPP={epp}", ControlAppearance.Success);
    }

    private async void OnResetWinPower(object sender, RoutedEventArgs e)
    {
        _loading = true;
        BoostModeBox.SelectedIndex = 2;
        WinMaxPctSlider.Value = 100;
        WinMaxFreqSlider.Value = 0;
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
        MainWindow.CurrentWindow?.Notify("已恢复默认", "已恢复 Windows 处理器性能调度默认值。", ControlAppearance.Info);
    }
}
