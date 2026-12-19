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
    private readonly PagePollingGuard _pollGuard;
    private bool _sampling;
    private bool _syncingUi;
    private TelemetrySnapshot? _lastSnap;

    public DashboardPage()
    {
        InitializeComponent();
        int refreshMs = Math.Clamp(ConfigService.Current.DashboardRefreshMs, 300, 10000);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(refreshMs) };
        _pollGuard = new PagePollingGuard(this, _timer, DetachStaticEvents);
        _timer.Tick += async (_, _) => await RefreshAsync();
        SyncIntervalCombo(refreshMs);

        Loaded += async (_, _) =>
        {
            _pollGuard.OnLoaded();
            RefreshHotkeyHints();
            SyncIntervalCombo(Math.Clamp(ConfigService.Current.DashboardRefreshMs, 300, 10000));
            DetachStaticEvents();
            ToolkitRuntime.Instance.StateChanged += OnExternalStateChanged;
            HotkeyService.HotkeysChanged += OnHotkeysOrLanguageChanged;
            L.LanguageChanged += OnLanguageChanged;
            await RefreshAsync();
            _pollGuard.StartTimerIfStillActive();
        };
        Unloaded += (_, _) => _pollGuard.StopAndDetach();
    }

    private void DetachStaticEvents()
    {
        ToolkitRuntime.Instance.StateChanged -= OnExternalStateChanged;
        HotkeyService.HotkeysChanged -= OnHotkeysOrLanguageChanged;
        L.LanguageChanged -= OnLanguageChanged;
    }

    private void OnExternalStateChanged()
    {
        _ = Dispatcher.InvokeAsync(async () =>
        {
            if (_pollGuard.CanPoll)
                await RefreshAsync();
        });
    }

    private async Task RefreshAsync()
    {
        if (_sampling || !_pollGuard.CanPoll) return;
        _sampling = true;
        try
        {
            var snap = await Task.Run(() => ToolkitRuntime.Instance.CaptureSnapshot());
            if (!_pollGuard.CanPoll) return;
            var kb = await Task.Run(() => InsydeDchuBridge.GetKbLight());
            var chg = await Task.Run(() => InsydeDchuBridge.GetCharger());
            int blue = await Task.Run(() => InsydeDchuBridge.GetBlueLight());
            bool cam = await Task.Run(() => InsydeDchuBridge.GetCamera());
            bool? tp = DisplayAndSystemBridge.GetTouchpadEnabled();
            if (!_pollGuard.CanPoll) return;

            _lastSnap = snap;

            // --- CPU Sensor Card ---
            double cpuTemp = snap.CpuMsr.PackageTempC > 0 ? snap.CpuMsr.PackageTempC
                : (snap.Lhm.CpuPackageTempC > 0 ? snap.Lhm.CpuPackageTempC : snap.ClevoSensors.CpuTemp);
            double cpuWatts = snap.CpuMsr.PackagePowerWatts > 0 ? snap.CpuMsr.PackagePowerWatts : snap.Lhm.CpuPackagePowerW;
            double cpuVolts = snap.CpuMsr.CoreVoltageV > 0 ? snap.CpuMsr.CoreVoltageV : snap.Lhm.CpuVoltageV;
            double cpuGhz = snap.Lhm.CpuAvgClockMhz > 0 ? snap.Lhm.CpuAvgClockMhz / 1000.0 : 0;

            BarCpuLoad.Value = Math.Clamp(snap.Lhm.CpuLoadPct, 0, 100);
            ValCpuLoad.Text = $"{snap.Lhm.CpuLoadPct:F0}%";

            BarCpuClock.Value = Math.Clamp(cpuGhz * 1000.0 / DeviceModelService.Current.CpuMaxClockMhz * 100.0, 0, 100);
            ValCpuClock.Text = cpuGhz > 0 ? $"{cpuGhz:F1} GHz" : "-";
            ValCpuClock.ToolTip = snap.WinMaxFreqMhz > 0 ? L.F("Dash_CpuCapTipFmt", WindowsPowerBridge.FormatFreqGhz(snap.WinMaxFreqMhz)) : null;

            BarCpuTemp.Value = Math.Clamp(cpuTemp, 0, 100);
            ValCpuTemp.Text = cpuTemp > 0 ? $"{cpuTemp:F0} °C" : "-";

            BarCpuPower.Value = Math.Clamp(cpuWatts / 115.0 * 100.0, 0, 100);
            ValCpuPower.Text = cpuWatts > 0 ? $"{cpuWatts:F1} W" : "-";

            BarCpuVoltage.Value = cpuVolts > 0 ? Math.Clamp(cpuVolts / 1.6 * 100.0, 0, 100) : 0;
            ValCpuVoltage.Text = cpuVolts > 0 ? $"{cpuVolts:F3} V" : "-";

            BarCpuFan.Value = Math.Clamp(snap.ClevoSensors.Fan1Pct, 0, 100);
            ValCpuFan.Text = $"{snap.ClevoSensors.Fan1Rpm}{L.T("Dash_RpmUnit")}";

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
            ValGpuFan.Text = snap.ClevoSensors.Fan2Rpm > 0 ? $"{snap.ClevoSensors.Fan2Rpm}{L.T("Dash_RpmUnit")}" : "-";

            // --- dGPU Sleep Card ---
            DgpuStateText.Text = snap.DgpuState.StatusLabel;
            switch (snap.DgpuState.State)
            {
                case DgpuSleepState.PoweredOff:
                    DgpuDot.Fill = BrushAmber;
                    BtnDgpuAction.IsEnabled = true;
                    BtnDgpuAction.Content = L.T("Dash_DgpuSleepingBtn");
                    MenuDisableDgpu.Header = L.T("Dash_DgpuMenuDisable");
                    break;
                case DgpuSleepState.Disabled:
                    DgpuDot.Fill = BrushRed;
                    BtnDgpuAction.IsEnabled = true;
                    BtnDgpuAction.Content = L.T("Dash_DgpuEnableBtn");
                    MenuDisableDgpu.Header = L.T("Dash_DgpuMenuEnable");
                    break;
                case DgpuSleepState.DiscreteDirect:
                    DgpuDot.Fill = BrushBlue;
                    BtnDgpuAction.IsEnabled = false;
                    BtnDgpuAction.Content = L.T("Dash_DgpuDirectBtn");
                    break;
                default:
                    int cnt = snap.Nvidia.ActiveProcesses.Count;
                    DgpuDot.Fill = BrushGreen;
                    DgpuStateText.Text = cnt > 0 ? L.F("Dash_DgpuWorkingFmt", cnt) : L.T("Dash_DgpuWorkingPlain");
                    BtnDgpuAction.IsEnabled = snap.GpuMux?.Current != GpuMode.DiscreteOnly;
                    BtnDgpuAction.Content = L.T("Dash_DgpuSleepDisableBtn");
                    MenuDisableDgpu.Header = L.T("Dash_DgpuMenuDisable");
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
                    ? L.F("Dash_ChargeSubFmt", snap.Battery.ChargePercent, chg.Enabled ? L.F("Dash_ChargeThreshFmt", chg.Start, chg.Stop) : L.T("Dash_ChargeNormalShort"))
                    : L.T("Dash_ChargeModeSub");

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
                SyncResolutionsCombo(snap.DisplayMode.Width, snap.DisplayMode.Height);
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
            if (ok)
                ToolkitRuntime.Instance.Osd.Show(OsdCategory.ChargeMode, L.T("Dash_ChargeMode"), enable ? L.F("Dash_ChargeSavedConservFmt", s, st) : L.T("Dash_ChargeSavedNormal"), "\uEBA2");
            MainWindow.CurrentWindow?.Notify(L.T("Dash_ChargeMode"), ok ? (enable ? L.F("Dash_ChargeSavedConservFmt", s, st) : L.T("Dash_ChargeSavedNormal")) : InsydeDchuBridge.LastError, ok ? ControlAppearance.Success : ControlAppearance.Danger);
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
            MainWindow.CurrentWindow?.Notify(L.T("Dash_GpuMode"), InsydeDchuBridge.LastError, ControlAppearance.Danger);
            await RefreshAsync();
            return;
        }

        string modeName = target switch
        {
            GpuMode.Hybrid => L.T("Dash_MuxHybridLong"),
            GpuMode.DiscreteOnly => L.T("Dash_MuxDiscreteLong"),
            GpuMode.IntegratedOnly => L.T("Dash_MuxIgpuLong"),
            GpuMode.Dynamic => L.T("Dash_MuxDynamicLong"),
            _ => L.T("Dash_MuxNewLong")
        };

        var box = new MessageBox
        {
            Title = L.T("Dash_RebootTitle"),
            Content = L.F("Dash_RebootMsgFmt", modeName),
            PrimaryButtonText = L.T("Dash_RebootNow"),
            CloseButtonText = L.T("Dash_RebootLater")
        };
        var res = await box.ShowDialogAsync();
        if (res == MessageBoxResult.Primary)
        {
            ConfigService.Save();
            Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 2 /c \"ColorfulToolkit\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            });
        }
        else
        {
            MainWindow.CurrentWindow?.Notify(L.T("Dash_GpuMode"), L.F("Dash_MuxScheduledFmt", modeName), ControlAppearance.Success);
        }
    }

    private async void OnMuxInfoClick(object sender, RoutedEventArgs e)
    {
        var box = new MessageBox
        {
            Title = L.T("Dash_MuxAboutTitle"),
            Content = L.T("Dash_MuxAboutBody"),
            CloseButtonText = L.T("Dash_Close")
        };
        await box.ShowDialogAsync();
    }

    private async void OnShowGpuProcsClick(object sender, RoutedEventArgs e)
    {
        var snap = _lastSnap ?? await Task.Run(() => ToolkitRuntime.Instance.CaptureSnapshot());
        if (snap.DgpuState.State == DgpuSleepState.Disabled)
        {
            MainWindow.CurrentWindow?.Notify(L.T("Dash_DgpuTitle"), L.T("Dash_GpuProcDisabledMsg"), ControlAppearance.Info);
            return;
        }

        var procs = snap.Nvidia.ActiveProcesses;
        if (procs.Count == 0)
        {
            MainWindow.CurrentWindow?.Notify(L.T("Dash_DgpuTitle"), L.T("Dash_GpuProcNoneMsg"), ControlAppearance.Info);
            return;
        }

        var lines = new System.Text.StringBuilder();
        foreach (var p in procs)
            lines.AppendLine(L.F("Dash_GpuProcLineFmt", p.Name, p.Pid, p.VramMb));

        var box = new MessageBox
        {
            Title = L.F("Dash_GpuProcTitleFmt", procs.Count),
            Content = lines.ToString() + L.T("Dash_GpuProcActionHint"),
            PrimaryButtonText = L.T("Dash_GpuProcKillAll"),
            CloseButtonText = L.T("Dash_Close")
        };
        if (await box.ShowDialogAsync() == MessageBoxResult.Primary)
        {
            int killed = 0;
            foreach (var p in procs)
            {
                try { Process.GetProcessById(p.Pid).Kill(); killed++; } catch { }
            }
            MainWindow.CurrentWindow?.Notify(L.T("Dash_GpuProcKilledTitle"), L.F("Dash_GpuProcKilledFmt", killed), ControlAppearance.Success);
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
        if (ok) ToolkitRuntime.Instance.Osd.Show(OsdCategory.GpuControl, L.T("Dash_DgpuTitle"), L.T("Dash_Osd_DgpuSleep"));
        MainWindow.CurrentWindow?.Notify(L.T("Dash_GpuSleepTitle"), msg, ok ? ControlAppearance.Success : ControlAppearance.Caution);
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
                Title = L.T("Dash_DisableDgpuTitle"),
                Content = L.T("Dash_DisableDgpuBody"),
                PrimaryButtonText = L.T("Dash_DisableDgpuPrimary"),
                CloseButtonText = L.T("Dash_Cancel")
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
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.GpuControl, L.T("Dash_DgpuTitle"), wantDisable ? L.T("Dash_DgpuDisabledShort") : L.T("Dash_DgpuEnabledShort"));
        }
        MainWindow.CurrentWindow?.Notify(L.T("Dash_DgpuTitle"), msg, ok ? ControlAppearance.Success : ControlAppearance.Danger);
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
                ToolkitRuntime.Instance.Osd.Show(OsdCategory.GpuControl, L.T("Dash_GpuFpsCap"), fps == 0 ? L.T("Dash_Unlimited") : $"{fps} FPS", "\uEC4A", null, fps == 0 ? 1.0 : Math.Clamp(fps / 240.0, 0.1, 1.0));
            MainWindow.CurrentWindow?.Notify(L.T("Dash_GpuFpsCap"), msg, ok ? ControlAppearance.Success : ControlAppearance.Danger);
        }
    }

    private async void OnResolutionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbResolution.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            var parts = tag.Split('x');
            if (parts.Length == 2 && int.TryParse(parts[0], out int w) && int.TryParse(parts[1], out int h))
            {
                var (ok, msg) = await Task.Run(() =>
                {
                    bool success = ToolkitRuntime.Instance.SetResolution(w, h, showOsd: true, out string m);
                    return (success, m);
                });
                MainWindow.CurrentWindow?.Notify(L.T("Dash_Resolution"), msg, ok ? ControlAppearance.Info : ControlAppearance.Danger);
                await RefreshAsync();
            }
        }
    }

    private void OnTelemetryIntervalChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbTelemetryInterval.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int ms))
        {
            ms = Math.Clamp(ms, 300, 10000);
            ConfigService.Current.DashboardRefreshMs = ms;
            ConfigService.Save();
            _timer.Interval = TimeSpan.FromMilliseconds(ms);
        }
    }

    private void OnHotkeysOrLanguageChanged() => Dispatcher.BeginInvoke(RefreshHotkeyHints);
    private void OnLanguageChanged(P16Toolkit.Models.AppLanguage _) => Dispatcher.BeginInvoke(RefreshHotkeyHints);

    private void RefreshHotkeyHints()
    {
        PerfHotkeyHintText.Text = L.F("Dash_HotkeyHintFmt", HotkeyService.GetShortcutDisplay("CyclePowerMode"));
        RefreshHotkeyHintText.Text = L.F("Dash_HotkeyHintFmt", HotkeyService.GetShortcutDisplay("ToggleRefreshRate"));
    }

    private void SyncIntervalCombo(int ms)
    {
        _syncingUi = true;
        try { SelectComboByTag(CmbTelemetryInterval, ms.ToString()); }
        finally { _syncingUi = false; }
    }

    private void SyncResolutionsCombo(int activeW, int activeH)
    {
        var modes = DisplayAndSystemBridge.GetSupportedResolutions();
        if (modes.Count == 0 && activeW > 0 && activeH > 0) modes.Add((activeW, activeH));

        bool needRebuild = CmbResolution.Items.Count != modes.Count;
        if (!needRebuild)
        {
            for (int i = 0; i < modes.Count; i++)
            {
                string tag = $"{modes[i].Width}x{modes[i].Height}";
                if (CmbResolution.Items[i] is not ComboBoxItem ci || ci.Tag?.ToString() != tag)
                {
                    needRebuild = true;
                    break;
                }
            }
        }

        if (needRebuild)
        {
            CmbResolution.Items.Clear();
            foreach (var (w, h) in modes)
            {
                CmbResolution.Items.Add(new ComboBoxItem { Content = $"{w} × {h}", Tag = $"{w}x{h}" });
            }
        }

        SelectComboByTag(CmbResolution, $"{activeW}x{activeH}");
    }

    private async void OnRefreshRateChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbRefreshRate.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int hz))
        {
            ToolkitRuntime.Instance.SetRefreshRate(hz, showOsd: true, out string msg);
            MainWindow.CurrentWindow?.Notify(L.T("Dash_RefreshRate"), msg, ControlAppearance.Info);
            await RefreshAsync();
        }
    }

    private async void OnBlueLightChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        if (CmbBlueLight.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int level))
        {
            await Task.Run(() => InsydeDchuBridge.SetBlueLight(level));
            string desc = level == 0 ? L.T("Dash_BlueOff") : level <= 3 ? L.T("Dash_BlueLow") : level <= 6 ? L.T("Dash_BlueMed") : L.T("Dash_BlueHigh");
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.BlueLight, L.T("Dash_Osd_BlueLight"), desc, "\uE708");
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
            string label = lvl switch
            {
                0 => L.T("Dash_KbOff"),
                1 => L.T("Dash_KbL1"),
                2 => L.T("Dash_KbL2"),
                3 => L.T("Dash_KbL3"),
                _ => L.T("Dash_KbL4")
            };
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.KeyboardLight, L.T("Dash_Osd_KbLight"), label, "\uE765");
        }
    }

    private void OnTestOsdClick(object sender, RoutedEventArgs e)
    {
        ToolkitRuntime.Instance.Osd.Show(OsdCategory.General, L.T("Dash_OsdPreviewTitle"), L.T("Dash_OsdPreviewSub"), "\uE767", Color.FromRgb(76, 194, 255), 0.72);
    }

    private void OnOsdToggle(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        ConfigService.Current.Osd.Enabled = SwOsdEnabled.IsChecked == true;
        ConfigService.Save();
        (System.Windows.Application.Current as App)?.NotifyLockKeyOsdChanged();
    }

    private async void OnCamToggle(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _syncingUi) return;
        bool want = SwCamera.IsChecked == true;
        await Task.Run(() => InsydeDchuBridge.SetCamera(want));
        ToolkitRuntime.Instance.Osd.Show(OsdCategory.Camera, L.T("Dash_Osd_Camera"), want ? L.T("Dash_On") : L.T("Dash_Off"), "\uE722");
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

        if (ok)
        {
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.Touchpad, L.T("Dash_Osd_Touchpad"), (actual ?? want) ? L.T("Dash_On") : L.T("Dash_Off"), "\uEFA5");
        }
        MainWindow.CurrentWindow?.Notify(L.T("Dash_Touchpad"), msg, ok ? ControlAppearance.Success : ControlAppearance.Danger);
    }

    private void OnGoPowerPage(object sender, RoutedEventArgs e) => MainWindow.CurrentWindow?.NavigateTo(typeof(PowerControlPage));
    private void OnGoFanPage(object sender, RoutedEventArgs e) => MainWindow.CurrentWindow?.NavigateTo(typeof(FanControlPage));
    private void OnGoKeyboardPage(object sender, RoutedEventArgs e) => MainWindow.CurrentWindow?.NavigateTo(typeof(KeyboardDevicePage));
}
