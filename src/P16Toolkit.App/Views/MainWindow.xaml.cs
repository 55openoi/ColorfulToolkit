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
    private readonly DispatcherTimer _topmostResetTimer;
    private bool _forceExit;
    public bool IsClosed { get; private set; }

    private static readonly IntPtr HwndTopmost = new(-1);
    private static readonly IntPtr HwndNotopmost = new(-2);
    private const uint SwpNosize = 0x0001;
    private const uint SwpNomove = 0x0002;
    private const uint SwpNoactivate = 0x0010;
    private const uint SwpShowwindow = 0x0040;

    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern void SwitchToThisWindow(IntPtr hWnd, bool fAltTab);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);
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

        _topmostResetTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
        _topmostResetTimer.Tick += (_, _) =>
        {
            _topmostResetTimer.Stop();
            if (IsClosed) return;
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                SetWindowPos(hwnd, HwndNotopmost, 0, 0, 0, 0, SwpNomove | SwpNosize | SwpNoactivate);
            }
            Topmost = false;
            Activate();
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
        _trayReleaseTimer.Stop();
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        if (hwnd != IntPtr.Zero)
        {
            ShowWindow(hwnd, IsIconic(hwnd) ? 9 : (IsZoomed(hwnd) ? 3 : 5));
            SetWindowPos(hwnd, HwndTopmost, 0, 0, 0, 0, SwpNomove | SwpNosize | SwpShowwindow);
            BringWindowToTop(hwnd);

            var fg = GetForegroundWindow();
            uint fgThread = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out _) : 0;
            uint myThread = GetCurrentThreadId();
            bool focused = false;
            if (fgThread != 0 && fgThread != myThread)
            {
                bool attached = AttachThreadInput(myThread, fgThread, true);
                try
                {
                    focused = SetForegroundWindow(hwnd);
                    BringWindowToTop(hwnd);
                }
                finally
                {
                    if (attached) AttachThreadInput(myThread, fgThread, false);
                }
            }
            else
            {
                focused = SetForegroundWindow(hwnd);
            }

            if (!focused || GetForegroundWindow() != hwnd)
            {
                SwitchToThisWindow(hwnd, true);
                SetForegroundWindow(hwnd);
            }
        }
        Activate();
        Focus();
        _topmostResetTimer.Stop();
        _topmostResetTimer.Start();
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
        _topmostResetTimer.Stop();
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
