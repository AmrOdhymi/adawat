using System.Windows;
using System.Windows.Controls;
using Adawat.App.Wheel;
using Adawat.Core;
using Adawat.Core.Firewall;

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
        menu.Items.Add(Entry("Network Usage", NetworkWindow.Present, "\uE968"));
        menu.Items.Add(Entry("Network Programs", NetworkProgramsWindow.Present, "\uE774"));
        menu.Items.Add(Entry("Music", MusicWindow.Present, "\uE8D6"));
        menu.Items.Add(Entry("Translate", TranslationWindow.Present, "\uE8C1"));
        menu.Items.Add(Entry("Translate Screen", ScreenTranslateOverlayWindow.Launch, "\uE774"));
        menu.Items.Add(Entry("Quick Wheel", () =>
        {
            if (Native.GetCursorPos(out var cursor))
                QuickWheel.ShowAt(new Point(cursor.X, cursor.Y));
        }, "\uE8B7"));
        menu.Items.Add(new Separator());
        menu.Items.Add(Entry("New Float", () => Floats.Create([]), "\uE840"));
        var closeFloats = Entry("Close All Floats", Floats.CloseAll, "\uE8BB");
        menu.Items.Add(closeFloats);
        menu.Items.Add(new Separator());
        menu.Items.Add(WidgetsHeader());
        Widget(menu, "Network speeds", Settings.Current.TaskbarNetwork, v => Settings.Current.TaskbarNetwork = v);
        Widget(menu, "Music player", Settings.Current.TaskbarMusic, v => Settings.Current.TaskbarMusic = v);
        Widget(menu, "CPU load", Settings.Current.TaskbarCpu, v => Settings.Current.TaskbarCpu = v);
        Widget(menu, "Memory", Settings.Current.TaskbarRam, v => Settings.Current.TaskbarRam = v);
        Widget(menu, "GPU load", Settings.Current.TaskbarGpu, v => Settings.Current.TaskbarGpu = v);
        Widget(menu, "FPS", Settings.Current.TaskbarFps, v => Settings.Current.TaskbarFps = v);
        Widget(menu, "Storage read/write", Settings.Current.TaskbarStorage, v => Settings.Current.TaskbarStorage = v);
        menu.Items.Add(new Separator());
        menu.Items.Add(Entry("Welcome Guide", WelcomeWindow.Present, "\uE897"));
        menu.Items.Add(Entry("Sensor values", SensorPopup.Show, "\uE9D9"));
        menu.Items.Add(Entry("Settings", SettingsWindow.Present, "\uE713"));
        if (!FirewallManager.IsElevated())
            menu.Items.Add(Entry("Restart as administrator", AppRestart.RestartElevated, "\uE7EF"));
        menu.Items.Add(new Separator());
        menu.Items.Add(Entry("Exit Adawat", () => Application.Current.Shutdown(), "\uE7E8"));
        menu.Opened += (_, _) => closeFloats.IsEnabled = Floats.Any;
        return menu;
    }

    private static MenuItem Entry(string title, Action action, string? icon = null) => UI.MenuEntry(title, action, icon);

    /// <summary>A dimmed header, so the widget switches read as one group.</summary>
    private static MenuItem WidgetsHeader()
    {
        var item = UI.MenuEntry("Taskbar widgets", enabled: false);
        item.FontSize = 11;
        return item;
    }

    private static void Widget(ContextMenu menu, string title, bool on, Action<bool> set)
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
