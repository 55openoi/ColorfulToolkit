using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using P16Toolkit.Hardware;
using P16Toolkit.Models;
using P16Toolkit.Services;
using Wpf.Ui.Controls;
using Application = System.Windows.Application;

namespace P16Toolkit.Views.Pages;

public partial class OsdHotkeyPage : Page
{
    private bool _loading;

    private sealed class HotkeyVm
    {
        public HotkeyBinding Source { get; set; } = null!;
        public string DisplayName => Source.DisplayName;
        public bool Enabled
        {
            get => Source.Enabled;
            set => Source.Enabled = value;
        }
        public string ShortcutText => HotkeyService.FormatBinding(Source.Modifiers, Source.VirtualKey);
    }

    public OsdHotkeyPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadPage();
    }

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

            ChkOsdMode.IsChecked = osd.ShowOnPowerMode;
            ChkOsdPowerLimit.IsChecked = osd.ShowOnPowerLimit;
            ChkOsdFan.IsChecked = osd.ShowOnFanMode;
            ChkOsdRefresh.IsChecked = osd.ShowOnRefreshRate;
            ChkOsdAcDc.IsChecked = osd.ShowOnAcDc;
            ChkOsdLockKey.IsChecked = osd.ShowOnCapsNumLock;

            var list = new List<HotkeyVm>();
            foreach (var h in cfg.Hotkeys) list.Add(new HotkeyVm { Source = h });
            HotkeyList.ItemsSource = list;

            SwAutoStart.IsChecked = ConfigService.IsAutoStartEnabled();
            SwCloseToTray.IsChecked = cfg.CloseToTray;
            SwApplyStartup.IsChecked = cfg.ApplyPowerCapsOnStartup;
            SwCoresAwake.IsChecked = cfg.EnforceCoresAwake;
            SwHags.IsChecked = WindowsPowerBridge.GetHagsConfigured() ?? true;
            SwHypervisor.IsChecked = WindowsPowerBridge.IsHypervisorConfigured();
            var dev = DeviceModelService.Current;
            bool dchuOk = InsydeDchuBridge.Available;
            bool pawnOk = ToolkitRuntime.Instance.PawnIo.IsReady;
            bool nvOk = ToolkitRuntime.Instance.Nvml.EnsureInit();
            DeviceDetectText.Text = $"{dev.DetailSummary}\n接口状态：DCHU {(dchuOk ? "已连接" : "未检测到")}  |  PawnIO {(pawnOk ? "已就绪" : "未就绪")}  |  NVML {(nvOk ? "已就绪" : "休眠/未连接")}";
            PathInfoText.Text = $"配置与日志：{ConfigService.DataDir}    |    CLI 示例：P16Toolkit.exe --gpu-pl 65 --cpu-pl 45 65 --refresh 165";
        }
        finally
        {
            _loading = false;
        }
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
        osd.ShowOnFanMode = ChkOsdFan.IsChecked == true;
        osd.ShowOnRefreshRate = ChkOsdRefresh.IsChecked == true;
        osd.ShowOnAcDc = ChkOsdAcDc.IsChecked == true;
        osd.ShowOnCapsNumLock = ChkOsdLockKey.IsChecked == true;
        ConfigService.Save();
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
        ToolkitRuntime.Instance.Osd.Show(OsdCategory.General, "独立 OSD 音量条样式", "78", "\uE767", System.Windows.Media.Color.FromRgb(76, 194, 255), 0.78);
    }

    private void OnSaveHotkeysClick(object sender, RoutedEventArgs e)
    {
        ConfigService.Save();
        (Application.Current as App)?.ReloadHotkeys();
        MainWindow.CurrentWindow?.Notify("全局热键", "快捷键配置已重新注册生效。", ControlAppearance.Success);
    }

    private void OnAutoStartToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        bool want = SwAutoStart.IsChecked == true;
        bool ok = ConfigService.SetAutoStart(want);
        MainWindow.CurrentWindow?.Notify("开机自启", ok ? (want ? "已创建开机自启任务（随登录静默进托盘）" : "已移除开机自启任务") : "设置计划任务失败", ok ? ControlAppearance.Success : ControlAppearance.Danger);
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
        MainWindow.CurrentWindow?.Notify("核心调度", on ? "已开启全核心唤醒" : "已恢复默认核心休眠", ControlAppearance.Info);
    }

    private async void OnHagsToggle(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loading) return;
        bool on = SwHags.IsChecked == true;
        await Task.Run(() => WindowsPowerBridge.SetHags(on));
        MainWindow.CurrentWindow?.Notify("HAGS", on ? "已开启 HAGS，重启后生效" : "已关闭 HAGS，重启后生效", ControlAppearance.Caution);
    }

    private async void OnHypervisorToggle(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loading) return;
        bool on = SwHypervisor.IsChecked == true;
        bool ok = await Task.Run(() => WindowsPowerBridge.SetHypervisor(on));
        MainWindow.CurrentWindow?.Notify("虚拟化 Hypervisor", ok ? "bcdedit 设置成功，重启后生效" : "设置失败", ok ? ControlAppearance.Caution : ControlAppearance.Danger);
    }

    private void OnOpenDataDirClick(object sender, RoutedEventArgs e)
    {
        try
        {
            System.IO.Directory.CreateDirectory(ConfigService.DataDir);
            Process.Start(new ProcessStartInfo("explorer.exe", ConfigService.DataDir) { UseShellExecute = true });
        }
        catch { }
    }
}
