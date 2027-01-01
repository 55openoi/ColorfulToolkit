using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using P16Toolkit.Hardware;
using P16Toolkit.Models;
using P16Toolkit.Services;
using Wpf.Ui.Controls;
using Application = System.Windows.Application;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace P16Toolkit.Views.Pages;

public partial class OsdHotkeyPage : Page
{
    private const string GitHubRepoUrl = "https://github.com/55openoi/ColorfulToolkit";
    private bool _loading;
    private string? _recordingActionId;
    private Window? _recordingWindow;
    private List<HotkeyVm> _hotkeyVms = new();

    private sealed class HotkeyVm : INotifyPropertyChanged
    {
        public HotkeyBinding Source { get; set; } = null!;
        private bool _isRecording;

        public string DisplayName => L.HotkeyName(Source.ActionId);

        public bool Enabled
        {
            get => Source.Enabled;
            set
            {
                if (Source.Enabled != value)
                {
                    Source.Enabled = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsRecording
        {
            get => _isRecording;
            set
            {
                if (_isRecording != value)
                {
                    _isRecording = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(ButtonText));
                }
            }
        }

        public string ButtonText => IsRecording
            ? L.T("Set_Recording")
            : HotkeyService.FormatBinding(Source);

        public void RefreshTexts()
        {
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(ButtonText));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public OsdHotkeyPage()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            LoadPage();
            L.LanguageChanged -= OnExternalLanguageChanged;
            L.LanguageChanged += OnExternalLanguageChanged;
            MainWindow.HostDeactivating -= OnHostDeactivating;
            MainWindow.HostDeactivating += OnHostDeactivating;
        };
        Unloaded += (_, _) => DetachPageListeners();
    }

    private void OnHostDeactivating() => Dispatcher.BeginInvoke(DetachPageListeners);

    private void DetachPageListeners()
    {
        L.LanguageChanged -= OnExternalLanguageChanged;
        MainWindow.HostDeactivating -= OnHostDeactivating;
        CancelRecording();
    }

    private void OnExternalLanguageChanged(AppLanguage _) => Dispatcher.BeginInvoke(RefreshLocalizedSummaryAndHotkeys);

    private void LoadPage()
    {
        _loading = true;
        try
        {
            var cfg = ConfigService.Current;
            var osd = cfg.Osd;
            SwOsdEnabled.IsChecked = osd.Enabled;
            foreach (ComboBoxItem item in OsdCornerBox.Items)
            {
                if (item.Tag?.ToString() == osd.Corner.ToString()) { OsdCornerBox.SelectedItem = item; break; }
            }
            OsdDurationSlider.Value = Math.Clamp(osd.DurationMs, 800, 4500);
            OsdDurationText.Text = $"{osd.DurationMs} ms";

            SyncOsdCheckboxes(osd);

            _hotkeyVms = cfg.Hotkeys.Select(h => new HotkeyVm { Source = h }).ToList();
            HotkeyList.ItemsSource = _hotkeyVms;

            foreach (ComboBoxItem item in CmbLanguage.Items)
            {
                if (item.Tag?.ToString() == cfg.Language.ToString()) { CmbLanguage.SelectedItem = item; break; }
            }

            SwAutoStart.IsChecked = ConfigService.IsAutoStartEnabled();
            SwCloseToTray.IsChecked = cfg.CloseToTray;
            SwApplyStartup.IsChecked = cfg.ApplyPowerCapsOnStartup;
            SwCoresAwake.IsChecked = cfg.EnforceCoresAwake;
            SwAutoCheckUpdate.IsChecked = cfg.CheckUpdatesOnStartup;
            SwHags.IsChecked = WindowsPowerBridge.GetHagsConfigured() ?? true;
            SwHypervisor.IsChecked = WindowsPowerBridge.IsHypervisorConfigured();

            RefreshLocalizedSummaryAndHotkeys();
        }
        finally
        {
            _loading = false;
        }
    }

    private void SyncOsdCheckboxes(OsdSettings osd)
    {
        ChkOsdMode.IsChecked = osd.ShowOnPowerMode;
        ChkOsdPowerLimit.IsChecked = osd.ShowOnPowerLimit;
        ChkOsdGpuControl.IsChecked = osd.ShowOnGpuControl;
        ChkOsdFan.IsChecked = osd.ShowOnFanMode;
        ChkOsdRefresh.IsChecked = osd.ShowOnRefreshRate;
        ChkOsdResolution.IsChecked = osd.ShowOnResolution;
        ChkOsdKbLight.IsChecked = osd.ShowOnKeyboardLight;
        ChkOsdCharge.IsChecked = osd.ShowOnChargeMode;
        ChkOsdBlueLight.IsChecked = osd.ShowOnBlueLight;
        ChkOsdCamera.IsChecked = osd.ShowOnCamera;
        ChkOsdTouchpad.IsChecked = osd.ShowOnTouchpad;
        ChkOsdAcDc.IsChecked = osd.ShowOnAcDc;
        ChkOsdLockKey.IsChecked = osd.ShowOnCapsNumLock;
        ChkOsdAutomation.IsChecked = osd.ShowOnAutomation;
    }

    private void RefreshLocalizedSummaryAndHotkeys()
    {
        foreach (var vm in _hotkeyVms)
        {
            vm.RefreshTexts();
        }
        var dev = DeviceModelService.Current;
        bool dchuOk = InsydeDchuBridge.Available;
        bool pawnOk = ToolkitRuntime.Instance.PawnIo.IsReady;
        bool nvOk = ToolkitRuntime.Instance.Nvml.EnsureInit();
        DeviceDetectText.Text = L.F("Set_DeviceLineFmt",
            dev.DetailSummary,
            dchuOk ? L.T("Set_DchuOk") : L.T("Set_DchuNone"),
            pawnOk ? L.T("Set_PawnOk") : L.T("Set_PawnNone"),
            nvOk ? L.T("Set_NvmlOk") : L.T("Set_NvmlIdle"));
        PathInfoText.Text = L.F("Set_PathLineFmt", ConfigService.DataDir);
        AboutVersionText.Text = L.F("Set_AboutVersionFmt", GetAppVersionText());
        AboutRepoPrefixRun.Text = L.T("Set_RepoPrefix");
    }

    private static string GetAppVersionText()
    {
        var asm = Assembly.GetExecutingAssembly();
        var infoVer = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(infoVer))
        {
            int plus = infoVer.IndexOf('+');
            return plus > 0 ? infoVer[..plus] : infoVer;
        }
        return asm.GetName().Version?.ToString(3) ?? "1.3.1";
    }

    private void SaveOsdFromUi()
    {
        var osd = ConfigService.Current.Osd;
        osd.Enabled = SwOsdEnabled.IsChecked == true;
        if (OsdCornerBox.SelectedItem is ComboBoxItem ci && Enum.TryParse<OsdCorner>(ci.Tag?.ToString(), out var c))
            osd.Corner = c;
        osd.DurationMs = (int)Math.Round(OsdDurationSlider.Value);
        osd.ShowOnPowerMode = ChkOsdMode.IsChecked == true;
        osd.ShowOnPowerLimit = ChkOsdPowerLimit.IsChecked == true;
        osd.ShowOnGpuControl = ChkOsdGpuControl.IsChecked == true;
        osd.ShowOnFanMode = ChkOsdFan.IsChecked == true;
        osd.ShowOnRefreshRate = ChkOsdRefresh.IsChecked == true;
        osd.ShowOnResolution = ChkOsdResolution.IsChecked == true;
        osd.ShowOnKeyboardLight = ChkOsdKbLight.IsChecked == true;
        osd.ShowOnChargeMode = ChkOsdCharge.IsChecked == true;
        osd.ShowOnBlueLight = ChkOsdBlueLight.IsChecked == true;
        osd.ShowOnCamera = ChkOsdCamera.IsChecked == true;
        osd.ShowOnTouchpad = ChkOsdTouchpad.IsChecked == true;
        osd.ShowOnAcDc = ChkOsdAcDc.IsChecked == true;
        osd.ShowOnCapsNumLock = ChkOsdLockKey.IsChecked == true;
        osd.ShowOnAutomation = ChkOsdAutomation.IsChecked == true;
        ConfigService.Save();
        (Application.Current as App)?.NotifyLockKeyOsdChanged();
    }

    private void OnOsdSelectAllClick(object sender, RoutedEventArgs e) => SetAllOsdTriggers(true);
    private void OnOsdSelectNoneClick(object sender, RoutedEventArgs e) => SetAllOsdTriggers(false);

    private void SetAllOsdTriggers(bool enabled)
    {
        _loading = true;
        try
        {
            var osd = ConfigService.Current.Osd;
            osd.ShowOnPowerMode = enabled;
            osd.ShowOnPowerLimit = enabled;
            osd.ShowOnGpuControl = enabled;
            osd.ShowOnFanMode = enabled;
            osd.ShowOnRefreshRate = enabled;
            osd.ShowOnResolution = enabled;
            osd.ShowOnKeyboardLight = enabled;
            osd.ShowOnChargeMode = enabled;
            osd.ShowOnBlueLight = enabled;
            osd.ShowOnCamera = enabled;
            osd.ShowOnTouchpad = enabled;
            osd.ShowOnAcDc = enabled;
            osd.ShowOnCapsNumLock = enabled;
            osd.ShowOnAutomation = enabled;
            SyncOsdCheckboxes(osd);
            ConfigService.Save();
            (Application.Current as App)?.NotifyLockKeyOsdChanged();
        }
        finally
        {
            _loading = false;
        }
    }

    private void OnOsdSettingChanged(object sender, RoutedEventArgs e) { if (IsLoaded && !_loading) SaveOsdFromUi(); }
    private void OnOsdCornerChanged(object sender, SelectionChangedEventArgs e) { if (IsLoaded && !_loading) SaveOsdFromUi(); }
    private void OnOsdCheckChanged(object sender, RoutedEventArgs e) { if (IsLoaded && !_loading) SaveOsdFromUi(); }

    private void OnOsdDurationChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (OsdDurationText != null) OsdDurationText.Text = $"{e.NewValue:F0} ms";
        if (IsLoaded && !_loading) SaveOsdFromUi();
    }

    private void OnPreviewOsdClick(object sender, RoutedEventArgs e)
    {
        SaveOsdFromUi();
        ToolkitRuntime.Instance.Osd.Show(OsdCategory.General, L.T("Set_OsdVolumeTitle"), "78", "\uE767", System.Windows.Media.Color.FromRgb(76, 194, 255), 0.78);
    }

    private void OnRecordHotkeyClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not string actionId) return;

        if (_recordingActionId == actionId)
        {
            CancelRecording();
            return;
        }

        CancelRecording();
        _recordingActionId = actionId;
        foreach (var vm in _hotkeyVms) vm.IsRecording = vm.Source.ActionId == actionId;
        (Application.Current as App)?.PauseHotkeys(true);
        HotkeyService.HardwareFnKeyPressed += OnHardwareFnKeyPressed;
        _recordingWindow = Window.GetWindow(this);
        if (_recordingWindow != null) _recordingWindow.PreviewKeyDown += OnWindowPreviewKeyDown;
        Focusable = true;
        Focus();
        Keyboard.Focus(this);
    }

    private void OnClearHotkeyClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.Tag is not string actionId) return;
        CancelRecording();
        var vm = _hotkeyVms.FirstOrDefault(x => x.Source.ActionId == actionId);
        if (vm == null) return;

        vm.Source.UseFnEsc = false;
        vm.Source.HardwareFnCode = 0;
        vm.Source.Modifiers = 0;
        vm.Source.VirtualKey = 0;
        vm.Enabled = false;
        vm.RefreshTexts();
        ConfigService.Save();
        (Application.Current as App)?.ReloadHotkeys();
        MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyHotkeyTitle"), L.T("Set_HotkeyCleared"), ControlAppearance.Info);
    }

    private void OnResetHotkeysClick(object sender, RoutedEventArgs e)
    {
        CancelRecording();
        ConfigService.Current.Hotkeys = ToolkitConfig.CreateDefaultHotkeys();
        ConfigService.Save();
        (Application.Current as App)?.ReloadHotkeys();
        _hotkeyVms = ConfigService.Current.Hotkeys.Select(h => new HotkeyVm { Source = h }).ToList();
        HotkeyList.ItemsSource = _hotkeyVms;
        MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyHotkeyTitle"), L.T("Set_HotkeyResetDone"), ControlAppearance.Success);
    }

    private void OnHotkeyCheckChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loading) return;
        ConfigService.Save();
        (Application.Current as App)?.ReloadHotkeys();
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e) => HandleRecordingKeyDown(e);

    private void OnPagePreviewKeyDown(object sender, KeyEventArgs e) => HandleRecordingKeyDown(e);

    private void HandleRecordingKeyDown(KeyEventArgs e)
    {
        if (_recordingActionId == null || e.Handled) return;
        e.Handled = true;

        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
        {
            CancelRecording();
            return;
        }

        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.None)
        {
            return;
        }

        uint mods = 0;
        ModifierKeys mk = Keyboard.Modifiers;
        if ((mk & ModifierKeys.Control) != 0) mods |= 2;
        if ((mk & ModifierKeys.Alt) != 0) mods |= 1;
        if ((mk & ModifierKeys.Shift) != 0) mods |= 4;
        if (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin)) mods |= 8;

        var targetVm = _hotkeyVms.FirstOrDefault(x => x.Source.ActionId == _recordingActionId);
        if (targetVm == null)
        {
            CancelRecording();
            return;
        }

        if (mods == 0 && (key == Key.Back || key == Key.Delete))
        {
            targetVm.Source.UseFnEsc = false;
            targetVm.Source.HardwareFnCode = 0;
            targetVm.Source.Modifiers = 0;
            targetVm.Source.VirtualKey = 0;
            targetVm.Enabled = false;
            CancelRecording();
            targetVm.RefreshTexts();
            ConfigService.Save();
            (Application.Current as App)?.ReloadHotkeys();
            MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyHotkeyTitle"), L.T("Set_HotkeyCleared"), ControlAppearance.Info);
            return;
        }

        if (mods == 0)
        {
            MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyHotkeyTitle"), L.T("Set_HotkeyNeedMod"), ControlAppearance.Caution);
            return;
        }

        uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        if (vk == 0) return;

        var conflict = _hotkeyVms.FirstOrDefault(x =>
            x.Source.ActionId != _recordingActionId &&
            x.Source.EffectiveHardwareFnCode == 0 &&
            x.Source.VirtualKey == vk &&
            x.Source.Modifiers == mods);
        if (conflict != null)
        {
            MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyHotkeyTitle"), L.F("Set_HotkeyConflict", conflict.DisplayName), ControlAppearance.Caution);
            return;
        }

        targetVm.Source.UseFnEsc = false;
        targetVm.Source.HardwareFnCode = 0;
        targetVm.Source.Modifiers = mods;
        targetVm.Source.VirtualKey = vk;
        targetVm.Enabled = true;

        FinishRecordingAndSave(targetVm);
    }

    private void OnHardwareFnKeyPressed(int fnCode)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (_recordingActionId == null) return;
            var targetVm = _hotkeyVms.FirstOrDefault(x => x.Source.ActionId == _recordingActionId);
            if (targetVm == null)
            {
                CancelRecording();
                return;
            }

            var conflict = _hotkeyVms.FirstOrDefault(x => x.Source.ActionId != _recordingActionId && x.Source.EffectiveHardwareFnCode == fnCode);
            if (conflict != null)
            {
                MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyHotkeyTitle"), L.F("Set_HotkeyConflict", conflict.DisplayName), ControlAppearance.Caution);
                return;
            }

            targetVm.Source.UseFnEsc = fnCode == 149;
            targetVm.Source.HardwareFnCode = fnCode;
            targetVm.Source.Modifiers = 0;
            targetVm.Source.VirtualKey = 0;
            targetVm.Enabled = true;

            FinishRecordingAndSave(targetVm);
        });
    }

    private void FinishRecordingAndSave(HotkeyVm targetVm)
    {
        DetachRecordingHooks();
        _recordingActionId = null;
        foreach (var vm in _hotkeyVms) vm.IsRecording = false;
        targetVm.RefreshTexts();

        ConfigService.Save();
        var app = Application.Current as App;
        app?.PauseHotkeys(false);

        int failed = app?.HotkeyServiceInstance?.LastFailedCount ?? 0;
        if (failed > 0)
        {
            MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyHotkeyTitle"),
                L.F("Set_HotkeyConflictWarnFmt", HotkeyService.FormatBinding(targetVm.Source)),
                ControlAppearance.Caution);
        }
        else
        {
            MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyHotkeyTitle"), L.T("Set_HotkeySaved"), ControlAppearance.Success);
        }
    }

    private void CancelRecording()
    {
        if (_recordingActionId == null) return;
        DetachRecordingHooks();
        _recordingActionId = null;
        foreach (var vm in _hotkeyVms) vm.IsRecording = false;
        (Application.Current as App)?.PauseHotkeys(false);
    }

    private void DetachRecordingHooks()
    {
        HotkeyService.HardwareFnKeyPressed -= OnHardwareFnKeyPressed;
        if (_recordingWindow != null)
        {
            _recordingWindow.PreviewKeyDown -= OnWindowPreviewKeyDown;
            _recordingWindow = null;
        }
    }

    private void OnSaveHotkeysClick(object sender, RoutedEventArgs e)
    {
        CancelRecording();
        ConfigService.Save();
        var app = Application.Current as App;
        app?.ReloadHotkeys();
        int failed = app?.HotkeyServiceInstance?.LastFailedCount ?? 0;
        MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyHotkeyTitle"),
            failed > 0 ? L.F("Set_HotkeyConflictWarnFmt", failed.ToString()) : L.T("Set_HotkeySaved"),
            failed > 0 ? ControlAppearance.Caution : ControlAppearance.Success);
    }

    private void OnLanguageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _loading) return;
        if (CmbLanguage.SelectedItem is ComboBoxItem ci && Enum.TryParse<AppLanguage>(ci.Tag?.ToString(), out var lang))
        {
            ConfigService.Current.Language = lang;
            ConfigService.Save();
            L.Apply(lang);
        }
    }

    private void OnAutoStartToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        bool want = SwAutoStart.IsChecked == true;
        bool ok = ConfigService.SetAutoStart(want);
        MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyAutoStart"),
            ok ? (want ? L.T("Set_AutoStartOn") : L.T("Set_AutoStartOff")) : L.T("Set_AutoStartFail"),
            ok ? ControlAppearance.Success : ControlAppearance.Danger);
    }

    private void OnBehaviorChanged(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        ConfigService.Current.CloseToTray = SwCloseToTray.IsChecked == true;
        ConfigService.Current.ApplyPowerCapsOnStartup = SwApplyStartup.IsChecked == true;
        ConfigService.Save();
    }

    private async void OnCoresToggle(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loading) return;
        bool on = SwCoresAwake.IsChecked == true;
        ConfigService.Current.EnforceCoresAwake = on;
        ConfigService.Save();
        await Task.Run(() => WindowsPowerBridge.SetAllCoresAwake(on));
        MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyCores"), on ? L.T("Set_CoresOn") : L.T("Set_CoresOff"), ControlAppearance.Info);
    }

    private async void OnHagsToggle(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loading) return;
        bool on = SwHags.IsChecked == true;
        await Task.Run(() => WindowsPowerBridge.SetHags(on));
        MainWindow.CurrentWindow?.Notify("HAGS", on ? L.T("Set_HagsOn") : L.T("Set_HagsOff"), ControlAppearance.Caution);
    }

    private async void OnHypervisorToggle(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loading) return;
        bool on = SwHypervisor.IsChecked == true;
        bool ok = await Task.Run(() => WindowsPowerBridge.SetHypervisor(on));
        MainWindow.CurrentWindow?.Notify(L.T("Set_NotifyHv"), ok ? L.T("Set_HvOk") : L.T("Set_HvFail"), ok ? ControlAppearance.Caution : ControlAppearance.Danger);
    }

    private void OnOpenDataDirClick(object sender, RoutedEventArgs e)
    {
        try
        {
            System.IO.Directory.CreateDirectory(ConfigService.DataDir);
            Process.Start(new ProcessStartInfo("explorer.exe", ConfigService.DataDir) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MainWindow.CurrentWindow?.Notify(L.T("App_MsgTitle"), L.F("Set_DirFail", ex.Message), ControlAppearance.Danger);
        }
    }

    private void OnOpenGitHubClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(GitHubRepoUrl) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MainWindow.CurrentWindow?.Notify(L.T("App_MsgTitle"), ex.Message, ControlAppearance.Danger);
        }
    }

    private void OnAutoCheckUpdateToggle(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loading) return;
        ConfigService.Current.CheckUpdatesOnStartup = SwAutoCheckUpdate.IsChecked == true;
        ConfigService.Save();
    }

    private async void OnCheckUpdateClick(object sender, RoutedEventArgs e)
    {
        BtnCheckUpdate.IsEnabled = false;
        BtnCheckUpdate.Content = L.T("Update_Checking");
        try
        {
            var res = await UpdateService.CheckForUpdateAsync();
            if (!res.Success)
            {
                MainWindow.CurrentWindow?.Notify(L.T("Update_Title"), L.F("Update_FailedFmt", res.ErrorMessage), ControlAppearance.Danger);
                return;
            }
            if (res.HasUpdate && res.Info != null)
            {
                (Application.Current as App)?.ShowUpdateDialog(res.Info);
            }
            else
            {
                MainWindow.CurrentWindow?.Notify(L.T("Update_Title"), L.F("Update_UpToDateFmt", UpdateService.GetCurrentVersionString()), ControlAppearance.Success);
            }
        }
        finally
        {
            BtnCheckUpdate.Content = L.T("Update_CheckBtn");
            BtnCheckUpdate.IsEnabled = true;
        }
    }
}
