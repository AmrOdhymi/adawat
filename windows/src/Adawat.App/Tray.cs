using System.Windows;
using System.Windows.Controls;
using Adawat.App.Wheel;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// The one menu the app has. There is no notification-area icon any more: the accent dot in the
/// taskbar strip is the only entrance, and it builds this same list.
/// </summary>
public static class Tray
{
    public static string Key(ModifierKey key) => key switch { ModifierKey.Shift => "Shift", ModifierKey.Ctrl => "Ctrl", ModifierKey.Alt => "Alt", _ => "—" };

    /// <summary>
    /// The menu shared by the dot and the rest of the strip. Widget switches live here so the
    /// taskbar strip can be rearranged without opening Settings.
    /// </summary>
    internal static ContextMenu AppMenu()
    {
        var menu = UI.Menu();
        var tools = UI.MenuSubmenu("Tools", "\uE90F");
        tools.Items.Add(Entry("Network Usage", NetworkWindow.Present, "\uE968"));
        tools.Items.Add(Entry("Network Programs", NetworkProgramsWindow.Present, "\uE774"));
        tools.Items.Add(Entry("Music", MusicWindow.Present, "\uE8D6"));
        tools.Items.Add(Entry("Translate", TranslationWindow.Present, "\uE8C1"));
        tools.Items.Add(Entry("Quick Wheel", () =>
        {
            if (Native.GetCursorPos(out var cursor))
                QuickWheel.ShowAt(new Point(cursor.X, cursor.Y));
        }, "\uE8B7"));
        tools.Items.Add(new Separator());
        tools.Items.Add(Entry("Launcher", QuickLauncherWindow.Present, "\uE71D"));
        tools.Items.Add(Entry("Clipboard", ClipboardWindow.Present, "\uE77F"));
        tools.Items.Add(Entry("Notepad", NotepadWindow.Present, Catalog.Icons.Edit));
        tools.Items.Add(Entry("Documents", Adawat.App.Documents.DocumentViewer.PickOrPresent, Catalog.Icons.Document));
        tools.Items.Add(Entry("Extract Text", TextOverlayWindow.Launch, Catalog.Icons.TextScan));
        tools.Items.Add(Entry("Spell Check", SpellCheckWindow.Present, "\uE73E"));
        tools.Items.Add(Entry("Color Picker", ColorPicker.Launch, Catalog.Icons.Eyedropper));
        tools.Items.Add(Entry("Screenshot", () => ScreenCapture.StartSnipping(), Catalog.Icons.Camera));
        tools.Items.Add(Entry("Record Screen", ScreenRecording.Launch, Catalog.Icons.Record));
        tools.Items.Add(Entry("Make QR", () => ToolWindows.Open("qr", []), Catalog.Icons.Qr));
        tools.Items.Add(Entry("Scan QR", QrScanner.StartScan, Catalog.Icons.Crop));
        tools.Items.Add(Entry("Bluetooth Transfer", BluetoothSender.OpenBluetoothTransfer, Catalog.Icons.Bluetooth));
        menu.Items.Add(tools);
        menu.Items.Add(new Separator());
        menu.Items.Add(Entry("New Float", () => Floats.Create([]), "\uE840"));
        var closeFloats = Entry("Close All Floats", Floats.CloseAll, "\uE8BB");
        menu.Items.Add(closeFloats);
        menu.Items.Add(new Separator());
        var widgets = UI.MenuSubmenu("Taskbar widgets & sensors", "\uE7F4");
        Widget(widgets, "Network speeds", Settings.Current.TaskbarNetwork, v => Settings.Current.SetTaskbarWidgetEnabled("network", v));
        Widget(widgets, "Music player", Settings.Current.TaskbarMusic, v => Settings.Current.SetTaskbarWidgetEnabled("music", v));
        Widget(widgets, "CPU load", Settings.Current.TaskbarCpu, v => Settings.Current.SetTaskbarSensorEnabled("cpu", v));
        Widget(widgets, "Memory", Settings.Current.TaskbarRam, v => Settings.Current.SetTaskbarSensorEnabled("ram", v));
        Widget(widgets, "GPU load", Settings.Current.TaskbarGpu, v => Settings.Current.SetTaskbarSensorEnabled("gpu", v));
        Widget(widgets, "FPS", Settings.Current.TaskbarFps, v => Settings.Current.SetTaskbarSensorEnabled("fps", v));
        Widget(widgets, "Storage read/write", Settings.Current.TaskbarStorage, v => Settings.Current.SetTaskbarSensorEnabled("storage", v));
        widgets.Items.Add(new Separator());
        widgets.Items.Add(Entry("Sensor values", SensorPopup.Show, "\uE9D9"));
        menu.Items.Add(widgets);
        menu.Items.Add(new Separator());
        menu.Items.Add(Entry("Welcome Guide", WelcomeWindow.Present, "\uE897"));
        menu.Items.Add(Entry("Settings", SettingsWindow.Present, "\uE713"));
        menu.Items.Add(new Separator());
        menu.Items.Add(Entry("Exit Adawat", () => Application.Current.Shutdown(), "\uE7E8"));
        menu.Opened += (_, _) => closeFloats.IsEnabled = Floats.Any;
        return menu;
    }

    private static MenuItem Entry(string title, Action action, string? icon = null) => UI.MenuEntry(title, action, icon);

    private static void Widget(MenuItem menu, string title, bool on, Action<bool> set)
    {
        var item = UI.MenuEntry(title, () =>
        {
            set(!on);
            Settings.Current.Save();
            TaskbarMonitor.RefreshDeferred();
        }, on ? "\uE73E" : "\uE739");
        menu.Items.Add(item);
    }
}
