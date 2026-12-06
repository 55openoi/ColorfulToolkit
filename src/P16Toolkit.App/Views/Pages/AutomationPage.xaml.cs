using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using P16Toolkit.Models;
using P16Toolkit.Services;
using Wpf.Ui.Controls;
using ComboBox = System.Windows.Controls.ComboBox;

namespace P16Toolkit.Views.Pages;

public partial class AutomationPage : Page
{
    private bool _loading;

    private sealed class ModeOption
    {
        public int Value { get; set; }
        public string Label { get; set; } = "";
        public override string ToString() => Label;
    }

    private static readonly List<ModeOption> ModeOptions = new()
    {
        new() { Value = -1, Label = "不改变" },
        new() { Value = 0, Label = "安静模式" },
        new() { Value = 1, Label = "省电模式" },
        new() { Value = 2, Label = "性能模式" },
        new() { Value = 3, Label = "娱乐模式" }
    };

    public AutomationPage()
    {
        InitializeComponent();
        Loaded += (_, _) => LoadFromConfig();
    }

    private void LoadFromConfig()
    {
        _loading = true;
        try
        {
            var cfg = ConfigService.Current;
            SwAcDcEnabled.IsChecked = cfg.EnableAcDcAutomation;

            AcModeBox.ItemsSource = ModeOptions;
            DcModeBox.ItemsSource = ModeOptions;
            AcModeBox.SelectedValuePath = nameof(ModeOption.Value);
            DcModeBox.SelectedValuePath = nameof(ModeOption.Value);

            AcModeBox.SelectedValue = cfg.OnAcProfile.ClevoMode;
            AcCpuPl1.Text = (cfg.OnAcProfile.CpuPl1Watts ?? 55).ToString();
            AcCpuPl2.Text = (cfg.OnAcProfile.CpuPl2Watts ?? 90).ToString();
            AcGpuPl.Text = (cfg.OnAcProfile.GpuPowerLimitWatts ?? 115).ToString();
            SelectHz(AcHzBox, cfg.OnAcProfile.RefreshRateHz ?? 165);

            DcModeBox.SelectedValue = cfg.OnBatteryProfile.ClevoMode;
            DcCpuPl1.Text = (cfg.OnBatteryProfile.CpuPl1Watts ?? 20).ToString();
            DcCpuPl2.Text = (cfg.OnBatteryProfile.CpuPl2Watts ?? 30).ToString();
            DcGpuPl.Text = (cfg.OnBatteryProfile.GpuPowerLimitWatts ?? 35).ToString();
            SelectHz(DcHzBox, cfg.OnBatteryProfile.RefreshRateHz ?? 60);

            RulesList.ItemsSource = null;
            RulesList.ItemsSource = cfg.ProcessRules;
        }
        finally
        {
            _loading = false;
        }
    }

    private static void SelectHz(ComboBox box, int hz)
    {
        foreach (ComboBoxItem item in box.Items)
        {
            if (item.Tag?.ToString() == hz.ToString()) { box.SelectedItem = item; return; }
        }
        box.SelectedIndex = 0;
    }

    private void SaveAcDcToConfig()
    {
        var cfg = ConfigService.Current;
        cfg.EnableAcDcAutomation = SwAcDcEnabled.IsChecked == true;

        cfg.OnAcProfile.ClevoMode = AcModeBox.SelectedValue is int m1 ? m1 : 2;
        if (int.TryParse(AcCpuPl1.Text, out int ap1)) cfg.OnAcProfile.CpuPl1Watts = ap1;
        if (int.TryParse(AcCpuPl2.Text, out int ap2)) cfg.OnAcProfile.CpuPl2Watts = ap2;
        if (int.TryParse(AcGpuPl.Text, out int agp)) cfg.OnAcProfile.GpuPowerLimitWatts = agp;
        if (AcHzBox.SelectedItem is ComboBoxItem ahz && int.TryParse(ahz.Tag?.ToString(), out int hz1)) cfg.OnAcProfile.RefreshRateHz = hz1;

        cfg.OnBatteryProfile.ClevoMode = DcModeBox.SelectedValue is int m2 ? m2 : 1;
        if (int.TryParse(DcCpuPl1.Text, out int dp1)) cfg.OnBatteryProfile.CpuPl1Watts = dp1;
        if (int.TryParse(DcCpuPl2.Text, out int dp2)) cfg.OnBatteryProfile.CpuPl2Watts = dp2;
        if (int.TryParse(DcGpuPl.Text, out int dgp)) cfg.OnBatteryProfile.GpuPowerLimitWatts = dgp;
        if (DcHzBox.SelectedItem is ComboBoxItem dhz && int.TryParse(dhz.Tag?.ToString(), out int hz2)) cfg.OnBatteryProfile.RefreshRateHz = hz2;

        ConfigService.Save();
    }

    private void OnAcDcToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        SaveAcDcToConfig();
        MainWindow.CurrentWindow?.Notify("电源联动", SwAcDcEnabled.IsChecked == true ? "已开启插拔电自动切换" : "已暂停插拔电自动切换", ControlAppearance.Info);
    }

    private void OnSaveAcDcProfiles(object sender, RoutedEventArgs e)
    {
        SaveAcDcToConfig();
        MainWindow.CurrentWindow?.Notify("已保存", "插电与离电自动切换预设已保存。", ControlAppearance.Success);
    }

    private async void OnTestAcProfile(object sender, RoutedEventArgs e)
    {
        SaveAcDcToConfig();
        string detail = await Task.Run(() => ToolkitRuntime.Instance.ApplyProfile(ConfigService.Current.OnAcProfile, showOsd: true));
        MainWindow.CurrentWindow?.Notify("已应用插电预设", detail, ControlAppearance.Success);
    }

    private async void OnTestDcProfile(object sender, RoutedEventArgs e)
    {
        SaveAcDcToConfig();
        string detail = await Task.Run(() => ToolkitRuntime.Instance.ApplyProfile(ConfigService.Current.OnBatteryProfile, showOsd: true));
        MainWindow.CurrentWindow?.Notify("已应用离电预设", detail, ControlAppearance.Success);
    }

    private void OnAddRuleClick(object sender, RoutedEventArgs e)
    {
        ConfigService.Current.ProcessRules.Add(new ProcessAutomationRule
        {
            Name = $"自定义规则 {ConfigService.Current.ProcessRules.Count + 1}",
            ProcessNames = "example_game",
            Enabled = true,
            ClevoMode = 2,
            CpuPl1Watts = 55,
            CpuPl2Watts = 85,
            GpuPowerLimitWatts = 115,
            RefreshRateHz = 165,
            RestoreOnExit = true
        });
        RulesList.ItemsSource = null;
        RulesList.ItemsSource = ConfigService.Current.ProcessRules;
    }

    private void OnDeleteRuleClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string id })
        {
            ConfigService.Current.ProcessRules.RemoveAll(r => r.Id == id);
            ConfigService.Save();
            RulesList.ItemsSource = null;
            RulesList.ItemsSource = ConfigService.Current.ProcessRules;
        }
    }

    private void OnSaveRulesClick(object sender, RoutedEventArgs e)
    {
        ConfigService.Save();
        MainWindow.CurrentWindow?.Notify("已保存规则", "游戏/进程自动化联动规则已生效（每 3 秒扫描运行进程）。", ControlAppearance.Success);
    }
}
