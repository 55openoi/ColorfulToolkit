using System;
using System.Collections.Generic;
using System.Linq;
using LibreHardwareMonitor.Hardware;

namespace P16Toolkit.Hardware;

public sealed class LiveHardwareTelemetry
{
    public double CpuLoadPct { get; set; }
    public double CpuAvgClockMhz { get; set; }
    public double CpuMaxCoreClockMhz { get; set; }
    public double CpuPackagePowerW { get; set; }
    public double CpuPackageTempC { get; set; }
    public double CpuVoltageV { get; set; }
    public double RamUsedGb { get; set; }
    public double RamTotalGb { get; set; }
    public double RamLoadPct { get; set; }
    public List<string> StorageTemps { get; set; } = new();
}

/// <summary>
/// Wraps LibreHardwareMonitorLib (using installed PawnIO) for supplemental CPU/RAM/Storage telemetry.
/// </summary>
public sealed class LibreMonitorService : IDisposable
{
    private readonly object _gate = new();
    private Computer? _computer;
    private bool _opened;

    public void EnsureOpen()
    {
        lock (_gate)
        {
            if (_opened) return;
            try
            {
                _computer = new Computer
                {
                    IsCpuEnabled = true,
                    IsMemoryEnabled = false,
                    IsStorageEnabled = false,
                    IsGpuEnabled = false,
                    IsMotherboardEnabled = false,
                    IsControllerEnabled = false,
                    IsNetworkEnabled = false,
                    IsBatteryEnabled = false
                };
                _computer.Open();
                _opened = true;
            }
            catch
            {
                _computer = null;
            }
        }
    }

    public LiveHardwareTelemetry Sample(bool allowOpen = true)
    {
        var result = new LiveHardwareTelemetry();
        lock (_gate)
        {
            if (!_opened && allowOpen) EnsureOpen();
            if (!_opened || _computer == null) return result;
            try
            {
                double totalMemUsed = 0, totalMemFree = 0;
                foreach (var hw in _computer.Hardware)
                {
                    hw.Update();
                    if (hw.HardwareType == HardwareType.Cpu)
                    {
                        var coreClocks = new List<double>();
                        foreach (var s in hw.Sensors)
                        {
                            if (!s.Value.HasValue) continue;
                            float v = s.Value.Value;
                            if (s.SensorType == SensorType.Load && s.Name == "CPU Total") result.CpuLoadPct = Math.Round(v, 1);
                            else if (s.SensorType == SensorType.Power && s.Name.Contains("Package")) result.CpuPackagePowerW = Math.Round(v, 1);
                            else if (s.SensorType == SensorType.Temperature && (s.Name.Contains("Package") || s.Name.Contains("Tctl"))) result.CpuPackageTempC = Math.Round(v, 1);
                            else if (s.SensorType == SensorType.Clock && s.Name.Contains("Core #")) coreClocks.Add(v);
                            else if (s.SensorType == SensorType.Voltage && (s.Name.Contains("Core") || s.Name.Contains("CPU")) && v > 0.2f && v < 2.5f && result.CpuVoltageV <= 0) result.CpuVoltageV = Math.Round(v, 3);
                        }
                        if (coreClocks.Count > 0)
                        {
                            result.CpuAvgClockMhz = Math.Round(coreClocks.Average(), 0);
                            result.CpuMaxCoreClockMhz = Math.Round(coreClocks.Max(), 0);
                        }
                    }
                    else if (hw.HardwareType == HardwareType.Memory && hw.Name == "Total Memory")
                    {
                        foreach (var s in hw.Sensors)
                        {
                            if (!s.Value.HasValue) continue;
                            if (s.SensorType == SensorType.Load && s.Name == "Memory") result.RamLoadPct = Math.Round(s.Value.Value, 1);
                            else if (s.SensorType == SensorType.Data && s.Name == "Memory Used") totalMemUsed = s.Value.Value;
                            else if (s.SensorType == SensorType.Data && s.Name == "Memory Available") totalMemFree = s.Value.Value;
                        }
                    }
                    else if (hw.HardwareType == HardwareType.Storage)
                    {
                        var temp = hw.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Temperature && s.Value.HasValue);
                        if (temp?.Value != null)
                            result.StorageTemps.Add($"{hw.Name}: {temp.Value.Value:F0} °C");
                    }
                }
                if (totalMemUsed > 0 || totalMemFree > 0)
                {
                    result.RamUsedGb = Math.Round(totalMemUsed, 1);
                    result.RamTotalGb = Math.Round(totalMemUsed + totalMemFree, 1);
                }
            }
            catch
            {
                // Keep partial sample.
            }
        }
        return result;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_computer != null)
            {
                try { _computer.Close(); } catch { }
                _computer = null;
                _opened = false;
            }
        }
    }
}
