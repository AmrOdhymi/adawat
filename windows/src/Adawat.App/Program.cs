using System.ComponentModel;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Markup;
using Adawat.App.Wheel;
using Adawat.Core;
using Adawat.Core.Firewall;
using Microsoft.Win32.SafeHandles;

namespace Adawat.App;

public static class Program
{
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
        if (!AcquireSingleInstance(single, restart ? TimeSpan.FromSeconds(60) : TimeSpan.Zero)) return 0;
        try
        {
            var main = new AdawatApp();
            return main.Run();
        }
        finally
        {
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
            using var networkEtw = new NetworkEtwSession();

            while (true)
            {
                var line = reader.ReadLine();
                if (line is null) break;

                FirewallResponse response;
                try
                {
                    var request = JsonSerializer.Deserialize<FirewallRequest>(line, FirewallManager.LineJson)
                                  ?? throw new JsonException("The firewall request is empty.");
                    var action = (request.Action ?? "").Trim();
                    if (string.Equals(action, "shutdown", StringComparison.OrdinalIgnoreCase)) break;
                    if (string.Equals(action, "network-advanced-start", StringComparison.OrdinalIgnoreCase))
                    {
                        var started = networkEtw.Start(out var error);
                        Log.Write($"firewall helper: advanced mode start={started} {error}");
                        response = new FirewallResponse
                        {
                            Success = started,
                            NetworkAdvanced = started && networkEtw.IsRunning,
                            Message = started
                                ? "Advanced mode on: measuring TCP and UDP traffic for every program."
                                : error,
                        };
                    }
                    else if (string.Equals(action, "network-advanced-stop", StringComparison.OrdinalIgnoreCase))
                    {
                        networkEtw.Stop();
                        Log.Write("firewall helper: advanced mode stopped");
                        response = new FirewallResponse
                        {
                            Success = true,
                            NetworkAdvanced = false,
                            Message = "Advanced mode off: measuring TCP connections only.",
                        };
                    }
                    else if (string.Equals(action, "network-rates", StringComparison.OrdinalIgnoreCase))
                    {
                        var running = networkEtw.IsRunning;
                        response = new FirewallResponse
                        {
                            Success = true,
                            NetworkAdvanced = running,
                            NetworkCounters = running ? networkEtw.Snapshot().ToList() : [],
                            Message = running ? "" : "Advanced mode is not running.",
                        };
                    }
                    else
                    {
                        response = FirewallManager.Execute(request);
                    }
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
    /// Creates the helper pipe with an explicit DACL that grants the real user SID (not the
    /// elevated token's default owner, BUILTIN\Administrators) and labels the pipe Medium with
    /// no-write-up. PipeOptions.CurrentUserOnly uses the token owner, which under UAC is the
    /// Administrators group, so a normal Medium-integrity Adawat gets access denied on connect.
    /// The pipe name carries a random nonce chosen by the UI, so unrelated processes cannot squat
    /// on it. The Medium label also stops Low-integrity processes of the same user from driving
    /// elevated firewall changes while allowing the Medium-integrity UI.
    /// </summary>
    private static NamedPipeServerStream CreateFirewallPipe(string pipeName)
    {
        var sid = WindowsIdentity.GetCurrent().User?.Value;
        if (string.IsNullOrWhiteSpace(sid))
            throw new InvalidOperationException("The current user SID is unavailable.");
        var sddl = $"O:{sid}D:P(A;;0x1f019f;;;{sid})S:(ML;;NW;;;ME)";
        if (!ConvertStringSecurityDescriptorToSecurityDescriptorW(sddl, 1, out var descriptor, out _))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not build the firewall pipe security descriptor.");
        try
        {
            var attributes = new SecurityAttributes
            {
                Length = Marshal.SizeOf<SecurityAttributes>(),
                SecurityDescriptor = descriptor,
                InheritHandle = false,
            };
            var handle = CreateNamedPipeW(
                @"\\.\pipe\" + pipeName,
                PipeAccessDuplex | FileFlagOverlapped | FileFlagFirstPipeInstance,
                PipeTypeByte | PipeRejectRemoteClients,
                1, 4096, 4096, 0, ref attributes);
            if (handle == new IntPtr(-1))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not create the firewall helper pipe.");
            var safe = new SafePipeHandle(handle, ownsHandle: true);
            try
            {
                return new NamedPipeServerStream(PipeDirection.InOut, isAsync: true, isConnected: false, safe);
            }
            catch
            {
                safe.Dispose();
                throw;
            }
        }
        finally
        {
            LocalFree(descriptor);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SecurityAttributes
    {
        public int Length;
        public IntPtr SecurityDescriptor;
        [MarshalAs(UnmanagedType.Bool)]
        public bool InheritHandle;
    }

    private const uint PipeAccessDuplex = 0x00000003;
    private const uint FileFlagFirstPipeInstance = 0x00080000;
    private const uint FileFlagOverlapped = 0x40000000;
    private const uint PipeTypeByte = 0x00000000;
    private const uint PipeRejectRemoteClients = 0x00000008;

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(string sddl, uint revision, out IntPtr descriptor, out uint size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateNamedPipeW(
        string name, uint openMode, uint pipeMode, uint maxInstances,
        uint outBufferSize, uint inBufferSize, uint defaultTimeOut, ref SecurityAttributes securityAttributes);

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
        Adawat.Core.Documents.WebView2Runtime.Progress = text =>
            Dispatcher.BeginInvoke(() => Hud.Shared.ShowMessage(text, Hud.Style.Working));
        // Adawat itself stays unelevated so drag and drop keeps working. Firewall changes run in
        // the separate elevated helper, started only when the user presses Grant access in
        // Network Programs; it then stays alive for the session so blocking asks for UAC once.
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
        FileActions.BluetoothHandler = files => Dispatcher.Invoke<Task>(() => BluetoothSender.SendFilesAsync(files));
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
        Step("screen recorder", ScreenRecording.Shutdown);
        Step("floats", Floats.CloseAll);
        Step("quick wheel", Wheel.QuickWheel.Shutdown);
        Step("taskbar strip", TaskbarMonitor.Stop);
        Step("alert monitor", AlertMonitor.Stop);
        Step("auto backup", AutoBackup.Stop);
        Step("webview2", () => Adawat.Core.Documents.WebView2Runtime.Progress = null);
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
        Step("firewall status", FirewallStatusCache.Stop);
        Step("storage monitor", StorageMonitor.Stop);
        Step("system monitor", SystemMonitor.Stop);
        Step("advanced traffic", NetworkEtwClient.Shutdown);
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
