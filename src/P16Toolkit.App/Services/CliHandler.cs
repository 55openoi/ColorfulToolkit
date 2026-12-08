using System;
using P16Toolkit.Hardware;

namespace P16Toolkit.Services;

public static class CliHandler
{
    /// <summary>
    /// Handles one-shot CLI switches (`--mode`, `--gpu-pl`, `--cpu-pl`, `--cpu-freq`, `--refresh`, `--osd`) without launching GUI.
    /// Returns true if execution should terminate after CLI work.
    /// </summary>
    public static bool TryRunOneShot(string[] args, out int exitCode)
    {
        exitCode = 0;
        bool hasAction = false;
        var rt = ToolkitRuntime.Instance;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i].ToLowerInvariant())
            {
                case "--mode" when i + 1 < args.Length:
                    hasAction = true;
                    string m = args[++i].ToLowerInvariant();
                    var pm = m switch
                    {
                        "quiet" => PowerMode.Quiet,
                        "powersaving" => PowerMode.PowerSaving,
                        "performance" => PowerMode.Performance,
                        "entertainment" => PowerMode.Entertainment,
                        _ => PowerMode.Unknown
                    };
                    if (pm == PowerMode.Unknown || !rt.SetClevoPowerMode(pm, showOsd: false)) exitCode = 2;
                    break;

                case "--gpu-pl" when i + 1 < args.Length:
                    hasAction = true;
                    if (!int.TryParse(args[++i], out int gw) || !rt.SetGpuPowerLimit(gw, showOsd: false, out _)) exitCode = 3;
                    break;

                case "--cpu-pl" when i + 2 < args.Length:
                    hasAction = true;
                    if (!double.TryParse(args[++i], out double pl1)
                        || !double.TryParse(args[++i], out double pl2)
                        || !rt.SetCpuMsrLimits(pl1, pl2, null, showOsd: false, out _))
                        exitCode = 4;
                    break;

                case "--cpu-freq" when i + 1 < args.Length:
                    hasAction = true;
                    if (!int.TryParse(args[++i], out int mhz) || !rt.SetCpuMaxFreqMhz(mhz, showOsd: false, out _)) exitCode = 6;
                    break;

                case "--refresh" when i + 1 < args.Length:
                    hasAction = true;
                    if (!int.TryParse(args[++i], out int hz) || !rt.SetRefreshRate(hz, showOsd: false, out _)) exitCode = 5;
                    break;
            }
        }

        return hasAction;
    }
}
