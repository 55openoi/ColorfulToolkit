using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using P16Toolkit.Hardware;
using P16Toolkit.Services;
using Wpf.Ui.Controls;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Point = System.Windows.Point;
using TextBlock = System.Windows.Controls.TextBlock;

namespace P16Toolkit.Views.Pages;

public partial class FanControlPage : Page
{
    private readonly DispatcherTimer _timer;
    private readonly PagePollingGuard _pollGuard;
    private FanCurve[]? _curves;
    private int _dragTarget = -1; // 0=CPU, 1=GPU
    private int _dragPoint = -1;  // 2 or 3

    private const double PadL = 36, PadR = 16, PadT = 16, PadB = 26;

    public FanControlPage()
    {
        InitializeComponent();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        _pollGuard = new PagePollingGuard(this, _timer);
        _timer.Tick += async (_, _) => await RefreshSensorsAsync();
        Loaded += async (_, _) =>
        {
            _pollGuard.OnLoaded();
            await LoadDataAsync();
            _pollGuard.StartTimerIfStillActive();
        };
        Unloaded += (_, _) => _pollGuard.StopAndDetach();
    }

    private async Task LoadDataAsync()
    {
        if (!_pollGuard.CanPoll) return;
        var (mode, curves) = await Task.Run(() => (
            InsydeDchuBridge.GetFanMode(),
            InsydeDchuBridge.GetFanCurves()
        ));
        if (!_pollGuard.CanPoll) return;
        _curves = curves;
        UpdateModeButtons(mode);
        RedrawAll();
        await RefreshSensorsAsync();
    }

    private async Task RefreshSensorsAsync()
    {
        if (!_pollGuard.CanPoll) return;
        var (s, m) = await Task.Run(() => (InsydeDchuBridge.GetSensors(), InsydeDchuBridge.GetFanMode()));
        if (!_pollGuard.CanPoll) return;
        SensorSummaryText.Text = L.F("Fan_SensorsFullFmt", s.CpuTemp, s.Fan1Rpm, s.Fan1Pct, s.GpuTemp, s.Fan2Rpm, s.Fan2Pct);
        UpdateModeButtons(m);
    }

    private void UpdateModeButtons(int mode)
    {
        BtnFanAuto.Appearance = mode == InsydeDchuBridge.FanAuto ? ControlAppearance.Primary : ControlAppearance.Secondary;
        BtnFanMax.Appearance = mode == InsydeDchuBridge.FanMax ? ControlAppearance.Primary : ControlAppearance.Secondary;
        BtnFanCustom.Appearance = mode == InsydeDchuBridge.FanCustom ? ControlAppearance.Primary : ControlAppearance.Secondary;
    }

    private async void OnFanModeClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string t } && int.TryParse(t, out int mode))
        {
            await Task.Run(() => ToolkitRuntime.Instance.SetFanMode(mode, showOsd: true));
            await RefreshSensorsAsync();
        }
    }

    private void OnResetCurveClick(object sender, RoutedEventArgs e)
    {
        if (_curves == null) return;
        _curves[0].Reset();
        _curves[1].Reset();
        RedrawAll();
        MainWindow.CurrentWindow?.Notify(L.T("Fan_ResetTitle"), L.T("Fan_ResetMsg"), ControlAppearance.Info);
    }

    private async void OnApplyCurveClick(object sender, RoutedEventArgs e)
    {
        if (_curves == null) return;
        var cpu = _curves[0].Clone();
        var gpu = _curves[1].Clone();
        bool ok = await Task.Run(() => InsydeDchuBridge.SetFanCurves(cpu, gpu));
        if (ok)
        {
            ToolkitRuntime.Instance.Osd.Show(OsdCategory.FanMode, L.T("Fan_OsdCustomSaved"), $"CPU({cpu.T2}°/{cpu.D2}%→{cpu.T3}°/{cpu.D3}%) GPU({gpu.T2}°/{gpu.D2}%→{gpu.T3}°/{gpu.D3}%)");
            MainWindow.CurrentWindow?.Notify(L.T("Fan_NotifyCurve"), L.T("Fan_NotifyCurveOk"), ControlAppearance.Success);
        }
        else
        {
            MainWindow.CurrentWindow?.Notify(L.T("Fan_NotifyCurveFail"), InsydeDchuBridge.LastError, ControlAppearance.Danger);
        }
        await RefreshSensorsAsync();
    }

    private void RedrawAll()
    {
        if (_curves == null) return;
        DrawCurve(CpuCurveCanvas, _curves[0], Color.FromRgb(96, 165, 250), CpuCurveHeader, L.T("Fan_Cpu"));
        DrawCurve(GpuCurveCanvas, _curves[1], Color.FromRgb(74, 222, 128), GpuCurveHeader, L.T("Fan_Gpu"));
    }

    private static void DrawCurve(Canvas canvas, FanCurve c, Color stroke, TextBlock header, string title)
    {
        canvas.Children.Clear();
        header.Text = L.F("Fan_HeaderCurveFmt", title, c.T1, c.D1, c.T2, c.D2, c.T3, c.D3);

        double w = canvas.Width - PadL - PadR;
        double h = canvas.Height - PadT - PadB;

        Point Map(double temp, double duty) => new(
            PadL + Math.Clamp((temp - 30.0) / 70.0, 0, 1) * w,
            PadT + (1.0 - Math.Clamp(duty / 100.0, 0, 1)) * h);

        var gridBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
        var lblBrush = new SolidColorBrush(Color.FromRgb(148, 163, 184));

        for (int pct = 0; pct <= 100; pct += 25)
        {
            double y = PadT + (1.0 - pct / 100.0) * h;
            canvas.Children.Add(new Line { X1 = PadL, Y1 = y, X2 = PadL + w, Y2 = y, Stroke = gridBrush, StrokeThickness = 1 });
            var tb = new TextBlock { Text = pct + "%", Foreground = lblBrush, FontSize = 10 };
            Canvas.SetLeft(tb, 2);
            Canvas.SetTop(tb, y - 7);
            canvas.Children.Add(tb);
        }

        for (int t = 40; t <= 100; t += 20)
        {
            double x = PadL + (t - 30.0) / 70.0 * w;
            canvas.Children.Add(new Line { X1 = x, Y1 = PadT, X2 = x, Y2 = PadT + h, Stroke = gridBrush, StrokeThickness = 1 });
            var tb = new TextBlock { Text = t + "°", Foreground = lblBrush, FontSize = 10 };
            Canvas.SetLeft(tb, x - 10);
            Canvas.SetTop(tb, PadT + h + 4);
            canvas.Children.Add(tb);
        }

        var pts = new[] { Map(c.T1, c.D1), Map(c.T2, c.D2), Map(c.T3, c.D3), Map(100, 100) };
        var poly = new Polyline { Stroke = new SolidColorBrush(stroke), StrokeThickness = 2.5 };
        foreach (var pt in pts) poly.Points.Add(pt);
        canvas.Children.Add(poly);

        for (int i = 0; i < pts.Length; i++)
        {
            bool editable = i is 1 or 2;
            double sz = editable ? 12 : 8;
            var dot = new Ellipse
            {
                Width = sz,
                Height = sz,
                Fill = editable ? new SolidColorBrush(stroke) : Brushes.SlateGray,
                Stroke = Brushes.White,
                StrokeThickness = editable ? 2 : 1
            };
            Canvas.SetLeft(dot, pts[i].X - sz / 2);
            Canvas.SetTop(dot, pts[i].Y - sz / 2);
            canvas.Children.Add(dot);
        }
    }

    private void BeginDrag(Canvas canvas, int curveIndex, MouseButtonEventArgs e)
    {
        if (_curves == null) return;
        var pos = e.GetPosition(canvas);
        var c = _curves[curveIndex];
        double w = canvas.Width - PadL - PadR;
        double h = canvas.Height - PadT - PadB;
        Point Map(double t, double d) => new(PadL + (t - 30.0) / 70.0 * w, PadT + (1.0 - d / 100.0) * h);

        var p2 = Map(c.T2, c.D2);
        var p3 = Map(c.T3, c.D3);
        double d2 = (pos - p2).Length;
        double d3 = (pos - p3).Length;
        if (Math.Min(d2, d3) < 22)
        {
            _dragTarget = curveIndex;
            _dragPoint = d2 <= d3 ? 2 : 3;
            canvas.CaptureMouse();
        }
    }

    private void MoveDrag(Canvas canvas, int curveIndex, MouseEventArgs e)
    {
        if (_curves == null || _dragTarget != curveIndex || _dragPoint is not (2 or 3)) return;
        var pos = e.GetPosition(canvas);
        double w = canvas.Width - PadL - PadR;
        double h = canvas.Height - PadT - PadB;
        int temp = (int)Math.Round(30.0 + Math.Clamp((pos.X - PadL) / w, 0, 1) * 70.0);
        int duty = (int)Math.Round((1.0 - Math.Clamp((pos.Y - PadT) / h, 0, 1)) * 100.0);

        var c = _curves[curveIndex];
        if (_dragPoint == 2)
        {
            c.T2 = Math.Clamp(temp, c.T1 + 3, c.T3 - 3);
            c.D2 = Math.Clamp(duty, c.D1, c.D3);
        }
        else
        {
            c.T3 = Math.Clamp(temp, c.T2 + 3, 97);
            c.D3 = Math.Clamp(duty, c.D2, 100);
        }
        RedrawAll();
    }

    private void OnCpuCanvasDown(object sender, MouseButtonEventArgs e) => BeginDrag(CpuCurveCanvas, 0, e);
    private void OnGpuCanvasDown(object sender, MouseButtonEventArgs e) => BeginDrag(GpuCurveCanvas, 1, e);
    private void OnCpuCanvasMove(object sender, MouseEventArgs e) => MoveDrag(CpuCurveCanvas, 0, e);
    private void OnGpuCanvasMove(object sender, MouseEventArgs e) => MoveDrag(GpuCurveCanvas, 1, e);

    private void OnCanvasUp(object sender, MouseButtonEventArgs e)
    {
        _dragTarget = -1;
        _dragPoint = -1;
        if (sender is Canvas c && c.IsMouseCaptured) c.ReleaseMouseCapture();
    }
}
