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
    public string GpuSummary { get; set; } = "";
    public string BadgeText { get; set; } = "COLORFUL / Clevo";
    public string DetailSummary { get; set; } = "";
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

        string cpuUpper = $"{info.CpuVendor} {info.CpuName}".ToUpperInvariant();
        info.IsIntelCpu = cpuUpper.Contains("INTEL") || cpuUpper.Contains("GENUINEINTEL");
        info.IsAmdCpu = cpuUpper.Contains("AMD") || cpuUpper.Contains("RYZEN") || cpuUpper.Contains("AUTHENTICAMD");

        // Build clean badge text without duplicating brand name
        if (info.Model.Contains(info.Manufacturer, StringComparison.OrdinalIgnoreCase))
            info.BadgeText = info.Model;
        else
            info.BadgeText = $"{info.Manufacturer} {info.Model}".Trim();

        string seriesHint = DetectColorfulSeriesHint(info.Model, info.BaseBoard);
        if (!string.IsNullOrEmpty(seriesHint) && !info.BadgeText.Contains(seriesHint, StringComparison.OrdinalIgnoreCase))
            info.BadgeText = $"{info.BadgeText} ({seriesHint})";

        info.DetailSummary =
            $"机型：{info.Manufacturer} {info.Model}  |  主板：{info.BaseBoard}  |  BIOS：{(string.IsNullOrEmpty(info.BiosVersion) ? "未知" : info.BiosVersion)}\n" +
            $"处理器：{(string.IsNullOrEmpty(info.CpuName) ? "未知" : info.CpuName)}  |  显卡：{(string.IsNullOrEmpty(info.GpuSummary) ? "未知" : info.GpuSummary)}";

        return info;
    }

    private static string DetectColorfulSeriesHint(string model, string board)
    {
        var s = $"{model} {board}".ToUpperInvariant();
        if (s.Contains("MEOW")) return "橘宝系列";
        if (s.Contains("EVOL")) return "隐星/EVOL";
        if (s.Contains("P16") || s.Contains("P15")) return "将星/隐星系列";
        if (s.Contains("X15") || s.Contains("X17")) return "将星 X 系列";
        if (s.Contains("G15") || s.Contains("G16")) return "隐星 G 系列";
        return "";
    }
}
