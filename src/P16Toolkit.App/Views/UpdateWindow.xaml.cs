using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using P16Toolkit.Services;
using Wpf.Ui.Controls;

namespace P16Toolkit.Views;

public partial class UpdateWindow : FluentWindow
{
    private readonly AppUpdateInfo _info;
    private CancellationTokenSource? _dlCts;

    public UpdateWindow(AppUpdateInfo info)
    {
        _info = info;
        InitializeComponent();
        ApplyLocalizedText();
        Closing += (_, _) => _dlCts?.Cancel();
    }

    private void ApplyLocalizedText()
    {
        string title = L.T("Update_Title");
        Title = $"{title} - ColorfulToolkit";
        TitleBarCtrl.Title = Title;

        HeadingText.Text = title;
        VersionSummaryText.Text = L.F("Update_AvailableFmt", _info.CurrentVersion, _info.LatestVersion);
        NotesLabelText.Text = L.T("Update_NotesLabel");
        NotesBox.Text = string.IsNullOrWhiteSpace(_info.ReleaseNotes)
            ? _info.ReleaseUrl
            : _info.ReleaseNotes;

        BtnDownloadInstall.Content = L.T("Update_DownloadInstall");
        BtnDownloadInstall.IsEnabled = !string.IsNullOrWhiteSpace(_info.SetupDownloadUrl);
        BtnGitHub.Content = L.T("Update_OpenGitHub");
        BtnLater.Content = L.T("Update_Later");
    }

    private async void OnDownloadInstallClick(object sender, RoutedEventArgs e)
    {
        BtnDownloadInstall.IsEnabled = false;
        BtnGitHub.IsEnabled = false;
        DownloadPanel.Visibility = Visibility.Visible;
        DownloadProgressBar.Value = 0;
        DownloadStatusText.Text = L.F("Update_DownloadingFmt", 0);

        _dlCts = new CancellationTokenSource();
        try
        {
            var progress = new Progress<double>(pct =>
            {
                DownloadProgressBar.Value = pct;
                DownloadStatusText.Text = L.F("Update_DownloadingFmt", (int)Math.Round(pct));
            });

            string installerPath = await UpdateService.DownloadInstallerAsync(_info, progress, _dlCts.Token);
            DownloadStatusText.Text = L.T("Update_Installing");
            UpdateService.LaunchInstallerAndExit(installerPath);
        }
        catch (OperationCanceledException)
        {
            // Window closed by user
        }
        catch (Exception ex)
        {
            DownloadStatusText.Text = L.F("Update_FailedFmt", ex.Message);
            BtnDownloadInstall.IsEnabled = !string.IsNullOrWhiteSpace(_info.SetupDownloadUrl);
            BtnGitHub.IsEnabled = true;
        }
    }

    private void OnOpenGitHubClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(_info.ReleaseUrl) { UseShellExecute = true });
        }
        catch { }
    }

    private void OnLaterClick(object sender, RoutedEventArgs e)
    {
        _dlCts?.Cancel();
        Close();
    }
}
