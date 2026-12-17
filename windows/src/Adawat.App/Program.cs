using System.Windows;
using System.Windows.Markup;
using Adawat.App.Wheel;
using Adawat.Core;

namespace Adawat.App;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // The elevated sensor helper has no UI, no single-instance mutex and no WPF application.
        if (args.Length > 0 && args[0] == "--sensor-helper") return SensorHelperRuntime.Run(args);
        // Firewall changes run in a short-lived elevated copy and answer through temp files.
        if (args.Length > 0 && args[0] == Adawat.Core.Firewall.FirewallManager.HelperArgument) return RunFirewallHelper(args);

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
