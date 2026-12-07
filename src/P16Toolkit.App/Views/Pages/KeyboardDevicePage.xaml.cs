using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using P16Toolkit.Hardware;
using P16Toolkit.Views;
using Wpf.Ui.Controls;
using Color = System.Windows.Media.Color;
using ComboBox = System.Windows.Controls.ComboBox;

namespace P16Toolkit.Views.Pages;

public partial class KeyboardDevicePage : Page
{
    private bool _loading;

    public KeyboardDevicePage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        try
        {
            var (kb, chg, cam, kbdInfo, bat) = await Task.Run(() => (
                InsydeDchuBridge.GetKbLight(),
                InsydeDchuBridge.GetCharger(),
                InsydeDchuBridge.GetCamera(),
                InsydeDchuBridge.GetKeyboard(),
                DisplayAndSystemBridge.ReadBattery(includeWmiDetails: true)
            ));
            if (!IsLoaded) return;

            if (kb != null)
            {
                SwKbOn.IsChecked = kb.On;
                SelectTag(KbLevelBox, kb.Level.ToString());
                SelectTag(KbModeBox, kb.Mode.ToString());
                SliderR.Value = kb.R;
                SliderG.Value = kb.G;
                SliderB.Value = kb.B;
                SwKbSleep.IsChecked = kb.SleepOn;
                SelectTag(KbSleepBox, kb.SleepSeconds.ToString(), defaultIdx: 1);
                UpdateColorPreview();
            }

            string rateStr = bat.IsCharging ? L.F("Kb_ChargingRateFmt", bat.ChargeRateMw / 1000.0)
                : bat.IsDischarging ? L.F("Kb_DischargingRateFmt", bat.DischargeRateMw / 1000.0)
                : bat.AcOnline ? L.T("Kb_AcStandbyFull") : L.T("Kb_OnBattery");
            string designStr = bat.DesignedCapacityMwh > 0 ? L.F("Kb_DesignFmt", bat.DesignedCapacityMwh) : "";
            string cycleStr = bat.CycleCount > 0 ? L.F("Kb_CycleFmt", bat.CycleCount) : "";
            BatteryDetailText.Text = bat.Present
                ? L.F("Kb_BatteryFullFmt", bat.ChargePercent, rateStr, bat.VoltageMv, bat.FullChargedCapacityMwh, designStr, cycleStr)
                : L.T("Kb_NoBattery");

            SwChargerLimit.IsChecked = chg.Enabled;
            ChgStartBox.ItemsSource = chg.StartOptions.Length > 0 ? chg.StartOptions : new[] { 40, 50, 60, 70, 80 };
            ChgStopBox.ItemsSource = chg.StopOptions.Length > 0 ? chg.StopOptions : new[] { 60, 70, 80, 90, 100 };
            ChgStartBox.SelectedItem = chg.Start > 0 ? chg.Start : 70;
            ChgStopBox.SelectedItem = chg.Stop > 0 ? chg.Stop : 80;
            SwChargerLimit.IsEnabled = chg.Supported;

            SwCamera.IsChecked = cam;
            SwFnLock.IsEnabled = kbdInfo.FnLock != 0;
            SwFnLock.IsChecked = kbdInfo.FnLock == 1;
            SwWinKey.IsEnabled = kbdInfo.WinKeyEnabled != 0;
            SwWinKey.IsChecked = kbdInfo.WinKeyEnabled == 1;
            SwWinFnSwap.IsEnabled = kbdInfo.WinFnSwap != 0;
            SwWinFnSwap.IsChecked = kbdInfo.WinFnSwap == 1;
        }
        finally
        {
            _loading = false;
        }
    }

    private static void SelectTag(ComboBox box, string tag, int defaultIdx = 0)
    {
        foreach (ComboBoxItem item in box.Items)
        {
            if (item.Tag?.ToString() == tag) { box.SelectedItem = item; return; }
        }
        if (box.Items.Count > defaultIdx) box.SelectedIndex = defaultIdx;
    }

    private void UpdateColorPreview()
    {
        ColorPreview.Background = new SolidColorBrush(Color.FromRgb((byte)SliderR.Value, (byte)SliderG.Value, (byte)SliderB.Value));
    }

    private void OnRgbSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (ColorPreview == null) return;
        UpdateColorPreview();
    }

    private void OnColorPreset(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string s })
        {
            var p = s.Split(',').Select(int.Parse).ToArray();
            SliderR.Value = p[0];
            SliderG.Value = p[1];
            SliderB.Value = p[2];
            UpdateColorPreview();
            OnApplyKbClick(sender, e);
        }
    }

    private void OnKbChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loading) return;
        OnApplyKbClick(sender, e);
    }

    private void OnKbChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || _loading) return;
        OnApplyKbClick(sender, e);
    }

    private async void OnApplyKbClick(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var k = new KbLight
        {
            On = SwKbOn.IsChecked == true,
            Level = KbLevelBox.SelectedItem is ComboBoxItem lv && int.TryParse(lv.Tag?.ToString(), out int l) ? l : 2,
            Mode = KbModeBox.SelectedItem is ComboBoxItem md && int.TryParse(md.Tag?.ToString(), out int m) ? m : 8,
            R = (int)Math.Round(SliderR.Value),
            G = (int)Math.Round(SliderG.Value),
            B = (int)Math.Round(SliderB.Value),
            SleepOn = SwKbSleep.IsChecked == true,
            SleepSeconds = KbSleepBox.SelectedItem is ComboBoxItem sl && int.TryParse(sl.Tag?.ToString(), out int s) ? s : 60
        };
        bool ok = await Task.Run(() => InsydeDchuBridge.SetKbLight(k));
        if (ok)
        {
            string lvDesc = k.On ? (k.Level switch { 1 => L.T("Dash_KbL1"), 2 => L.T("Dash_KbL2"), 3 => L.T("Dash_KbL3"), _ => L.T("Dash_KbL4") }) : L.T("Dash_KbOff");
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.KeyboardLight, L.T("Dash_Osd_KbLight"), lvDesc, "\uE765");
        }
        MainWindow.CurrentWindow?.Notify(L.T("Kb_NotifyBacklight"), ok ? L.T("Kb_BacklightSaved") : InsydeDchuBridge.LastError, ok ? ControlAppearance.Success : ControlAppearance.Danger);
    }

    private async void OnSaveChargerClick(object sender, RoutedEventArgs e)
    {
        bool en = SwChargerLimit.IsChecked == true;
        int start = ChgStartBox.SelectedItem is int s ? s : 70;
        int stop = ChgStopBox.SelectedItem is int st ? st : 80;
        if (stop <= start) stop = Math.Min(100, start + 10);
        bool ok = await Task.Run(() => InsydeDchuBridge.SetCharger(en, start, stop));
        if (ok)
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.ChargeMode, L.T("Dash_Osd_Charge"), en ? $"{start}% ~ {stop}%" : L.T("Dash_ChargeNormalShort"), "\uEBA2");
        MainWindow.CurrentWindow?.Notify(L.T("Kb_NotifyCharge"), ok ? (en ? L.F("Kb_ChargeEnabledFmt", start, stop) : L.T("Kb_ChargeDisabled")) : InsydeDchuBridge.LastError, ok ? ControlAppearance.Success : ControlAppearance.Danger);
    }

    private async void OnMaxChargerClick(object sender, RoutedEventArgs e)
    {
        SwChargerLimit.IsChecked = false;
        int start = ChgStartBox.SelectedItem is int s ? s : 70;
        int stop = ChgStopBox.SelectedItem is int st ? st : 80;
        bool ok = await Task.Run(() => InsydeDchuBridge.SetCharger(false, start, stop));
        if (ok)
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.ChargeMode, L.T("Dash_Osd_Charge"), L.T("Dash_ChargeNormalShort"), "\uEBA2");
        MainWindow.CurrentWindow?.Notify(L.T("Dash_ChargeMode"), ok ? L.T("Kb_ChargeFullTemp") : InsydeDchuBridge.LastError, ok ? ControlAppearance.Info : ControlAppearance.Danger);
    }

    private async void OnDeviceToggle(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        bool want = SwCamera.IsChecked == true;
        await Task.Run(() => InsydeDchuBridge.SetCamera(want));
        ToolkitRuntime.Instance.Osd.Show(OsdCategory.Camera, L.T("Dash_Osd_Camera"), want ? L.T("Dash_On") : L.T("Dash_Off"), "\uE722");
    }

    private async void OnKbdSettingChanged(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var k = new KeyboardInfo
        {
            FnLock = SwFnLock.IsChecked == true ? 1 : 2,
            WinKeyEnabled = SwWinKey.IsChecked == true ? 1 : 2,
            WinFnSwap = SwWinFnSwap.IsChecked == true ? 1 : 2
        };
        bool ok = await Task.Run(() => InsydeDchuBridge.SetKeyboard(k));
        MainWindow.CurrentWindow?.Notify(L.T("Kb_NotifyKbd"), ok ? L.T("Kb_SavedShort") : InsydeDchuBridge.LastError, ok ? ControlAppearance.Success : ControlAppearance.Danger);
    }
}
