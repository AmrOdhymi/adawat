using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// The full music window: queues on one side, the active queue on the other, and a transport bar
/// with seek and volume. Files can be dropped anywhere in it; the rows themselves drag to reorder.
/// </summary>
public static class MusicWindow
{
    private static ToolWindow? _open;

    public static void Present()
    {
        if (_open != null) { WindowLifecycle.ActivateIfOpen(_open); return; }
        _open = Make();
        _open.Closed += (_, _) => _open = null;
        _open.Present();
    }

    public static ToolWindow Make()
    {
        var window = new ToolWindow("Music", 620);
        Action refresh = () => { };

        var title = UI.Text("Nothing playing", 15.5, FontWeights.SemiBold, Theme.Ink);
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        var subtitle = UI.Text("Drop audio or video files here, or add them with the button below.", 11.5, color: Theme.Muted);
        var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        titles.Children.Add(title);
        titles.Children.Add(subtitle);

        var artIcon = UI.Icon("\uE8D6", 28, Theme.Accent);
        artIcon.HorizontalAlignment = HorizontalAlignment.Center;
        artIcon.VerticalAlignment = VerticalAlignment.Center;
        var artBrush = new ImageBrush { Stretch = Stretch.UniformToFill };
        var art = new Border
        {
            Width = 76, Height = 76, Background = Theme.AccentSoft, VerticalAlignment = VerticalAlignment.Center,
            Child = artIcon,
        }.Radius("Theme.RadiusMedium");

        var playButton = UI.IconButton("\uE768", () =>
        {
            MusicPlayer.PlayPause();
            refresh();
        }, "Play or pause", 38);
        var previous = UI.IconButton("\uE892", () => { MusicPlayer.Previous(); refresh(); }, "Previous track", 32);
        var next = UI.IconButton("\uE893", () => { MusicPlayer.Next(); refresh(); }, "Next track", 32);
        var shuffle = UI.IconButton("\uE8B1", () => { MusicLibrary.ToggleShuffle(); refresh(); }, "Shuffle", 32);
        var repeat = UI.IconButton("\uE8EE", () => { MusicLibrary.ToggleRepeat(); refresh(); }, "Repeat", 32);
        ((TextBlock)playButton.Content).FontSize = 17;
        ((TextBlock)previous.Content).FontSize = 13;
        ((TextBlock)next.Content).FontSize = 13;
        ((TextBlock)shuffle.Content).FontSize = 13;
        ((TextBlock)repeat.Content).FontSize = 13;

        var transport = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        transport.Children.Add(previous);
        transport.Children.Add(new Border { Width = 3 });
        transport.Children.Add(playButton);
        transport.Children.Add(new Border { Width = 3 });
        transport.Children.Add(next);
        transport.Children.Add(new Border { Width = 10 });
        transport.Children.Add(shuffle);
        transport.Children.Add(new Border { Width = 3 });
        transport.Children.Add(repeat);

        var timeNow = UI.Text("0:00", 11, color: Theme.Muted);
        var timeTotal = UI.Text("0:00", 11, color: Theme.Muted);
        var seek = new Slider { Minimum = 0, Maximum = 1, Value = 0, IsMoveToPointEnabled = true, VerticalAlignment = VerticalAlignment.Center };
        var seeking = false;
        seek.PreviewMouseLeftButtonDown += (_, _) => seeking = true;
        seek.PreviewMouseLeftButtonUp += (_, _) => seeking = false;
        seek.ValueChanged += (_, e) =>
        {
            if (!seeking) return;
            MusicPlayer.Seek(TimeSpan.FromSeconds(e.NewValue));
        };
        var seekRow = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        seekRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        seekRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        seekRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        seekRow.Children.Add(timeNow);
        Grid.SetColumn(seek, 1);
        seek.Margin = new Thickness(10, 0, 10, 0);
        seekRow.Children.Add(seek);
        Grid.SetColumn(timeTotal, 2);
        seekRow.Children.Add(timeTotal);

        var volume = new Slider { Minimum = 0, Maximum = 1, Value = MusicLibrary.State.Volume, Width = 84, VerticalAlignment = VerticalAlignment.Center, IsMoveToPointEnabled = true };
        volume.ValueChanged += (_, e) =>
        {
            MusicLibrary.SetVolume(e.NewValue);
            MusicPlayer.ApplyVolume();
        };
        var volumeIcon = UI.Icon("\uE767", 14, Theme.Muted);
        var volumeRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        volumeRow.Children.Add(volumeIcon);
        volumeRow.Children.Add(new Border { Width = 8 });
        volumeRow.Children.Add(volume);

        var rightActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        rightActions.Children.Add(volumeRow);
        rightActions.Children.Add(new Border { Width = 14 });

        var nowPlaying = new Grid { Margin = new Thickness(0, 0, 0, 16) };
        nowPlaying.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        nowPlaying.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        nowPlaying.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        nowPlaying.Children.Add(art);
        Grid.SetColumn(titles, 1);
        titles.Margin = new Thickness(14, 0, 14, 0);
        nowPlaying.Children.Add(titles);
        Grid.SetColumn(rightActions, 2);
        nowPlaying.Children.Add(rightActions);
        rightActions.Children.Add(new Border { Width = 10 });
        rightActions.Children.Add(transport);

        var seekHost = new StackPanel { Margin = new Thickness(0, 0, 0, 0) };
        seekHost.Children.Add(nowPlaying);
        seekHost.Children.Add(seekRow);

        // ---- queues -------------------------------------------------------
        var queueList = new StackPanel();
        var queueHost = new ScrollViewer
        {
            Content = queueList, Height = 210, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Margin = new Thickness(0, 8, 0, 8),
        };
        var newQueue = UI.Button("New queue", () => { MusicLibrary.NewQueue(); refresh(); }, icon: "\uE710");
        newQueue.HorizontalAlignment = HorizontalAlignment.Stretch;
        var queues = new StackPanel();
        queues.Children.Add(UI.Text("Queues", 13, FontWeights.SemiBold, Theme.Ink));
        queues.Children.Add(queueHost);
        queues.Children.Add(newQueue);

        // ---- tracks -------------------------------------------------------
        var trackList = new StackPanel();
        var trackHost = new ScrollViewer
        {
            Content = trackList, Height = 210, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Margin = new Thickness(0, 8, 0, 8),
            AllowDrop = true,
        };
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var add = UI.Button("Add files", () =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Multiselect = true,
                Title = "Add audio or video",
                Filter = "Audio and video files|*.mp3;*.wav;*.wma;*.m4a;*.aac;*.flac;*.ogg;*.opus;*.mp4;*.m4v;*.mov;*.wmv;*.avi;*.mkv;*.webm;*.mpg;*.mpeg;*.3gp|Audio files|*.mp3;*.wav;*.wma;*.m4a;*.aac;*.flac;*.ogg;*.opus|Video files|*.mp4;*.m4v;*.mov;*.wmv;*.avi;*.mkv;*.webm;*.mpg;*.mpeg;*.3gp|All files|*.*",
            };
            if (dialog.ShowDialog() == true) AddFiles(dialog.FileNames);
        }, primary: true, icon: "\uE710");
        header.Children.Add(UI.Text("Tracks", 13, FontWeights.SemiBold, Theme.Ink));
        Grid.SetColumn(add, 1);
        header.Children.Add(add);
        var tracks = new StackPanel();
        tracks.Children.Add(header);
        tracks.Children.Add(trackHost);

        var columns = new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        columns.Children.Add(new Border { Child = queues, BorderBrush = Theme.Hairline, BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(0, 0, 14, 0) });
        Grid.SetColumn(tracks, 1);
        tracks.Margin = new Thickness(18, 0, 0, 0);
        columns.Children.Add(tracks);

        var root = new StackPanel();
        root.Children.Add(seekHost);
        root.Children.Add(columns);

        // ---- drag and drop ------------------------------------------------
        var dragIndex = -1;
        Point dragStart = default;
        var queueDragIndex = -1;
        Point queueDragStart = default;
        trackList.AllowDrop = true;
        trackHost.DragOver += (_, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent("AdawatTrack"))
            {
                e.Effects = e.Data.GetDataPresent("AdawatTrack") ? DragDropEffects.Move : DragDropEffects.Copy;
                e.Handled = true;
            }
        };
        trackHost.Drop += (_, e) =>
        {
            var at = DropIndex(trackList, e.GetPosition(trackList));
            if (e.Data.GetData("AdawatTrack") is int from)
            {
                // DropIndex names the slot before removal; a downward move lands one slot up.
                if (at > from) at--;
                MusicLibrary.MoveTrack(from, at);
            }
            else if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
            {
                var added = MusicLibrary.AddFiles(files, insertAt: at);
                if (added > 0 && !MusicPlayer.IsPlaying) MusicPlayer.PlayTrack(MusicLibrary.State.Index);
            }
            e.Handled = true;
            refresh();
        };

        queueList.AllowDrop = true;
        queueHost.AllowDrop = true;
        queueHost.DragOver += (_, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent("AdawatQueue"))
            {
                e.Effects = e.Data.GetDataPresent("AdawatQueue") ? DragDropEffects.Move : DragDropEffects.Copy;
                e.Handled = true;
            }
        };
        queueHost.Drop += (_, e) =>
        {
            var at = DropIndex(queueList, e.GetPosition(queueList));
            if (e.Data.GetData("AdawatQueue") is int from)
            {
                if (at > from) at--;
                MusicLibrary.MoveQueue(from, at);
            }
            else if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
            {
                var target = Math.Clamp(at, 0, MusicLibrary.State.Queues.Count - 1);
                if (MusicLibrary.AddFiles(files, queueIndex: target) > 0 && MusicLibrary.State.Active != target)
                    MusicLibrary.SelectQueue(target);
            }
            e.Handled = true;
            refresh();
        };

        // ---- refresh ------------------------------------------------------
        void Refresh()
        {
            var state = MusicLibrary.State;
            var queue = MusicLibrary.ActiveQueue;

            queueList.Children.Clear();
            for (var i = 0; i < state.Queues.Count; i++)
            {
                var index = i;
                var entry = state.Queues[i];
                var active = i == state.Active;
                var name = UI.Text(entry.Name, 12.5, active ? FontWeights.SemiBold : FontWeights.Normal, active ? Theme.Accent : Theme.Ink);
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                var count = UI.Text($"{entry.Tracks.Count}", 11, color: Theme.Muted);
                var row = new Grid { Margin = new Thickness(0, 1, 0, 1), MinHeight = 30 };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.Children.Add(name);
                Grid.SetColumn(count, 1);
                row.Children.Add(count);
                var border = new Border { Child = row, Padding = new Thickness(9, 4, 9, 4), Background = active ? Theme.AccentSoft : Brushes.Transparent }.Radius("Theme.RadiusSmall");
                border.Cursor = Cursors.Hand;
                border.MouseLeftButtonDown += (_, e) =>
                {
                    if (e.ClickCount == 2)
                    {
                        queueDragIndex = -1;
                        RenameQueue(window, index, refresh);
                        e.Handled = true;
                        return;
                    }
                    queueDragIndex = index;
                    queueDragStart = e.GetPosition(queueList);
                };
                border.MouseMove += (_, e) =>
                {
                    if (e.LeftButton != MouseButtonState.Pressed || queueDragIndex != index) return;
                    var point = e.GetPosition(queueList);
                    if (Math.Abs(point.Y - queueDragStart.Y) < 6) return;
                    DragDrop.DoDragDrop(border, new DataObject("AdawatQueue", index), DragDropEffects.Move);
                    queueDragIndex = -1;
                };
                border.MouseLeftButtonUp += (_, _) =>
                {
                    if (queueDragIndex != index) return;
                    MusicLibrary.SelectQueue(index);
                    refresh();
                    queueDragIndex = -1;
                };
                var menu = UI.Menu();
                menu.Items.Add(UI.MenuEntry("Play this queue", () => { MusicLibrary.SelectQueue(index); MusicPlayer.PlayPause(); refresh(); }));
                menu.Items.Add(UI.MenuEntry("Rename queue...", () => RenameQueue(window, index, refresh)));
                menu.Items.Add(UI.MenuEntry("Move up", () => { MusicLibrary.MoveQueue(index, Math.Max(0, index - 1)); refresh(); }, enabled: index > 0));
                menu.Items.Add(UI.MenuEntry("Move down", () => { MusicLibrary.MoveQueue(index, index + 1); refresh(); }, enabled: index < state.Queues.Count - 1));
                menu.Items.Add(UI.MenuEntry("Delete queue", () =>
                {
                    // Let the context menu close before its own row is rebuilt; removing the menu's
                    // placement target while it is still open can leave a stuck popup.
                    window.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
                    {
                        // Resolve the row again: the list may have been reordered by another action.
                        var at = MusicLibrary.State.Queues.IndexOf(entry);
                        if (at < 0) return;
                        // Stop when the open file lives in this queue, even if another queue was
                        // selected meanwhile: audio must never outlive the queue it came from.
                        var playing = MusicPlayer.CurrentPath;
                        if (playing is not null &&
                            entry.Tracks.Exists(track => string.Equals(track, playing, StringComparison.OrdinalIgnoreCase)))
                            MusicPlayer.Stop();
                        MusicLibrary.DeleteQueue(at);
                        refresh();
                    });
                }, enabled: state.Queues.Count > 1));
                border.ContextMenu = menu;
                queueList.Children.Add(border);
            }

            trackList.Children.Clear();
            if (queue is null || queue.Tracks.Count == 0)
            {
                var empty = UI.Text("This queue is empty. Drop audio or video files here.", 12, color: Theme.Muted);
                empty.Margin = new Thickness(10, 16, 10, 10);
                trackList.Children.Add(empty);
            }
            else
            {
                for (var i = 0; i < queue.Tracks.Count; i++)
                {
                    var index = i;
                    var path = queue.Tracks[i];
                    var current = i == state.Index;
                    var number = UI.Text((i + 1).ToString(CultureInfo.InvariantCulture), 10.5, color: Theme.Muted);
                    number.Width = 22;
                    number.TextAlignment = TextAlignment.Right;
                    var track = UI.Text(Path.GetFileNameWithoutExtension(path), 12.5, current ? FontWeights.SemiBold : FontWeights.Normal, current ? Theme.Accent : Theme.Ink);
                    track.TextTrimming = TextTrimming.CharacterEllipsis;
                    var folder = UI.Text(Path.GetDirectoryName(path) ?? "", 10.5, color: Theme.Muted);
                    folder.TextTrimming = TextTrimming.CharacterEllipsis;
                    var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    text.Children.Add(track);
                    text.Children.Add(folder);
                    var row = new Grid { MinHeight = 40 };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.Children.Add(number);
                    Grid.SetColumn(text, 1);
                    row.Children.Add(text);
                    var border = new Border { Child = row, Padding = new Thickness(6, 3, 8, 3), Margin = new Thickness(0, 1, 0, 1), Background = current ? Theme.AccentSoft : Brushes.Transparent }.Radius("Theme.RadiusSmall");
                    border.Cursor = Cursors.Hand;
                    border.MouseLeftButtonDown += (_, e) => { dragIndex = index; dragStart = e.GetPosition(trackList); };
                    border.MouseMove += (_, e) =>
                    {
                        if (e.LeftButton != MouseButtonState.Pressed || dragIndex != index) return;
                        var point = e.GetPosition(trackList);
                        if (Math.Abs(point.Y - dragStart.Y) < 6) return;
                        DragDrop.DoDragDrop(border, new DataObject("AdawatTrack", index), DragDropEffects.Move);
                        dragIndex = -1;
                    };
                    border.MouseLeftButtonUp += (_, _) => { if (dragIndex == index) { MusicPlayer.PlayTrack(index); refresh(); dragIndex = -1; } };
                    var menu = UI.Menu();
                    menu.Items.Add(UI.MenuEntry("Play", () => { MusicPlayer.PlayTrack(index); refresh(); }));
                    menu.Items.Add(UI.MenuEntry("Remove", () =>
                    {
                        var wasCurrent = index == MusicLibrary.State.Index;
                        var wasPlaying = MusicPlayer.IsPlaying;
                        MusicLibrary.RemoveTrack(index);
                        if (wasCurrent)
                        {
                            // Keep the queue moving if it still has a track; otherwise close the
                            // open file so no audio survives without a row to control it.
                            if (wasPlaying && MusicLibrary.CurrentTrack is not null)
                                MusicPlayer.PlayTrack(MusicLibrary.State.Index);
                            else
                                MusicPlayer.Stop();
                        }
                        refresh();
                    }));
                    menu.Items.Add(UI.MenuEntry("Move up", () => { MusicLibrary.MoveTrack(index, Math.Max(0, index - 1)); refresh(); }, enabled: index > 0));
                    menu.Items.Add(UI.MenuEntry("Move down", () => { MusicLibrary.MoveTrack(index, index + 1); refresh(); }, enabled: index < queue.Tracks.Count - 1));
                    menu.Items.Add(UI.MenuEntry("Show in Explorer", () =>
                    {
                        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true }); }
                        catch (Exception e) { Log.Write($"music reveal: {e.Message}"); }
                    }, enabled: File.Exists(path)));
                    border.ContextMenu = menu;
                    trackList.Children.Add(border);
                }
            }

            var pathNow = MusicLibrary.CurrentTrack;
            title.Text = pathNow is null ? "Nothing playing" : Path.GetFileNameWithoutExtension(pathNow);
            subtitle.Text = pathNow is null
                ? "Drop audio or video files here, or add them with the button below."
                : queue?.Name ?? "";

            var cover = MusicArt.For(pathNow);
            if (cover is null)
            {
                art.Background = Theme.AccentSoft;
                artIcon.Visibility = Visibility.Visible;
            }
            else
            {
                // The image is the border's background so the theme's rounded corners clip it.
                artBrush.ImageSource = cover;
                art.Background = artBrush;
                artIcon.Visibility = Visibility.Collapsed;
            }

            ((TextBlock)shuffle.Content).Foreground = state.Shuffle ? Theme.Accent : Theme.Ink;
            ((TextBlock)repeat.Content).Foreground = state.Repeat ? Theme.Accent : Theme.Ink;
            Tick();
        }

        // The 400 ms clock only moves the seek bar and the two clocks; rebuilding the queue and
        // track rows on every tick would throw away scroll position and cost more than it shows.
        void Tick()
        {
            var total = MusicPlayer.Duration;
            seek.Maximum = Math.Max(1, total.TotalSeconds);
            if (!seeking) seek.Value = Math.Min(seek.Maximum, MusicPlayer.Position.TotalSeconds);
            timeNow.Text = Clock(MusicPlayer.Position);
            timeTotal.Text = total > TimeSpan.Zero ? Clock(total) : "0:00";
            ((TextBlock)playButton.Content).Text = MusicPlayer.IsPlaying ? "\uE769" : "\uE768";
        }

        refresh = Refresh;

        void AddFiles(IEnumerable<string> files)
        {
            var count = MusicLibrary.AddFiles(files);
            if (count > 0 && !MusicPlayer.IsPlaying) MusicPlayer.PlayTrack(MusicLibrary.State.Index);
            refresh();
        }

        // ---- wiring -------------------------------------------------------
        window.AllowDrop = true;
        window.DragOver += (_, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effects = DragDropEffects.Copy; e.Handled = true; }
        };
        window.Drop += (_, e) =>
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files) { AddFiles(files); e.Handled = true; }
        };

        var clock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        clock.Tick += (_, _) => Tick();
        clock.Start();
        window.Closed += (_, _) =>
        {
            clock.Stop();
            MusicLibrary.Changed -= Refresh;
            MusicPlayer.Changed -= Refresh;
        };
        MusicLibrary.Changed += Refresh;
        MusicPlayer.Changed += Refresh;

        refresh();
        window.Body = root;
        return window;
    }

    /// <summary>A small themed dialog for renaming one queue; the row resolves again on apply.</summary>
    private static void RenameQueue(Window owner, int index, Action refresh)
    {
        var queues = MusicLibrary.State.Queues;
        if (index < 0 || index >= queues.Count) return;
        var entry = queues[index];

        var dialog = new ToolWindow("Rename queue", 420) { Owner = owner };
        var name = new TextBox
        {
            Text = entry.Name,
            FontSize = 13,
            FontFamily = Theme.Font,
            Padding = new Thickness(8, 6, 8, 6),
            Margin = new Thickness(0, 10, 0, 0),
        };
        var stack = new StackPanel();
        stack.Children.Add(UI.Text("Queue name", 12, FontWeights.SemiBold, Theme.Ink));
        stack.Children.Add(name);
        dialog.Body = stack;

        void Apply()
        {
            var at = MusicLibrary.State.Queues.IndexOf(entry);
            if (at >= 0) MusicLibrary.RenameQueue(at, name.Text);
            refresh();
            dialog.Close();
        }

        dialog.Leading(UI.Button("Cancel", dialog.Close));
        dialog.Trailing(UI.Button("Rename", Apply, primary: true));
        name.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { Apply(); e.Handled = true; }
            else if (e.Key == Key.Escape) dialog.Close();
        };
        dialog.Loaded += (_, _) => { name.Focus(); name.SelectAll(); };
        dialog.Present();
    }

    /// <summary>The row under the pointer, or the end of the list.</summary>
    private static int DropIndex(Panel list, Point point)
    {
        for (var i = 0; i < list.Children.Count; i++)
        {
            if (list.Children[i] is not FrameworkElement row) continue;
            var top = row.TranslatePoint(new Point(0, 0), list).Y;
            if (point.Y < top + row.ActualHeight / 2) return i;
        }
        return list.Children.Count;
    }

    private static string Clock(TimeSpan time) =>
        time.TotalHours >= 1
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes}:{time.Seconds:00}";
}
