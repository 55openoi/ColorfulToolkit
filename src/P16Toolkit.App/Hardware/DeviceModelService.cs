using System;
using System.Collections.Generic;
using System.Management;

namespace P16Toolkit.Hardware;

public sealed class DeviceModelInfo
{
    public string Manufacturer { get; set; } = "";
    public string Model { get; set; } = "";
    public string BaseBoard { get; set; } = "";
    public string BiosVersion { get; set; } = "";
    public string CpuName { get; set; } = "";
    public string CpuVendor { get; set; } = "";
    public int CpuMaxClockMhz { get; set; } = 4700;
    public bool IsIntelCpu { get; set; }
    public bool IsAmdCpu { get; set; }
    public bool IsColorfulBrand { get; set; }
    public bool IsClevoBrand { get; set; }
    public string GpuSummary { get; set; } = "";
    public string BadgeText => DeviceModelService.BuildBadgeText(this);
    public string DetailSummary => DeviceModelService.BuildDetailSummary(this);
}

/// <summary>
/// Dynamically detects laptop brand, model, baseboard, BIOS, CPU vendor, and GPU adapters
/// across COLORFUL (将星 / 隐星 / 橘宝 MEOW / X15 / X17 / P15 / P16 / EVOL) and Clevo-based laptops.
/// </summary>
public static class DeviceModelService
{
    private static readonly object Gate = new();
    private static DeviceModelInfo? _cached;

    public static DeviceModelInfo Current
    {
        get
        {
            if (_cached != null) return _cached;
            lock (Gate)
            {
                return _cached ??= Probe();
            }
        }
    }

    public static DeviceModelInfo Refresh()
    {
        lock (Gate)
        {
            _cached = Probe();
            return _cached;
        }
    }

    private static bool IsPlaceholder(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return true;
        var t = s.Trim();
        return t.Equals("Not Applicable", StringComparison.OrdinalIgnoreCase)
            || t.Equals("To be filled by O.E.M.", StringComparison.OrdinalIgnoreCase)
            || t.Equals("Default string", StringComparison.OrdinalIgnoreCase)
            || t.Equals("System Product Name", StringComparison.OrdinalIgnoreCase)
            || t.Equals("Standard", StringComparison.OrdinalIgnoreCase);
    }

    private static string PickValid(params string?[] candidates)
    {
        foreach (var c in candidates)
        {
            if (!IsPlaceholder(c)) return c!.Trim();
        }
        return "";
    }

    private static DeviceModelInfo Probe()
    {
        var info = new DeviceModelInfo();
        string csMfg = "", csModel = "", csFamily = "", cspVendor = "", cspName = "", cspVer = "", bbProd = "";

        try
        {
            using var s = new ManagementObjectSearcher("SELECT Manufacturer, Model, SystemFamily FROM Win32_ComputerSystem");
            foreach (ManagementObject o in s.Get())
            {
                csMfg = o["Manufacturer"]?.ToString() ?? "";
                csModel = o["Model"]?.ToString() ?? "";
                csFamily = o["SystemFamily"]?.ToString() ?? "";
                break;
            }
        }
        catch { }

        try
        {
            using var s = new ManagementObjectSearcher("SELECT Vendor, Name, Version FROM Win32_ComputerSystemProduct");
            foreach (ManagementObject o in s.Get())
            {
                cspVendor = o["Vendor"]?.ToString() ?? "";
                cspName = o["Name"]?.ToString() ?? "";
                cspVer = o["Version"]?.ToString() ?? "";
                break;
            }
        }
        catch { }

        try
        {
            using var s = new ManagementObjectSearcher("SELECT Product FROM Win32_BaseBoard");
            foreach (ManagementObject o in s.Get())
            {
                bbProd = o["Product"]?.ToString() ?? "";
                break;
            }
        }
        catch { }

        try
        {
            using var s = new ManagementObjectSearcher("SELECT SMBIOSBIOSVersion FROM Win32_BIOS");
            foreach (ManagementObject o in s.Get())
            {
                info.BiosVersion = (o["SMBIOSBIOSVersion"]?.ToString() ?? "").Trim();
                break;
            }
        }
        catch { }

        try
        {
            using var s = new ManagementObjectSearcher("SELECT Name, Manufacturer, MaxClockSpeed FROM Win32_Processor");
            foreach (ManagementObject o in s.Get())
            {
                info.CpuName = (o["Name"]?.ToString() ?? "").Trim();
                info.CpuVendor = (o["Manufacturer"]?.ToString() ?? "").Trim();
                int mhz = Convert.ToInt32(o["MaxClockSpeed"] ?? 0);
                if (mhz > 0) info.CpuMaxClockMhz = Math.Max(mhz, 4500);
                break;
            }
        }
        catch { }

        try
        {
            var gpus = new List<string>();
            using var s = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
            foreach (ManagementObject o in s.Get())
            {
                var n = (o["Name"]?.ToString() ?? "").Trim();
                if (!string.IsNullOrEmpty(n) && !gpus.Contains(n)) gpus.Add(n);
            }
            info.GpuSummary = string.Join(" + ", gpus);
        }
        catch { }

        info.Manufacturer = PickValid(csMfg, cspVendor, "COLORFUL");
        info.Model = PickValid(csModel, cspName, bbProd, csFamily, cspVer, "Notebook");
        info.BaseBoard = PickValid(bbProd, csModel, "Generic");

        string fullVendorCheck = $"{info.Manufacturer} {info.Model} {info.BiosVersion}".ToUpperInvariant();
        info.IsColorfulBrand = fullVendorCheck.Contains("COLORFUL")
            || fullVendorCheck.Contains("COLORFIRE")
            || fullVendorCheck.Contains("COLO")
            || fullVendorCheck.Contains("IGAME");
        info.IsClevoBrand = fullVendorCheck.Contains("CLEVO");

        string cpuUpper = $"{info.CpuVendor} {info.CpuName}".ToUpperInvariant();
        info.IsIntelCpu = cpuUpper.Contains("INTEL") || cpuUpper.Contains("GENUINEINTEL");
        info.IsAmdCpu = cpuUpper.Contains("AMD") || cpuUpper.Contains("RYZEN") || cpuUpper.Contains("AUTHENTICAMD");

        // Build clean badge text without duplicating brand name
        return info;
    }

    public static string BuildBadgeText(DeviceModelInfo info)
    {
        string badge;
        if (string.IsNullOrEmpty(info.Model))
        {
            badge = "COLORFUL / Clevo";
        }
        else if (info.Model.Contains(info.Manufacturer, StringComparison.OrdinalIgnoreCase))
        {
            badge = info.Model;
        }
        else
        {
            badge = $"{info.Manufacturer} {info.Model}".Trim();
        }

        string seriesHint = DetectColorfulSeriesHint(info.Model, info.BaseBoard);
        if (!string.IsNullOrEmpty(seriesHint) && !badge.Contains(seriesHint, StringComparison.OrdinalIgnoreCase))
        {
            badge = $"{badge} ({seriesHint})";
        }
        return badge;
    }

    public static string BuildDetailSummary(DeviceModelInfo info) =>
        Services.L.F("Dev_DetailFmt",
            info.Manufacturer,
            info.Model,
            info.BaseBoard,
            string.IsNullOrEmpty(info.BiosVersion) ? Services.L.T("Dev_Unknown") : info.BiosVersion,
            string.IsNullOrEmpty(info.CpuName) ? Services.L.T("Dev_Unknown") : info.CpuName,
            string.IsNullOrEmpty(info.GpuSummary) ? Services.L.T("Dev_Unknown") : info.GpuSummary);

    private static string DetectColorfulSeriesHint(string model, string board)
    {
        var s = $"{model} {board}".ToUpperInvariant();
        if (s.Contains("MEOW")) return Services.L.T("Dev_Series_Meow");
        if (s.Contains("EVOL")) return Services.L.T("Dev_Series_Evol");
        if (s.Contains("P16") || s.Contains("P15")) return Services.L.T("Dev_Series_PSeries");
        if (s.Contains("X15") || s.Contains("X17")) return Services.L.T("Dev_Series_XSeries");
        if (s.Contains("G15") || s.Contains("G16")) return Services.L.T("Dev_Series_GSeries");
        return "";
    }
}
