using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace P16Toolkit.Hardware;

public sealed class PowerPlanItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public override string ToString() => Name;
}

public static class WindowsPowerBridge
{
    [DllImport("powrprof.dll")] private static extern uint PowerEnumerate(IntPtr root, IntPtr scheme, IntPtr sub, uint access, uint index, byte[] buf, ref uint size);
    [DllImport("powrprof.dll")] private static extern uint PowerReadFriendlyName(IntPtr root, ref Guid scheme, IntPtr sub, IntPtr setting, byte[]? buf, ref uint size);
    [DllImport("powrprof.dll")] private static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);
    [DllImport("powrprof.dll")] private static extern uint PowerSetActiveScheme(IntPtr root, ref Guid scheme);
    [DllImport("powrprof.dll")] private static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint value);
    [DllImport("powrprof.dll")] private static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, out uint value);
    [DllImport("powrprof.dll")] private static extern uint PowerWriteACValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);
    [DllImport("powrprof.dll")] private static extern uint PowerWriteDCValueIndex(IntPtr root, ref Guid scheme, ref Guid sub, ref Guid setting, uint value);
    [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr p);

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }

    [DllImport("kernel32.dll")] private static extern bool GetSystemPowerStatus(out SystemPowerStatus status);

    private static readonly Guid SubProc = new("54533251-82be-4824-96c1-47b60b740d00");
    private static readonly Guid CpMinCores = new("0cc5b647-c1df-4637-891a-dec35c318583");
    private static readonly Guid ProcMaxPct = new("bc5038f7-23e0-4960-96da-33abaf5935ec");
    private static readonly Guid ProcBoostMode = new("be337238-0d82-4146-a960-4f3749d470c7");
    private static readonly Guid ProcEpp = new("36687f9e-e3a5-4dbf-b1dc-15eb381c6863");
    private static readonly Guid ProcMaxFreq = new("75b0ae3f-bce0-45a7-8c89-c9611c25e100");
    private static readonly Guid ProcMaxFreq1 = new("75b0ae3f-bce0-45a7-8c89-c9611c25e101");
    private static readonly Guid ProcMaxFreq2 = new("75b0ae3f-bce0-45a7-8c89-c9611c25e102");

    private static readonly Guid SubButtons = new("4f971e89-eebd-4455-a8de-9e59040e7347");
    private static readonly Guid LidAction = new("5ca83367-6e45-459f-a27b-476b1d01c936");
    private static readonly Guid SubVideo = new("7516b95f-f776-4464-8c53-06167f40cc99");
    private static readonly Guid VideoIdle = new("3c0bc021-c8a8-4e07-a973-6b14cbcb2b7e");
    private static readonly Guid SubSleep = new("238c9fa8-0aad-41ed-83f4-97be242c8f20");
    private static readonly Guid StandbyIdle = new("29f6c1db-86da-48c5-9fdb-f2b67b1f44da");

    private const string GfxKey = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers";

    public static bool IsAcOnline()
        => GetSystemPowerStatus(out var st) && st.ACLineStatus == 1;

    public static (bool Present, bool AcOnline, int ChargePercent, bool IsCharging) GetQuickBatteryStatus()
    {
        if (!GetSystemPowerStatus(out var st)) return (false, false, 0, false);
        bool noBattery = (st.BatteryFlag & 128) != 0 || st.BatteryFlag == 255;
        bool acOnline = st.ACLineStatus == 1;
        bool charging = (st.BatteryFlag & 8) != 0;
        int pct = st.BatteryLifePercent <= 100 ? st.BatteryLifePercent : 0;
        return (!noBattery, acOnline, pct, charging);
    }

    public static List<PowerPlanItem> GetPowerPlans()
    {
        var list = new List<PowerPlanItem>();
        for (uint i = 0; ; i++)
        {
            var buf = new byte[16];
            uint size = 16;
            if (PowerEnumerate(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 16, i, buf, ref size) != 0) break;
            var g = new Guid(buf);
            uint n = 0;
            PowerReadFriendlyName(IntPtr.Zero, ref g, IntPtr.Zero, IntPtr.Zero, null, ref n);
            var nb = new byte[Math.Max(n, 2)];
            PowerReadFriendlyName(IntPtr.Zero, ref g, IntPtr.Zero, IntPtr.Zero, nb, ref n);
            var name = Encoding.Unicode.GetString(nb).TrimEnd('\0');
            if (name == "Ultimate Performance") name = L.T("Win_UltimatePlan");
            list.Add(new PowerPlanItem { Id = g, Name = name });
        }
        return list;
    }

    public static Guid GetActivePlan()
    {
        if (PowerGetActiveScheme(IntPtr.Zero, out var p) != 0 || p == IntPtr.Zero) return Guid.Empty;
        var g = Marshal.PtrToStructure<Guid>(p);
        LocalFree(p);
        return g;
    }

    public static bool SetActivePlan(Guid g) => PowerSetActiveScheme(IntPtr.Zero, ref g) == 0;

    private static uint ReadIndex(Guid sub, Guid setting, bool ac)
    {
        var s = GetActivePlan();
        uint r = ac
            ? PowerReadACValueIndex(IntPtr.Zero, ref s, ref sub, ref setting, out uint v)
            : PowerReadDCValueIndex(IntPtr.Zero, ref s, ref sub, ref setting, out v);
        return r == 0 ? v : uint.MaxValue;
    }

    private static bool WriteAllPlansIndex(Guid sub, Guid setting, uint value, bool bothAcDc = true, bool reactivate = true)
    {
        var active = GetActivePlan();
        bool anyOk = false;
        bool activeOk = false;
        var plans = GetPowerPlans();
        if (plans.Count == 0 && active != Guid.Empty)
            plans.Add(new PowerPlanItem { Id = active });

        foreach (var p in plans)
        {
            var id = p.Id;
            bool acOk = PowerWriteACValueIndex(IntPtr.Zero, ref id, ref sub, ref setting, value) == 0;
            bool dcOk = !bothAcDc || PowerWriteDCValueIndex(IntPtr.Zero, ref id, ref sub, ref setting, value) == 0;
            if (acOk && dcOk)
            {
                anyOk = true;
                if (id == active) activeOk = true;
            }
        }
        if (reactivate && active != Guid.Empty) PowerSetActiveScheme(IntPtr.Zero, ref active);
        return active != Guid.Empty ? activeOk : anyOk;
    }

    private static bool TryWriteAllPlansIfSupported(Guid sub, Guid setting, uint value, bool bothAcDc = true)
    {
        var active = GetActivePlan();
        if (active == Guid.Empty) return false;
        if (PowerReadACValueIndex(IntPtr.Zero, ref active, ref sub, ref setting, out _) != 0
            && PowerReadDCValueIndex(IntPtr.Zero, ref active, ref sub, ref setting, out _) != 0)
        {
            return false;
        }
        return WriteAllPlansIndex(sub, setting, value, bothAcDc, reactivate: false);
    }

    public static int GetBoostMode()
    {
        uint v = ReadIndex(SubProc, ProcBoostMode, IsAcOnline());
        return v == uint.MaxValue ? 2 : (int)v;
    }

    public static bool SetBoostMode(int mode) => WriteAllPlansIndex(SubProc, ProcBoostMode, (uint)Math.Clamp(mode, 0, 6));

    public static int GetMaxCpuStatePct()
    {
        uint v = ReadIndex(SubProc, ProcMaxPct, IsAcOnline());
        return v == uint.MaxValue ? 100 : (int)v;
    }

    public static bool SetMaxCpuStatePct(int pct) => WriteAllPlansIndex(SubProc, ProcMaxPct, (uint)Math.Clamp(pct, 5, 100));

    public static int GetMaxCpuFreqMhz()
    {
        uint v = ReadIndex(SubProc, ProcMaxFreq, IsAcOnline());
        return v == uint.MaxValue || v > 10000 ? 0 : (int)v;
    }

    public static string FormatFreqGhz(int mhz) => mhz <= 0
        ? "0 GHz"
        : (mhz % 100 == 0
            ? (mhz / 1000.0).ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " GHz"
            : (mhz / 1000.0).ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + " GHz");

    public static bool SetMaxCpuFreqMhz(int mhz)
    {
        uint v = mhz <= 0 ? 0u : (uint)Math.Clamp(mhz, 800, 6500);
        bool okPrimary = WriteAllPlansIndex(SubProc, ProcMaxFreq, v, bothAcDc: true, reactivate: false);
        TryWriteAllPlansIfSupported(SubProc, ProcMaxFreq1, v);
        TryWriteAllPlansIfSupported(SubProc, ProcMaxFreq2, v);
        var active = GetActivePlan();
        if (active != Guid.Empty) PowerSetActiveScheme(IntPtr.Zero, ref active);
        return okPrimary;
    }

    public static int GetEpp()
    {
        uint v = ReadIndex(SubProc, ProcEpp, IsAcOnline());
        return v == uint.MaxValue ? 50 : (int)v;
    }

    public static bool SetEpp(int epp) => WriteAllPlansIndex(SubProc, ProcEpp, (uint)Math.Clamp(epp, 0, 100));

    public static int GetCoreParkingMinPct()
    {
        uint v = ReadIndex(SubProc, CpMinCores, true);
        return v == uint.MaxValue ? -1 : (int)v;
    }

    public static bool SetAllCoresAwake(bool on)
    {
        bool ok = true;
        foreach (var p in GetPowerPlans())
        {
            var id = p.Id;
            var sub = SubProc;
            var set = CpMinCores;
            if (PowerWriteACValueIndex(IntPtr.Zero, ref id, ref sub, ref set, on ? 100u : 4u) != 0) ok = false;
        }
        var active = GetActivePlan();
        PowerSetActiveScheme(IntPtr.Zero, ref active);
        return ok;
    }

    public static int GetTimeoutItem(int item, bool ac)
    {
        var (sub, set) = item switch
        {
            0 => (SubButtons, LidAction),
            1 => (SubVideo, VideoIdle),
            _ => (SubSleep, StandbyIdle)
        };
        uint v = ReadIndex(sub, set, ac);
        return v == uint.MaxValue ? -1 : (int)v;
    }

    public static bool SetTimeoutItem(int item, bool ac, uint value)
    {
        var (sub, set) = item switch
        {
            0 => (SubButtons, LidAction),
            1 => (SubVideo, VideoIdle),
            _ => (SubSleep, StandbyIdle)
        };
        var s = GetActivePlan();
        uint r = ac
            ? PowerWriteACValueIndex(IntPtr.Zero, ref s, ref sub, ref set, value)
            : PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref sub, ref set, value);
        return r == 0 && PowerSetActiveScheme(IntPtr.Zero, ref s) == 0;
    }

    public static bool? GetHagsConfigured()
    {
        using var k = Registry.LocalMachine.OpenSubKey(GfxKey);
        var v = k?.GetValue("HwSchMode");
        return v == null ? null : Convert.ToInt32(v) == 2;
    }

    public static void SetHags(bool on)
    {
        using var k = Registry.LocalMachine.CreateSubKey(GfxKey);
        k.SetValue("HwSchMode", on ? 2 : 1, RegistryValueKind.DWord);
    }

    public static bool IsHypervisorPresent()
    {
        try
        {
            using var s = new ManagementObjectSearcher("SELECT HypervisorPresent FROM Win32_ComputerSystem");
            foreach (ManagementObject o in s.Get()) return (bool)o["HypervisorPresent"];
        }
        catch { }
        return false;
    }

    public static bool IsHypervisorConfigured()
    {
        try
        {
            var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "bcdedit.exe"), "/enum {current}")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };
            using var p = Process.Start(psi)!;
            var outStr = p.StandardOutput.ReadToEnd();
            p.WaitForExit(8000);
            var m = Regex.Match(outStr, @"hypervisorlaunchtype\s+(\w+)", RegexOptions.IgnoreCase);
            return !m.Success || !m.Groups[1].Value.Equals("Off", StringComparison.OrdinalIgnoreCase);
        }
        catch { return true; }
    }

    public static bool SetHypervisor(bool on)
    {
        try
        {
            var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "bcdedit.exe"), "/set {current} hypervisorlaunchtype " + (on ? "auto" : "off"))
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi)!;
            p.WaitForExit(8000);
            return IsHypervisorConfigured() == on;
        }
        catch { return false; }
    }
}
