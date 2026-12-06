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
            Text = "P16 Toolkit",
            ContextMenuStrip = BuildMenu()
        };
        _icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) _showWindow(); };
        _icon.MouseDoubleClick += (_, _) => _showWindow();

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

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("打开 P16 Toolkit 主界面", null, (_, _) => _showWindow());
        menu.Items.Add(new ToolStripSeparator());

        var modeItem = new ToolStripMenuItem("性能模式");
        modeItem.DropDownItems.Add("安静模式", null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetClevoPowerMode(PowerMode.Quiet)));
        modeItem.DropDownItems.Add("省电模式", null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetClevoPowerMode(PowerMode.PowerSaving)));
        modeItem.DropDownItems.Add("性能模式", null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetClevoPowerMode(PowerMode.Performance)));
        modeItem.DropDownItems.Add("娱乐模式", null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetClevoPowerMode(PowerMode.Entertainment)));
        menu.Items.Add(modeItem);

        var fanItem = new ToolStripMenuItem("风扇模式");
        fanItem.DropDownItems.Add("自动温控", null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetFanMode(InsydeDchuBridge.FanAuto)));
        fanItem.DropDownItems.Add("全速强冷", null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetFanMode(InsydeDchuBridge.FanMax)));
        fanItem.DropDownItems.Add("自定义曲线", null, (_, _) => RunAsync(() => ToolkitRuntime.Instance.SetFanMode(InsydeDchuBridge.FanCustom)));
        menu.Items.Add(fanItem);

        var hzItem = new ToolStripMenuItem("屏幕刷新率");
        hzItem.DropDownItems.Add("165 Hz", null, (_, _) => ToolkitRuntime.Instance.SetRefreshRate(165, true, out _));
        hzItem.DropDownItems.Add("60 Hz", null, (_, _) => ToolkitRuntime.Instance.SetRefreshRate(60, true, out _));
        menu.Items.Add(hzItem);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出 P16 Toolkit", null, (_, _) => _exitApp());
        return menu;
    }

    private static void RunAsync(Action action) => Task.Run(action);

    private static Icon CreateTrayIcon()
    {
        try
        {
            var res = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/P16Toolkit;component/Assets/app.ico"));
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
        _icon.Visible = false;
        _icon.Dispose();
        _generatedIcon?.Dispose();
        _generatedIcon = null;
    }
}
