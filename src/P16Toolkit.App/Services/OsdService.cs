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
    GpuControl,
    FanMode,
    RefreshRate,
    Resolution,
    KeyboardLight,
    ChargeMode,
    BlueLight,
    Camera,
    Touchpad,
    AcDc,
    LockKey,
    Automation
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
            OsdCategory.GpuControl => cfg.ShowOnGpuControl,
            OsdCategory.FanMode => cfg.ShowOnFanMode,
            OsdCategory.RefreshRate => cfg.ShowOnRefreshRate,
            OsdCategory.Resolution => cfg.ShowOnResolution,
            OsdCategory.KeyboardLight => cfg.ShowOnKeyboardLight,
            OsdCategory.ChargeMode => cfg.ShowOnChargeMode,
            OsdCategory.BlueLight => cfg.ShowOnBlueLight,
            OsdCategory.Camera => cfg.ShowOnCamera,
            OsdCategory.Touchpad => cfg.ShowOnTouchpad,
            OsdCategory.AcDc => cfg.ShowOnAcDc,
            OsdCategory.LockKey => cfg.ShowOnCapsNumLock,
            OsdCategory.Automation => cfg.ShowOnAutomation,
            _ => true
        };
        if (!allowed) return;

        string chosenGlyph = glyph ?? category switch
        {
            OsdCategory.PowerMode => "\uE945",
            OsdCategory.PowerLimit => "\uEC4A",
            OsdCategory.GpuControl => "\uE7F4",
            OsdCategory.FanMode => "\uE9CA",
            OsdCategory.RefreshRate => "\uE7F4",
            OsdCategory.Resolution => "\uE7F4",
            OsdCategory.KeyboardLight => "\uE765",
            OsdCategory.ChargeMode => "\uEBA2",
            OsdCategory.BlueLight => "\uE708",
            OsdCategory.Camera => "\uE722",
            OsdCategory.Touchpad => "\uEFA5",
            OsdCategory.AcDc => "\uE83F",
            OsdCategory.LockKey => "\uE765",
            OsdCategory.Automation => "\uE950",
            _ => "\uE946"
        };

        Color chosenColor = accent ?? category switch
        {
            OsdCategory.PowerMode => Color.FromRgb(56, 189, 248),
            OsdCategory.PowerLimit => Color.FromRgb(251, 146, 60),
            OsdCategory.GpuControl => Color.FromRgb(168, 85, 247),
            OsdCategory.FanMode => Color.FromRgb(34, 211, 238),
            OsdCategory.RefreshRate => Color.FromRgb(167, 139, 250),
            OsdCategory.Resolution => Color.FromRgb(96, 165, 250),
            OsdCategory.KeyboardLight => Color.FromRgb(244, 114, 182),
            OsdCategory.ChargeMode => Color.FromRgb(16, 185, 129),
            OsdCategory.BlueLight => Color.FromRgb(245, 158, 11),
            OsdCategory.Camera => Color.FromRgb(34, 211, 238),
            OsdCategory.Touchpad => Color.FromRgb(129, 140, 248),
            OsdCategory.AcDc => Color.FromRgb(74, 222, 128),
            OsdCategory.LockKey => Color.FromRgb(244, 114, 182),
            OsdCategory.Automation => Color.FromRgb(45, 212, 191),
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
