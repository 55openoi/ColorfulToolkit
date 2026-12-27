using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;
using P16Toolkit.Services;
using P16Toolkit.Views;
using Wpf.Ui.Appearance;
using Application = System.Windows.Application;

namespace P16Toolkit;

public partial class App : Application
{
    private const string MutexName = "Local\\ColorfulToolkit_SingleInstance_v1";
    private static string PipeName => "ColorfulToolkit_IPC_" + Environment.UserName;

    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern IntPtr GetThreadDesktop(uint dwThreadId);
    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool GetUserObjectInformation(IntPtr hObj, int nIndex, System.Text.StringBuilder pvInfo, int nLength, out int lpnLengthNeeded);
    [DllImport("user32.dll")] private static extern bool AllowSetForegroundWindow(int dwProcessId);
    [DllImport("psapi.dll")] private static extern bool EmptyWorkingSet(IntPtr hProcess);
    [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")] private static extern bool SetProcessInformation(IntPtr hProcess, int processInformationClass, ref PROCESS_POWER_THROTTLING_STATE processInformation, int processInformationSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_POWER_THROTTLING_STATE
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    private const int ProcessPowerThrottlingClass = 4;
    private const uint ProcessPowerThrottlingExecutionSpeed = 0x1;

    private string _uiDesktopName = "Default";
    private Mutex? _mutex;
    private CancellationTokenSource? _ipcCts;
    private MainWindow? _mainWindow;
    private HotkeyService? _hotkeys;
    private AutomationService? _automation;
    private TrayService? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Keep WPF in light software rasterizer so hidden/open states avoid loading heavy GPU D3D shader heaps & driver threads
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

        // Catch ALL UI & WinForms & Background exceptions cleanly so no WinForms crash box ever appears
        System.Windows.Forms.Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        System.Windows.Forms.Application.ThreadException += (_, ex) =>
        {
            ConfigService.Log("WinForms ThreadException: " + ex.Exception);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, ex) =>
        {
            ConfigService.Log("AppDomain Unhandled: " + ex.ExceptionObject);
        };
        DispatcherUnhandledException += (_, ex) =>
        {
            ConfigService.Log("WPF DispatcherUnhandled: " + ex.Exception);
            ex.Handled = true;
        };

        if (CliHandler.TryRunOneShot(e.Args, out int code))
        {
            ToolkitRuntime.Instance.Dispose();
            Shutdown(code);
            return;
        }

        if (e.Args.Any(a => a.Equals("--test-compat-dialog", StringComparison.OrdinalIgnoreCase)))
        {
            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
            _ = ConfigService.Load();
            L.Apply(ConfigService.Current.Language);
            _ = new CompatibilityWindow(Hardware.DeviceModelService.Current).ShowDialog();
            Shutdown(0);
            return;
        }

        _uiDesktopName = GetCurrentDesktopName();

        if (!AcquireSingleInstanceOrWake())
        {
            Shutdown(0);
            return;
        }

        try
        {
            ApplicationThemeManager.Apply(ApplicationTheme.Dark);
            _ = ConfigService.Load();
            L.Apply(ConfigService.Current.Language);

            bool startTray = e.Args.Any(a => a.Equals("--tray", StringComparison.OrdinalIgnoreCase))
                             || ConfigService.Current.StartMinimized;
            bool ignoreCompat = e.Args.Any(a => a.Equals("--ignore-compatibility", StringComparison.OrdinalIgnoreCase));

            if (!startTray && !ignoreCompat && !ConfigService.Current.SkipCompatibilityWarning)
            {
                var dev = Hardware.DeviceModelService.Current;
                bool compatible = dev.IsColorfulBrand || dev.IsClevoBrand || Hardware.InsydeDchuBridge.Available;
                if (!compatible)
                {
                    var compatDlg = new CompatibilityWindow(dev);
                    bool? proceed = compatDlg.ShowDialog();
                    if (proceed != true)
                    {
                        ExitToolkit();
                        return;
                    }
                    if (compatDlg.DontShowAgain)
                    {
                        ConfigService.Current.SkipCompatibilityWarning = true;
                        ConfigService.Save();
                    }
                }
            }

            // Start IPC immediately after mutex acquisition so rapid second clicks never wait on subsystem init.
            StartIpcServer();

            _hotkeys = new HotkeyService();
            _hotkeys.Start();

            _automation = new AutomationService();
            _automation.Start();

            _tray = new TrayService(ShowOrActivateMainWindow, ExitToolkit);

            if (!startTray)
            {
                ShowOrActivateMainWindow();
            }
            else
            {
                ToolkitRuntime.Instance.SetBackgroundSuspended(true);
                SetEfficiencyMode(true);
                _ = Task.Run(async () =>
                {
                    await Task.Delay(2500);
                    TrimBackgroundMemoryIfNoMainWindow();
                });
            }

            if (ConfigService.Current.CheckUpdatesOnStartup)
            {
                ScheduleStartupUpdateCheck();
            }
        }
        catch (Exception ex)
        {
            ConfigService.Log("Fatal OnStartup: " + ex);
            ExitToolkit();
        }
    }

    public static string GetCurrentDesktopName()
    {
        try
        {
            var desk = GetThreadDesktop(GetCurrentThreadId());
            if (desk != IntPtr.Zero)
            {
                var sb = new System.Text.StringBuilder(128);
                if (GetUserObjectInformation(desk, 2 /* UOI_NAME */, sb, sb.Capacity * 2, out _) && sb.Length > 0)
                    return sb.ToString();
            }
        }
        catch { }
        return "Default";
    }

    private bool AcquireSingleInstanceOrWake()
    {
        _mutex = new Mutex(true, MutexName, out bool isFirst);
        if (isFirst) return true;

        AllowSetForegroundWindow(-1);
        string status = TrySignalExistingInstance($"SHOW|{_uiDesktopName}", timeoutMs: 3000);
        if (string.Equals(status, "OK", StringComparison.Ordinal))
        {
            _mutex.Dispose();
            _mutex = null;
            return false;
        }

        ConfigService.Log($"Existing ColorfulToolkit instance did not restore window (status={status}); replacing stale/mismatched instance.");
        if (string.Equals(status, "MISMATCH", StringComparison.Ordinal))
        {
            string curProc = Process.GetCurrentProcess().ProcessName;
            // Give mismatched-desktop instance a short moment to self-exit gracefully before killing.
            for (int i = 0; i < 8; i++)
            {
                if (!Process.GetProcessesByName(curProc).Any(p => p.Id != Environment.ProcessId)) break;
                Thread.Sleep(150);
            }
        }

        int myPid = Environment.ProcessId;
        string procName = Process.GetCurrentProcess().ProcessName;
        foreach (var p in Process.GetProcessesByName(procName))
        {
            if (p.Id == myPid) continue;
            try
            {
                p.Kill(entireProcessTree: true);
                p.WaitForExit(1500);
            }
            catch { }
        }

        try { _mutex.Dispose(); } catch { }
        _mutex = new Mutex(true, MutexName, out _);
        return true;
    }

    private static string TrySignalExistingInstance(string command, int timeoutMs)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut);
            client.Connect(timeoutMs);
            using var sw = new StreamWriter(client, leaveOpen: true) { AutoFlush = true };
            using var sr = new StreamReader(client, leaveOpen: true);
            sw.WriteLine(command);
            var ackTask = sr.ReadLineAsync();
            if (ackTask.Wait(timeoutMs))
            {
                return ackTask.Result ?? "EMPTY";
            }
            return "TIMEOUT";
        }
        catch (Exception ex)
        {
            ConfigService.Log("IPC client signal error: " + ex.Message);
            return "ERROR";
        }
    }

    private void StartIpcServer()
    {
        _ipcCts = new CancellationTokenSource();
        var ct = _ipcCts.Token;
        Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var ps = new PipeSecurity();
                    var userSid = WindowsIdentity.GetCurrent().User;
                    if (userSid != null)
                        ps.AddAccessRule(new PipeAccessRule(userSid, PipeAccessRights.FullControl, AccessControlType.Allow));
                    ps.AddAccessRule(new PipeAccessRule(
                        new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                        PipeAccessRights.FullControl,
                        AccessControlType.Allow));

                    using var server = NamedPipeServerStreamAcl.Create(
                        PipeName,
                        PipeDirection.InOut,
                        4,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous,
                        0,
                        0,
                        ps);

                    await server.WaitForConnectionAsync(ct);
                    using var sr = new StreamReader(server, leaveOpen: true);
                    using var sw = new StreamWriter(server, leaveOpen: true) { AutoFlush = true };
                    var cmd = (await sr.ReadLineAsync(ct))?.Trim() ?? "";
                    if (cmd.StartsWith("SHOW", StringComparison.OrdinalIgnoreCase))
                    {
                        string? callerDesk = null;
                        int sep = cmd.IndexOf('|');
                        if (sep >= 0 && sep + 1 < cmd.Length) callerDesk = cmd[(sep + 1)..].Trim();

                        if (!string.IsNullOrEmpty(callerDesk)
                            && !string.Equals(callerDesk, _uiDesktopName, StringComparison.OrdinalIgnoreCase))
                        {
                            await sw.WriteLineAsync("MISMATCH");
                            ExitToolkit();
                            break;
                        }

                        bool shown = await ShowOrActivateMainWindowAndVerifyAsync(2200);
                        await sw.WriteLineAsync(shown ? "OK" : "ERR");
                    }
                    else if (string.Equals(cmd, "EXIT", StringComparison.OrdinalIgnoreCase))
                    {
                        await sw.WriteLineAsync("OK");
                        ExitToolkit();
                        break;
                    }
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    ConfigService.Log("IPC server loop error: " + ex.Message);
                    await Task.Delay(300, ct);
                }
            }
        }, ct);
    }

    public void ReloadHotkeys() => _hotkeys?.ReloadHotkeys();
    public void PauseHotkeys(bool paused) => _hotkeys?.PauseHotkeys(paused);
    public void NotifyAutomationRulesChanged() => _automation?.RefreshRulesState();
    public void NotifyLockKeyOsdChanged() => _hotkeys?.RefreshLockKeyMonitor();
    public HotkeyService? HotkeyServiceInstance => _hotkeys;

    private UpdateWindow? _updateWindow;

    public void ShowUpdateDialog(AppUpdateInfo info)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (_updateWindow is { IsVisible: true })
            {
                _updateWindow.Activate();
                return;
            }
            _updateWindow = new UpdateWindow(info);
            _updateWindow.Closed += (_, _) => _updateWindow = null;
            _updateWindow.Show();
            _updateWindow.Activate();
        });
    }

    private void ScheduleStartupUpdateCheck()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(2200);
                var res = await UpdateService.CheckForUpdateAsync();
                if (res.Success && res.HasUpdate && res.Info != null)
                {
                    ShowUpdateDialog(res.Info);
                }
            }
            catch (Exception ex)
            {
                ConfigService.Log("Startup update check skipped: " + ex.Message);
            }
        });
    }

    public void ShowOrActivateMainWindow()
    {
        if (Dispatcher.CheckAccess())
        {
            ShowOrActivateMainWindowSync();
            return;
        }
        Dispatcher.InvokeAsync(ShowOrActivateMainWindowSync, System.Windows.Threading.DispatcherPriority.Send);
    }

    public bool ShowOrActivateMainWindowImmediate()
    {
        if (Dispatcher.CheckAccess())
        {
            return ShowOrActivateMainWindowSync();
        }
        return ShowOrActivateMainWindowAndVerifyAsync(2000).GetAwaiter().GetResult();
    }

    private bool ShowOrActivateMainWindowSync()
    {
        try
        {
            AllowSetForegroundWindow(-1);
            SetEfficiencyMode(false);
            ToolkitRuntime.Instance.SetBackgroundSuspended(false);
            if (_mainWindow == null || _mainWindow.IsClosed)
            {
                _mainWindow = new MainWindow();
                _mainWindow.Closed += (_, _) => _mainWindow = null;
            }
            if (_mainWindow.WindowState == WindowState.Minimized)
                _mainWindow.WindowState = WindowState.Normal;
            if (!_mainWindow.IsVisible)
                _mainWindow.Show();
            _mainWindow.ForceBringToForeground();
            return _mainWindow.IsVisible;
        }
        catch (InvalidOperationException)
        {
            _mainWindow = new MainWindow();
            _mainWindow.Closed += (_, _) => _mainWindow = null;
            _mainWindow.Show();
            _mainWindow.ForceBringToForeground();
            return _mainWindow.IsVisible;
        }
        catch (Exception ex)
        {
            ConfigService.Log("ShowOrActivateMainWindow error: " + ex);
            return false;
        }
    }

    private async Task<bool> ShowOrActivateMainWindowAndVerifyAsync(int timeoutMs)
    {
        try
        {
            var op = Dispatcher.InvokeAsync(ShowOrActivateMainWindowSync, System.Windows.Threading.DispatcherPriority.Send);
            return await op.Task.WaitAsync(TimeSpan.FromMilliseconds(timeoutMs));
        }
        catch (Exception ex)
        {
            ConfigService.Log("ShowOrActivateMainWindowAndVerify error: " + ex.Message);
            return false;
        }
    }

    public void ReleaseHiddenWindowForTray()
    {
        Dispatcher.BeginInvoke(() =>
        {
            try
            {
                if (_mainWindow != null && !_mainWindow.IsClosed && _mainWindow.IsVisible)
                {
                    return;
                }
                ToolkitRuntime.Instance.SetBackgroundSuspended(true);
                if (_mainWindow != null && !_mainWindow.IsClosed && !_mainWindow.IsVisible)
                {
                    _mainWindow.ForceClose();
                    _mainWindow = null;
                }
            }
            catch { _mainWindow = null; }

            ToolkitRuntime.Instance.ReleaseBackgroundResources();
            SetEfficiencyMode(true);
            TrimProcessWorkingSet();

            // Second settle pass after any in-flight ThreadPool hardware call finishes
            _ = Task.Run(async () =>
            {
                await Task.Delay(800);
                TrimBackgroundMemoryIfNoMainWindow();
            });
        });
    }

    public void TrimBackgroundMemoryIfNoMainWindow()
    {
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, () =>
        {
            if (_mainWindow == null || _mainWindow.IsClosed || !_mainWindow.IsVisible)
            {
                ToolkitRuntime.Instance.SetBackgroundSuspended(true);
                SetEfficiencyMode(true);
                TrimProcessWorkingSet();
            }
        });
    }

    private static void SetEfficiencyMode(bool enable)
    {
        try
        {
            var state = new PROCESS_POWER_THROTTLING_STATE
            {
                Version = 1,
                ControlMask = ProcessPowerThrottlingExecutionSpeed,
                StateMask = enable ? ProcessPowerThrottlingExecutionSpeed : 0
            };
            SetProcessInformation(GetCurrentProcess(), ProcessPowerThrottlingClass, ref state, Marshal.SizeOf<PROCESS_POWER_THROTTLING_STATE>());
        }
        catch { }
    }

    private static void TrimProcessWorkingSet()
    {
        try
        {
            GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            using var p = Process.GetCurrentProcess();
            EmptyWorkingSet(p.Handle);
        }
        catch { }
    }

    public void ExitToolkit()
    {
        Dispatcher.BeginInvoke(() =>
        {
            try { _ipcCts?.Cancel(); } catch { }
            try { _mutex?.ReleaseMutex(); _mutex?.Dispose(); _mutex = null; } catch { }
            try { _automation?.Dispose(); } catch { }
            try { _hotkeys?.Dispose(); } catch { }
            try { _tray?.Dispose(); } catch { }
            try { _mainWindow?.ForceClose(); } catch { }
            try { ToolkitRuntime.Instance.Dispose(); } catch { }
            Shutdown(0);
        });
    }
}
