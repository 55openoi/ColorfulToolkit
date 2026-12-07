using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using P16Toolkit.Services;

namespace P16Toolkit.Views.Pages;

/// <summary>
/// Prevents async Loaded/Unloaded races and cached NavigationView pages from leaving
/// background DispatcherTimers or static event subscriptions alive after the window hides or closes.
/// </summary>
internal sealed class PagePollingGuard
{
    private readonly Page _page;
    private readonly DispatcherTimer _timer;
    private readonly Action? _onDeactivate;
    private Window? _hostWindow;
    private bool _active;

    public PagePollingGuard(Page page, DispatcherTimer timer, Action? onDeactivate = null)
    {
        _page = page;
        _timer = timer;
        _onDeactivate = onDeactivate;
    }

    public bool CanPoll =>
        _active
        && _page.IsLoaded
        && (_hostWindow == null || _hostWindow.IsVisible)
        && !ToolkitRuntime.Instance.IsBackgroundSuspended;

    public void OnLoaded()
    {
        DetachHostListeners();
        _active = true;
        ToolkitRuntime.Instance.SetBackgroundSuspended(false);

        _hostWindow = Window.GetWindow(_page);
        if (_hostWindow != null)
        {
            _hostWindow.IsVisibleChanged += OnHostVisibilityChanged;
            _hostWindow.Closed += OnHostClosed;
        }
        MainWindow.HostDeactivating += OnDeactivateSignal;
    }

    public void StartTimerIfStillActive()
    {
        if (CanPoll)
            _timer.Start();
        else
            _timer.Stop();
    }

    public void StopAndDetach()
    {
        _active = false;
        _timer.Stop();
        DetachHostListeners();
        _onDeactivate?.Invoke();
    }

    private void OnHostVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && _active && _page.IsLoaded && !ToolkitRuntime.Instance.IsBackgroundSuspended)
            _timer.Start();
        else
            _timer.Stop();
    }

    private void OnHostClosed(object? sender, EventArgs e) => StopAndDetach();

    private void OnDeactivateSignal() => _page.Dispatcher.BeginInvoke(StopAndDetach);

    private void DetachHostListeners()
    {
        MainWindow.HostDeactivating -= OnDeactivateSignal;
        if (_hostWindow != null)
        {
            _hostWindow.IsVisibleChanged -= OnHostVisibilityChanged;
            _hostWindow.Closed -= OnHostClosed;
            _hostWindow = null;
        }
    }
}
