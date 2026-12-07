using System;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;

namespace P16Toolkit.Hardware;

public enum DgpuSleepState
{
    Unknown,
    DiscreteDirect, // 独显直连（内屏直连独立显卡，不可休眠/禁用）
    Active,         // 混合模式，且处于 D0 唤醒活动态
    PoweredOff,     // 混合模式，处于 D3 深度休眠（0 W）
    Disabled        // 混合模式，已被用户禁用（彻底断电休眠）
}

public sealed class DgpuStatusSnapshot
{
    public DgpuSleepState State { get; set; }
    public string DeviceInstanceId { get; set; } = "";
    public bool IntegratedGpuActive { get; set; }
    public string StatusLabel { get; set; } = "";
}

/// <summary>
/// Queries NVIDIA dGPU D0/D3 power state via CfgMgr32 WITHOUT waking the dGPU,
/// and supports safe Hybrid-mode sleep/deactivate &amp; disable/enable across Intel + AMD Colorful laptops.
/// </summary>
public static class DgpuPowerManager
{
    [StructLayout(LayoutKind.Sequential)]
    private struct DEVPROPKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Locate_DevNode(out uint pdnDevInst, string pDeviceID, int ulFlags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Get_DevNode_Status(out uint pulStatus, out uint pulProblemNumber, uint dnDevInst, int ulFlags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_DevNode_Property(uint dnDevInst, ref DEVPROPKEY PropertyKey, out uint PropertyType, byte[]? PropertyBuffer, ref uint PropertyBufferSize, int ulFlags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Disable_DevNode(uint dnDevInst, int ulFlags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Enable_DevNode(uint dnDevInst, int ulFlags);

    private static DEVPROPKEY DevPkeyDevicePowerData = new()
    {
        fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
        pid = 32
    };

    private const uint DnStarted = 0x00000008;
    private const uint CmProbDisabled = 22;
    private const int CmDisablePersist = 0x00000002;

    private static string? _cachedNvidiaId;
    private static string? _cachedIgpuId;
    private static long _lastDiscoveryTickMs;

    private static void DiscoverDisplayIds()
    {
        long now = Environment.TickCount64;
        if ((_cachedNvidiaId != null && _cachedIgpuId != null)
            || (_lastDiscoveryTickMs != 0 && now - _lastDiscoveryTickMs < 30_000))
            return;
        _lastDiscoveryTickMs = now;
        try
        {
            using var s = new ManagementObjectSearcher("SELECT PNPDeviceID FROM Win32_VideoController");
            using var col = s.Get();
            foreach (ManagementObject o in col)
            {
                using (o)
                {
                    var id = o["PNPDeviceID"]?.ToString();
                    if (string.IsNullOrEmpty(id)) continue;
                    if (id.Contains("VEN_10DE", StringComparison.OrdinalIgnoreCase)) _cachedNvidiaId ??= id;
                    else if (id.Contains("VEN_8086", StringComparison.OrdinalIgnoreCase) || id.Contains("VEN_1002", StringComparison.OrdinalIgnoreCase))
                        _cachedIgpuId ??= id;
                }
            }
        }
        catch { }

        if (_cachedNvidiaId == null || _cachedIgpuId == null)
        {
            try
            {
                using var s = new ManagementObjectSearcher("SELECT DeviceID FROM Win32_PnPEntity WHERE PNPClass='Display'");
                using var col = s.Get();
                foreach (ManagementObject o in col)
                {
                    using (o)
                    {
                        var id = o["DeviceID"]?.ToString();
                        if (string.IsNullOrEmpty(id)) continue;
                        if (id.Contains("VEN_10DE", StringComparison.OrdinalIgnoreCase)) _cachedNvidiaId ??= id;
                        else if (id.Contains("VEN_8086", StringComparison.OrdinalIgnoreCase) || id.Contains("VEN_1002", StringComparison.OrdinalIgnoreCase))
                            _cachedIgpuId ??= id;
                    }
                }
            }
            catch { }
        }
    }

    public static DgpuStatusSnapshot GetStatus(GpuMode muxMode)
    {
        DiscoverDisplayIds();
        var snap = new DgpuStatusSnapshot { DeviceInstanceId = _cachedNvidiaId ?? "" };

        if (!string.IsNullOrEmpty(_cachedIgpuId) && CM_Locate_DevNode(out uint igpuNode, _cachedIgpuId, 0) == 0)
        {
            if (CM_Get_DevNode_Status(out uint st, out uint prob, igpuNode, 0) == 0)
                snap.IntegratedGpuActive = (st & DnStarted) != 0 && prob == 0;
        }

        if (muxMode == GpuMode.DiscreteOnly)
        {
            snap.State = DgpuSleepState.DiscreteDirect;
            snap.StatusLabel = L.T("Dgpu_StateDirect");
            return snap;
        }

        if (string.IsNullOrEmpty(_cachedNvidiaId) || CM_Locate_DevNode(out uint nvNode, _cachedNvidiaId, 0) != 0)
        {
            snap.State = muxMode == GpuMode.IntegratedOnly ? DgpuSleepState.PoweredOff : DgpuSleepState.Unknown;
            snap.StatusLabel = muxMode == GpuMode.IntegratedOnly ? L.T("Dgpu_StateIgpuOnly") : L.T("Dgpu_StateMissing");
            return snap;
        }

        if (CM_Get_DevNode_Status(out uint nvSt, out uint nvProb, nvNode, 0) == 0)
        {
            if (nvProb == CmProbDisabled || (nvSt & DnStarted) == 0)
            {
                snap.State = DgpuSleepState.Disabled;
                snap.StatusLabel = L.T("Dgpu_StateDisabled");
                return snap;
            }
        }

        var key = DevPkeyDevicePowerData;
        uint sz = 64;
        var buf = new byte[sz];
        if (CM_Get_DevNode_Property(nvNode, ref key, out _, buf, ref sz, 0) == 0 && sz >= 8)
        {
            int curPowerState = BitConverter.ToInt32(buf, 4);
            if (curPowerState == 4)
            {
                snap.State = DgpuSleepState.PoweredOff;
                snap.StatusLabel = L.T("Dgpu_StateD3");
                return snap;
            }
        }

        snap.State = DgpuSleepState.Active;
        snap.StatusLabel = L.T("Dgpu_StateD0");
        return snap;
    }

    /// <summary>
    /// Fast zero-WMI check confirming NVIDIA dGPU node exists, is started, and is NOT in D3 sleep.
    /// Called immediately before NVML API calls to minimize D0->D3 transition races.
    /// </summary>
    public static bool IsDgpuReadyForNvml()
    {
        if (string.IsNullOrEmpty(_cachedNvidiaId)) DiscoverDisplayIds();
        if (string.IsNullOrEmpty(_cachedNvidiaId) || CM_Locate_DevNode(out uint nvNode, _cachedNvidiaId, 0) != 0)
            return false;

        if (CM_Get_DevNode_Status(out uint nvSt, out uint nvProb, nvNode, 0) == 0)
        {
            if (nvProb == CmProbDisabled || (nvSt & DnStarted) == 0)
                return false;
        }

        var key = DevPkeyDevicePowerData;
        uint sz = 64;
        var buf = new byte[sz];
        if (CM_Get_DevNode_Property(nvNode, ref key, out _, buf, ref sz, 0) == 0 && sz >= 8)
        {
            int curPowerState = BitConverter.ToInt32(buf, 4);
            if (curPowerState == 4)
                return false;
        }

        return true;
    }

    public static bool ForceSleepCycle(GpuMode muxMode, NvidiaNvmlBridge nvml, out string message)
    {
        var st = GetStatus(muxMode);
        if (muxMode == GpuMode.DiscreteOnly || !st.IntegratedGpuActive)
        {
            message = L.T("Dgpu_ErrDirectSleep");
            return false;
        }

        if (string.IsNullOrEmpty(st.DeviceInstanceId) || CM_Locate_DevNode(out uint node, st.DeviceInstanceId, 0) != 0)
        {
            message = L.T("Dgpu_ErrNotFound");
            return false;
        }

        nvml.ReleaseNvmlHandle();
        int rcDis = CM_Disable_DevNode(node, 0);
        if (rcDis != 0)
        {
            message = L.F("Dgpu_ErrDisable", rcDis);
            return false;
        }

        Thread.Sleep(700);
        int rcEn = CM_Enable_DevNode(node, 0);
        if (rcEn != 0)
        {
            message = L.F("Dgpu_ErrReenable", rcEn);
            return false;
        }

        message = L.T("Dgpu_SleepDone");
        return true;
    }

    public static bool SetDgpuDisabled(bool disable, GpuMode muxMode, NvidiaNvmlBridge nvml, out string message)
    {
        var st = GetStatus(muxMode);
        if (disable && (muxMode == GpuMode.DiscreteOnly || !st.IntegratedGpuActive))
        {
            message = L.T("Dgpu_ErrDirectDisable");
            return false;
        }

        if (string.IsNullOrEmpty(st.DeviceInstanceId) || CM_Locate_DevNode(out uint node, st.DeviceInstanceId, 0) != 0)
        {
            message = L.T("Dgpu_ErrNotFound");
            return false;
        }

        if (disable)
        {
            nvml.ReleaseNvmlHandle();
            int rc = CM_Disable_DevNode(node, CmDisablePersist);
            message = rc == 0 ? L.T("Dgpu_DisabledOk") : L.F("Dgpu_DisableFail", rc);
            return rc == 0;
        }
        else
        {
            int rc = CM_Enable_DevNode(node, 0);
            message = rc == 0 ? L.T("Dgpu_EnabledOk") : L.F("Dgpu_EnableFail", rc);
            return rc == 0;
        }
    }
}
