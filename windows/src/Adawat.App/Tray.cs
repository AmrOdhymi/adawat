using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Adawat.App.Wheel;
using Adawat.Core;
using H.NotifyIcon;

namespace Adawat.App;

/// <summary>The icon next to the clock and its menu.</summary>
public sealed class Tray : IDisposable
{
    private readonly TaskbarIcon _icon;
    private ContextMenu? _menu;

    /// <summary>The live tray instance, so the taskbar readout can hide and restore it.</summary>
    public static Tray? Current { get; private set; }

    public Tray()
    {
        Current = this;
        var settings = Settings.Current;
        _icon = new TaskbarIcon
        {
            ToolTipText = L10n.T($"Drag files, then press {Key(settings.ConvertKey)}, {Key(settings.ToolsKey)} or {Key(settings.ActionsKey)}"),
            IconSource = new BitmapImage(new Uri("pack://application:,,,/Assets/Adawat.ico")),
            NoLeftClickDelay = true,
        };
        // Both clicks open our own menu. Leaving ContextMenu on the icon would send right-click
        // through the library's internal popup path, which is where the menu lost its text colours.
        _icon.TrayLeftMouseUp += (_, _) => OpenMenu();
        _icon.TrayRightMouseUp += (_, _) => OpenMenu();
        Theme.Changed += ResetMenu;
        _icon.ForceCreate(enablesEfficiencyMode: false);
    }

    /// <summary>
    /// While the taskbar readout is installed it replaces the notification icon: the readout has
    /// the full menu, so two entrances would only duplicate each other. If the readout ever fails
    /// or disappears, the icon is restored immediately.
    /// </summary>
    /// <remarks>
    /// This must not use WPF <c>Visibility</c>. H.NotifyIcon routes a Visibility change through
    /// <c>TrayIcon.UpdateVisibility</c>, whose Shell_NotifyIcon modify call fails on some shells
    /// ("UpdateState failed."), and the exception used to abort the readout refresh halfway. Adding
    /// and removing the icon is the library's own supported path (it uses it after Explorer
    /// restarts), cannot throw for the caller, and is cheap enough to enforce on every refresh.
    /// </remarks>
    public void SetMonitorMode(bool active)
    {
        try
        {
            if (active)
            {
                if (_icon.TrayIcon.IsCreated) _icon.TrayIcon.TryRemove();
            }
            else if (!_icon.TrayIcon.IsCreated)
            {
                _icon.ForceCreate(enablesEfficiencyMode: false);
            }
        }
        catch (Exception e)
        {
            Log.Write($"tray icon state: {e.Message}");
        }
    }

    public static void SyncMonitor(bool active) => Current?.SetMonitorMode(active);

    private void OpenMenu()
    {
        var menu = _menu ??= Menu();
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        menu.IsOpen = true;
    }

    /// <summary>Drops the cached menu so the next open builds it from the current theme resources.</summary>
    private void ResetMenu()
    {
        if (_menu is null) return;
        _menu.IsOpen = false;
        _menu = null;
    }

    public static string Key(ModifierKey key) => key switch { ModifierKey.Shift => "Shift", ModifierKey.Ctrl => "Ctrl", ModifierKey.Alt => "Alt", _ => "—" };

    private static ContextMenu Menu() => AppMenu(monitorActive: false);

    /// <summary>
    /// The menu shared by the notification icon and the taskbar readout. Keeping one list means the
    /// readout can replace the icon without losing a command. Labels are written in full: an
    /// ellipsis here made completed labels look cut off even when the menu had room to spare.
    /// </summary>
    internal static ContextMenu AppMenu(bool monitorActive)
    {
        var menu = UI.Menu();
        MenuItem Item(string title, Action action, string? icon = null) => UI.MenuEntry(title, action, icon);
        menu.Items.Add(Item("Network Usage", NetworkWindow.Present, "\uE968"));
        menu.Items.Add(Item("Quick Wheel", () =>
        {
            if (Native.GetCursorPos(out var cursor))
                QuickWheel.ShowAt(new Point(cursor.X, cursor.Y));
        }, "\uE8B7"));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("New Float", () => Floats.Create([]), "\uE840"));
        var closeFloats = Item("Close All Floats", Floats.CloseAll, "\uE8BB");
        menu.Items.Add(closeFloats);
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Welcome Guide", WelcomeWindow.Present, "\uE897"));
        menu.Items.Add(Item("Settings", SettingsWindow.Present, "\uE713"));
        if (monitorActive)
        {
            menu.Items.Add(Item("Hide Taskbar Monitor", () =>
            {
                Settings.Current.ShowTaskbarMonitor = false;
                Settings.Current.Save();
                TaskbarMonitor.RefreshDeferred();
            }, "\uE7F4"));
        }
        else
        {
            menu.Items.Add(Item("Show Taskbar Monitor", () =>
            {
                Settings.Current.ShowTaskbarMonitor = true;
                Settings.Current.Save();
                TaskbarMonitor.RefreshDeferred();
            }, "\uE7F4"));
        }
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("Exit Adawat", () => Application.Current.Shutdown(), "\uE7E8"));
        menu.Opened += (_, _) => closeFloats.IsEnabled = Floats.Any;
        return menu;
    }

    public void Dispose()
    {
        Theme.Changed -= ResetMenu;
        if (Current == this) Current = null;
        _icon.Dispose();
    }
}
