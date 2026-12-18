using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Markup;
using Adawat.App.Wheel;
using Adawat.Core;
using Adawat.Core.Firewall;

namespace Adawat.App;

public static class Program
{
    private const string ElevationRequestEventName = @"Local\Adawat.ElevationRequest";

    [STAThread]
    public static int Main(string[] args)
    {
        // The elevated sensor helper has no UI, no single-instance mutex and no WPF application.
        if (args.Length > 0 && args[0] == "--sensor-helper") return SensorHelperRuntime.Run(args);
        // The persistent firewall helper stays alive while Adawat runs and answers on a named pipe.
        if (args.Length > 0 && args[0] == FirewallManager.HelperServerArgument) return RunFirewallHelperServer(args);
        // Firewall changes can also run in a short-lived elevated copy and answer through temp files.
        if (args.Length > 0 && args[0] == FirewallManager.HelperArgument) return RunFirewallHelper(args);

        // Test and documentation modes render a window to a picture and exit; they never touch the running app.
        if (args.Length > 0 && args[0].StartsWith("--snapshot"))
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            return Snapshots.Run(app, args);
        }
        var restart = args.Any(arg => string.Equals(arg, AppRestart.Argument, StringComparison.OrdinalIgnoreCase));
        using var single = new Mutex(false, SensorHelper.InstanceMutexName);
        // A restarted instance waits briefly for the previous process to release the single-instance mutex.
        var acquired = AcquireSingleInstance(single, restart ? TimeSpan.FromSeconds(60) : TimeSpan.Zero);

        // Windows lets a user choose "Run as administrator" while Adawat is already running in the
        // tray. Without a handoff that elevated copy would hit the single-instance mutex and exit
        // silently, so the user would see nothing happen. Ask the running copy to close, wait for
        // the mutex, and let the elevated copy take over.
        EventWaitHandle? elevationRequest = null;
        if (!acquired && !restart && FirewallManager.IsElevated())
        {
            var proceed = MessageBox.Show(
                "Adawat is already running. Close it and restart as administrator?\n\nWindows blocks dragging files from Explorer into an elevated app. Firewall blocking normally works without elevating the whole app by approving the helper once.",
                "Adawat", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.Yes);
            if (proceed != MessageBoxResult.Yes)
            {
                Log.Write("elevation: user cancelled the running-copy handoff");
                return 0;
            }
            try
            {
                elevationRequest = new EventWaitHandle(false, EventResetMode.ManualReset, ElevationRequestEventName);
                for (var attempt = 0; attempt < 40 && !acquired; attempt++)
                {
                    elevationRequest.Set();
                    acquired = AcquireSingleInstance(single, TimeSpan.FromMilliseconds(500));
                }
                Log.Write(acquired
                    ? "elevation: running copy handed over to the elevated instance"
                    : "elevation: running copy did not exit in time");
            }
            catch (Exception e)
            {
                Log.Write($"elevation: handoff failed: {e.Message}");
            }
        }

        if (!acquired)
        {
            if (elevationRequest is not null)
            {
                try { elevationRequest.Reset(); } catch (Exception) { }
                elevationRequest.Dispose();
            }
            if (!restart && FirewallManager.IsElevated())
                MessageBox.Show(
                    "Adawat is already running. Close it from the tray, then try running as administrator again.",
                    "Adawat", MessageBoxButton.OK, MessageBoxImage.Information);
            return 0;
        }

        try
        {
            // Clear a request left by an earlier attempt; then let a new elevated copy ask this
            // instance to close. Registering before Run() also catches a request that arrived
            // while the window was starting.
            elevationRequest ??= new EventWaitHandle(false, EventResetMode.ManualReset, ElevationRequestEventName);
            elevationRequest.Reset();
            var main = new AdawatApp();
            var registration = ThreadPool.RegisterWaitForSingleObject(
                elevationRequest,
                (_, _) =>
                {
                    try { main.Dispatcher.BeginInvoke(new Action(() => main.Shutdown())); }
                    catch (Exception) { }
                },
                null, Timeout.Infinite, executeOnlyOnce: true);
            try
            {
                return main.Run();
            }
            finally
            {
                registration.Unregister(null);
            }
        }
        finally
        {
            elevationRequest?.Dispose();
            try { single.ReleaseMutex(); } catch (ApplicationException) { }
        }
    }

    private static int RunFirewallHelper(string[] args)
    {
        if (args.Length < 3)
        {
            Console.Error.WriteLine("usage: Adawat --firewall-helper <request.json> <response.json>");
            return 2;
        }
        try
        {
            var response = Adawat.Core.Firewall.FirewallManager.ExecuteRequestFile(args[1]);
            Adawat.Core.Firewall.FirewallManager.WriteResponseFile(args[2], response);
            return response.Success ? 0 : 1;
        }
        catch (Exception e)
        {
            try
            {
                Adawat.Core.Firewall.FirewallManager.WriteResponseFile(args[2], new Adawat.Core.Firewall.FirewallResponse
                {
                    Success = false,
                    Message = e.Message,
                });
            }
            catch { }
            return 1;
        }
    }

    private static int RunFirewallHelperServer(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("usage: Adawat --firewall-helper-server <pipe-name>");
            return 2;
        }

        try
        {
            Log.Write($"firewall helper: server starting (elevated={FirewallManager.IsElevated()}) pipe={args[1]}");
            using var server = CreateFirewallPipe(args[1]);

            // If the UI never connects (for example the user closes Adawat while UAC is pending),
            // do not leave an elevated process waiting forever.
            if (!server.WaitForConnectionAsync().Wait(TimeSpan.FromSeconds(30)))
            {
                Log.Write("firewall helper: no UI connected within 30 seconds");
                return 0;
            }
            Log.Write("firewall helper: UI connected");

            using var reader = new StreamReader(server, new UTF8Encoding(false), false, 4096, leaveOpen: true);
            using var writer = new StreamWriter(server, new UTF8Encoding(false), 4096, leaveOpen: true)
            {
                AutoFlush = true,
                NewLine = "\n",
            };

            while (true)
            {
                var line = reader.ReadLine();
                if (line is null) break;

                FirewallResponse response;
                try
                {
                    var request = JsonSerializer.Deserialize<FirewallRequest>(line, FirewallManager.LineJson)
                                  ?? throw new JsonException("The firewall request is empty.");
                    if (string.Equals((request.Action ?? "").Trim(), "shutdown", StringComparison.OrdinalIgnoreCase)) break;
                    response = FirewallManager.Execute(request);
                }
                catch (JsonException)
                {
                    response = new FirewallResponse { Success = false, Message = "The firewall request could not be read." };
                }
                catch (Exception e)
                {
                    response = new FirewallResponse { Success = false, Message = e.Message };
                }
                writer.WriteLine(JsonSerializer.Serialize(response, FirewallManager.LineJson));
            }
            Log.Write("firewall helper: server stopped");
            return 0;
        }
        catch (Exception e)
        {
            Log.Write($"firewall helper: server failed: {e}");
            Console.Error.WriteLine(e);
            return 1;
        }
    }

    /// <summary>
    /// The elevated helper creates this pipe with CurrentUserOnly so the normal app (same user,
    /// Medium integrity) can connect while other users cannot. The pipe name carries a random
    /// nonce chosen by the UI, so an unrelated process cannot squat on a predictable name.
    /// A pipe gets no explicit mandatory label by default; label it Medium (no-write-up) so a
    /// Low-integrity process of the same user cannot drive elevated firewall changes, while the
    /// Medium-integrity UI still can. If labelling fails the pipe still works for the same user.
    /// </summary>
    private static NamedPipeServerStream CreateFirewallPipe(string pipeName)
    {
        var server = new NamedPipeServerStream(
            pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.CurrentUserOnly | PipeOptions.Asynchronous);
        try
        {
            if (ConvertStringSecurityDescriptorToSecurityDescriptorW("S:(ML;;NW;;;ME)", 1, out var descriptor, out _))
            {
                try
                {
                    if (GetSecurityDescriptorSacl(descriptor, out _, out var sacl, out _))
                    {
                        var result = SetSecurityInfo(
                            server.SafePipeHandle.DangerousGetHandle(), SealKernelObject, LabelSecurityInformation,
                            IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, sacl);
                        if (result != 0) Console.Error.WriteLine($"firewall pipe label failed: {result}");
                    }
                }
                finally { LocalFree(descriptor); }
            }
            else
            {
                Console.Error.WriteLine($"firewall pipe label SDDL failed: {Marshal.GetLastWin32Error()}");
            }
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"firewall pipe label error: {e.Message}");
        }
        return server;
    }

    private const int SealKernelObject = 6;
    private const uint LabelSecurityInformation = 0x10;

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(string sddl, uint revision, out IntPtr descriptor, out uint size);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool GetSecurityDescriptorSacl(IntPtr descriptor, out bool present, out IntPtr sacl, out bool defaulted);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern uint SetSecurityInfo(IntPtr handle, int objectType, uint securityInfo, IntPtr owner, IntPtr group, IntPtr dacl, IntPtr sacl);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr memory);

    private static bool AcquireSingleInstance(Mutex mutex, TimeSpan wait)
    {
        var deadline = DateTime.UtcNow + wait;
        while (true)
        {
            try
            {
                var remaining = deadline - DateTime.UtcNow;
                if (mutex.WaitOne(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero)) return true;
            }
            catch (AbandonedMutexException) { return true; }
            if (DateTime.UtcNow >= deadline) return false;
        }
    }
}

/// <summary>The taskbar app: watches drags, shows the wheel, and owns the taskbar strip, Floats and tool windows.</summary>
public sealed class AdawatApp : Application
{
    private readonly DragMonitor _drags = new();
    private WheelWindow? _wheel;

    /// <summary>The drag wheel, shared with the taskbar strip for file drops.</summary>
    public static WheelWindow? SharedWheel { get; private set; }

    public AdawatApp()
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        DispatcherUnhandledException += (_, e) =>
        {
            Log.Write($"unhandled: {e.Exception}");
            Hud.Shared.ShowMessage(e.Exception.Message, Hud.Style.Failure);
            e.Handled = true;
        };
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("en-US")));
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Log.Write($"started {typeof(AdawatApp).Assembly.GetName().Version} on {Environment.OSVersion}");
        Theme.ApplyFromSettings();
        UI.InstallThemeResources();
        // Ask for administrator rights once at startup and keep the short-lived helper alive for
        // the whole session, so blocking a program never asks for UAC again. Run it on the UI
        // dispatcher once startup is idle so the consent prompt has a foreground owner. Tests and
        // snapshots use their own profile and skip this prompt.
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ADAWAT_PROFILE_DIR")))
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,
                new Action(() => _ = FirewallClient.WarmUpAsync(interactive: true)));
        NetworkMonitor.Start();
        SystemMonitor.Start();
        SensorHelper.StartIfEnabled();
        _wheel = new WheelWindow();
        SharedWheel = _wheel;
        _drags.IsWheelActive = () => _wheel?.IsWheelShown == true;
        _drags.WheelTurned += delta => _wheel?.WheelTurned(delta);
        _drags.KeyDuringDrag += (key, point) =>
        {
            var settings = Settings.Current;
            WheelMode? mode = key == settings.ConvertKey ? WheelMode.Convert : key == settings.ToolsKey ? WheelMode.Tools : key == settings.ActionsKey ? WheelMode.Actions : null;
            if (mode is { } m)
            {
                if (_wheel.IsWheelShown && _wheel.Mode == m)
                {
                    _wheel.HideWheel();
                }
                else
                {
                    settings.LastWheelMode = m;
                    settings.Save();
                    _wheel.Show(m, point);
                }
            }
        };
        _drags.DragEnded += () =>
        {
            // The drop handler runs before the button-up is seen; a short delay lets it finish first.
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            timer.Tick += (_, _) => { timer.Stop(); if (!Native.IsDown(Native.VK_LBUTTON)) _wheel.EndDrag(); };
            timer.Start();
        };
        _drags.Start();
        FileActions.FloatHandler = files => { Floats.Create(files); return Task.CompletedTask; };
        FileActions.ShareHandler = files => { Dispatcher.Invoke(() => ShareUI.Share(files)); return Task.CompletedTask; };
        FileActions.ChooseFolder = files => Task.FromResult(Dispatcher.Invoke(() =>
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog { Title = L10n.T($"Choose where to move {(files.Count == 1 ? Path.GetFileName(files[0]) : L10n.T($"{files.Count} items"))}") };
            return dialog.ShowDialog() == true ? dialog.FolderName : null;
        }));
        GlobalHotkeys.Start();
        TaskbarMonitor.Refresh();
        SensorOverlay.Refresh();
        AlertMonitor.Start();
        AutoBackup.Start();
        if (!Settings.Current.HasSeenWelcome) WelcomeWindow.Present();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // One failure must never leave a helper, timer or global hook alive after Adawat closes.
        Step("floats", Floats.CloseAll);
        Step("quick wheel", Wheel.QuickWheel.Shutdown);
        Step("taskbar strip", TaskbarMonitor.Stop);
        Step("alert monitor", AlertMonitor.Stop);
        Step("auto backup", AutoBackup.Stop);
        Step("alert notifier", AlertNotifier.Shutdown);
        Step("sensor overlay", SensorOverlay.Stop);
        Step("music", MusicPlayer.Shutdown);
        Step("translation", Adawat.Core.Translation.TranslationRuntime.Shutdown);
        Step("wheel settings", () => _wheel?.FlushSettings());
        Step("wheel window", () =>
        {
            if (_wheel is { } wheel) WindowLifecycle.CloseOnce(wheel);
        });
        SharedWheel = null;
        Step("global hotkeys", GlobalHotkeys.Stop);
        Step("network monitor", NetworkMonitor.Stop);
        Step("storage monitor", StorageMonitor.Stop);
        Step("system monitor", SystemMonitor.Stop);
        Step("firewall helper", FirewallClient.Shutdown);
        // Stops the elevated helper, PresentMon and the running logon-task instance before the UI
        // process goes away; the task definition stays for the next logon.
        Step("sensor helper", SensorHelper.ShutdownForAppExit);
        Step("sensor bridge", SensorBridge.Stop);
        Step("drag hook", _drags.Dispose);
        base.OnExit(e);
    }

    private static void Step(string name, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Log.Write($"shutdown: {name} failed: {ex.Message}");
        }
    }
}
