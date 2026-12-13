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
        // Test and documentation modes render a window to a picture and exit; they never touch the running app.
        if (args.Length > 0 && args[0].StartsWith("--snapshot"))
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            return Snapshots.Run(app, args);
        }
        using var single = new Mutex(true, "Local\\Adawat.SingleInstance", out var first);
        if (!first) return 0;
        var main = new AdawatApp();
        return main.Run();
    }
}

/// <summary>The tray app: watches drags, shows the wheel, and owns the tray icon, Floats and tool windows.</summary>
public sealed class AdawatApp : Application
{
    private readonly DragMonitor _drags = new();
    private WheelWindow? _wheel;
    private Tray? _tray;

    /// <summary>The drag wheel, shared with the taskbar readout for file drops.</summary>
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
        _tray = new Tray();
        GlobalHotkeys.Start();
        TaskbarMonitor.Refresh();
        if (!Settings.Current.HasSeenWelcome) WelcomeWindow.Present();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        TaskbarMonitor.Stop(restoreTray: false);
        _wheel?.FlushSettings();
        SharedWheel = null;
        GlobalHotkeys.Stop();
        NetworkMonitor.Stop();
        _drags.Dispose();
        _tray?.Dispose();
        base.OnExit(e);
    }
}
