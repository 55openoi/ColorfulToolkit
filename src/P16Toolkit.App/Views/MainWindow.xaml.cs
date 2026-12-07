using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using P16Toolkit.Services;
using P16Toolkit.Views.Pages;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace P16Toolkit.Views;

public partial class MainWindow : FluentWindow
{
    public static MainWindow? CurrentWindow { get; private set; }
    public static event Action? HostDeactivating;
    private readonly SnackbarService _snackbar = new();
    private readonly DispatcherTimer _trayReleaseTimer;
    private bool _forceExit;
    public bool IsClosed { get; private set; }

    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

    public MainWindow()
    {
        InitializeComponent();
        CurrentWindow = this;
        _snackbar.SetSnackbarPresenter(RootSnackbarPresenter);

        _trayReleaseTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        _trayReleaseTimer.Tick += (_, _) =>
        {
            _trayReleaseTimer.Stop();
            if (!IsClosed && !IsVisible)
            {
                (System.Windows.Application.Current as App)?.ReleaseHiddenWindowForTray();
            }
        };

        Loaded += (_, _) =>
        {
            RefreshDeviceBadge();
            P16Toolkit.Services.L.LanguageChanged += OnLanguageChanged;
            RootNav.Navigated += (_, _) => ScrollContentToTop();
            RootNav.Navigate(typeof(DashboardPage));
        };

        Closed += (_, _) => P16Toolkit.Services.L.LanguageChanged -= OnLanguageChanged;

        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Minimized && ConfigService.Current.MinimizeToTray)
            {
                DeactivateForTray();
                Hide();
                _trayReleaseTimer.Stop();
                _trayReleaseTimer.Start();
            }
            else if (IsVisible && WindowState != WindowState.Minimized)
            {
                _trayReleaseTimer.Stop();
                ToolkitRuntime.Instance.SetBackgroundSuspended(false);
            }
        };

        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                _trayReleaseTimer.Stop();
                ToolkitRuntime.Instance.SetBackgroundSuspended(false);
            }
        };
    }

    private void OnLanguageChanged(P16Toolkit.Models.AppLanguage _) => RefreshDeviceBadge();

    private void RefreshDeviceBadge()
    {
        var dev = P16Toolkit.Hardware.DeviceModelService.Current;
        ModelBadgeText.Text = dev.BadgeText;
        ModelBadgeText.ToolTip = dev.DetailSummary;
    }

    public void ForceBringToForeground()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            ShowWindow(hwnd, IsIconic(hwnd) ? 9 : (IsZoomed(hwnd) ? 3 : 5));
            var fg = GetForegroundWindow();
            uint fgThread = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out _) : 0;
            uint myThread = GetCurrentThreadId();
            if (fgThread != 0 && fgThread != myThread)
            {
                AttachThreadInput(myThread, fgThread, true);
                SetForegroundWindow(hwnd);
                AttachThreadInput(myThread, fgThread, false);
            }
            else
            {
                SetForegroundWindow(hwnd);
            }
        }
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    public void Notify(string title, string message, ControlAppearance appearance = ControlAppearance.Info)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _snackbar.Show(title, message, appearance, null, TimeSpan.FromSeconds(3));
        });
    }

    public void NavigateTo(Type pageType) => Dispatcher.BeginInvoke(() => RootNav.Navigate(pageType));

    private void ScrollContentToTop()
    {
        var sv = FindContentScrollViewer(RootNav);
        sv?.ScrollToTop();
    }

    private static ScrollViewer? FindContentScrollViewer(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var c = VisualTreeHelper.GetChild(root, i);
            if (c is NavigationViewContentPresenter)
            {
                for (int j = 0; j < VisualTreeHelper.GetChildrenCount(c); j++)
                {
                    if (VisualTreeHelper.GetChild(c, j) is ScrollViewer sv) return sv;
                }
            }
            var nested = FindContentScrollViewer(c);
            if (nested != null) return nested;
        }
        return null;
    }

    private static void DeactivateForTray()
    {
        ToolkitRuntime.Instance.SetBackgroundSuspended(true);
        HostDeactivating?.Invoke();
    }

    public void ForceClose()
    {
        DeactivateForTray();
        _forceExit = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_forceExit && ConfigService.Current.CloseToTray)
        {
            e.Cancel = true;
            DeactivateForTray();
            Hide();
            Dispatcher.BeginInvoke(() => (System.Windows.Application.Current as App)?.ReleaseHiddenWindowForTray());
            return;
        }
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        IsClosed = true;
        _trayReleaseTimer.Stop();
        P16Toolkit.Services.L.LanguageChanged -= OnLanguageChanged;
        DeactivateForTray();
        try
        {
            RootNav.MenuItems.Clear();
            RootNav.FooterMenuItems.Clear();
        }
        catch { }
        if (ReferenceEquals(CurrentWindow, this)) CurrentWindow = null;
        base.OnClosed(e);
        if (!_forceExit)
        {
            (System.Windows.Application.Current as App)?.TrimBackgroundMemoryIfNoMainWindow();
        }
    }
}
