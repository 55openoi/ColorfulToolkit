using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using P16Toolkit.Models;

namespace P16Toolkit.Services;

public static class ConfigService
{
    public static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ColorfulToolkit");

    private static readonly string LegacyDataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "P16Toolkit");

    public static readonly string ConfigPath = Path.Combine(DataDir, "config.json");
    public static readonly string LogPath = Path.Combine(DataDir, "app.log");
    public const string StartupTaskName = "ColorfulToolkitAutoStart";
    private const string LegacyStartupTaskName = "P16ToolkitAutoStart";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly object Gate = new();
    public static ToolkitConfig Current { get; private set; } = Load();

    public static ToolkitConfig Load()
    {
        lock (Gate)
        {
            try
            {
                if (!File.Exists(ConfigPath))
                {
                    var legacyCfg = Path.Combine(LegacyDataDir, "config.json");
                    if (File.Exists(legacyCfg))
                    {
                        Directory.CreateDirectory(DataDir);
                        File.Copy(legacyCfg, ConfigPath, overwrite: false);
                    }
                }

                if (File.Exists(ConfigPath))
                {
                    var raw = File.ReadAllText(ConfigPath);
                    var cfg = JsonSerializer.Deserialize<ToolkitConfig>(raw, JsonOpts);
                    if (cfg != null)
                    {
                        EnsureDefaultHotkeys(cfg);
                        Current = cfg;
                        return cfg;
                    }
                }
            }
            catch (Exception ex)
            {
                Log("Load config failed: " + ex.Message);
            }

            Current = new ToolkitConfig();
            return Current;
        }
    }

    private static void EnsureDefaultHotkeys(ToolkitConfig cfg)
    {
        cfg.Hotkeys ??= new();
        var defaults = ToolkitConfig.CreateDefaultHotkeys();
        int insertIndex = 0;
        foreach (var def in defaults)
        {
            bool exists = cfg.Hotkeys.Exists(h => string.Equals(h.ActionId, def.ActionId, StringComparison.OrdinalIgnoreCase));
            if (!exists)
            {
                cfg.Hotkeys.Insert(Math.Min(insertIndex, cfg.Hotkeys.Count), def);
            }
            insertIndex++;
        }
    }

    public static void Save()
    {
        lock (Gate)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var tmp = ConfigPath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(Current, JsonOpts));
                File.Move(tmp, ConfigPath, true);
            }
            catch (Exception ex)
            {
                Log("Save config failed: " + ex.Message);
            }
        }
    }

    public static void Log(string message)
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch
        {
            // Logging should never throw.
        }
    }

    public static bool IsAutoStartEnabled()
    {
        try
        {
            var code = RunSchtasks($"/Query /TN \"{StartupTaskName}\"", out _);
            return code == 0;
        }
        catch
        {
            return false;
        }
    }

    public static bool SetAutoStart(bool enabled)
    {
        if (!enabled)
        {
            RunSchtasks($"/Delete /TN \"{StartupTaskName}\" /F", out _);
            RunSchtasks($"/Delete /TN \"{LegacyStartupTaskName}\" /F", out _);
            return !IsAutoStartEnabled();
        }

        var exe = Process.GetCurrentProcess().MainModule?.FileName;
        if (string.IsNullOrWhiteSpace(exe)) return false;

        var xml = $"""
<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <Triggers>
    <LogonTrigger>
      <Enabled>true</Enabled>
    </LogonTrigger>
  </Triggers>
  <Principals>
    <Principal id="Author">
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <AllowHardTerminate>true</AllowHardTerminate>
    <StartWhenAvailable>true</StartWhenAvailable>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <Enabled>true</Enabled>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
  </Settings>
  <Actions Context="Author">
    <Exec>
      <Command>{System.Security.SecurityElement.Escape(exe)}</Command>
      <Arguments>--tray</Arguments>
    </Exec>
  </Actions>
</Task>
""";
        Directory.CreateDirectory(DataDir);
        var xmlPath = Path.Combine(DataDir, "task.xml");
        File.WriteAllText(xmlPath, xml, System.Text.Encoding.Unicode);
        try
        {
            RunSchtasks($"/Delete /TN \"{LegacyStartupTaskName}\" /F", out _);
            var code = RunSchtasks($"/Create /TN \"{StartupTaskName}\" /XML \"{xmlPath}\" /F", out var output);
            if (code != 0) Log("Create task failed: " + output);
            return code == 0;
        }
        finally
        {
            try { File.Delete(xmlPath); } catch { }
        }
    }

    private static int RunSchtasks(string args, out string output)
    {
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), args)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using var p = Process.Start(psi)!;
        output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
        p.WaitForExit(8000);
        return p.ExitCode;
    }
}
