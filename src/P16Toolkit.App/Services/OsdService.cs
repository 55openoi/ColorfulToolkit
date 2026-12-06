using System;
using P16Toolkit.Models;
using P16Toolkit.Views;
using Application = System.Windows.Application;
using Color = System.Windows.Media.Color;

namespace P16Toolkit.Services;

public enum OsdCategory
{
    General,
    PowerMode,
    PowerLimit,
    FanMode,
    RefreshRate,
    AcDc,
    LockKey
}

public sealed class OsdService
{
    private OsdWindow? _window;

    public void Show(OsdCategory category, string title, string subtitle = "", string? glyph = null, Color? accent = null, double? progress01 = null)
    {
        var cfg = ConfigService.Current.Osd;
        if (!cfg.Enabled) return;

        bool allowed = category switch
        {
            OsdCategory.PowerMode => cfg.ShowOnPowerMode,
            OsdCategory.PowerLimit => cfg.ShowOnPowerLimit,
            OsdCategory.FanMode => cfg.ShowOnFanMode,
            OsdCategory.RefreshRate => cfg.ShowOnRefreshRate,
            OsdCategory.AcDc => cfg.ShowOnAcDc,
            OsdCategory.LockKey => cfg.ShowOnCapsNumLock,
            _ => true
        };
        if (!allowed) return;

        string chosenGlyph = glyph ?? category switch
        {
            OsdCategory.PowerMode => "\uE945",
            OsdCategory.PowerLimit => "\uEC4A",
            OsdCategory.FanMode => "\uE9CA",
            OsdCategory.RefreshRate => "\uE7F4",
            OsdCategory.AcDc => "\uE83F",
            OsdCategory.LockKey => "\uE765",
            _ => "\uE946"
        };

        Color chosenColor = accent ?? category switch
        {
            OsdCategory.PowerMode => Color.FromRgb(56, 189, 248),
            OsdCategory.PowerLimit => Color.FromRgb(251, 146, 60),
            OsdCategory.FanMode => Color.FromRgb(34, 211, 238),
            OsdCategory.RefreshRate => Color.FromRgb(167, 139, 250),
            OsdCategory.AcDc => Color.FromRgb(74, 222, 128),
            OsdCategory.LockKey => Color.FromRgb(244, 114, 182),
            _ => Color.FromRgb(96, 165, 250)
        };

        var app = Application.Current;
        if (app == null) return;

        app.Dispatcher.BeginInvoke(() =>
        {
            try
            {
                if (_window == null || _window.IsClosed)
                {
                    _window = new OsdWindow();
                }
                _window.ShowMessage(title, subtitle, chosenGlyph, chosenColor, progress01, cfg);
            }
            catch (InvalidOperationException)
            {
                try
                {
                    _window = new OsdWindow();
                    _window.ShowMessage(title, subtitle, chosenGlyph, chosenColor, progress01, cfg);
                }
                catch (Exception ex2)
                {
                    ConfigService.Log("OSD recreate error: " + ex2.Message);
                }
            }
            catch (Exception ex)
            {
                ConfigService.Log("OSD show error: " + ex.Message);
            }
        });
    }

    public void Shutdown()
    {
        var app = Application.Current;
        if (app == null || _window == null) return;
        app.Dispatcher.Invoke(() =>
        {
            try { if (!_window.IsClosed) _window.Close(); } catch { }
            _window = null;
        });
    }
}
