using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using P16Toolkit.Models;
using Color = System.Windows.Media.Color;

namespace P16Toolkit.Views;

public partial class OsdWindow : Window
{
    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x00000020;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    private static readonly SolidColorBrush GlyphBrush = FreezeBrush(Color.FromRgb(243, 243, 243));
    private static readonly SolidColorBrush MeterBrush = FreezeBrush(Color.FromRgb(76, 194, 255));
    private static readonly SolidColorBrush ValueWhiteBrush = FreezeBrush(Color.FromRgb(248, 250, 252));

    private static SolidColorBrush FreezeBrush(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private readonly DispatcherTimer _hideTimer;
    private readonly DispatcherTimer _idleReleaseTimer;
    public bool IsClosed { get; private set; }

    public OsdWindow()
    {
        InitializeComponent();
        _hideTimer = new DispatcherTimer();
        _hideTimer.Tick += (_, _) => HideAnimated();
        _idleReleaseTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(12) };
        _idleReleaseTimer.Tick += (_, _) =>
        {
            _idleReleaseTimer.Stop();
            if (!IsClosed && !IsVisible)
            {
                Close();
                (System.Windows.Application.Current as App)?.TrimBackgroundMemoryIfNoMainWindow();
            }
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        long exStyle = GetWindowLongPtr64(hwnd, GwlExStyle).ToInt64();
        exStyle |= WsExTransparent | WsExToolWindow | WsExNoActivate;
        SetWindowLongPtr64(hwnd, GwlExStyle, new IntPtr(exStyle));
    }

    public void ShowMessage(string title, string valueOrSubtitle, string glyph, Color accent, double? progress01, OsdSettings settings)
    {
        if (IsClosed) return;

        _idleReleaseTimer.Stop();
        GlyphText.Text = glyph;
        GlyphText.Foreground = GlyphBrush;

        TitleText.Text = title;
        TitleText.Visibility = string.IsNullOrWhiteSpace(title) ? Visibility.Collapsed : Visibility.Visible;

        if (progress01.HasValue)
        {
            double pct = Math.Clamp(progress01.Value, 0.0, 1.0);
            ProgressTrack.Visibility = Visibility.Visible;
            MeterFill.Background = MeterBrush;
            MeterFill.Width = Math.Max(6, 128.0 * pct);

            ValueText.Text = string.IsNullOrWhiteSpace(valueOrSubtitle)
                ? $"{Math.Round(pct * 100):F0}"
                : valueOrSubtitle;
            ValueText.Foreground = ValueWhiteBrush;
            ValueText.Visibility = Visibility.Visible;
        }
        else
        {
            ProgressTrack.Visibility = Visibility.Collapsed;
            if (!string.IsNullOrWhiteSpace(valueOrSubtitle))
            {
                ValueText.Text = valueOrSubtitle;
                ValueText.Foreground = new SolidColorBrush(accent);
                ValueText.Visibility = Visibility.Visible;
            }
            else
            {
                ValueText.Visibility = Visibility.Collapsed;
            }
        }

        CardBorder.Opacity = Math.Clamp(settings.Opacity, 0.65, 1.0);

        UpdateLayout();
        PositionAtCorner(settings.Corner);

        BeginAnimation(OpacityProperty, null);
        if (!IsVisible)
        {
            Opacity = 0;
            Show();
        }
        var fadeIn = new DoubleAnimation(Opacity, 1.0, TimeSpan.FromMilliseconds(120));
        BeginAnimation(OpacityProperty, fadeIn);

        _hideTimer.Stop();
        _hideTimer.Interval = TimeSpan.FromMilliseconds(Math.Clamp(settings.DurationMs, 600, 6000));
        _hideTimer.Start();
    }

    private void HideAnimated()
    {
        _hideTimer.Stop();
        if (IsClosed) return;
        var fadeOut = new DoubleAnimation(Opacity, 0.0, TimeSpan.FromMilliseconds(180));
        fadeOut.Completed += (_, _) =>
        {
            if (!IsClosed && Opacity < 0.05)
            {
                Hide();
                _idleReleaseTimer.Stop();
                _idleReleaseTimer.Start();
            }
        };
        BeginAnimation(OpacityProperty, fadeOut);
    }

    private void PositionAtCorner(OsdCorner corner)
    {
        var work = SystemParameters.WorkArea;
        double w = ActualWidth > 0 ? ActualWidth : 260;
        double h = ActualHeight > 0 ? ActualHeight : 60;
        const double edgeMargin = 14;

        Left = corner switch
        {
            OsdCorner.TopLeft or OsdCorner.BottomLeft => work.Left + edgeMargin,
            OsdCorner.TopRight or OsdCorner.BottomRight => work.Right - w - edgeMargin,
            _ => work.Left + (work.Width - w) / 2.0
        };

        Top = corner switch
        {
            OsdCorner.TopLeft or OsdCorner.TopCenter or OsdCorner.TopRight => work.Top + edgeMargin,
            _ => work.Bottom - h - edgeMargin
        };
    }

    protected override void OnClosed(EventArgs e)
    {
        IsClosed = true;
        _hideTimer.Stop();
        _idleReleaseTimer.Stop();
        base.OnClosed(e);
    }
}
