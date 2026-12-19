using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace P16Toolkit.Hardware;

public sealed class CpuMsrPowerInfo
{
    public bool Available { get; set; }
    public bool CanWrite { get; set; }
    public bool IsLocked { get; set; }
    public double Pl1Watts { get; set; }
    public double Pl2Watts { get; set; }
    public bool Pl1Enabled { get; set; }
    public bool Pl1Clamp { get; set; }
    public bool Pl2Enabled { get; set; }
    public double Tau1Seconds { get; set; }
    public double PackageTempC { get; set; }
    public int TjMaxC { get; set; } = 100;
    public double PackagePowerWatts { get; set; }
    public double CoreVoltageV { get; set; }
    public int PowerLimit1MsrMaxRatio { get; set; }
    public string StatusText { get; set; } = "";
    public ulong RawMsr610 { get; set; }
}

/// <summary>
/// PawnIO + signed IntelMSR.bin hardware bridge (read/write MSR 0x610 PL1/PL2 + live CPU Package power & temp).
/// Works under Windows 11 HVCI / Memory Integrity.
/// </summary>
public sealed class PawnIoMsrBridge : IDisposable
{
    private const uint MsrRaplPowerUnit = 0x606;
    private const uint MsrPkgPowerLimit = 0x610;
    private const uint MsrPkgEnergyStatus = 0x611;
    private const uint MsrIa32ThermStatus = 0x19C;
    private const uint MsrIa32TempTarget = 0x1A2;
    private const uint MsrIa32PerfStatus = 0x198;
    private const uint MsrPackageThermStatus = 0x1B1;

    private const string LibName = "PawnIOLib.dll";

    [DllImport(LibName, CallingConvention = CallingConvention.StdCall)]
    private static extern int pawnio_version(out uint version);

    [DllImport(LibName, CallingConvention = CallingConvention.StdCall)]
    private static extern int pawnio_open(out IntPtr handle);

    [DllImport(LibName, CallingConvention = CallingConvention.StdCall)]
    private static extern int pawnio_load(IntPtr handle, byte[] blob, nuint size);

    [DllImport(LibName, CallingConvention = CallingConvention.StdCall)]
    private static extern int pawnio_execute(
        IntPtr handle,
        [MarshalAs(UnmanagedType.LPStr)] string name,
        ulong[] input,
        nuint inSize,
        ulong[]? output,
        nuint outSize,
        out nuint returnSize);

    [DllImport(LibName, CallingConvention = CallingConvention.StdCall)]
    private static extern int pawnio_close(IntPtr handle);

    private readonly object _gate = new();
    private IntPtr _handle = IntPtr.Zero;
    private bool _loaded;
    private double _powerUnit = 0.125;
    private double _energyUnit = 0.00006103515625;
    private double _timeUnit = 1.0 / 1024.0;
    private int _tjMax = 100;

    private ulong _lastEnergy;
    private long _lastEnergyTicks;
    private double _lastPkgWatts;

    public string LastError { get; private set; } = "";
    public string DriverVersionText { get; private set; } = L.T("Pawn_UnknownVer");
    public bool IsReady { get; private set; }

    public PawnIoMsrBridge() => Initialize();

    public bool Initialize()
    {
        lock (_gate)
        {
            if (IsReady) return true;
            try
            {
                if (!LoadNativeLibrary())
                {
                    LastError = L.T("Pawn_NoDll");
                    return false;
                }

                int hr = pawnio_version(out uint ver);
                if (hr >= 0)
                {
                    DriverVersionText = $"{(ver >> 16) & 0xFF}.{(ver >> 8) & 0xFF}.{ver & 0xFF}";
                }

                hr = pawnio_open(out _handle);
                if (hr < 0 || _handle == IntPtr.Zero)
                {
                    LastError = L.F("Pawn_OpenFail", hr);
                    return false;
                }

                var blob = LoadEmbeddedIntelMsr();
                if (blob == null || blob.Length == 0)
                {
                    LastError = L.T("Pawn_NoBin");
                    CleanupHandle();
                    return false;
                }

                hr = pawnio_load(_handle, blob, (nuint)blob.Length);
                if (hr < 0)
                {
                    LastError = L.F("Pawn_LoadFail", hr);
                    CleanupHandle();
                    return false;
                }

                _loaded = true;
                ReadUnitsAndTjMax();
                IsReady = true;
                LastError = "";
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                CleanupHandle();
                return false;
            }
        }
    }

    private static bool LoadNativeLibrary()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, LibName),
            Path.Combine(AppContext.BaseDirectory, "Native", LibName),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PawnIO", LibName)
        };
        foreach (var path in candidates)
        {
            if (File.Exists(path) && NativeLibrary.TryLoad(path, out _)) return true;
        }
        return NativeLibrary.TryLoad(LibName, out _);
    }

    private static byte[]? LoadEmbeddedIntelMsr()
    {
        var asm = Assembly.GetExecutingAssembly();
        foreach (var name in asm.GetManifestResourceNames())
        {
            if (!name.EndsWith("IntelMSR.bin", StringComparison.OrdinalIgnoreCase)) continue;
            using var s = asm.GetManifestResourceStream(name);
            if (s == null) continue;
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            return ms.ToArray();
        }
        var diskPath = Path.Combine(AppContext.BaseDirectory, "Native", "IntelMSR.bin");
        return File.Exists(diskPath) ? File.ReadAllBytes(diskPath) : null;
    }

    private void ReadUnitsAndTjMax()
    {
        if (ReadMsr(MsrRaplPowerUnit, out ulong unit))
        {
            uint pu = (uint)(unit & 0xF);
            uint eu = (uint)((unit >> 8) & 0x1F);
            uint tu = (uint)((unit >> 16) & 0xF);
            _powerUnit = 1.0 / (1 << (int)pu);
            _energyUnit = 1.0 / (1UL << (int)eu);
            _timeUnit = 1.0 / (1 << (int)tu);
        }

        if (ReadMsr(MsrIa32TempTarget, out ulong tt))
        {
            int tj = (int)((tt >> 16) & 0xFF);
            if (tj is >= 70 and <= 125) _tjMax = tj;
        }
    }

    public bool ReadMsr(uint msr, out ulong value)
    {
        value = 0;
        lock (_gate)
        {
            if (!_loaded || _handle == IntPtr.Zero) return false;
            var input = new ulong[] { msr };
            var output = new ulong[1];
            int hr = pawnio_execute(_handle, "ioctl_read_msr", input, 1, output, 1, out nuint ret);
            if (hr < 0 || ret == 0)
            {
                LastError = L.F("Pawn_ReadFail", msr, hr);
                return false;
            }
            value = output[0];
            return true;
        }
    }

    public bool WriteMsr(uint msr, ulong value, out string error)
    {
        error = "";
        lock (_gate)
        {
            if (!_loaded || _handle == IntPtr.Zero)
            {
                error = L.T("Pawn_NotInit");
                return false;
            }
            var input = new[] { (ulong)msr, value };
            int hr = pawnio_execute(_handle, "ioctl_write_msr", input, 2, null, 0, out _);
            if (hr < 0)
            {
                error = L.F("Pawn_WriteFail", msr, hr);
                LastError = error;
                return false;
            }
            return true;
        }
    }

    public CpuMsrPowerInfo ReadPowerInfo()
    {
        var info = new CpuMsrPowerInfo { TjMaxC = _tjMax };
        if (!IsReady && !Initialize())
        {
            info.StatusText = LastError;
            return info;
        }

        if (!ReadMsr(MsrPkgPowerLimit, out ulong raw))
        {
            info.StatusText = LastError;
            return info;
        }

        info.Available = true;
        info.RawMsr610 = raw;
        info.IsLocked = ((raw >> 63) & 1UL) != 0;
        info.CanWrite = !info.IsLocked;

        ulong pl1Raw = raw & 0x7FFFUL;
        ulong pl2Raw = (raw >> 32) & 0x7FFFUL;
        info.Pl1Watts = Math.Round(pl1Raw * _powerUnit, 1);
        info.Pl2Watts = Math.Round(pl2Raw * _powerUnit, 1);
        info.Pl1Enabled = ((raw >> 15) & 1UL) != 0;
        info.Pl1Clamp = ((raw >> 16) & 1UL) != 0;
        info.Pl2Enabled = ((raw >> 47) & 1UL) != 0;

        uint y = (uint)((raw >> 17) & 0x1F);
        uint z = (uint)((raw >> 22) & 0x3);
        info.Tau1Seconds = Math.Round(Math.Pow(2.0, y) * (1.0 + z / 4.0) * _timeUnit, 2);

        if (ReadMsr(MsrPackageThermStatus, out ulong pkgTherm) || ReadMsr(MsrIa32ThermStatus, out pkgTherm))
        {
            int delta = (int)((pkgTherm >> 16) & 0x7F);
            info.PackageTempC = Math.Max(0, _tjMax - delta);
        }

        if (ReadMsr(MsrPkgEnergyStatus, out ulong eRaw))
        {
            uint eNow = (uint)(eRaw & 0xFFFFFFFFUL);
            long nowTicks = System.Diagnostics.Stopwatch.GetTimestamp();
            if (_lastEnergyTicks > 0)
            {
                double dt = (double)(nowTicks - _lastEnergyTicks) / System.Diagnostics.Stopwatch.Frequency;
                if (dt > 0.08)
                {
                    uint deltaE = eNow >= (uint)_lastEnergy ? eNow - (uint)_lastEnergy : (uint.MaxValue - (uint)_lastEnergy) + eNow + 1;
                    double watts = (deltaE * _energyUnit) / dt;
                    if (watts >= 0 && watts < 300) _lastPkgWatts = watts;
                    _lastEnergy = eNow;
                    _lastEnergyTicks = nowTicks;
                }
            }
            else
            {
                _lastEnergy = eNow;
                _lastEnergyTicks = nowTicks;
            }
            info.PackagePowerWatts = Math.Round(_lastPkgWatts, 1);
        }

        if (ReadMsr(MsrIa32PerfStatus, out ulong perfStatus))
        {
            uint vidRaw = (uint)((perfStatus >> 32) & 0xFFFFUL);
            if (vidRaw > 0)
            {
                double volts = vidRaw / 8192.0;
                if (volts > 0.2 && volts < 2.5)
                    info.CoreVoltageV = Math.Round(volts, 3);
            }
        }

        info.StatusText = info.IsLocked
            ? L.T("Pawn_StatusLocked")
            : L.F("Pawn_StatusReady", DriverVersionText);
        return info;
    }

    public bool SetPackagePowerLimits(double pl1Watts, double pl2Watts, double? tauSeconds, bool clamp, out string message)
    {
        message = "";
        if (!IsReady && !Initialize())
        {
            message = LastError;
            return false;
        }

        if (!ReadMsr(MsrPkgPowerLimit, out ulong raw))
        {
            message = LastError;
            return false;
        }

        if (((raw >> 63) & 1UL) != 0)
        {
            message = L.T("Pawn_BiosLockedMsg");
            return false;
        }

        pl1Watts = Math.Clamp(pl1Watts, 5, 135);
        pl2Watts = Math.Clamp(pl2Watts, pl1Watts, 175);

        ulong pl1Raw = (ulong)Math.Clamp(Math.Round(pl1Watts / _powerUnit), 1, 0x7FFF);
        ulong pl2Raw = (ulong)Math.Clamp(Math.Round(pl2Watts / _powerUnit), 1, 0x7FFF);

        // Preserve reserved / existing bits, then update PL1 + PL2 + Enable + Clamp
        ulong updated = raw;
        updated &= ~0x0001FFFFUL;          // clear bits [16:0]
        updated |= pl1Raw;
        updated |= 1UL << 15;              // PL1 Enable
        if (clamp) updated |= 1UL << 16;   // PL1 Clamp

        if (tauSeconds.HasValue && tauSeconds.Value > 0)
        {
            EncodeTimeWindow(tauSeconds.Value, out uint y, out uint z);
            updated &= ~(0x7FUL << 17);
            updated |= ((ulong)y & 0x1F) << 17;
            updated |= ((ulong)z & 0x3) << 22;
        }

        updated &= ~(0x0001FFFFUL << 32);  // clear bits [48:32]
        updated |= pl2Raw << 32;
        updated |= 1UL << 47;              // PL2 Enable
        if (clamp) updated |= 1UL << 48;   // PL2 Clamp

        if (!WriteMsr(MsrPkgPowerLimit, updated, out string writeErr))
        {
            message = writeErr;
            return false;
        }

        ReadMsr(MsrPkgPowerLimit, out ulong verify);
        double actualPl1 = Math.Round((verify & 0x7FFFUL) * _powerUnit, 1);
        double actualPl2 = Math.Round(((verify >> 32) & 0x7FFFUL) * _powerUnit, 1);
        message = L.F("Pawn_AppliedMsg", actualPl1, actualPl2);
        return true;
    }

    private void EncodeTimeWindow(double seconds, out uint bestY, out uint bestZ)
    {
        bestY = 0;
        bestZ = 0;
        double bestDiff = double.MaxValue;
        for (uint y = 0; y < 32; y++)
        {
            for (uint z = 0; z < 4; z++)
            {
                double t = Math.Pow(2.0, y) * (1.0 + z / 4.0) * _timeUnit;
                double diff = Math.Abs(t - seconds);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    bestY = y;
                    bestZ = z;
                }
            }
        }
    }

    private void CleanupHandle()
    {
        if (_handle != IntPtr.Zero)
        {
            try { pawnio_close(_handle); } catch { }
            _handle = IntPtr.Zero;
        }
        _loaded = false;
        IsReady = false;
    }

    public void Dispose()
    {
        lock (_gate) CleanupHandle();
    }
}
