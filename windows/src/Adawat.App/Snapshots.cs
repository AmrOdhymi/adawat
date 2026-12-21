using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Adawat.App;

/// <summary>
/// Renders windows to PNG for checking builds and for the documentation, without showing them:
///   Adawat.exe --snapshot-window &lt;name|taskbar&gt; &lt;out.png&gt; [files…]
///   Adawat.exe --snapshot-wheel &lt;convert|tools|actions&gt; &lt;out.png&gt; &lt;files…&gt; [hovered index]
///   Adawat.exe --snapshot-menu &lt;name&gt; &lt;out.png&gt;   (the name is ignored; there is one menu)
///   Adawat.exe --snapshot-taskbar-live [seconds]   (installs the strip for a live screenshot)
/// </summary>
public static class Snapshots
{
    public static int Run(Application app, string[] args)
    {
        var code = 1;
        app.Startup += (_, _) =>
        {
            try { code = Render(args); }
            catch (Exception e) { Console.Error.WriteLine(e); code = 1; }
            app.Shutdown(code);
        };
        app.Run();
        return code;
    }

    private static int Render(string[] args)
    {
        if (args.Length >= 2 && args[0] == "--snapshot-taskbar-live")
        {
            Theme.ApplyFromSettings();
            UI.InstallThemeResources();
            TaskbarMonitor.Refresh();
            Pump(TimeSpan.FromSeconds(args.Length > 1 && double.TryParse(args[1], out var seconds) ? seconds : 5));
            TaskbarMonitor.Stop();
            return 0;
        }
        if (args.Length < 3) return 2;
        Theme.ApplyFromSettings();
        UI.InstallThemeResources();
        FrameworkElement? element = null;
        Window? window = null;
        if (args[0] == "--snapshot-window")
        {
            var name = args[1];
            var files = args.Skip(3).Select(Path.GetFullPath).ToList();
            if (name == "taskbar") element = TaskbarMonitor.Preview();
            else if (name == "taskbar-dock") element = TaskbarMonitor.Preview(Core.TaskbarLayout.UnifiedDock);
            else if (name == "taskbar-dock-scrolled") element = TaskbarMonitor.Preview(Core.TaskbarLayout.UnifiedDock, 0.55);
            else if (name == "taskbar-glyph") element = TaskbarMonitor.Preview(Core.TaskbarLayout.GlyphPills);
            else if (name == "taskbar-glyph-scrolled") element = TaskbarMonitor.Preview(Core.TaskbarLayout.GlyphPills, 0.55);
            else if (name == "taskbar-focus") element = TaskbarMonitor.Preview(Core.TaskbarLayout.SmartFocus);
            else if (name == "taskbar-focus-panel") element = TaskbarMonitor.PreviewFocusPanel();
            else if (name == "taskbar-network-panel") element = TaskbarMonitor.PreviewNetworkPanel();
            else if (name == "sensor-popup") element = SensorPopup.Preview();
            else if (name == "live-box") element = LiveTranslateBoxWindow.Preview();
            else if (name == "region-translation") element = RegionTranslateWindow.Preview();
            else if (name == "screen-translate-modes") element = ScreenTranslateOverlayWindow.PreviewChooser();
            else if (name == "sensor-overlay") element = SensorOverlay.Preview();
            else if (name == "alert-toast") element = AlertToast.Preview();
            else if (name == "quick-wheel") element = Wheel.QuickWheelWindow.Make();
            else if (name == "quick-wheel-hover") element = Wheel.QuickWheelWindow.Make(11);
            else if (name == "quick-wheel-hover-spell") element = Wheel.QuickWheelWindow.Make(12);
            else if (name == "quick-wheel-hover-color") element = Wheel.QuickWheelWindow.Make(13);
            else if (name == "color-picker") element = ColorPickerOverlayWindow.MakePreview();
            else window = name switch
            {
                "welcome0" or "welcome1" or "welcome2" or "welcome3" => WelcomeWindow.Make(name[^1] - '0'),
                "settings" => SettingsWindow.Make(),
                "settings-taskbar" => SettingsWindow.Make(4),
                "settings-alerts" => SettingsWindow.Make(6),
                "settings-network" => SettingsWindow.Make(7),
                "settings-tools" => SettingsWindow.Make(3),
                "settings-translation" => SettingsWindow.Make(10),
                "settings-backup" => SettingsWindow.Make(11),
                "settings-order" => SettingsWindow.Make(5),
                "translation" => TranslationWindow.Make(),
                "spellcheck" => SpellCheckWindow.Make(),
                "spellcheck-dictionaries" => SpellCheckDictionariesWindow.Make(),
                "network" => NetworkWindow.Make(),
                "network-programs" => NetworkProgramsWindow.Make(),
                "music" => MusicWindow.Make(),
                "recorder" => ScreenRecorderWindow.MakePreview(),
                "image-editor-annotate" or "image-editor-redact" or "image-editor-crop" or "image-editor-background" =>
                    Windows.ImageEditorWindow.Make(files, name["image-editor-".Length..] switch
                    {
                        "annotate" => Windows.EditorTab.Annotate,
                        "redact" => Windows.EditorTab.Redact,
                        "crop" => Windows.EditorTab.Crop,
                        _ => Windows.EditorTab.Background,
                    }),
                _ => ToolWindows.Make(name, files),
            };
            if (window == null && element == null) { Console.Error.WriteLine($"No window {name}. Known: {string.Join(" ", ToolWindows.Names)}"); return 2; }
        }
        else if (args[0] == "--snapshot-wheel")
        {
            var mode = Enum.Parse<Core.WheelMode>(args[1], true);
            var files = args.Skip(3).Where(a => !int.TryParse(a, out _)).Select(Path.GetFullPath).ToList();
            int? hovered = args.Skip(3).Select(a => int.TryParse(a, out var i) ? i : (int?)null).FirstOrDefault(i => i != null);
            element = Wheel.WheelPreview.Make(mode, files, hovered);
        }
        else if (args[0] == "--snapshot-menu")
        {
            // Lays the shared menu out without opening a popup window, so the labels can be
            // checked for clipping the same way a user sees them.
            var menu = Tray.AppMenu();
            menu.ApplyTemplate();
            menu.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            menu.Arrange(new Rect(new Point(), menu.DesiredSize));
            element = menu;
        }
        if (window != null)
        {
            window.ShowActivated = false;
            window.Left = -20000;
            window.Show();
            element = (FrameworkElement)window.Content;
            Pump(TimeSpan.FromSeconds(2.5));
        }
        if (element == null) return 2;
        // A shown window is already laid out at its own width; a loose element is measured to fit its content.
        if (window == null)
        {
            element.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            element.Arrange(new Rect(element.DesiredSize));
        }
        element.UpdateLayout();
        var width = (int)Math.Ceiling(window?.ActualWidth ?? element.ActualWidth);
        var height = (int)Math.Ceiling(window?.ActualHeight ?? element.ActualHeight);
        var bitmap = new RenderTargetBitmap(width * 2, height * 2, 192, 192, PixelFormats.Pbgra32);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(window?.Background ?? Brushes.Transparent, null, new Rect(0, 0, width, height));
            // A right-to-left window is mirrored where it meets the screen, so its content alone draws the other way round.
            var mirrored = window?.FlowDirection == FlowDirection.RightToLeft;
            if (mirrored) dc.PushTransform(new ScaleTransform(-1, 1, width / 2.0, 0));
            dc.DrawRectangle(new VisualBrush(element), null, new Rect(0, 0, width, height));
            if (mirrored) dc.Pop();
        }
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var stream = File.Create(args[2])) encoder.Save(stream);
        Console.WriteLine(Path.GetFullPath(args[2]));
        window?.Close();
        return 0;
    }

    /// <summary>Lets layout, image loading and background work settle.</summary>
    public static void Pump(TimeSpan time)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = time };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }
}
