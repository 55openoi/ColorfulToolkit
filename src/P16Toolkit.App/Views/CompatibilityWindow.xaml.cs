using System.Windows;
using P16Toolkit.Hardware;
using P16Toolkit.Services;
using Wpf.Ui.Controls;

namespace P16Toolkit.Views;

public partial class CompatibilityWindow : FluentWindow
{
    public bool DontShowAgain => ChkDontShow.IsChecked == true;

    public CompatibilityWindow(DeviceModelInfo dev)
    {
        InitializeComponent();

        string title = L.T("Compat_Title");
        Title = title;
        TitleBarCtrl.Title = title;
        HeadlineText.Text = L.T("Compat_Headline");
        DetailText.Text = L.F("Compat_DetailFmt", dev.BadgeText);
        ChkDontShow.Content = L.T("Compat_DontShow");
        BtnContinue.Content = L.T("Compat_Continue");
        BtnExit.Content = L.T("Compat_Exit");
    }

    private void OnContinueClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void OnExitClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
