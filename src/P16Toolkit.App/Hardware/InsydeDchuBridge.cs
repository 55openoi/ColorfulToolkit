using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace P16Toolkit.Hardware;

public enum GpuMode { Unknown = 0, IntegratedOnly = 1, DiscreteOnly = 2, Hybrid = 3, Dynamic = 4 }
public enum PowerMode { Unknown = -1, Quiet = 0, PowerSaving = 1, Performance = 2, Entertainment = 3 }

public sealed class GpuInfo
{
    public GpuMode Current { get; set; }
    public int SupportMask { get; set; }
    public bool Supports(GpuMode m) => m >= GpuMode.IntegratedOnly && m <= GpuMode.Dynamic && (SupportMask & (1 << ((int)m - 1))) != 0;
}

public sealed class SensorInfo
{
    public int CpuTemp { get; set; }
    public int GpuTemp { get; set; }
    public int Fan1Pct { get; set; }
    public int Fan2Pct { get; set; }
    public int Fan1Rpm { get; set; }
    public int Fan2Rpm { get; set; }
    public bool Valid { get; set; }
}

public sealed class FanCurve
{
    public int T1 { get; set; }
    public int T2 { get; set; }
    public int T3 { get; set; }
    public int D1 { get; set; }
    public int D2 { get; set; }
    public int D3 { get; set; }
    public int T2Def { get; set; }
    public int T3Def { get; set; }
    public int D2Def { get; set; }
    public int D3Def { get; set; }
    public FanCurve Clone() => (FanCurve)MemberwiseClone();
    public void Reset() { T2 = T2Def; T3 = T3Def; D2 = D2Def; D3 = D3Def; }
}

public sealed class KbLight
{
    public bool On { get; set; }
    public bool SleepOn { get; set; }
    public int Level { get; set; } = 2;
    public int Mode { get; set; } = 8; // 8: 单色 2: 呼吸 3: 循环 4: 波浪
    public int R { get; set; }
    public int G { get; set; } = 190;
    public int B { get; set; } = 255;
    public int SleepSeconds { get; set; } = 60;
}

public sealed class ChargerInfo
{
    public bool Supported { get; set; }
    public bool Enabled { get; set; }
    public int Start { get; set; }
    public int Stop { get; set; }
    public int[] StartOptions { get; set; } = Array.Empty<int>();
    public int[] StopOptions { get; set; } = Array.Empty<int>();
}

public sealed class KeyboardInfo
{
    public int FnLock { get; set; }        // 0 不支持 1 开 2 关
    public int WinKeyEnabled { get; set; } // 0 不支持 1 开 2 关
    public int WinFnSwap { get; set; }     // 0 不支持 1 开 2 关
}

public static class InsydeDchuBridge
{
    private const string DllName = "InsydeDCHU.dll";
    private static readonly object Gate = new();
    private static readonly object ModeGate = new();
    private static readonly int[] KbLevels = { 0, 47, 95, 143, 191 };

    public const int FanAuto = 0;
    public const int FanMax = 1;
    public const int FanCustom = 6;

    public static string? LoadedFrom { get; private set; }
    public static string LastError { get; private set; } = "";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryEx(string path, IntPtr file, int flags);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
    private static extern IntPtr GetProcAddress(IntPtr h, string name);

    [DllImport("kernel32.dll")]
    private static extern bool FreeLibrary(IntPtr h);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string name);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SetDCHU_DataEx(int cmd, byte[] inBuf, int len, byte[] outBuf);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SetDCHU_Data(int cmd, byte[] buf, int len);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int GetDCHU_Data_Integer(int cmd, ref int value);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int ReadAppSettings(int page, int offset, int len, byte[] buf);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int WriteAppSettings(int page, int offset, int len, byte[] buf);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int GetDCHU_Data_Buffer(int cmd, byte[] buf);

    static InsydeDchuBridge() => EnsureLoaded();

    public static void EnsureLoaded()
    {
        if (GetModuleHandle(DllName) != IntPtr.Zero && LoadedFrom != null) return;
        foreach (var path in CandidatePaths())
        {
            try
            {
                if (!File.Exists(path)) continue;
                var h = LoadLibraryEx(path, IntPtr.Zero, 0x8); // LOAD_WITH_ALTERED_SEARCH_PATH
                if (h == IntPtr.Zero) continue;
                if (GetProcAddress(h, "SetDCHU_DataEx") != IntPtr.Zero
                    && GetProcAddress(h, "ReadAppSettings") != IntPtr.Zero
                    && GetProcAddress(h, "WriteAppSettings") != IntPtr.Zero
                    && GetProcAddress(h, "GetDCHU_Data_Buffer") != IntPtr.Zero)
                {
                    LoadedFrom = path;
                    return;
                }
                FreeLibrary(h);
            }
            catch
            {
                // Try next path.
            }
        }
    }

    private static IEnumerable<string> CandidatePaths()
    {
        var baseDir = AppContext.BaseDirectory;
        yield return Path.Combine(baseDir, DllName);
        yield return Path.Combine(baseDir, "Native", DllName);
        var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        yield return Path.Combine(pf, "P15 CONTROL", DllName);
        var pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        yield return Path.Combine(pf86, @"ControlCenter\DCHU", DllName);
        yield return Path.Combine(pf86, @"ControlCenter\AppInstall", DllName);
        yield return Path.Combine(pf86, @"ControlCenter", DllName);

        var apps = Path.Combine(pf, "WindowsApps");
        if (Directory.Exists(apps))
        {
            var found = new List<string>();
            try
            {
                foreach (var pat in new[] { "CLEVOCO.*_x64_*", "Colorful.*_x64_*" })
                    foreach (var dir in Directory.GetDirectories(apps, pat))
                    {
                        found.Add(Path.Combine(dir, @"FnKey", DllName));
                        found.Add(Path.Combine(dir, @"FnKey\DCHU", DllName));
                        found.Add(Path.Combine(dir, DllName));
                    }
            }
            catch { }
            foreach (var p in found) yield return p;
        }
    }

    private static T Guard<T>(Func<T> action, T fallback)
    {
        try
        {
            lock (Gate) return action();
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return fallback;
        }
    }

    public static bool Available => Guard(() =>
    {
        if (LoadedFrom == null) EnsureLoaded();
        if (LoadedFrom == null) return false;
        int v = 0;
        GetDCHU_Data_Integer(70, ref v);
        return true;
    }, false);

    public static int GetInt(int cmd) => Guard(() =>
    {
        int v = 0;
        GetDCHU_Data_Integer(cmd, ref v);
        return v;
    }, 0);

    public static byte[]? GetBuffer(int cmd) => Guard<byte[]?>(() =>
    {
        var b = new byte[256];
        GetDCHU_Data_Buffer(cmd, b);
        return b;
    }, null);

    public static byte[]? Package(params byte[] data) => Guard<byte[]?>(() =>
    {
        var inb = new byte[256];
        Array.Copy(data, inb, Math.Min(data.Length, 256));
        var outb = new byte[256];
        SetDCHU_DataEx(4, inb, 256, outb);
        return outb;
    }, null);

    public static bool SetWmi(int cmd, int sub, uint data) => Guard(() =>
    {
        var b = BitConverter.GetBytes(data);
        b[3] = (byte)sub;
        SetDCHU_Data(cmd, b, 4);
        return true;
    }, false);

    public static bool SetWmiRaw(int cmd, uint data) => Guard(() =>
    {
        SetDCHU_Data(cmd, BitConverter.GetBytes(data), 4);
        return true;
    }, false);

    public static byte[]? ReadApp(int page, int offset, int len) => Guard<byte[]?>(() =>
    {
        var b = new byte[Math.Max(len, 4)];
        ReadAppSettings(page, offset, len, b);
        return b;
    }, null);

    public static bool WriteApp(int page, int offset, params byte[] data) => Guard(() =>
    {
        WriteAppSettings(page, offset, data.Length, data);
        return true;
    }, false);

    public static bool FnKeyRunning
    {
        get
        {
            try { return Process.GetProcessesByName("FnKey").Length > 0; }
            catch { return false; }
        }
    }

    public static bool OutLog(string msg)
    {
        try
        {
            if (!EventLog.SourceExists("PowerBIOSServer_Out")) return false;
            using var log = new EventLog("OutLog") { Source = "PowerBIOSServer_Out" };
            log.WriteEntry(msg);
            return true;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return false;
        }
    }

    public static PowerMode GetPowerMode() => Guard(() =>
    {
        var b = new byte[4];
        ReadAppSettings(1, 1, 1, b);
        return b[0] <= 3 ? (PowerMode)b[0] : PowerMode.Unknown;
    }, PowerMode.Unknown);

    public static bool CpuBoostSupported => ((GetInt(16) >> 12) & 1) == 1;
    public static bool GetCpuBoost()
    {
        var b = ReadApp(1, 32, 1);
        return b != null && b[0] == 1;
    }

    public static bool SetPowerMode(PowerMode mode, int timeoutMs = 2000)
    {
        if (mode == PowerMode.Unknown) return false;
        lock (ModeGate)
        {
            if (FnKeyRunning && OutLog("clevocc30^101^" + (int)mode))
            {
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < timeoutMs)
                {
                    Thread.Sleep(150);
                    if (GetPowerMode() == mode) return true;
                }
            }
            return SetPowerModeDirect(mode);
        }
    }

    private static bool SetPowerModeDirect(PowerMode mode)
    {
        uint data = (uint)mode;
        if (mode == PowerMode.Performance && CpuBoostSupported && GetCpuBoost()) data |= 0x80;
        if (!SetWmi(121, 25, data))
        {
            if (string.IsNullOrEmpty(LastError)) LastError = L.T("Insyde_NoDchu");
            return false;
        }
        WriteApp(1, 1, (byte)mode);
        Thread.Sleep(100);
        if (GetPowerMode() == mode) return true;
        LastError = L.T("Insyde_NoConfirm");
        return false;
    }

    public static string PowerModeName(PowerMode m) => m switch
    {
        PowerMode.Quiet => L.T("Mode_Quiet"),
        PowerMode.PowerSaving => L.T("Mode_PowerSaving"),
        PowerMode.Performance => L.T("Mode_Performance"),
        PowerMode.Entertainment => L.T("Mode_Entertainment"),
        _ => L.T("Dev_Unrecognized")
    };

    public static SensorInfo GetSensors()
    {
        var o = GetBuffer(12);
        if (o == null) return new SensorInfo();
        int r1 = (o[2] << 8) | o[3];
        int r2 = (o[4] << 8) | o[5];
        return new SensorInfo
        {
            Fan1Rpm = r1 > 0 ? (int)Math.Round(2156250.0 / r1) : 0,
            Fan2Rpm = r2 > 0 ? (int)Math.Round(2156250.0 / r2) : 0,
            Fan1Pct = o[16] * 100 / 255,
            Fan2Pct = o[19] * 100 / 255,
            CpuTemp = o[18],
            GpuTemp = o[21],
            Valid = o[18] > 0 && o[18] < 120
        };
    }

    public static int GetFanMode()
    {
        var b = ReadApp(4, 5, 1);
        return b == null ? -1 : b[0];
    }

    public static bool SetFanMode(int mode)
    {
        bool ok = SetWmi(121, 1, (uint)mode);
        WriteApp(4, 5, (byte)mode);
        OutLog("113^" + mode);
        return ok;
    }

    public static FanCurve[]? GetFanCurves()
    {
        var p = ReadApp(4, 0, 256);
        if (p == null) return null;
        var r = new FanCurve[2];
        for (int f = 0; f < 2; f++)
        {
            int o = 16 + f * 18;
            r[f] = new FanCurve
            {
                D1 = p[o],
                D2 = p[o + 1],
                D3 = p[o + 2],
                D2Def = p[o + 4],
                D3Def = p[o + 5],
                T1 = p[o + 6],
                T2 = p[o + 7],
                T3 = p[o + 8],
                T2Def = p[o + 10],
                T3Def = p[o + 11]
            };
            if (r[f].T3 == 0) return null;
        }
        return r;
    }

    private static int Slope(int d1, int d2, int t1, int t2)
        => t2 == t1 ? 0 : (int)Math.Round((double)(d2 - d1) / (t2 - t1) * 2.55 * 16.0);

    public static bool SetFanCurves(FanCurve cpu, FanCurve gpu)
    {
        byte Raw(int d) => (byte)Math.Round(d / 100.0 * 255.0);
        var fans = new[] { cpu, gpu };
        var t = new byte[256];
        for (int f = 0; f < 2; f++)
        {
            var c = fans[f];
            t[2 + f * 4] = (byte)c.T2;
            t[3 + f * 4] = Raw(c.D2);
            t[4 + f * 4] = (byte)c.T3;
            t[5 + f * 4] = Raw(c.D3);
            int[] rs = { Slope(c.D1, c.D2, c.T1, c.T2), Slope(c.D2, c.D3, c.T2, c.T3), Slope(c.D3, 100, c.T3, 100) };
            for (int k = 0; k < 3; k++)
            {
                t[14 + f * 6 + k * 2] = (byte)(rs[k] >> 8);
                t[15 + f * 6 + k * 2] = (byte)(rs[k] & 0xFF);
            }
        }
        if (!Guard(() => { SetDCHU_Data(14, t, 256); return true; }, false)) return false;

        var p = ReadApp(4, 0, 256) ?? new byte[256];
        var page = new byte[256];
        Array.Copy(p, page, 8);
        page[5] = FanCustom;
        for (int f = 0; f < 2; f++)
        {
            var c = fans[f];
            int o = 16 + f * 18;
            page[o] = (byte)c.D1; page[o + 1] = (byte)c.D2; page[o + 2] = (byte)c.D3; page[o + 3] = 100;
            page[o + 4] = (byte)c.D2Def; page[o + 5] = (byte)c.D3Def;
            page[o + 6] = (byte)c.T1; page[o + 7] = (byte)c.T2; page[o + 8] = (byte)c.T3; page[o + 9] = 100;
            page[o + 10] = (byte)c.T2Def; page[o + 11] = (byte)c.T3Def;
            int[] rs = { Slope(c.D1, c.D2, c.T1, c.T2), Slope(c.D2, c.D3, c.T2, c.T3), Slope(c.D3, 100, c.T3, 100) };
            for (int k = 0; k < 3; k++)
            {
                page[o + 12 + k * 2] = (byte)(rs[k] & 0xFF);
                page[o + 13 + k * 2] = (byte)(rs[k] >> 8);
            }
        }
        WriteApp(4, 0, page);
        return SetFanMode(FanCustom);
    }

    public static GpuInfo? GetGpu()
    {
        var o = Package(21);
        return o == null ? null : new GpuInfo { Current = (GpuMode)o[0], SupportMask = o[1] };
    }

    public static bool SetGpu(GpuMode mode)
    {
        var g = GetGpu();
        if (g == null || !g.Supports(mode)) return false;
        return Package(22, (byte)mode) != null;
    }

    public static KbLight? GetKbLight()
    {
        var p = ReadApp(2, 0, 100);
        if (p == null) return null;
        return new KbLight
        {
            Mode = p[32],
            Level = p[35],
            SleepOn = p[36] == 1,
            SleepSeconds = p[37] * 3600 + p[38] * 60 + p[39],
            On = p[80] == 1,
            R = p[81],
            G = p[82],
            B = p[83]
        };
    }

    private static uint KbColor(int r, int g, int b)
    {
        if (r == 0 && g == 255 && b == 127) return (uint)(0x460000 | (r << 8) | g);
        return (uint)(((int)Math.Round(0.784313725490196 * b) << 16) | (r << 8) | g);
    }

    public static bool SetKbLight(KbLight k)
    {
        k.Level = Math.Clamp(k.Level, 1, 4);
        SetWmiRaw(103, 0xF4000000);
        SetWmiRaw(103, k.On ? 0xE007B001u : 0xE0000007u);
        if (k.On)
        {
            SetWmiRaw(103, 0xF4000000u + (uint)KbLevels[k.Level]);
            uint col = KbColor(k.R, k.G, k.B);
            switch (k.Mode)
            {
                case 2:
                    for (uint z = 0xF0; z <= 0xF2; z++) SetWmiRaw(103, (z << 24) | col);
                    SetWmiRaw(103, 0x1002A000);
                    break;
                case 3: SetWmiRaw(103, 0x33010000); break;
                case 4: SetWmiRaw(103, 0xB0000000); break;
                default:
                    k.Mode = 8;
                    for (uint z = 0xF0; z <= 0xF2; z++) SetWmiRaw(103, (z << 24) | col);
                    break;
            }
        }
        SetWmiRaw(121, k.SleepOn ? (0x18000000u + ((uint)k.SleepSeconds << 8)) | 0xFF : 0x18000000u);

        byte rr = (byte)k.R, gg = (byte)k.G, bb = (byte)k.B;
        WriteApp(2, 80, (byte)(k.On ? 1 : 0));
        WriteApp(2, 35, (byte)k.Level);
        WriteApp(2, 32, (byte)k.Mode);
        WriteApp(2, 81, rr, gg, bb);
        WriteApp(2, 85, rr, gg, bb);
        WriteApp(2, 89, rr, gg, bb);
        WriteApp(2, 93, rr, gg, bb);
        WriteApp(2, 36, (byte)(k.SleepOn ? 1 : 0));
        WriteApp(2, 37, (byte)(k.SleepSeconds / 3600), (byte)(k.SleepSeconds / 60 % 60), (byte)(k.SleepSeconds % 60));
        return true;
    }

    public static int GetBlueLight()
    {
        var b = ReadApp(1, 34, 1);
        return b == null ? 0 : Math.Min(10, (int)b[0]);
    }

    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] private static extern bool SetDeviceGammaRamp(IntPtr dc, ushort[] ramp);

    public static bool ApplyBlueLight(int level)
    {
        double range = 1.0 + 0.1 * Math.Clamp(level, 0, 10);
        var ramp = new ushort[768];
        for (int i = 0; i < 256; i++)
        {
            ramp[i] = ramp[256 + i] = (ushort)(256 * i);
            ramp[512 + i] = (ushort)(256.0 / range * i);
        }
        var dc = GetDC(IntPtr.Zero);
        try { return SetDeviceGammaRamp(dc, ramp); }
        finally { ReleaseDC(IntPtr.Zero, dc); }
    }

    public static bool SetBlueLight(int level)
    {
        WriteApp(1, 34, (byte)level);
        return ApplyBlueLight(level);
    }

    public static bool GetCamera() => (GetInt(0x06) & 1) == 1;
    public static bool SetCamera(bool on) => SetWmiRaw(0x22, on ? 1u : 0u);

    /// <summary>Reads Clevo EC touchpad state (CMD 9); returns null when unsupported.</summary>
    public static bool? GetTouchPadState()
    {
        return Guard<bool?>(() =>
        {
            int v = -1;
            int rc = GetDCHU_Data_Integer(0x09, ref v);
            if (v is 0 or 1 && rc is 0 or 1) return v == 1;
            return null;
        }, null);
    }

    public static bool SetTouchPadState(bool on) => SetWmiRaw(0x2A, on ? 1u : 0u);

    public static ChargerInfo GetCharger()
    {
        var o = Package(30);
        var c = new ChargerInfo();
        if (o == null) return c;
        c.Enabled = o[0] != 0;
        c.Start = o[1];
        c.Stop = o[2];
        var s = new List<int>();
        for (int i = 16; i < 32; i++) if (o[i] > 0) s.Add(o[i]);
        var t = new List<int>();
        for (int i = 32; i < 48; i++) if (o[i] > 0) t.Add(o[i]);
        c.StartOptions = s.ToArray();
        c.StopOptions = t.ToArray();
        c.Supported = s.Count > 0 && t.Count > 0;
        return c;
    }

    public static bool SetCharger(bool enabled, int start, int stop)
        => Package(31, (byte)(enabled ? 1 : 0), (byte)start, (byte)stop) != null;

    public static KeyboardInfo GetKeyboard()
    {
        var o = Package(24);
        if (o == null) return new KeyboardInfo();
        return new KeyboardInfo { FnLock = o[0], WinKeyEnabled = o[1], WinFnSwap = o[2] };
    }

    public static bool SetKeyboard(KeyboardInfo k)
    {
        byte a = (byte)(k.FnLock == 1 ? 1 : 2);
        byte b = (byte)(k.WinKeyEnabled == 2 ? 2 : 1);
        byte c = (byte)(k.WinFnSwap == 1 ? 1 : 2);
        return Package(25, a, b, c) != null;
    }
}
