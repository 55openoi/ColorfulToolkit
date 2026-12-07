using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using P16Toolkit.Hardware;

namespace P16Toolkit.Services;

public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly Action _showWindow;
    private readonly Action _exitApp;
    private Icon? _generatedIcon;

    public TrayService(Action showWindow, Action exitApp)
    {
        _showWindow = showWindow;
        _exitApp = exitApp;

        _generatedIcon = CreateTrayIcon();
        _icon = new NotifyIcon
        {
            Icon = _generatedIcon,
            Text = L.T("Tray_Tooltip"),
            ContextMenuStrip = BuildMenu()
        };
        _icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) _showWindow(); };
        _icon.MouseDoubleClick += (_, _) => _showWindow();
        L.LanguageChanged += OnLanguageChanged;

        // Retry setting Visible=true briefly in case Windows Explorer taskbar is still starting at logon
        TryShowIconWithRetry();
    }

    private void TryShowIconWithRetry()
    {
        for (int i = 0; i < 3; i++)
        {
            try { _icon.Visible = true; return; }
            catch { System.Threading.Thread.Sleep(400); }
        }
        Task.Run(async () =>
        {
            for (int i = 0; i < 10; i++)
            {
                await Task.Delay(1500);
                try
                {
                    System.Windows.Application.Current?.Dispatcher.Invoke(() => _icon.Visible = true);
                    return;
                }
                catch { }
            }
        });
    }

    private void OnLanguageChanged(Models.AppLanguage _)
    {
        void RefreshOnUi()
        {
            try
            {
                _icon.Text = L.T("Tray_Tooltip");
                var old = _icon.ContextMenuStrip;
                _icon.ContextMenuStrip = BuildMenu();
                old?.Dispose();
            }
            catch { }
        }

        if (System.Windows.Application.Current?.Dispatcher is { } disp)
        {
            if (disp.CheckAccess()) RefreshOnUi();
            else disp.BeginInvoke(RefreshOnUi);
        }
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(L.T("Tray_Open"), null, (_, _) => _showWindow());
        menu.Items.Add(new ToolStripSeparator());

        var modeItem = new ToolStripMenuItem(L.T("Tray_PerfMode"));
        modeItem.DropDownItems.Add(L.T("Mode_Quiet"), null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetClevoPowerMode(PowerMode.Quiet)));
        modeItem.DropDownItems.Add(L.T("Mode_PowerSaving"), null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetClevoPowerMode(PowerMode.PowerSaving)));
        modeItem.DropDownItems.Add(L.T("Mode_Performance"), null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetClevoPowerMode(PowerMode.Performance)));
        modeItem.DropDownItems.Add(L.T("Mode_Entertainment"), null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetClevoPowerMode(PowerMode.Entertainment)));
        menu.Items.Add(modeItem);

        var fanItem = new ToolStripMenuItem(L.T("Tray_FanMode"));
        fanItem.DropDownItems.Add(L.T("Fan_Auto"), null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetFanMode(InsydeDchuBridge.FanAuto)));
        fanItem.DropDownItems.Add(L.T("Fan_Max"), null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetFanMode(InsydeDchuBridge.FanMax)));
        fanItem.DropDownItems.Add(L.T("Fan_Custom"), null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetFanMode(InsydeDchuBridge.FanCustom)));
        menu.Items.Add(fanItem);

        var hzItem = new ToolStripMenuItem(L.T("Tray_RefreshRate"));
        menu.Opening += (_, _) =>
        {
            hzItem.DropDownItems.Clear();
            var rates = DisplayAndSystemBridge.GetSupportedRefreshRatesForCurrentResolution();
            if (rates.Count == 0) rates = new System.Collections.Generic.List<int> { 165, 60 };
            foreach (int hz in rates)
            {
                int capture = hz;
                hzItem.DropDownItems.Add($"{capture} Hz", null, (_, _) => ToolkitRuntime.Instance.SetRefreshRate(capture, true, out _));
            }
        };
        menu.Items.Add(hzItem);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("Tray_Exit"), null, (_, _) => _exitApp());
        return menu;
    }

    private static void RunAsync(Action action) => Task.Run(action);

    private static Icon CreateTrayIcon()
    {
        try
        {
            var res = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/ColorfulToolkit;component/Assets/app.ico"));
            if (res != null)
            {
                using var stream = res.Stream;
                return new Icon(stream, SystemInformation.SmallIconSize);
            }
        }
        catch { }

        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
            {
                var assoc = Icon.ExtractAssociatedIcon(exe);
                if (assoc != null) return assoc;
            }
        }
        catch { }

        int sz = Math.Max(24, SystemInformation.SmallIconSize.Width);
        using var bmp = new Bitmap(sz, sz);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using var bg = new LinearGradientBrush(new Rectangle(0, 0, sz, sz), Color.FromArgb(14, 165, 233), Color.FromArgb(37, 99, 235), 45f);
            g.FillEllipse(bg, 1, 1, sz - 2, sz - 2);
            using var f = new Font("Segoe UI", sz * 0.36f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("P16", f, Brushes.White, new RectangleF(0, 0, sz, sz), sf);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    public void Dispose()
    {
        L.LanguageChanged -= OnLanguageChanged;
        _icon.Visible = false;
        _icon.Dispose();
        _generatedIcon?.Dispose();
        _generatedIcon = null;
    }
}
