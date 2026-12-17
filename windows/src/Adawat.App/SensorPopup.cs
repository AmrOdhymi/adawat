using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// The live sensor values list opened from the tray menu or by clicking the taskbar sensors.
/// It is a plain context menu, so a click anywhere outside — or Escape — dismisses it, just like
/// the tray menu itself.
/// </summary>
public static class SensorPopup
{
    private static ContextMenu? _open;
    private static DispatcherTimer? _timer;

    private static readonly (string Label, string Icon, Func<string> Read)[] Sensors =
    [
        ("CPU", "\uE950", CpuText),
        ("Memory", "\uE964", MemoryText),
        ("GPU", "\uE9D9", GpuText),
        ("FPS", "\uEC4A", FpsText),
        ("Storage", "\uE8B7", StorageText),
        ("Network", "\uE968", NetworkText),
    ];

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
        var rows = BuildRows(out var refreshers);
        var item = new MenuItem
        {
            Header = rows,
            IsHitTestVisible = false,
            Focusable = false,
            Padding = new Thickness(0),
            Template = ContentOnlyTemplate(),
        };
        menu.Items.Add(item);
        menu.MinWidth = 348;
        menu.MaxWidth = 400;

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

    private static ControlTemplate ContentOnlyTemplate()
    {
        var template = new ControlTemplate(typeof(MenuItem));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(MenuItem.HeaderProperty));
        presenter.SetValue(FrameworkElement.MarginProperty, new Thickness(0));
        presenter.SetValue(UIElement.IsHitTestVisibleProperty, false);
        template.VisualTree = presenter;
        return template;
    }

    private static StackPanel BuildRows(out List<Action> refreshers)
    {
        var rows = new StackPanel { Width = 336 };
        var update = new List<Action>();
        for (var i = 0; i < Sensors.Length; i++)
        {
            var sensor = Sensors[i];
            var row = BuildRow(sensor.Label, sensor.Icon, sensor.Read, out var refresh, i == Sensors.Length - 1);
            rows.Children.Add(row);
            update.Add(refresh);
        }
        refreshers = update;
        return rows;
    }

    private static Border BuildRow(string label, string icon, Func<string> read, out Action refresh, bool last)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var badge = new Border
        {
            Width = 30,
            Height = 30,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = Theme.SmallRadius,
            Background = Theme.AccentSoft,
            Child = new TextBlock
            {
                Text = icon,
                FontFamily = Theme.Icons,
                FontSize = 13,
                Foreground = Theme.Accent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };
        grid.Children.Add(badge);

        var caption = new TextBlock
        {
            Text = L10n.T(label),
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Muted,
        };
        var value = new TextBlock
        {
            Text = "—",
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Ink,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 1, 0, 0),
        };
        var texts = new StackPanel
        {
            Margin = new Thickness(10, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        texts.Children.Add(caption);
        texts.Children.Add(value);
        Grid.SetColumn(texts, 1);
        grid.Children.Add(texts);

        refresh = () => value.Text = read();
        return new Border
        {
            Background = Theme.Surface2,
            CornerRadius = Theme.SmallRadius,
            Padding = new Thickness(8, 7, 10, 7),
            Margin = new Thickness(0, 0, 0, last ? 0 : 4),
            Child = grid,
        };
    }

    /// <summary>Renders the list for snapshot checks without opening a popup window.</summary>
    internal static FrameworkElement Preview()
    {
        var rows = BuildRows(out var refreshers);
        foreach (var refresh in refreshers) refresh();
        return new Border
        {
            Background = Theme.Surface,
            BorderBrush = Theme.Line,
            BorderThickness = new Thickness(1),
            CornerRadius = Theme.MediumRadius,
            Padding = new Thickness(4),
            Child = rows,
        };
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
