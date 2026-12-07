using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace P16Toolkit.Hardware;

public sealed class GpuProcessItem
{
    public int Pid { get; set; }
    public string Name { get; set; } = "";
    public string TypeLabel { get; set; } = "";
    public double VramMb { get; set; }
}

public sealed class NvidiaTelemetry
{
    public bool Available { get; set; }
    public string Name { get; set; } = L.T("Nvml_NoGpu");
    public int TemperatureC { get; set; }
    public double PowerDrawWatts { get; set; }
    public double CurrentPowerLimitWatts { get; set; }
    public double DefaultPowerLimitWatts { get; set; }
    public double MinPowerLimitWatts { get; set; }
    public double MaxPowerLimitWatts { get; set; }
    public int GraphicsClockMHz { get; set; }
    public int MemoryClockMHz { get; set; }
    public int MaxGraphicsClockMHz { get; set; }
    public int GpuUtilizationPct { get; set; }
    public int MemUtilizationPct { get; set; }
    public int PerformanceState { get; set; }
    public int ActiveLockedClockCapMHz { get; set; }
    public int DriverMaxFps { get; set; }
    public int DriverPowerMode { get; set; } = -1; // 0 Adaptive, 1 MaxPerf, 5 Normal
    public List<GpuProcessItem> ActiveProcesses { get; set; } = new();
    public string StatusText { get; set; } = "";
}

public sealed class NvidiaNvmlBridge : IDisposable
{
    private const string NvmlDll = "nvml.dll";
    private const string NvApiDll = "nvapi64.dll";
    private const int NvmlErrorInsufficientSize = 7;

    private const uint SettingFrlFps = 0x10835002u;
    private const uint SettingPreferredPstate = 0x1057EB71u;
    private const int NvDrsSettingSize = 12320;

    [StructLayout(LayoutKind.Sequential)]
    private struct NvmlUtilization
    {
        public uint gpu;
        public uint memory;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NvmlProcessInfoV3
    {
        public uint pid;
        public ulong usedGpuMemory;
        public uint gpuInstanceId;
        public uint computeInstanceId;
    }

    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlInit_v2();
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlShutdown();
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetCount_v2(out uint deviceCount);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetName(IntPtr device, byte[] name, uint length);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetTemperature(IntPtr device, int sensorType, out uint temp);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetPowerUsage(IntPtr device, out uint powerMw);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetPowerManagementLimit(IntPtr device, out uint limitMw);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetPowerManagementDefaultLimit(IntPtr device, out uint defaultLimitMw);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetPowerManagementLimitConstraints(IntPtr device, out uint minLimitMw, out uint maxLimitMw);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceSetPowerManagementLimit(IntPtr device, uint limitMw);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetClockInfo(IntPtr device, int type, out uint clockMHz);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceSetGpuLockedClocks(IntPtr device, uint minGpuClockMHz, uint maxGpuClockMHz);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceResetGpuLockedClocks(IntPtr device);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out NvmlUtilization utilization);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetPerformanceState(IntPtr device, out int pState);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetGraphicsRunningProcesses_v3(IntPtr device, ref uint infoCount, [Out] NvmlProcessInfoV3[]? infos);
    [DllImport(NvmlDll, CallingConvention = CallingConvention.Cdecl)] private static extern int nvmlDeviceGetComputeRunningProcesses_v3(IntPtr device, ref uint infoCount, [Out] NvmlProcessInfoV3[]? infos);

    [DllImport(NvApiDll, EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr nvapi_QueryInterface(uint id);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int DDrsSimple();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int DDrsOutPtr(out IntPtr h);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int DDrsHandle(IntPtr h);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int DDrsHandleOutPtr(IntPtr h, out IntPtr p);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int DDrsGetSetting(IntPtr sess, IntPtr prof, uint id, IntPtr buf);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int DDrsSetSetting(IntPtr sess, IntPtr prof, IntPtr buf);

    private readonly object _gate = new();
    private bool _initialized;
    private IntPtr _device = IntPtr.Zero;
    private int _lockedClockCapMHz;

    private string? _cachedName;
    private double _cachedDefaultLimW;
    private double _cachedMinLimW;
    private double _cachedMaxLimW;

    private bool _drsCached;
    private int _cachedDrsFps;
    private int _cachedDrsPowerMode = -1;

    public string LastError { get; private set; } = "";

    public NvidiaNvmlBridge() { }

    public bool EnsureInit()
    {
        lock (_gate)
        {
            if (_initialized && _device != IntPtr.Zero) return true;
            try
            {
                var candidates = new[]
                {
                    Path.Combine(Environment.SystemDirectory, NvmlDll),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NVIDIA Corporation", "NVSMI", NvmlDll)
                };
                bool loaded = false;
                foreach (var p in candidates)
                {
                    if (File.Exists(p) && NativeLibrary.TryLoad(p, out _)) { loaded = true; break; }
                }
                if (!loaded && !NativeLibrary.TryLoad(NvmlDll, out _))
                {
                    LastError = L.T("Nvml_NoDll");
                    return false;
                }

                int rc = nvmlInit_v2();
                if (rc != 0)
                {
                    LastError = L.F("Nvml_InitFail", rc);
                    return false;
                }

                _initialized = true;
                if (nvmlDeviceGetCount_v2(out uint count) != 0 || count == 0 || nvmlDeviceGetHandleByIndex_v2(0, out _device) != 0)
                {
                    LastError = L.T("Nvml_Inactive");
                    _device = IntPtr.Zero;
                    return false;
                }

                LastError = "";
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }
    }

    public void ReleaseNvmlHandle()
    {
        lock (_gate)
        {
            ReleaseNvmlHandleLocked();
        }
    }

    private void ReleaseNvmlHandleLocked()
    {
        if (_initialized)
        {
            try { nvmlShutdown(); } catch { }
            _initialized = false;
            _device = IntPtr.Zero;
        }
        _cachedName = null;
        _cachedDefaultLimW = 0;
        _cachedMinLimW = 0;
        _cachedMaxLimW = 0;
    }

    private static bool IsFatalNvmlError(int rc) => rc != 0 && rc != 3 /* NVML_ERROR_NOT_SUPPORTED */;

    public NvidiaTelemetry ReadTelemetry()
    {
        var t = new NvidiaTelemetry { ActiveLockedClockCapMHz = _lockedClockCapMHz };
        lock (_gate)
        {
            if (!DgpuPowerManager.IsDgpuReadyForNvml())
            {
                ReleaseNvmlHandleLocked();
                t.StatusText = L.T("Nvml_Inactive");
                if (!_drsCached) RefreshDrsCacheLocked();
                t.DriverMaxFps = _cachedDrsFps;
                t.DriverPowerMode = _cachedDrsPowerMode;
                return t;
            }

            if (!EnsureInit())
            {
                t.StatusText = LastError;
                if (!_drsCached) RefreshDrsCacheLocked();
                t.DriverMaxFps = _cachedDrsFps;
                t.DriverPowerMode = _cachedDrsPowerMode;
                return t;
            }

            try
            {
                if (string.IsNullOrEmpty(_cachedName))
                {
                    var nameBuf = new byte[96];
                    int rcName = nvmlDeviceGetName(_device, nameBuf, (uint)nameBuf.Length);
                    if (IsFatalNvmlError(rcName))
                    {
                        ReleaseNvmlHandleLocked();
                        t.StatusText = L.T("Nvml_Inactive");
                        return t;
                    }
                    if (rcName == 0)
                        _cachedName = System.Text.Encoding.UTF8.GetString(nameBuf).TrimEnd('\0');
                }
                if (!string.IsNullOrEmpty(_cachedName)) t.Name = _cachedName;

                int rcTemp = nvmlDeviceGetTemperature(_device, 0, out uint temp);
                if (IsFatalNvmlError(rcTemp))
                {
                    ReleaseNvmlHandleLocked();
                    t.StatusText = L.T("Nvml_Inactive");
                    return t;
                }
                if (rcTemp == 0) t.TemperatureC = (int)temp;

                int rcPower = nvmlDeviceGetPowerUsage(_device, out uint mw);
                if (IsFatalNvmlError(rcPower))
                {
                    ReleaseNvmlHandleLocked();
                    t.StatusText = L.T("Nvml_Inactive");
                    return t;
                }
                if (rcPower == 0) t.PowerDrawWatts = Math.Round(mw / 1000.0, 1);

                if (_cachedDefaultLimW <= 0 && nvmlDeviceGetPowerManagementDefaultLimit(_device, out uint defLim) == 0)
                    _cachedDefaultLimW = Math.Round(defLim / 1000.0, 1);
                t.DefaultPowerLimitWatts = _cachedDefaultLimW;

                if (nvmlDeviceGetPowerManagementLimit(_device, out uint curLim) == 0)
                    t.CurrentPowerLimitWatts = Math.Round(curLim / 1000.0, 1);
                else if (t.DefaultPowerLimitWatts > 0)
                    t.CurrentPowerLimitWatts = t.DefaultPowerLimitWatts;

                if (_cachedMaxLimW <= 0 && nvmlDeviceGetPowerManagementLimitConstraints(_device, out uint minLim, out uint maxLim) == 0)
                {
                    _cachedMinLimW = Math.Round(minLim / 1000.0, 1);
                    _cachedMaxLimW = Math.Round(maxLim / 1000.0, 1);
                }
                t.MinPowerLimitWatts = _cachedMinLimW;
                t.MaxPowerLimitWatts = _cachedMaxLimW;

                if (nvmlDeviceGetClockInfo(_device, 0, out uint gClk) == 0) t.GraphicsClockMHz = (int)gClk;
                if (nvmlDeviceGetClockInfo(_device, 2, out uint mClk) == 0) t.MemoryClockMHz = (int)mClk;
                if (nvmlDeviceGetUtilizationRates(_device, out var util) == 0)
                {
                    t.GpuUtilizationPct = (int)util.gpu;
                    t.MemUtilizationPct = (int)util.memory;
                }
                if (nvmlDeviceGetPerformanceState(_device, out int ps) == 0) t.PerformanceState = ps;

                if (!_drsCached) RefreshDrsCacheLocked();
                t.DriverMaxFps = _cachedDrsFps;
                t.DriverPowerMode = _cachedDrsPowerMode;

                t.ActiveProcesses = QueryProcessesLocked();
                t.Available = true;
                t.StatusText = L.F("Nvml_StatusFmt", t.DefaultPowerLimitWatts, t.MaxPowerLimitWatts);
            }
            catch (Exception ex)
            {
                ReleaseNvmlHandleLocked();
                t.StatusText = ex.Message;
            }
            return t;
        }
    }

    private List<GpuProcessItem> QueryProcessesLocked()
    {
        var map = new Dictionary<int, GpuProcessItem>();
        CollectProcType(true, map);
        CollectProcType(false, map);
        return new List<GpuProcessItem>(map.Values);
    }

    private void CollectProcType(bool graphics, Dictionary<int, GpuProcessItem> map)
    {
        uint count = 32;
        var arr = new NvmlProcessInfoV3[count];
        int rc = graphics
            ? nvmlDeviceGetGraphicsRunningProcesses_v3(_device, ref count, arr)
            : nvmlDeviceGetComputeRunningProcesses_v3(_device, ref count, arr);

        if (rc == NvmlErrorInsufficientSize && count > 0)
        {
            arr = new NvmlProcessInfoV3[count];
            rc = graphics
                ? nvmlDeviceGetGraphicsRunningProcesses_v3(_device, ref count, arr)
                : nvmlDeviceGetComputeRunningProcesses_v3(_device, ref count, arr);
        }

        if (rc != 0) return;

        for (int i = 0; i < count; i++)
        {
            int pid = (int)arr[i].pid;
            if (pid <= 0) continue;
            if (!map.TryGetValue(pid, out var item))
            {
                string pname = $"PID {pid}";
                try { pname = Process.GetProcessById(pid).ProcessName + ".exe"; } catch { }
                item = new GpuProcessItem
                {
                    Pid = pid,
                    Name = pname,
                    TypeLabel = graphics ? L.T("Nvml_TypeGfx") : L.T("Nvml_TypeComp"),
                    VramMb = arr[i].usedGpuMemory == ulong.MaxValue ? 0 : Math.Round(arr[i].usedGpuMemory / (1024.0 * 1024.0), 1)
                };
                map[pid] = item;
            }
            else if (!graphics && !item.TypeLabel.Contains(L.T("Nvml_TypeComp")))
            {
                item.TypeLabel += "/" + L.T("Nvml_TypeComp");
            }
        }
    }

    public bool SetPowerLimitWatts(int watts, out string message)
    {
        lock (_gate)
        {
            if (!EnsureInit())
            {
                message = LastError;
                return false;
            }

            if (nvmlDeviceGetPowerManagementLimitConstraints(_device, out uint minMw, out uint maxMw) == 0)
            {
                uint reqMw = (uint)Math.Clamp(watts * 1000L, minMw, maxMw);
                int rc = nvmlDeviceSetPowerManagementLimit(_device, reqMw);
                if (rc == 0)
                {
                    message = L.F("Nvml_SetPowerOk", reqMw / 1000.0);
                    return true;
                }

                message = rc == 3
                    ? L.T("Nvml_SetPowerLock")
                    : L.F("Nvml_SetPowerFail", rc);
                return false;
            }

            message = L.T("Nvml_NoPowerRange");
            return false;
        }
    }

    public bool SetLockedClockMax(int maxClockMHz, out string message)
    {
        lock (_gate)
        {
            if (!EnsureInit())
            {
                message = LastError;
                return false;
            }

            if (maxClockMHz <= 0)
            {
                int rcReset = nvmlDeviceResetGpuLockedClocks(_device);
                if (rcReset != 0)
                {
                    message = rcReset == 3
                        ? L.T("Nvml_UnlockFail3")
                        : L.F("Nvml_UnlockFail", rcReset);
                    return false;
                }
                _lockedClockCapMHz = 0;
                message = L.T("Nvml_UnlockOk");
                return true;
            }

            int clamped = Math.Clamp(maxClockMHz, 210, 3105);
            int rc = nvmlDeviceSetGpuLockedClocks(_device, 210, (uint)clamped);
            if (rc != 0)
            {
                message = rc == 3
                    ? L.T("Nvml_LockFail3")
                    : L.F("Nvml_LockFail", rc);
                return false;
            }
            _lockedClockCapMHz = clamped;
            message = L.F("Nvml_LockOk", clamped);
            return true;
        }
    }

    private static bool TryOpenDrs(out IntPtr session, out IntPtr baseProfile)
    {
        session = IntPtr.Zero;
        baseProfile = IntPtr.Zero;
        try
        {
            var initPtr = nvapi_QueryInterface(0x0150E828u);
            if (initPtr == IntPtr.Zero || Marshal.GetDelegateForFunctionPointer<DDrsSimple>(initPtr)() != 0)
                return false;

            var createPtr = nvapi_QueryInterface(0x0694D52Eu);
            var loadPtr = nvapi_QueryInterface(0x375DBD6Bu);
            var basePtr = nvapi_QueryInterface(0xDA8466A0u);
            if (createPtr == IntPtr.Zero || loadPtr == IntPtr.Zero || basePtr == IntPtr.Zero) return false;

            if (Marshal.GetDelegateForFunctionPointer<DDrsOutPtr>(createPtr)(out session) != 0) return false;
            if (Marshal.GetDelegateForFunctionPointer<DDrsHandle>(loadPtr)(session) != 0) { DestroyDrsSession(session); session = IntPtr.Zero; return false; }
            if (Marshal.GetDelegateForFunctionPointer<DDrsHandleOutPtr>(basePtr)(session, out baseProfile) != 0) { DestroyDrsSession(session); session = IntPtr.Zero; return false; }
            return true;
        }
        catch
        {
            if (session != IntPtr.Zero) { DestroyDrsSession(session); session = IntPtr.Zero; }
            return false;
        }
    }

    private static void DestroyDrsSession(IntPtr session)
    {
        if (session == IntPtr.Zero) return;
        try
        {
            var destroyPtr = nvapi_QueryInterface(0xDAD9CFF8u); // NvAPI_DRS_DestroySession
            if (destroyPtr != IntPtr.Zero)
                Marshal.GetDelegateForFunctionPointer<DDrsHandle>(destroyPtr)(session);
        }
        catch { }
    }

    private void RefreshDrsCacheLocked()
    {
        _drsCached = true;
        if (!TryOpenDrs(out var sess, out var prof)) return;

        IntPtr buf = Marshal.AllocHGlobal(NvDrsSettingSize);
        try
        {
            var getPtr = nvapi_QueryInterface(0x73BF8338u);
            if (getPtr == IntPtr.Zero) return;
            var getSet = Marshal.GetDelegateForFunctionPointer<DDrsGetSetting>(getPtr);

            if (ReadDrsDword(getSet, sess, prof, SettingFrlFps, buf, out uint fps))
                _cachedDrsFps = (int)fps;
            if (ReadDrsDword(getSet, sess, prof, SettingPreferredPstate, buf, out uint pmode))
                _cachedDrsPowerMode = (int)pmode;
        }
        finally
        {
            Marshal.FreeHGlobal(buf);
            DestroyDrsSession(sess);
        }
    }

    private static bool ReadDrsDword(DDrsGetSetting getSet, IntPtr sess, IntPtr prof, uint id, IntPtr buf, out uint value)
    {
        value = 0;
        for (int i = 0; i < NvDrsSettingSize; i += 4) Marshal.WriteInt32(buf, i, 0);
        Marshal.WriteInt32(buf, 0, (1 << 16) | NvDrsSettingSize);
        if (getSet(sess, prof, id, buf) != 0) return false;
        value = (uint)Marshal.ReadInt32(buf, 8220);
        return true;
    }

    public bool SetDriverLimits(int? maxFps, int? powerManagementMode, out string message)
    {
        lock (_gate)
        {
            if (!TryOpenDrs(out var sess, out var prof))
            {
                message = L.T("Nvapi_NoDll");
                return false;
            }

            IntPtr buf = Marshal.AllocHGlobal(NvDrsSettingSize);
            try
            {
                var setPtr = nvapi_QueryInterface(0x577DD202u);
                var savePtr = nvapi_QueryInterface(0xFCBC7E14u);
                if (setPtr == IntPtr.Zero || savePtr == IntPtr.Zero)
                {
                    message = L.T("Nvapi_NoDrs");
                    return false;
                }
                var setSet = Marshal.GetDelegateForFunctionPointer<DDrsSetSetting>(setPtr);
                var saveSet = Marshal.GetDelegateForFunctionPointer<DDrsHandle>(savePtr);

                var notes = new List<string>();
                if (maxFps.HasValue)
                {
                    uint fps = maxFps.Value <= 0 ? 0u : (uint)Math.Clamp(maxFps.Value, 30, 300);
                    if (WriteDrsDword(setSet, sess, prof, SettingFrlFps, buf, fps) != 0)
                    {
                        message = L.T("Nvapi_FpsFail");
                        return false;
                    }
                    _cachedDrsFps = (int)fps;
                    notes.Add(fps == 0 ? L.T("Nvapi_FpsUnlim") : L.F("Nvapi_FpsVal", fps));
                }

                if (powerManagementMode.HasValue)
                {
                    uint mode = (uint)powerManagementMode.Value;
                    if (WriteDrsDword(setSet, sess, prof, SettingPreferredPstate, buf, mode) != 0)
                    {
                        message = L.T("Nvapi_ModeFail");
                        return false;
                    }
                    _cachedDrsPowerMode = (int)mode;
                    string mName = mode switch { 5 => L.T("Nvapi_ModeNormal"), 0 => L.T("Nvapi_ModeAdaptive"), 1 => L.T("Nvapi_ModeMax"), _ => mode.ToString() };
                    notes.Add(L.F("Nvapi_ModeNote", mName));
                }

                if (saveSet(sess) != 0)
                {
                    message = L.T("Nvapi_SaveFail");
                    return false;
                }
                _drsCached = true;
                message = L.F("Nvapi_SaveOk", string.Join(" · ", notes));
                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
                DestroyDrsSession(sess);
            }
        }
    }

    private static int WriteDrsDword(DDrsSetSetting setSet, IntPtr sess, IntPtr prof, uint id, IntPtr buf, uint value)
    {
        for (int i = 0; i < NvDrsSettingSize; i += 4) Marshal.WriteInt32(buf, i, 0);
        Marshal.WriteInt32(buf, 0, (1 << 16) | NvDrsSettingSize);
        Marshal.WriteInt32(buf, 4100, (int)id);
        Marshal.WriteInt32(buf, 4104, 0);
        Marshal.WriteInt32(buf, 4120, (int)value);
        Marshal.WriteInt32(buf, 8220, (int)value);
        return setSet(sess, prof, buf);
    }

    public void Dispose() => ReleaseNvmlHandle();
}
