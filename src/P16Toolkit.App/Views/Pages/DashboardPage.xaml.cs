using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using P16Toolkit.Hardware;
using P16Toolkit.Services;
using Wpf.Ui.Controls;
using Color = System.Windows.Media.Color;
using ComboBox = System.Windows.Controls.ComboBox;
using MessageBox = Wpf.Ui.Controls.MessageBox;
using MessageBoxResult = Wpf.Ui.Controls.MessageBoxResult;

namespace P16Toolkit.Views.Pages;

public partial class DashboardPage : Page
{
    private static readonly SolidColorBrush BrushAmber = FreezeBrush(Color.FromRgb(251, 191, 36));
    private static readonly SolidColorBrush BrushRed = FreezeBrush(Color.FromRgb(239, 68, 68));
    private static readonly SolidColorBrush BrushBlue = FreezeBrush(Color.FromRgb(96, 165, 250));
    private static readonly SolidColorBrush BrushGreen = FreezeBrush(Color.FromRgb(74, 222, 128));

    private static SolidColorBrush FreezeBrush(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private readonly DispatcherTimer _timer;
    private bool _sampling;
    private bool _syncingUi;
    private TelemetrySnapshot? _lastSnap;

    public DashboardPage()
    {
        InitializeComponent();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        _timer.Tick += async (_, _) => await RefreshAsync();

        Loaded += async (_, _) =>
        {
            await RefreshAsync();
            _timer.Start();
            ToolkitRuntime.Instance.StateChanged += OnExternalStateChanged;
            if (Window.GetWindow(this) is { } w)
                w.IsVisibleChanged += OnOwnerWindowVisibilityChanged;
        };
        Unloaded += (_, _) =>
        {
            _timer.Stop();
            ToolkitRuntime.Instance.StateChanged -= OnExternalStateChanged;
            if (Window.GetWindow(this) is { } w)
                w.IsVisibleChanged -= OnOwnerWindowVisibilityChanged;
        };
    }

    private void OnOwnerWindowVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true) _timer.Start();
        else _timer.Stop();
    }

    private void OnExternalStateChanged() => _ = Dispatcher.InvokeAsync(async () => await RefreshAsync());

    private async Task RefreshAsync()
    {
        if (_sampling) return;
        _sampling = true;
        try
        {
            var snap = await Task.Run(() => ToolkitRuntime.Instance.CaptureSnapshot());
            var kb = await Task.Run(() => InsydeDchuBridge.GetKbLight());
            var chg = await Task.Run(() => InsydeDchuBridge.GetCharger());
            int blue = await Task.Run(() => InsydeDchuBridge.GetBlueLight());
            bool cam = await Task.Run(() => InsydeDchuBridge.GetCamera());
            bool? tp = DisplayAndSystemBridge.GetTouchpadEnabled();

            _lastSnap = snap;

            // --- CPU Sensor Card ---
            double cpuTemp = snap.CpuMsr.PackageTempC > 0 ? snap.CpuMsr.PackageTempC
                : (snap.Lhm.CpuPackageTempC > 0 ? snap.Lhm.CpuPackageTempC : snap.ClevoSensors.CpuTemp);
            double cpuWatts = snap.CpuMsr.PackagePowerWatts > 0 ? snap.CpuMsr.PackagePowerWatts : snap.Lhm.CpuPackagePowerW;
            double cpuGhz = snap.Lhm.CpuAvgClockMhz > 0 ? snap.Lhm.CpuAvgClockMhz / 1000.0 : 0;

            BarCpuLoad.Value = Math.Clamp(snap.Lhm.CpuLoadPct, 0, 100);
            ValCpuLoad.Text = $"{snap.Lhm.CpuLoadPct:F0}%";

            BarCpuClock.Value = Math.Clamp(cpuGhz * 1000.0 / DeviceModelService.Current.CpuMaxClockMhz * 100.0, 0, 100);
            ValCpuClock.Text = cpuGhz > 0 ? $"{cpuGhz:F1} GHz" : "-";

            BarCpuTemp.Value = Math.Clamp(cpuTemp, 0, 100);
            ValCpuTemp.Text = cpuTemp > 0 ? $"{cpuTemp:F0} °C" : "-";

            BarCpuPower.Value = Math.Clamp(cpuWatts / 115.0 * 100.0, 0, 100);
            ValCpuPower.Text = cpuWatts > 0 ? $"{cpuWatts:F1} W" : "-";

            BarCpuFan.Value = Math.Clamp(snap.ClevoSensors.Fan1Pct, 0, 100);
            ValCpuFan.Text = $"{snap.ClevoSensors.Fan1Rpm} 转";

            // --- GPU Sensor Card ---
            if (snap.Nvidia.Available)
            {
                BarGpuLoad.Value = Math.Clamp(snap.Nvidia.GpuUtilizationPct, 0, 100);
                ValGpuLoad.Text = $"{snap.Nvidia.GpuUtilizationPct}%";

                BarGpuClock.Value = Math.Clamp(snap.Nvidia.GraphicsClockMHz / 2800.0 * 100.0, 0, 100);
                ValGpuClock.Text = $"{snap.Nvidia.GraphicsClockMHz} MHz";

                BarGpuMem.Value = Math.Clamp(snap.Nvidia.MemoryClockMHz / 8500.0 * 100.0, 0, 100);
                ValGpuMem.Text = $"{snap.Nvidia.MemoryClockMHz} MHz";

                BarGpuTemp.Value = Math.Clamp(snap.Nvidia.TemperatureC, 0, 100);
                ValGpuTemp.Text = $"{snap.Nvidia.TemperatureC} °C / {snap.Nvidia.PowerDrawWatts:F0} W";
            }
            else
            {
                BarGpuLoad.Value = 0; ValGpuLoad.Text = "-";
                BarGpuClock.Value = 0; ValGpuClock.Text = "-";
                BarGpuMem.Value = 0; ValGpuMem.Text = "-";
                BarGpuTemp.Value = Math.Clamp(snap.ClevoSensors.GpuTemp, 0, 100);
                ValGpuTemp.Text = snap.DgpuState.State is DgpuSleepState.PoweredOff or DgpuSleepState.Disabled ? "-" : $"{snap.ClevoSensors.GpuTemp} °C";
            }

            BarGpuFan.Value = Math.Clamp(snap.ClevoSensors.Fan2Pct, 0, 100);
            ValGpuFan.Text = snap.ClevoSensors.Fan2Rpm > 0 ? $"{snap.ClevoSensors.Fan2Rpm} 转" : "-";

            // --- dGPU Sleep Card ---
            DgpuStateText.Text = snap.DgpuState.StatusLabel;
            switch (snap.DgpuState.State)
            {
                case DgpuSleepState.PoweredOff:
                    DgpuDot.Fill = BrushAmber;
                    BtnDgpuAction.IsEnabled = true;
                    BtnDgpuAction.Content = "休眠状态 (可重置)";
                    MenuDisableDgpu.Header = "彻底停用独显 (纯核显免重启切换)";
                    break;
                case DgpuSleepState.Disabled:
                    DgpuDot.Fill = BrushRed;
                    BtnDgpuAction.IsEnabled = true;
                    BtnDgpuAction.Content = "重新启用独显";
                    MenuDisableDgpu.Header = "重新启用 RTX 4060 独显";
                    break;
                case DgpuSleepState.DiscreteDirect:
                    DgpuDot.Fill = BrushBlue;
                    BtnDgpuAction.IsEnabled = false;
                    BtnDgpuAction.Content = "直连模式不可休眠";
                    break;
                default:
                    int cnt = snap.Nvidia.ActiveProcesses.Count;
                    DgpuDot.Fill = BrushGreen;
                    DgpuStateText.Text = cnt > 0 ? $"活动中 ({cnt} 进程)" : "工作中 (D0)";
                    BtnDgpuAction.IsEnabled = snap.GpuMux?.Current != GpuMode.DiscreteOnly;
                    BtnDgpuAction.Content = "v 休眠 / 停用显卡";
                    MenuDisableDgpu.Header = "彻底停用独显 (纯核显免重启切换)";
                    break;
            }

            // --- Sync Controls safely without triggering events ---
            _syncingUi = true;
            try
            {
                SelectComboByTag(CmbPowerMode, ((int)snap.ClevoMode).ToString());
                SelectComboByTag(CmbFanMode, snap.FanMode.ToString());
                SelectComboByTag(CmbChargeMode, chg.Enabled ? "1" : "0");
                BatteryHintText.Text = snap.Battery.Present
                    ? $"电量 {snap.Battery.ChargePercent}% · {(chg.Enabled ? $"阈值 {chg.Start}%~{chg.Stop}%" : "常规 100%")}"
                    : "养护保护可延长电池寿命";

                if (snap.GpuMux != null && snap.GpuMux.SupportMask != 0)
                {
                    CmbMuxMode.IsEnabled = true;
                    SelectComboByTag(CmbMuxMode, ((int)snap.GpuMux.Current).ToString());
                    foreach (ComboBoxItem item in CmbMuxMode.Items)
                    {
                        if (int.TryParse(item.Tag?.ToString(), out int m))
                            item.IsEnabled = snap.GpuMux.Supports((GpuMode)m);
                    }
                }
                else
                {
                    CmbMuxMode.IsEnabled = false;
                }

                CmbChargeMode.IsEnabled = chg.Supported;

                SelectComboByTag(CmbDrsFps, snap.Nvidia.DriverMaxFps.ToString());
                ResolutionText.Text = $"{snap.DisplayMode.Width} × {snap.DisplayMode.Height}";
                SyncRefreshRatesCombo(snap.DisplayMode.RefreshHz);
                SelectComboByTag(CmbBlueLight, blue <= 1 ? "0" : blue <= 4 ? "3" : blue <= 7 ? "6" : "9");

                if (kb != null)
                    SelectComboByTag(CmbKbBacklight, kb.On ? kb.Level.ToString() : "0");

                SwOsdEnabled.IsChecked = ConfigService.Current.Osd.Enabled;
                SwCamera.IsChecked = cam;
                SwTouchpad.IsChecked = tp ?? true;
            }
            finally
            {
                _syncingUi = false;
            }
        }
        finally
        {
            _sampling = false;
        }
    }

    private void SyncRefreshRatesCombo(int activeHz)
    {
        var rates = DisplayAndSystemBridge.GetSupportedRefreshRatesForCurrentResolution();
        if (rates.Count == 0) rates.Add(activeHz > 0 ? activeHz : 60);

        bool needRebuild = CmbRefreshRate.Items.Count != rates.Count;
        if (!needRebuild)
        {
            for (int i = 0; i < rates.Count; i++)
            {
                if (CmbRefreshRate.Items[i] is not ComboBoxItem ci || ci.Tag?.ToString() != rates[i].ToString())
                {
                    needRebuild = true;
                    break;
                }
            }
        }

        if (needRebuild)
        {
            CmbRefreshRate.Items.Clear();
            foreach (int r in rates)
            {
                CmbRefreshRate.Items.Add(new ComboBoxItem { Content = $"{r} Hz", Tag = r.ToString() });
            }
        }
        SelectComboByTag(CmbRefreshRate, activeHz.ToString());
    }

    private static void SelectComboByTag(ComboBox box, string tag)
    {
        foreach (ComboBoxItem item in box.Items)
        {
            if (item.Tag?.ToString() == tag) { box.SelectedItem = item; return; }
        }
    }

    private async void OnPowerModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbPowerMode.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int m))
        {
            await Task.Run(() => ToolkitRuntime.Instance.SetClevoPowerMode((PowerMode)m, showOsd: true));
            await RefreshAsync();
        }
    }

    private async void OnFanModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbFanMode.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int m))
        {
            await Task.Run(() => ToolkitRuntime.Instance.SetFanMode(m, showOsd: true));
            await RefreshAsync();
        }
    }

    private async void OnChargeModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbChargeMode.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int m))
        {
            bool enable = m == 1;
            var chg = await Task.Run(() => InsydeDchuBridge.GetCharger());
            int s = chg.Start > 0 ? chg.Start : 70;
            int st = chg.Stop > 0 ? chg.Stop : 80;
            if (st <= s) { s = 70; st = 80; }
            bool ok = await Task.Run(() => InsydeDchuBridge.SetCharger(enable, s, st));
            MainWindow.CurrentWindow?.Notify("充电模式", ok ? (enable ? $"已设为养护保护 ({s}%~{st}%)" : "已设为常规充满 100%") : InsydeDchuBridge.LastError, ok ? ControlAppearance.Success : ControlAppearance.Danger);
            await RefreshAsync();
        }
    }

    private async void OnMuxModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbMuxMode.SelectedItem is not ComboBoxItem item || !int.TryParse(item.Tag?.ToString(), out int m)) return;

        var target = (GpuMode)m;
        var current = _lastSnap?.GpuMux?.Current ?? GpuMode.Unknown;
        if (target == current) return;

        bool ok = await Task.Run(() => InsydeDchuBridge.SetGpu(target));
        if (!ok)
        {
            MainWindow.CurrentWindow?.Notify("显卡工作模式", InsydeDchuBridge.LastError, ControlAppearance.Danger);
            await RefreshAsync();
            return;
        }

        string modeName = target switch
        {
            GpuMode.Hybrid => "混合模式",
            GpuMode.DiscreteOnly => "独显直连模式",
            GpuMode.IntegratedOnly => "纯核显模式",
            GpuMode.Dynamic => "Dynamic 模式",
            _ => "新模式"
        };

        var box = new MessageBox
        {
            Title = "需要重启电脑",
            Content = $"已将显卡工作模式切换为「{modeName}」。\n该设置需要重启电脑后才能生效，是否立刻重启？",
            PrimaryButtonText = "立即重启",
            CloseButtonText = "稍后重启"
        };
        var res = await box.ShowDialogAsync();
        if (res == MessageBoxResult.Primary)
        {
            ConfigService.Save();
            Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 2 /c \"P16 Toolkit：切换显卡工作模式\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
        else
        {
            MainWindow.CurrentWindow?.Notify("显卡工作模式", $"已设为 {modeName}，将在下次重启后生效", ControlAppearance.Success);
        }
    }

    private async void OnMuxInfoClick(object sender, RoutedEventArgs e)
    {
        var box = new MessageBox
        {
            Title = "关于显卡工作模式",
            Content =
                "混合模式 (Hybrid)：\n核显与独显都会启用，系统按负载自动切换，支持在不重启的情况下让独显休眠省电。\n\n" +
                "独显直连模式 (Discrete Only)：\n仅使用独立显卡直接输出画面，能释放全部显卡与屏幕性能，但耗电增加且无法休眠独显。\n\n" +
                "纯核显模式 (Integrated Only)：\n彻底关闭独立显卡以获得最长续航。\n\n" +
                "所有模式切换后均需重启电脑生效。",
            CloseButtonText = "关闭"
        };
        await box.ShowDialogAsync();
    }

    private async void OnShowGpuProcsClick(object sender, RoutedEventArgs e)
    {
        var snap = _lastSnap ?? await Task.Run(() => ToolkitRuntime.Instance.CaptureSnapshot());
        if (snap.DgpuState.State == DgpuSleepState.Disabled)
        {
            MainWindow.CurrentWindow?.Notify("独立显卡", "当前 RTX 4060 已被停用，无占用进程。", ControlAppearance.Info);
            return;
        }

        var procs = snap.Nvidia.ActiveProcesses;
        if (procs.Count == 0)
        {
            MainWindow.CurrentWindow?.Notify("独立显卡", "当前没有检测到占用 RTX 4060 的应用进程。", ControlAppearance.Info);
            return;
        }

        var lines = new System.Text.StringBuilder();
        foreach (var p in procs)
            lines.AppendLine($"• {p.Name} (PID {p.Pid}, 显存 {p.VramMb:F0} MB)");

        var box = new MessageBox
        {
            Title = $"正在占用 RTX 4060 的进程 ({procs.Count})",
            Content = lines.ToString() + "\n如需彻底断开占用以便显卡休眠，可点下方「一键结束这些进程」（请先保存工作）。",
            PrimaryButtonText = "一键结束这些进程",
            CloseButtonText = "关闭"
        };
        if (await box.ShowDialogAsync() == MessageBoxResult.Primary)
        {
            int killed = 0;
            foreach (var p in procs)
            {
                try { Process.GetProcessById(p.Pid).Kill(); killed++; } catch { }
            }
            MainWindow.CurrentWindow?.Notify("清理占用完成", $"已尝试终止 {killed} 个独显占用进程", ControlAppearance.Success);
            await Task.Delay(500);
            await RefreshAsync();
        }
    }

    private void OnDgpuSleepMenuClick(object sender, RoutedEventArgs e)
    {
        if (_lastSnap?.DgpuState.State == DgpuSleepState.Disabled)
        {
            OnToggleDisableDgpuClick(sender, e);
            return;
        }

        if (BtnDgpuAction.ContextMenu != null)
        {
            BtnDgpuAction.ContextMenu.PlacementTarget = BtnDgpuAction;
            BtnDgpuAction.ContextMenu.IsOpen = true;
        }
    }

    private async void OnForceSleepCycleClick(object sender, RoutedEventArgs e)
    {
        var mux = _lastSnap?.GpuMux?.Current ?? GpuMode.Unknown;
        var (ok, msg) = await Task.Run(() =>
        {
            bool s = DgpuPowerManager.ForceSleepCycle(mux, ToolkitRuntime.Instance.Nvml, out string m);
            return (s, m);
        });
        MainWindow.CurrentWindow?.Notify("独立显卡休眠", msg, ok ? ControlAppearance.Success : ControlAppearance.Caution);
        await RefreshAsync();
    }

    private async void OnToggleDisableDgpuClick(object sender, RoutedEventArgs e)
    {
        var mux = _lastSnap?.GpuMux?.Current ?? GpuMode.Unknown;
        bool wantDisable = _lastSnap?.DgpuState.State != DgpuSleepState.Disabled;

        if (wantDisable)
        {
            var box = new MessageBox
            {
                Title = "停用独立显卡确认",
                Content = "确定要在混合模式下停用 RTX 4060 吗？\n停用后独显将完全断电休眠以获得最佳续航，游戏与外接独显口暂时不可用，随时可在本按钮点「重新启用独显」免重启恢复。",
                PrimaryButtonText = "停用独显",
                CloseButtonText = "取消"
            };
            if (await box.ShowDialogAsync() != MessageBoxResult.Primary) return;
        }

        var (ok, msg) = await Task.Run(() =>
        {
            bool s = DgpuPowerManager.SetDgpuDisabled(wantDisable, mux, ToolkitRuntime.Instance.Nvml, out string m);
            return (s, m);
        });
        if (ok)
        {
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.PowerLimit, "独立显卡", wantDisable ? "已停用休眠" : "已重新启用");
        }
        MainWindow.CurrentWindow?.Notify("独立显卡", msg, ok ? ControlAppearance.Success : ControlAppearance.Danger);
        await RefreshAsync();
    }

    private async void OnDrsFpsChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbDrsFps.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int fps))
        {
            var (ok, msg) = await Task.Run(() =>
            {
                bool s = ToolkitRuntime.Instance.Nvml.SetDriverLimits(fps, null, out string m);
                return (s, m);
            });
            if (ok)
                ToolkitRuntime.Instance.Osd.Show(OsdCategory.PowerLimit, "显卡帧率封顶", fps == 0 ? "不限制" : $"{fps} FPS", "\uEC4A", null, fps == 0 ? 1.0 : Math.Clamp(fps / 240.0, 0.1, 1.0));
            MainWindow.CurrentWindow?.Notify("显卡帧率封顶", msg, ok ? ControlAppearance.Success : ControlAppearance.Danger);
        }
    }

    private async void OnRefreshRateChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbRefreshRate.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int hz))
        {
            ToolkitRuntime.Instance.SetRefreshRate(hz, showOsd: true, out string msg);
            MainWindow.CurrentWindow?.Notify("刷新率", msg, ControlAppearance.Info);
            await RefreshAsync();
        }
    }

    private async void OnBlueLightChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbBlueLight.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int level))
        {
            await Task.Run(() => InsydeDchuBridge.SetBlueLight(level));
        }
    }

    private async void OnKbBacklightChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbKbBacklight.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int lvl))
        {
            await Task.Run(() =>
            {
                var k = InsydeDchuBridge.GetKbLight() ?? new KbLight();
                k.On = lvl > 0;
                if (lvl > 0) k.Level = lvl;
                InsydeDchuBridge.SetKbLight(k);
            });
        }
    }

    private void OnTestOsdClick(object sender, RoutedEventArgs e)
    {
        ToolkitRuntime.Instance.Osd.Show(OsdCategory.General, "P16 Toolkit", "72", "\uE767", Color.FromRgb(76, 194, 255), 0.72);
    }

    private void OnOsdToggle(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        ConfigService.Current.Osd.Enabled = SwOsdEnabled.IsChecked == true;
        ConfigService.Save();
    }

    private async void OnCamToggle(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        bool want = SwCamera.IsChecked == true;
        await Task.Run(() => InsydeDchuBridge.SetCamera(want));
    }

    private async void OnTouchpadToggle(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        bool want = SwTouchpad.IsChecked == true;
        var (ok, msg, actual) = await Task.Run(() =>
        {
            bool s = DisplayAndSystemBridge.SetTouchpadEnabled(want, out string m);
            bool? cur = DisplayAndSystemBridge.GetTouchpadEnabled();
            return (s, m, cur);
        });

        _syncingUi = true;
        SwTouchpad.IsChecked = actual ?? want;
        _syncingUi = false;

        MainWindow.CurrentWindow?.Notify("触控板", msg, ok ? ControlAppearance.Success : ControlAppearance.Danger);
    }

    private void OnGoPowerPage(object sender, RoutedEventArgs e) => MainWindow.CurrentWindow?.NavigateTo(typeof(PowerControlPage));
    private void OnGoFanPage(object sender, RoutedEventArgs e) => MainWindow.CurrentWindow?.NavigateTo(typeof(FanControlPage));
    private void OnGoKeyboardPage(object sender, RoutedEventArgs e) => MainWindow.CurrentWindow?.NavigateTo(typeof(KeyboardDevicePage));
}
