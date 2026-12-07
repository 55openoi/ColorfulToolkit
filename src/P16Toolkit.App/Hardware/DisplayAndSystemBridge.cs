using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using Microsoft.Win32;

namespace P16Toolkit.Hardware;

public sealed class BatteryHealthSnapshot
{
    public bool Present { get; set; }
    public bool AcOnline { get; set; }
    public int ChargePercent { get; set; }
    public bool IsCharging { get; set; }
    public bool IsDischarging { get; set; }
    public int VoltageMv { get; set; }
    public int ChargeRateMw { get; set; }
    public int DischargeRateMw { get; set; }
    public int FullChargedCapacityMwh { get; set; }
    public int RemainingCapacityMwh { get; set; }
    public int DesignedCapacityMwh { get; set; }
    public int CycleCount { get; set; }
}

public static class DisplayAndSystemBridge
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string? dev, int modeNum, ref DEVMODE dm);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettingsEx(string? dev, ref DEVMODE dm, IntPtr hwnd, uint flags, IntPtr lParam);

    private const int ENUM_CURRENT_SETTINGS = -1;
    private const int DM_PELSWIDTH = 0x80000;
    private const int DM_PELSHEIGHT = 0x100000;
    private const int DM_DISPLAYFREQUENCY = 0x400000;
    private const uint CDS_UPDATEREGISTRY = 0x01;

    private static int _cachedRateWidth;
    private static int _cachedRateHeight;
    private static List<int>? _cachedRates;
    private static List<(int Width, int Height)>? _cachedResolutions;
    private static long _cachedResolutionsTicks;

    private static long _lastStaticBatteryTicks;
    private static int _cachedFullCapMwh;
    private static int _cachedDesignCapMwh;
    private static int _cachedCycleCount;

    public static (int Width, int Height, int RefreshHz) GetCurrentDisplayMode()
    {
        var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        if (EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm))
            return (dm.dmPelsWidth, dm.dmPelsHeight, dm.dmDisplayFrequency);
        return (0, 0, 0);
    }

    public static List<int> GetSupportedRefreshRatesForCurrentResolution()
    {
        var (w, h, _) = GetCurrentDisplayMode();
        if (_cachedRates != null && w == _cachedRateWidth && h == _cachedRateHeight)
            return new List<int>(_cachedRates);

        var rates = new SortedSet<int>();
        var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        for (int i = 0; EnumDisplaySettings(null, i, ref dm); i++)
        {
            if (dm.dmPelsWidth == w && dm.dmPelsHeight == h && dm.dmDisplayFrequency > 0)
                rates.Add(dm.dmDisplayFrequency);
        }
        var list = rates.ToList();
        _cachedRateWidth = w;
        _cachedRateHeight = h;
        _cachedRates = list;
        return new List<int>(list);
    }

    public static bool SetRefreshRate(int hz, out string message)
    {
        var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        if (!EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm))
        {
            message = L.T("Disp_EnumFail");
            return false;
        }
        if (dm.dmDisplayFrequency == hz)
        {
            message = L.F("Disp_HzAlready", hz);
            return true;
        }

        dm.dmFields = DM_DISPLAYFREQUENCY;
        dm.dmDisplayFrequency = hz;
        int rc = ChangeDisplaySettingsEx(null, ref dm, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
        if (rc == 0)
        {
            message = L.F("Disp_HzSuccess", dm.dmPelsWidth, dm.dmPelsHeight, hz);
            return true;
        }
        message = L.F("Disp_HzFail", rc);
        return false;
    }

    public static List<(int Width, int Height)> GetSupportedResolutions()
    {
        long now = Environment.TickCount64;
        if (_cachedResolutions != null && now - _cachedResolutionsTicks < 10_000)
            return new List<(int Width, int Height)>(_cachedResolutions);

        var seen = new HashSet<(int Width, int Height)>();
        var list = new List<(int Width, int Height)>();
        var dm = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        int i = 0;
        while (EnumDisplaySettings(null, i++, ref dm))
        {
            if (dm.dmBitsPerPel == 32 && dm.dmPelsWidth >= 800 && dm.dmPelsHeight >= 600)
            {
                var item = (dm.dmPelsWidth, dm.dmPelsHeight);
                if (seen.Add(item))
                {
                    list.Add(item);
                }
            }
        }

        var cur = GetCurrentDisplayMode();
        if (cur.Width > 0 && cur.Height > 0 && seen.Add((cur.Width, cur.Height)))
        {
            list.Add((cur.Width, cur.Height));
        }

        var ordered = list.OrderByDescending(x => x.Width * x.Height).ThenByDescending(x => x.Width).ToList();
        _cachedResolutions = ordered;
        _cachedResolutionsTicks = now;
        return new List<(int Width, int Height)>(ordered);
    }

    public static bool SetResolution(int width, int height, out int resultingHz, out string message)
    {
        resultingHz = 60;
        var current = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        if (!EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref current))
        {
            message = L.T("Disp_EnumFail");
            return false;
        }

        int currentHz = current.dmDisplayFrequency;
        if (current.dmPelsWidth == width && current.dmPelsHeight == height)
        {
            resultingHz = currentHz;
            message = L.F("Disp_ResAlready", width, height);
            return true;
        }

        var rates = new List<int>();
        var probe = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        int i = 0;
        DEVMODE? bestMode = null;
        while (EnumDisplaySettings(null, i++, ref probe))
        {
            if (probe.dmBitsPerPel == 32 && probe.dmPelsWidth == width && probe.dmPelsHeight == height)
            {
                rates.Add(probe.dmDisplayFrequency);
                if (probe.dmDisplayFrequency == currentHz)
                {
                    bestMode = probe;
                }
            }
        }

        if (!bestMode.HasValue && rates.Count > 0)
        {
            int targetHz = rates.Max();
            probe = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
            i = 0;
            while (EnumDisplaySettings(null, i++, ref probe))
            {
                if (probe.dmBitsPerPel == 32 && probe.dmPelsWidth == width && probe.dmPelsHeight == height && probe.dmDisplayFrequency == targetHz)
                {
                    bestMode = probe;
                    break;
                }
            }
        }

        DEVMODE dm = bestMode ?? current;
        dm.dmSize = (short)Marshal.SizeOf<DEVMODE>();
        dm.dmPelsWidth = width;
        dm.dmPelsHeight = height;
        dm.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY;
        resultingHz = dm.dmDisplayFrequency;

        int rc = ChangeDisplaySettingsEx(null, ref dm, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
        if (rc == 0)
        {
            message = L.F("Disp_ResSuccess", width, height, resultingHz);
            return true;
        }

        if (rc == 1)
        {
            message = L.F("Disp_ResRestart", width, height);
            return true;
        }

        message = L.F("Disp_ResFail", width, height, rc);
        return false;
    }

    public static int GetBrightness()
    {
        try
        {
            using var s = new ManagementObjectSearcher("root\\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness");
            using var col = s.Get();
            foreach (ManagementObject o in col)
                using (o) return Convert.ToInt32(o["CurrentBrightness"]);
        }
        catch { }
        return -1;
    }

    public static bool SetBrightness(int level)
    {
        try
        {
            int clamped = Math.Clamp(level, 0, 100);
            using var s = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM WmiMonitorBrightnessMethods");
            using var col = s.Get();
            foreach (ManagementObject o in col)
            {
                using (o)
                {
                    o.InvokeMethod("WmiSetBrightness", new object[] { 1u, (byte)clamped });
                    return true;
                }
            }
        }
        catch { }
        return false;
    }

    private static int QueryWmiSingleInt(string wmiScope, string query, string prop)
    {
        using var s = new ManagementObjectSearcher(wmiScope, query);
        using var col = s.Get();
        foreach (ManagementObject o in col)
            using (o) return Convert.ToInt32(o[prop]);
        return 0;
    }

    public static BatteryHealthSnapshot ReadBattery(bool includeWmiDetails = true)
    {
        var quick = WindowsPowerBridge.GetQuickBatteryStatus();
        var snap = new BatteryHealthSnapshot
        {
            Present = quick.Present,
            AcOnline = quick.AcOnline,
            ChargePercent = quick.ChargePercent,
            IsCharging = quick.IsCharging,
            IsDischarging = quick.Present && !quick.AcOnline
        };

        if (!includeWmiDetails || !snap.Present) return snap;

        try
        {
            long nowTicks = Environment.TickCount64;
            if (_lastStaticBatteryTicks == 0 || nowTicks - _lastStaticBatteryTicks >= 60_000)
            {
                _cachedFullCapMwh = QueryWmiSingleInt("root\\WMI", "SELECT FullChargedCapacity FROM BatteryFullChargedCapacity", "FullChargedCapacity");
                _cachedDesignCapMwh = QueryWmiSingleInt("root\\WMI", "SELECT DesignedCapacity FROM BatteryStaticData", "DesignedCapacity");
                _cachedCycleCount = QueryWmiSingleInt("root\\WMI", "SELECT CycleCount FROM BatteryCycleCount", "CycleCount");
                _lastStaticBatteryTicks = nowTicks;
            }
            snap.FullChargedCapacityMwh = _cachedFullCapMwh;
            snap.DesignedCapacityMwh = _cachedDesignCapMwh;
            snap.CycleCount = _cachedCycleCount;

            using (var s = new ManagementObjectSearcher("root\\WMI", "SELECT PowerOnline,Charging,Discharging,ChargeRate,DischargeRate,Voltage,RemainingCapacity FROM BatteryStatus"))
            using (var col = s.Get())
            {
                foreach (ManagementObject o in col)
                {
                    using (o)
                    {
                        snap.AcOnline = Convert.ToBoolean(o["PowerOnline"]);
                        snap.IsCharging = Convert.ToBoolean(o["Charging"]);
                        snap.IsDischarging = Convert.ToBoolean(o["Discharging"]);
                        snap.ChargeRateMw = Convert.ToInt32(o["ChargeRate"]);
                        snap.DischargeRateMw = Convert.ToInt32(o["DischargeRate"]);
                        snap.VoltageMv = Convert.ToInt32(o["Voltage"]);
                        snap.RemainingCapacityMwh = Convert.ToInt32(o["RemainingCapacity"]);
                        break;
                    }
                }
            }
        }
        catch { }
        return snap;
    }

    private const string PrecisionTouchpadKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\PrecisionTouchPad\Status";
    private const uint SpiGetTouchpadParameters = 0x00AE;
    private const uint WmSettingChange = 0x001A;
    private const uint DnStarted = 0x00000008;
    private const uint CmProbDisabled = 22;
    private const int CmDisablePersist = 0x00000002;
    private static string? _cachedTouchpadPnpId;

    [StructLayout(LayoutKind.Sequential)]
    private struct TOUCHPAD_PARAMETERS_V1
    {
        public uint versionNumber;
        public uint maxSupportedContacts;
        public uint legacyTouchpadFeatures;
        public uint flags1;
        public uint flags2;
        public uint sensitivityLevel;
        public uint cursorSpeed;
        public uint feedbackIntensity;
        public uint clickForceSensitivity;
        public uint rightClickZoneWidth;
        public uint rightClickZoneHeight;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public INPUTUNION U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUTUNION
    {
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public MOUSEINPUT mi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx, dy;
        public uint mouseData, dwFlags, time;
        public UIntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, ref TOUCHPAD_PARAMETERS_V1 pvParam, uint fWinIni);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeoutW(IntPtr hWnd, uint msg, UIntPtr wParam, string lParam, uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKeyW(uint uCode, uint uMapType);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Locate_DevNode(out uint pdnDevInst, string pDeviceID, int ulFlags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Get_DevNode_Status(out uint pulStatus, out uint pulProblemNumber, uint dnDevInst, int ulFlags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Disable_DevNode(uint dnDevInst, int ulFlags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Enable_DevNode(uint dnDevInst, int ulFlags);

    private static string? DiscoverTouchpadPnpId()
    {
        if (_cachedTouchpadPnpId != null) return _cachedTouchpadPnpId;
        try
        {
            // Prefer the dedicated HID Touchpad collection (UP:000D_U:0005), falling back to the I2C HID parent node
            string? fallbackParent = null;
            using var s = new ManagementObjectSearcher("SELECT PNPDeviceID, HardwareID FROM Win32_PnPEntity WHERE PNPClass='HIDClass'");
            foreach (ManagementObject o in s.Get())
            {
                var id = o["PNPDeviceID"]?.ToString();
                if (string.IsNullOrEmpty(id)) continue;
                if (o["HardwareID"] is string[] hw && hw.Any(h => h.Contains("UP:000D_U:0005", StringComparison.OrdinalIgnoreCase)))
                {
                    _cachedTouchpadPnpId = id;
                    return _cachedTouchpadPnpId;
                }
                if (id.StartsWith("ACPI\\ELAN", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("ACPI\\SYN", StringComparison.OrdinalIgnoreCase)
                    || id.StartsWith("ACPI\\ETD", StringComparison.OrdinalIgnoreCase))
                {
                    fallbackParent ??= id;
                }
            }
            _cachedTouchpadPnpId = fallbackParent;
        }
        catch { }
        return _cachedTouchpadPnpId;
    }

    private static bool? ReadTouchpadPnpEnabled()
    {
        var id = DiscoverTouchpadPnpId();
        if (string.IsNullOrEmpty(id) || CM_Locate_DevNode(out uint node, id, 0) != 0) return null;
        if (CM_Get_DevNode_Status(out uint st, out uint prob, node, 0) == 0)
            return (st & DnStarted) != 0 && prob != CmProbDisabled;
        return null;
    }

    private static bool SetTouchpadPnpEnabled(bool enable)
    {
        var id = DiscoverTouchpadPnpId();
        if (string.IsNullOrEmpty(id) || CM_Locate_DevNode(out uint node, id, 0) != 0) return false;
        int rc = enable ? CM_Enable_DevNode(node, 0) : CM_Disable_DevNode(node, CmDisablePersist);
        return rc == 0;
    }

    private static bool? ReadSpiTouchpadEnabled()
    {
        try
        {
            var tp = new TOUCHPAD_PARAMETERS_V1 { versionNumber = 1 };
            uint sz = (uint)Marshal.SizeOf<TOUCHPAD_PARAMETERS_V1>();
            if (SystemParametersInfoW(SpiGetTouchpadParameters, sz, ref tp, 0) && (tp.flags1 & 0x01u) != 0)
            {
                return (tp.flags1 & 0x08u) != 0;
            }
        }
        catch { }
        return null;
    }

    private static bool IsElevatedAdmin()
    {
        try
        {
            using var id = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }

    private static void TryRunSettingsAdminFlowTouchpad(bool enabled)
    {
        if (!IsElevatedAdmin()) return;
        var exe = Path.Combine(Environment.SystemDirectory, "SystemSettingsAdminFlows.exe");
        if (!File.Exists(exe)) return;
        try
        {
            var psi = new ProcessStartInfo(exe, $"EnableTouchPad {(enabled ? 1 : 0)}")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            p?.WaitForExit(2500);
        }
        catch { }
    }

    private static void SendWinPrecisionTouchpadHotkey()
    {
        static INPUT MakeKey(ushort vk, bool up, bool ext = false) => new()
        {
            type = 1, // INPUT_KEYBOARD
            U = new INPUTUNION
            {
                ki = new KEYBDINPUT
                {
                    wVk = vk,
                    wScan = (ushort)MapVirtualKeyW(vk, 0),
                    dwFlags = (up ? 0x0002u : 0u) | (ext ? 0x0001u : 0u)
                }
            }
        };

        var inputs = new[]
        {
            MakeKey(0x11, false),       // VK_CONTROL
            MakeKey(0x5B, false, true), // VK_LWIN
            MakeKey(0x87, false),       // VK_F24
            MakeKey(0x87, true),
            MakeKey(0x5B, true, true),
            MakeKey(0x11, true)
        };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    public static bool? GetTouchpadEnabled()
    {
        if (InsydeDchuBridge.GetTouchPadState() == false) return false;
        if (ReadTouchpadPnpEnabled() == false) return false;

        var spi = ReadSpiTouchpadEnabled();
        if (spi.HasValue) return spi.Value;

        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(PrecisionTouchpadKey);
            var v = k?.GetValue("Enabled");
            return v == null ? null : Convert.ToInt32(v) != 0;
        }
        catch { return null; }
    }

    public static bool SetTouchpadEnabled(bool enabled) => SetTouchpadEnabled(enabled, out _);

    public static bool SetTouchpadEnabled(bool enabled, out string message)
    {
        if (enabled)
        {
            if (ReadTouchpadPnpEnabled() == false)
                SetTouchpadPnpEnabled(true);

            if (InsydeDchuBridge.GetTouchPadState() == false)
                InsydeDchuBridge.SetTouchPadState(true);
        }

        try
        {
            using var k = Registry.CurrentUser.CreateSubKey(PrecisionTouchpadKey);
            k.SetValue("Enabled", enabled ? 1 : 0, RegistryValueKind.DWord);
            SendMessageTimeoutW((IntPtr)(-1), WmSettingChange, (UIntPtr)0x00AF, "PrecisionTouchPad", 2, 500, out _);
        }
        catch { }

        var spiNow = ReadSpiTouchpadEnabled();
        if (spiNow.HasValue && spiNow.Value != enabled)
        {
            TryRunSettingsAdminFlowTouchpad(enabled);
            Thread.Sleep(150);
            spiNow = ReadSpiTouchpadEnabled();
        }

        if (spiNow.HasValue && spiNow.Value != enabled)
        {
            SendWinPrecisionTouchpadHotkey();
            Thread.Sleep(200);
            spiNow = ReadSpiTouchpadEnabled();
        }

        if (!enabled && (spiNow == null || spiNow.Value))
        {
            // Fallback: directly disable the HID Touchpad devnode if Windows soft toggle didn't engage
            SetTouchpadPnpEnabled(false);
            Thread.Sleep(120);
        }

        bool actual = GetTouchpadEnabled() ?? enabled;
        if (actual == enabled)
        {
            message = enabled ? L.T("Disp_TpOn") : L.T("Disp_TpOff");
            return true;
        }

        message = enabled
            ? L.T("Disp_TpEnableFail")
            : L.T("Disp_TpDisableFail");
        return false;
    }
}
