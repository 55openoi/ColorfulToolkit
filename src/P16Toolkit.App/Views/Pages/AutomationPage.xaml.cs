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

    private static List<ModeOption> BuildModeOptions() => new()
    {
        new() { Value = -1, Label = L.T("Auto_Unchanged") },
        new() { Value = 0, Label = L.T("Mode_Quiet") },
        new() { Value = 1, Label = L.T("Mode_PowerSaving") },
        new() { Value = 2, Label = L.T("Mode_Performance") },
        new() { Value = 3, Label = L.T("Mode_Entertainment") }
    };

    public AutomationPage()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            LoadFromConfig();
            L.LanguageChanged -= OnLanguageChanged;
            L.LanguageChanged += OnLanguageChanged;
            MainWindow.HostDeactivating -= OnHostDeactivating;
            MainWindow.HostDeactivating += OnHostDeactivating;
        };
        Unloaded += (_, _) => DetachEvents();
    }

    private void OnHostDeactivating() => Dispatcher.BeginInvoke(DetachEvents);

    private void DetachEvents()
    {
        L.LanguageChanged -= OnLanguageChanged;
        MainWindow.HostDeactivating -= OnHostDeactivating;
    }

    private void OnLanguageChanged(AppLanguage _) => Dispatcher.BeginInvoke(LoadFromConfig);

    private void LoadFromConfig()
    {
        _loading = true;
        try
        {
            var cfg = ConfigService.Current;
            SwAcDcEnabled.IsChecked = cfg.EnableAcDcAutomation;

            var modeOptions = BuildModeOptions();
            AcModeBox.ItemsSource = modeOptions;
            DcModeBox.ItemsSource = modeOptions;
            AcModeBox.SelectedValuePath = nameof(ModeOption.Value);
            DcModeBox.SelectedValuePath = nameof(ModeOption.Value);

            AcModeBox.SelectedValue = cfg.OnAcProfile.ClevoMode;
            AcCpuPl1.Text = (cfg.OnAcProfile.CpuPl1Watts ?? 55).ToString();
            AcCpuPl2.Text = (cfg.OnAcProfile.CpuPl2Watts ?? 90).ToString();
            AcCpuFreq.Text = (cfg.OnAcProfile.WindowsMaxFreqMhz ?? 0).ToString();
            AcGpuPl.Text = (cfg.OnAcProfile.GpuPowerLimitWatts ?? 115).ToString();
            SelectHz(AcHzBox, cfg.OnAcProfile.RefreshRateHz ?? 165);

            DcModeBox.SelectedValue = cfg.OnBatteryProfile.ClevoMode;
            DcCpuPl1.Text = (cfg.OnBatteryProfile.CpuPl1Watts ?? 20).ToString();
            DcCpuPl2.Text = (cfg.OnBatteryProfile.CpuPl2Watts ?? 30).ToString();
            DcCpuFreq.Text = (cfg.OnBatteryProfile.WindowsMaxFreqMhz ?? 2400).ToString();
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
        if (int.TryParse(AcCpuFreq.Text, out int afreq)) cfg.OnAcProfile.WindowsMaxFreqMhz = Math.Max(0, afreq);
        if (int.TryParse(AcGpuPl.Text, out int agp)) cfg.OnAcProfile.GpuPowerLimitWatts = agp;
        if (AcHzBox.SelectedItem is ComboBoxItem ahz && int.TryParse(ahz.Tag?.ToString(), out int hz1)) cfg.OnAcProfile.RefreshRateHz = hz1;

        cfg.OnBatteryProfile.ClevoMode = DcModeBox.SelectedValue is int m2 ? m2 : 1;
        if (int.TryParse(DcCpuPl1.Text, out int dp1)) cfg.OnBatteryProfile.CpuPl1Watts = dp1;
        if (int.TryParse(DcCpuPl2.Text, out int dp2)) cfg.OnBatteryProfile.CpuPl2Watts = dp2;
        if (int.TryParse(DcCpuFreq.Text, out int dfreq)) cfg.OnBatteryProfile.WindowsMaxFreqMhz = Math.Max(0, dfreq);
        if (int.TryParse(DcGpuPl.Text, out int dgp)) cfg.OnBatteryProfile.GpuPowerLimitWatts = dgp;
        if (DcHzBox.SelectedItem is ComboBoxItem dhz && int.TryParse(dhz.Tag?.ToString(), out int hz2)) cfg.OnBatteryProfile.RefreshRateHz = hz2;

        ConfigService.Save();
    }

    private void OnAcDcToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        SaveAcDcToConfig();
        MainWindow.CurrentWindow?.Notify(L.T("Auto_NotifyPowerLink"), SwAcDcEnabled.IsChecked == true ? L.T("Auto_AcDcOn") : L.T("Auto_AcDcOff"), ControlAppearance.Info);
    }

    private void OnSaveAcDcProfiles(object sender, RoutedEventArgs e)
    {
        SaveAcDcToConfig();
        MainWindow.CurrentWindow?.Notify(L.T("Auto_SavedTitle"), L.T("Auto_AcDcSavedMsg"), ControlAppearance.Success);
    }

    private async void OnTestAcProfile(object sender, RoutedEventArgs e)
    {
        SaveAcDcToConfig();
        string detail = await Task.Run(() => ToolkitRuntime.Instance.ApplyProfile(ConfigService.Current.OnAcProfile, showOsd: true, OsdCategory.Automation));
        MainWindow.CurrentWindow?.Notify(L.T("Auto_TestedAcTitle"), detail, ControlAppearance.Success);
    }

    private async void OnTestDcProfile(object sender, RoutedEventArgs e)
    {
        SaveAcDcToConfig();
        string detail = await Task.Run(() => ToolkitRuntime.Instance.ApplyProfile(ConfigService.Current.OnBatteryProfile, showOsd: true, OsdCategory.Automation));
        MainWindow.CurrentWindow?.Notify(L.T("Auto_TestedDcTitle"), detail, ControlAppearance.Success);
    }

    private void OnAddRuleClick(object sender, RoutedEventArgs e)
    {
        ConfigService.Current.ProcessRules.Add(new ProcessAutomationRule
        {
            Name = L.F("Auto_CustomRuleFmt", ConfigService.Current.ProcessRules.Count + 1),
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
            (System.Windows.Application.Current as App)?.NotifyAutomationRulesChanged();
            RulesList.ItemsSource = null;
            RulesList.ItemsSource = ConfigService.Current.ProcessRules;
        }
    }

    private void OnSaveRulesClick(object sender, RoutedEventArgs e)
    {
        ConfigService.Save();
        (System.Windows.Application.Current as App)?.NotifyAutomationRulesChanged();
        MainWindow.CurrentWindow?.Notify(L.T("Auto_RulesSavedTitle"), L.T("Auto_RulesSavedMsg"), ControlAppearance.Success);
    }
}
