using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// The network usage window: a period summary for the selected adapter plus a small bar chart of
/// the last two weeks. Totals come from <see cref="NetworkMonitor"/>; nothing is sent anywhere.
/// </summary>
public static class NetworkWindow
{
    private static ToolWindow? _open;

    private enum Period { Today, Yesterday, ThisWeek, ThisMonth, LastMonth, Custom }

    public static void Present()
    {
        if (_open != null) { WindowLifecycle.ActivateIfOpen(_open); return; }
        _open = Make();
        _open.Closed += (_, _) => _open = null;
        _open.Present();
    }

    public static ToolWindow Make()
    {
        var settings = Settings.Current;
        var window = new ToolWindow("Network Usage", 780);
        var period = Period.Today;
        var earliest = NetworkMonitor.TrackingSince.Date;
        if (earliest > DateTime.Today) earliest = DateTime.Today;
        var customFrom = DateTime.Today.AddDays(-6);
        if (customFrom < earliest) customFrom = earliest;
        var customTo = DateTime.Today;
        NetworkAdapterInfo? selected = NetworkMonitor.Selected();
        // Callbacks are created before the refresh helpers below are declared; this placeholder is
        // replaced once they exist so the compiler's definite-assignment rules stay happy.
        Action refreshAll = () => { };

        var root = new StackPanel();

        // ---- Adapter header -------------------------------------------------
        var adapterName = UI.Text("No network adapter", 15, FontWeights.SemiBold, Theme.Ink);
        var adapterStatus = UI.Text("", 11.5, color: Theme.Muted);
        var adapterText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        adapterText.Children.Add(adapterName);
        adapterText.Children.Add(adapterStatus);

        var adapterIcon = new Border
        {
            Width = 38, Height = 38, Background = Theme.AccentSoft, VerticalAlignment = VerticalAlignment.Center,
            Child = UI.Icon("\uE968", 17, Theme.Accent),
        }.Radius("Theme.RadiusMedium");
        ((TextBlock)adapterIcon.Child).HorizontalAlignment = HorizontalAlignment.Center;

        var adapterPicker = UI.Picker(NetworkMonitor.AdapterChoices(), settings.NetworkAdapterId, value =>
        {
            settings.NetworkAdapterId = value;
            settings.Save();
            selected = NetworkMonitor.Selected();
            refreshAll();
        });
        adapterPicker.MinWidth = 170;

        var header = new Grid { Margin = new Thickness(0, 0, 0, 16) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(adapterIcon);
        Grid.SetColumn(adapterText, 1);
        adapterText.Margin = new Thickness(12, 0, 12, 0);
        header.Children.Add(adapterText);
        Grid.SetColumn(adapterPicker, 2);
        header.Children.Add(adapterPicker);

        // ---- Period choices -------------------------------------------------
        var customPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0), Visibility = Visibility.Collapsed };
        var dates = new List<(DateTime Value, string Title)>();
        for (var day = DateTime.Today; day >= earliest; day = day.AddDays(-1)) dates.Add((day, day.ToString("d MMM yyyy", CultureInfo.InvariantCulture)));

        var fromPicker = UI.Picker(dates, customFrom, value => { customFrom = value; refreshAll(); });
        var toPicker = UI.Picker(dates, customTo, value => { customTo = value; refreshAll(); });
        fromPicker.MinWidth = 130;
        toPicker.MinWidth = 130;
        var fromLabel = UI.Text("From", 12, color: Theme.Muted);
        fromLabel.Margin = new Thickness(0, 0, 8, 0);
        var toLabel = UI.Text("To", 12, color: Theme.Muted);
        toLabel.Margin = new Thickness(14, 0, 8, 0);
        customPanel.Children.Add(fromLabel);
        customPanel.Children.Add(fromPicker);
        customPanel.Children.Add(toLabel);
        customPanel.Children.Add(toPicker);

        var periodBar = UI.Segmented([
            (Period.Today, "Today"),
            (Period.Yesterday, "Yesterday"),
            (Period.ThisWeek, "This week"),
            (Period.ThisMonth, "This month"),
            (Period.LastMonth, "Last month"),
            (Period.Custom, "Custom"),
        ], period, value => { period = value; refreshAll(); });

        // ---- Summary cards --------------------------------------------------
        var (downCard, downValue, downSub) = StatCard("Download", "\uE896", Theme.Accent);
        var (upCard, upValue, upSub) = StatCard("Upload", "\uE898", Theme.Accent2);
        var (totalCard, totalValue, totalSub) = StatCard("Total", "\uE8EF", Theme.Ok);
        var cards = new UniformGrid { Columns = 3, Margin = new Thickness(0, 14, 0, 0) };
        downCard.Margin = new Thickness(0, 0, 6, 0);
        upCard.Margin = new Thickness(6, 0, 6, 0);
        totalCard.Margin = new Thickness(6, 0, 0, 0);
        cards.Children.Add(downCard);
        cards.Children.Add(upCard);
        cards.Children.Add(totalCard);

        var rangeLabel = UI.Text("", 11.5, color: Theme.Muted);
        rangeLabel.Margin = new Thickness(2, 10, 0, 0);

        // ---- Live rate ------------------------------------------------------
        var liveValue = UI.Text("", 13, FontWeights.SemiBold, Theme.Ink);
        var liveRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 12, 0, 0) };
        var liveLabel = UI.Text("Live", 12, FontWeights.SemiBold, Theme.Muted);
        liveLabel.Margin = new Thickness(0, 0, 10, 0);
        liveRow.Children.Add(liveLabel);
        liveRow.Children.Add(liveValue);

        // ---- Chart ----------------------------------------------------------
        var chartBody = new Grid { Height = 156, Margin = new Thickness(0, 8, 0, 0) };
        string? chartSignature = null;
        var chartCard = new Border
        {
            Background = Theme.Surface2, Padding = new Thickness(14, 12, 14, 10), Margin = new Thickness(0, 16, 0, 0),
            Child = new StackPanel
            {
                Children =
                {
                    ChartHeader(),
                    chartBody,
                },
            },
        }.Radius("Theme.RadiusCard");

        var note = UI.Caption("").Pad(0, 12);

        void RefreshAdapter()
        {
            SetText(adapterName, selected?.Name ?? "No network adapter");
            adapterName.ToolTip = selected?.Description;
            if (selected == null)
            {
                SetText(adapterStatus, "Connect to a network to start recording.");
                adapterStatus.Foreground = Theme.Muted;
            }
            else
            {
                SetText(adapterStatus, selected.IsConnected ? "Connected" : "Disconnected - showing its last recorded totals");
                adapterStatus.Foreground = selected.IsConnected ? Theme.Ok : Theme.Muted;
            }
        }

        (DateTime From, DateTime To) Range()
        {
            var today = DateTime.Today;
            return period switch
            {
                Period.Yesterday => (today.AddDays(-1), today.AddDays(-1)),
                Period.ThisWeek => (today.AddDays(-(((int)today.DayOfWeek + 6) % 7)), today),
                Period.ThisMonth => (new DateTime(today.Year, today.Month, 1), today),
                Period.LastMonth => (new DateTime(today.Year, today.Month, 1).AddMonths(-1), new DateTime(today.Year, today.Month, 1).AddDays(-1)),
                Period.Custom => customFrom <= customTo ? (customFrom, customTo) : (customTo, customFrom),
                _ => (today, today),
            };
        }

        void RefreshSummary()
        {
            var (from, to) = Range();
            var custom = period == Period.Custom ? Visibility.Visible : Visibility.Collapsed;
            if (customPanel.Visibility != custom) customPanel.Visibility = custom;

            var usage = selected == null ? default : NetworkMonitor.UsageFor(selected.Id, from, to);
            var basis = Settings.Current.TaskbarByteBase;
            SetText(downValue, NetworkFormat.Bytes(usage.Down, basis));
            SetText(upValue, NetworkFormat.Bytes(usage.Up, basis));
            SetText(totalValue, NetworkFormat.Bytes(usage.Total, basis));
            SetText(downSub, usage.Total == 0 ? "Nothing recorded" : $"{Percent(usage.Down, usage.Total)} of total");
            SetText(upSub, usage.Total == 0 ? "Nothing recorded" : $"{Percent(usage.Up, usage.Total)} of total");
            var days = (to.Date - from.Date).Days + 1;
            SetText(totalSub, usage.Total == 0 ? "Nothing recorded" : days == 1 ? "1 day" : $"{days} days");
            SetText(rangeLabel, RangeText(from, to));

            var (rateDown, rateUp) = selected == null ? default : NetworkMonitor.LiveRate(selected.Id);
            SetText(liveValue, $"\u2193 {NetworkFormat.Rate(rateDown, RateUnit.Auto, basis)}     \u2191 {NetworkFormat.Rate(rateUp, RateUnit.Auto, basis)}");

            SetText(note, $"Adawat records totals while it is running. History starts {NetworkMonitor.TrackingSince.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}; usage before that date is not available.");
        }

        void RefreshChart()
        {
            var first = DateTime.Today.AddDays(-13);
            var basis = Settings.Current.TaskbarByteBase;
            var days = selected == null
                ? Enumerable.Range(0, 14).Select(i => new DailyUsage(first.AddDays(i), 0, 0)).ToList()
                : NetworkMonitor.DailySeries(selected.Id, first, DateTime.Today);

            // Rebuilding the bars every few seconds is visible work for nothing; only redraw when
            // the chosen adapter or one of the recorded daily totals actually changed.
            var signature = $"{selected?.Id}|{string.Join("|", days.Select(d => $"{d.Day:yyyyMMdd}:{d.Down}:{d.Up}"))}";
            if (signature == chartSignature) return;
            chartSignature = signature;

            chartBody.Children.Clear();
            chartBody.ColumnDefinitions.Clear();
            chartBody.RowDefinitions.Clear();

            var max = Math.Max(1, days.Max(d => d.Down + d.Up));

            chartBody.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            chartBody.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (var i = 0; i < days.Count; i++) chartBody.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var empty = days.All(d => d.Down + d.Up == 0);
            for (var i = 0; i < days.Count; i++)
            {
                var day = days[i];
                if (day.Day == DateTime.Today)
                {
                    var highlight = new Border { Background = Theme.AccentSoft, Opacity = 0.28, Margin = new Thickness(2, 0, 2, 0) }.Radius("Theme.RadiusSmall");
                    Grid.SetColumn(highlight, i);
                    Grid.SetRowSpan(highlight, 2);
                    chartBody.Children.Add(highlight);
                }

                var downHeight = day.Down / (double)max * 112;
                var upHeight = day.Up / (double)max * 112;
                var bars = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(4, 0, 4, 0) };
                bars.Children.Add(new Border { Height = upHeight, Background = Theme.Accent2, CornerRadius = new CornerRadius(2, 2, 0, 0) });
                bars.Children.Add(new Border { Height = downHeight, Background = Theme.Accent, CornerRadius = new CornerRadius(0, 0, 2, 2) });
                var hit = new Border
                {
                    Background = Brushes.Transparent, Child = bars,
                    ToolTip = $"{day.Day:ddd, d MMM}\nDownload  {NetworkFormat.Bytes(day.Down, basis)}\nUpload  {NetworkFormat.Bytes(day.Up, basis)}",
                };
                Grid.SetColumn(hit, i);
                chartBody.Children.Add(hit);

                var label = UI.Text(day.Day.ToString("ddd", CultureInfo.InvariantCulture), 9.5, color: day.Day == DateTime.Today ? Theme.Accent : Theme.Muted);
                label.HorizontalAlignment = HorizontalAlignment.Center;
                label.Margin = new Thickness(0, 6, 0, 0);
                Grid.SetColumn(label, i);
                Grid.SetRow(label, 1);
                chartBody.Children.Add(label);
            }

            if (empty)
            {
                var message = UI.Text("No traffic recorded in the last 14 days.", 12, color: Theme.Muted);
                var box = new Border
                {
                    Background = Theme.Surface2, Padding = new Thickness(10, 5, 10, 5), HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center, Child = message,
                }.Radius("Theme.RadiusSmall");
                Grid.SetColumnSpan(box, days.Count);
                Grid.SetRowSpan(box, 2);
                chartBody.Children.Add(box);
            }
        }

        void RefreshAll()
        {
            RefreshAdapter();
            RefreshSummary();
            RefreshChart();
        }

        refreshAll = RefreshAll;

        root.Children.Add(header);
        root.Children.Add(periodBar);
        root.Children.Add(customPanel);
        root.Children.Add(cards);
        root.Children.Add(rangeLabel);
        root.Children.Add(liveRow);
        root.Children.Add(chartCard);
        root.Children.Add(note);

        window.Body = new ScrollViewer
        {
            Content = root, MaxHeight = 566, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(0, 0, 8, 0),
        };
        window.Leading(UI.Button("Refresh", RefreshAll));
        window.Leading(UI.Button("Network Programs", NetworkProgramsWindow.Present, icon: "\uE774"));
        window.Trailing(UI.Button("Close", window.CloseOnce, primary: true));

        var ticks = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) =>
        {
            ticks++;
            if (ticks % 5 == 0)
            {
                selected = NetworkMonitor.Selected();
                refreshAll();
            }
            else
            {
                RefreshSummary();
            }
        };
        timer.Start();
        window.Closed += (_, _) => timer.Stop();

        refreshAll();
        return window;
    }

    private static (Border Card, TextBlock Value, TextBlock Sub) StatCard(string title, string glyph, Brush tint)
    {
        var value = UI.Text("0 B", 23, FontWeights.SemiBold, Theme.Ink);
        var sub = UI.Text("", 10.5, color: Theme.Muted);
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(UI.Icon(glyph, 11, tint));
        head.Children.Add(new Border { Width = 7 });
        head.Children.Add(UI.Text(title, 11.5, FontWeights.SemiBold, Theme.Muted));

        var stack = new StackPanel();
        stack.Children.Add(head);
        value.Margin = new Thickness(0, 6, 0, 2);
        stack.Children.Add(value);
        stack.Children.Add(sub);
        var card = new Border { Background = Theme.Surface2, Padding = new Thickness(14, 11, 14, 11), Child = stack }.Radius("Theme.RadiusCard");
        return (card, value, sub);
    }

    private static Grid ChartHeader()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(UI.Text("Last 14 days", 12, FontWeights.SemiBold, Theme.Ink));

        var legend = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        legend.Children.Add(Swatch(Theme.Accent));
        var downloadLabel = UI.Text("Download", 10.5, color: Theme.Muted);
        downloadLabel.Margin = new Thickness(5, 0, 12, 0);
        legend.Children.Add(downloadLabel);
        legend.Children.Add(Swatch(Theme.Accent2));
        var uploadLabel = UI.Text("Upload", 10.5, color: Theme.Muted);
        uploadLabel.Margin = new Thickness(5, 0, 0, 0);
        legend.Children.Add(uploadLabel);
        Grid.SetColumn(legend, 1);
        grid.Children.Add(legend);
        return grid;
    }

    private static Border Swatch(Brush brush) => new() { Width = 9, Height = 9, Background = brush, CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Center };

    private static string Percent(long value, long total) => total <= 0 ? "0%" : $"{value * 100.0 / total:0}%";

    /// <summary>Assigning the same string again would still invalidate layout, so skip it.</summary>
    private static void SetText(TextBlock block, string text)
    {
        if (!string.Equals(block.Text, text, StringComparison.Ordinal)) block.Text = text;
    }

    private static string RangeText(DateTime from, DateTime to)
    {
        if (from.Date == to.Date) return from.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture);
        if (from.Year == to.Year && from.Month == to.Month) return $"{from.Day}\u2013{to.Day} {from.ToString("MMMM yyyy", CultureInfo.InvariantCulture)}";
        return $"{from.ToString("d MMM yyyy", CultureInfo.InvariantCulture)} \u2013 {to.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}";
    }

    /// <summary>Bytes with a short unit, e.g. 1.24 GB.</summary>
    public static string Bytes(long bytes) => NetworkFormat.Bytes(bytes, Settings.Current.TaskbarByteBase);

    private static string Rate(double bytesPerSecond) => NetworkFormat.Rate(bytesPerSecond, RateUnit.Auto, Settings.Current.TaskbarByteBase);
}
