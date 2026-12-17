using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// The small live sensor list opened from the tray menu. It is a plain context menu, so a
/// click anywhere outside — or Escape — dismisses it, just like the tray menu itself.
/// </summary>
public static class SensorPopup
{
    private static ContextMenu? _open;
    private static DispatcherTimer? _timer;

    public static void Show()
    {
        // Let the tray menu finish its own dismiss pass before the quick list opens; opening it
        // inside the click handler would let that pass close the new menu immediately.
        Application.Current?.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(Open));
    }

    private static void Open()
    {
        CloseCurrent();

        var menu = UI.Menu();
        menu.MinWidth = 280;
        menu.MaxWidth = 380;

        var refreshers = new List<Action>();
        AddHeader(menu, "Sensors");
        menu.Items.Add(UI.Separator());
        AddRow(menu, refreshers, "CPU", CpuText);
        AddRow(menu, refreshers, "Memory", MemoryText);
        AddRow(menu, refreshers, "GPU", GpuText);
        AddRow(menu, refreshers, "FPS", FpsText);
        AddRow(menu, refreshers, "Storage", StorageText);
        AddRow(menu, refreshers, "Network", NetworkText);

        DispatcherTimer? timer = null;
        void Refresh()
        {
            foreach (var refresh in refreshers) refresh();
        }

        menu.Opened += (_, _) =>
        {
            Refresh();
            timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += (_, _) => Refresh();
            timer.Start();
            _timer = timer;
        };
        menu.Closed += (_, _) =>
        {
            timer?.Stop();
            if (ReferenceEquals(_timer, timer)) _timer = null;
            if (ReferenceEquals(_open, menu)) _open = null;
        };

        _open = menu;
        menu.Placement = PlacementMode.MousePoint;
        menu.HorizontalOffset = 6;
        menu.VerticalOffset = 6;
        menu.IsOpen = true;
    }

    private static void CloseCurrent()
    {
        _timer?.Stop();
        _timer = null;
        var previous = _open;
        _open = null;
        if (previous is not null) previous.IsOpen = false;
    }

    private static void AddHeader(ContextMenu menu, string title)
    {
        var label = new TextBlock
        {
            Text = L10n.T(title),
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
        };
        label.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Muted");
        menu.Items.Add(new MenuItem { Header = label, IsHitTestVisible = false, Focusable = false });
    }

    private static void AddRow(ContextMenu menu, List<Action> refreshers, string label, Func<string> read)
    {
        var row = new DockPanel { MinWidth = 252, LastChildFill = true };
        var caption = new TextBlock
        {
            Text = L10n.T(label),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 18, 0),
        };
        caption.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Muted");
        var reading = new TextBlock
        {
            Text = "—",
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        reading.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Ink");
        DockPanel.SetDock(caption, Dock.Left);
        row.Children.Add(caption);
        row.Children.Add(reading);

        // A disabled item dims to 45% in the shared menu style; making the row non-interactive
        // instead keeps the reading fully legible while still ignoring clicks and hover.
        menu.Items.Add(new MenuItem { Header = row, IsHitTestVisible = false, Focusable = false });
        refreshers.Add(() => reading.Text = read());
    }

    private static string CpuText()
    {
        var sample = SystemMonitor.Current;
        var load = $"{sample.CpuPercent:0}%";
        return sample.CpuTemperature is { } temperature ? $"{load} · {temperature:0}°C" : load;
    }

    private static string MemoryText()
    {
        var sample = SystemMonitor.Current;
        if (sample.RamTotal <= 0) return "—";
        var free = Math.Max(0, sample.RamTotal - sample.RamUsed);
        return $"{Gigabytes(sample.RamUsed)} used · {Gigabytes(free)} free · {sample.RamPercent:0}%";
    }

    private static string GpuText()
    {
        var sample = SystemMonitor.Current;
        if (!SystemMonitor.GpuAvailable && sample.GpuTemperature is null) return "—";
        var load = $"{sample.GpuPercent:0}%";
        return sample.GpuTemperature is { } temperature ? $"{load} · {temperature:0}°C" : load;
    }

    private static string FpsText() => SystemMonitor.Current.Fps is { } fps ? $"{fps:0}" : "—";

    private static string StorageText()
    {
        var storage = StorageMonitor.Selected();
        if (storage is null) return "—";
        var (read, write) = StorageMonitor.Live(storage.Id);
        return $"{StorageMonitor.DisplayName(storage)} · R {NetworkFormat.CompactMegabytes(read)} · W {NetworkFormat.CompactMegabytes(write)} · {storage.UsedPercent:0}%";
    }

    private static string NetworkText()
    {
        var adapter = NetworkMonitor.Selected();
        if (adapter is null) return "—";
        var settings = Settings.Current;
        var (down, up) = NetworkMonitor.LiveRate(adapter.Id);
        return $"↓ {NetworkFormat.CompactRate(down, settings.TaskbarRateUnit, settings.TaskbarByteBase)} · ↑ {NetworkFormat.CompactRate(up, settings.TaskbarRateUnit, settings.TaskbarByteBase)}";
    }

    private static string Gigabytes(long bytes) =>
        (bytes / 1024.0 / 1024.0 / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
}
