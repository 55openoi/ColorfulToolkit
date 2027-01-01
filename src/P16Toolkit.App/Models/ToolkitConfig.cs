using System.Collections.Generic;

namespace P16Toolkit.Models;

public enum OsdCorner
{
    TopLeft,
    TopCenter,
    TopRight,
    BottomLeft,
    BottomCenter,
    BottomRight
}

public enum AppLanguage
{
    Auto,
    ZhCn,
    EnUs,
    JaJp,
    KoKr,
    RuRu
}

public sealed class PowerCapProfile
{
    public string Name { get; set; } = "自定义";
    public int ClevoMode { get; set; } = -1; // -1 = 不改变
    public int? CpuPl1Watts { get; set; }
    public int? CpuPl2Watts { get; set; }
    public int? CpuTauSeconds { get; set; }
    public int? WindowsBoostMode { get; set; } // 0..6
    public int? WindowsMaxCpuPct { get; set; } // 1..100
    public int? WindowsMaxFreqMhz { get; set; } // 0 = 不限
    public int? WindowsEpp { get; set; } // 0..100
    public int? GpuPowerLimitWatts { get; set; } // 5..140
    public int? GpuMaxClockMhz { get; set; } // 0 = 解锁
    public int? RefreshRateHz { get; set; } // null = 不改变
    public bool? KeyboardBacklightOn { get; set; }
}

public sealed class ProcessAutomationRule
{
    public string Id { get; set; } = System.Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "游戏加速规则";
    public string ProcessNames { get; set; } = "eldenring,cyberpunk2077,cs2";
    public bool Enabled { get; set; } = true;
    public int ClevoMode { get; set; } = 2; // Performance
    public int? CpuPl1Watts { get; set; } = 55;
    public int? CpuPl2Watts { get; set; } = 85;
    public int? WindowsMaxFreqMhz { get; set; } = 0; // 0 = 不限
    public int? GpuPowerLimitWatts { get; set; } = 115;
    public int? GpuMaxClockMhz { get; set; } = 0;
    public int? RefreshRateHz { get; set; } = 165;
    public bool RestoreOnExit { get; set; } = true;
}

public sealed class HotkeyBinding
{
    public string ActionId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public bool UseFnEsc { get; set; }
    public int HardwareFnCode { get; set; } // 149=Fn+Esc, 93=Fn+F1, 246=Fn+F10
    public uint Modifiers { get; set; } // MOD_ALT=1, MOD_CONTROL=2, MOD_SHIFT=4, MOD_WIN=8
    public uint VirtualKey { get; set; } // VK_F1 = 0x70, etc.
    public bool Enabled { get; set; } = true;

    [System.Text.Json.Serialization.JsonIgnore]
    public int EffectiveHardwareFnCode => HardwareFnCode > 0 ? HardwareFnCode : (UseFnEsc ? 149 : 0);
}

public sealed class OsdSettings
{
    public bool Enabled { get; set; } = true;
    public OsdCorner Corner { get; set; } = OsdCorner.BottomCenter;
    public int DurationMs { get; set; } = 1800;
    public double Opacity { get; set; } = 0.94;
    public bool ShowOnPowerMode { get; set; } = true;
    public bool ShowOnPowerLimit { get; set; } = true;
    public bool ShowOnGpuControl { get; set; } = true;
    public bool ShowOnFanMode { get; set; } = true;
    public bool ShowOnRefreshRate { get; set; } = true;
    public bool ShowOnResolution { get; set; } = true;
    public bool ShowOnKeyboardLight { get; set; } = true;
    public bool ShowOnChargeMode { get; set; } = true;
    public bool ShowOnBlueLight { get; set; } = true;
    public bool ShowOnCamera { get; set; } = true;
    public bool ShowOnTouchpad { get; set; } = true;
    public bool ShowOnAcDc { get; set; } = true;
    public bool ShowOnCapsNumLock { get; set; } = true;
    public bool ShowOnAutomation { get; set; } = true;
}

public sealed class ToolkitConfig
{
    public AppLanguage Language { get; set; } = AppLanguage.Auto;
    public int DashboardRefreshMs { get; set; } = 1500;
    public bool MinimizeToTray { get; set; } = true;
    public bool CloseToTray { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
    public bool EnforceCoresAwake { get; set; } = false;
    public bool SkipCompatibilityWarning { get; set; } = false;
    public bool CheckUpdatesOnStartup { get; set; } = true;

    public bool ApplyPowerCapsOnStartup { get; set; } = false;
    public PowerCapProfile StartupProfile { get; set; } = new() { Name = "开机恢复档" };

    public bool EnableAcDcAutomation { get; set; } = false;
    public PowerCapProfile OnAcProfile { get; set; } = new()
    {
        Name = "插电性能",
        ClevoMode = 2,
        CpuPl1Watts = 55,
        CpuPl2Watts = 90,
        WindowsBoostMode = 2,
        WindowsMaxCpuPct = 100,
        WindowsMaxFreqMhz = 0,
        WindowsEpp = 10,
        GpuPowerLimitWatts = 115,
        GpuMaxClockMhz = 0,
        RefreshRateHz = 165,
        KeyboardBacklightOn = true
    };

    public PowerCapProfile OnBatteryProfile { get; set; } = new()
    {
        Name = "离电静音省电",
        ClevoMode = 1,
        CpuPl1Watts = 20,
        CpuPl2Watts = 30,
        WindowsBoostMode = 0,
        WindowsMaxCpuPct = 85,
        WindowsMaxFreqMhz = 2400,
        WindowsEpp = 80,
        GpuPowerLimitWatts = 35,
        GpuMaxClockMhz = 1200,
        RefreshRateHz = 60,
        KeyboardBacklightOn = false
    };

    public List<ProcessAutomationRule> ProcessRules { get; set; } = new()
    {
        new ProcessAutomationRule
        {
            Name = "大型游戏高能档",
            ProcessNames = "cs2,valorant,eldenring,cyberpunk2077,DeltaForceClient-Win64-Shipping",
            Enabled = false,
            ClevoMode = 2,
            CpuPl1Watts = 55,
            CpuPl2Watts = 90,
            GpuPowerLimitWatts = 115,
            RefreshRateHz = 165,
            RestoreOnExit = true
        }
    };

    public OsdSettings Osd { get; set; } = new();

    public List<HotkeyBinding> Hotkeys { get; set; } = CreateDefaultHotkeys();

    public static List<HotkeyBinding> CreateDefaultHotkeys() => new()
    {
        new() { ActionId = "ShowMainWindow", DisplayName = "快速呼出 ColorfulToolkit", UseFnEsc = true, HardwareFnCode = 149, Modifiers = 0, VirtualKey = 0, Enabled = true },
        new() { ActionId = "CyclePowerMode", DisplayName = "循环切换性能模式（安静/省电/性能/娱乐）", Modifiers = 2 | 1, VirtualKey = 0x70, Enabled = true },
        new() { ActionId = "ToggleRefreshRate", DisplayName = "切换屏幕刷新率（165Hz / 60Hz）", Modifiers = 2 | 1, VirtualKey = 0x71, Enabled = true },
        new() { ActionId = "CycleGpuCap", DisplayName = "循环切换显卡功耗封顶（45W / 85W / 115W）", Modifiers = 2 | 1, VirtualKey = 0x72, Enabled = true },
        new() { ActionId = "CycleCpuCap", DisplayName = "循环切换处理器功耗档（25W / 45W / 65W）", Modifiers = 2 | 1, VirtualKey = 0x73, Enabled = true },
        new() { ActionId = "ToggleMaxFan", DisplayName = "切换风扇（自动 / 最大风速）", Modifiers = 2 | 1, VirtualKey = 0x74, Enabled = true },
        new() { ActionId = "ToggleTouchpad", DisplayName = "切换触控板开关", HardwareFnCode = 93, Modifiers = 0, VirtualKey = 0, Enabled = true },
        new() { ActionId = "ToggleCamera", DisplayName = "切换摄像头开关", HardwareFnCode = 246, Modifiers = 0, VirtualKey = 0, Enabled = true }
    };
}
