using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Adawat.Core;
using Adawat.Core.Images;
using Adawat.Core.Media;

namespace Adawat.App.Windows;

/// <summary>Trim: drag the two ends of the timeline, or type the times; audio can also lose its silent ends.</summary>
public static class TrimWindow
{
    public static Window? Make(IReadOnlyList<string> files) => MediaUI.Open(files, Build, bars: 220);

    private static ToolWindow Build(MediaSession media)
    {
        var video = media.Info.HasVideo;
        double start = 0, end = media.Duration;
        var silence = false;
        var window = new ToolWindow(video ? "Trim Video" : "Trim Audio", video ? 580 : 500);
        var stack = new StackPanel();
        stack.Children.Add(video ? MediaUI.Stage(media, 300) : MediaUI.AudioHost(media));
        var header = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 10, 0, 6) };
        var hint = UI.Text("Drag the ends to trim", 11, color: Theme.Muted);
        var length = UI.Text("", 11, color: Theme.Muted);
        DockPanel.SetDock(hint, Dock.Left);
        DockPanel.SetDock(length, Dock.Right);
        header.Children.Add(hint);
        header.Children.Add(length);
        stack.Children.Add(header);

        var timeline = new Timeline(media, video ? 64 : 96);
        TextBox? startField = null, endField = null;
        void Update()
        {
            length.Text = L10n.T($"{Format.Time(end - start)} selected");
            if (startField != null && !startField.IsKeyboardFocused) startField.Text = Format.Time(start);
            if (endField != null && !endField.IsKeyboardFocused) endField.Text = Format.Time(end);
            timeline.InvalidateVisual();
        }
        void SetStart(double value) { start = Math.Clamp(value, 0, Math.Max(0, end - 0.1)); media.Seek(start); Update(); }
        void SetEnd(double value) { end = Math.Clamp(value, Math.Min(media.Duration, start + 0.1), media.Duration); media.Seek(end); Update(); }
        var dim = new SolidColorBrush(Color.FromArgb(0xA6, 0xFF, 0xFF, 0xFF));
        timeline.Overlay = (dc, w, h) =>
        {
            var x1 = timeline.XAt(start);
            var x2 = timeline.XAt(end);
            // Dim what will be cut.
            dc.DrawRectangle(dim, null, new Rect(0, 0, Math.Max(0, x1), h));
            dc.DrawRectangle(dim, null, new Rect(x2, 0, Math.Max(0, w - x2), h));
            dc.DrawRoundedRectangle(null, new Pen(Theme.Accent, 3), new Rect(x1 + 1.5, 1.5, Math.Max(20, x2 - x1) - 3, h - 3), Theme.SmallRadiusValue, Theme.SmallRadiusValue);
            foreach (var x in new[] { x1, x2 - 12 })
            {
                dc.DrawRoundedRectangle(Theme.Accent, null, new Rect(x, 0, 12, h), Theme.SmallRadiusValue, Theme.SmallRadiusValue);
                dc.DrawRoundedRectangle(Theme.OnAccent, null, new Rect(x + 4.75, h / 2 - 9, 2.5, 18), 1.25, 1.25);
            }
        };
        var mode = 0;
        timeline.Pressed = (t, p) =>
        {
            var x1 = timeline.XAt(start);
            var x2 = timeline.XAt(end);
            mode = Math.Abs(p.X - x1 - 6) < 12 ? 1 : Math.Abs(p.X - x2 + 6) < 12 ? 2 : 0;
            return mode != 0;
        };
        timeline.Dragged = t => { if (mode == 1) SetStart(t); else if (mode == 2) SetEnd(t); else media.Seek(t); };
        timeline.Released = () => mode = 0;
        stack.Children.Add(timeline);

        var fields = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 8, 0, 4) };
        startField = MediaUI.TimeField(start, SetStart);
        endField = MediaUI.TimeField(end, SetEnd);
        StackPanel Field(string title, TextBox box)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(UI.Text(title, 12, color: Theme.Muted).Pad(0, 0));
            row.Children.Add(new Border { Width = 6 });
            row.Children.Add(box);
            return row;
        }
        var startRow = Field("Start", startField);
        var endRow = Field("End", endField);
        DockPanel.SetDock(startRow, Dock.Left);
        DockPanel.SetDock(endRow, Dock.Right);
        fields.Children.Add(startRow);
        fields.Children.Add(endRow);
        stack.Children.Add(fields);

        void PlaySelection()
        {
            if (media.IsPlaying) { media.Pause(); return; }
            media.Play(media.Current < start || media.Current >= end - 0.05 ? start : null, end);
        }
        if (video) stack.Children.Add(MediaUI.Transport(media, PlaySelection));
        else
        {
            stack.Children.Add(MediaUI.Transport(media, PlaySelection, frames: false));
            stack.Children.Add(UI.Check("Trim silent ends automatically", false, v => silence = v).Pad(0, 4));
            stack.Children.Add(UI.Caption("Silent ends inside the selected range are removed when you save. The preview plays the range as it is.").Pad(0, 0));
        }
        window.Body = stack;
        var apply = UI.Button("Apply", () =>
        {
            var (s, e, trim) = (start, end, silence);
            window.Close();
            Runner.Run("Trim", [media.File], async (f, c) => [await MediaOps.Trim(f[0], s, e, trim, c)]);
        }, primary: true);
        apply.IsDefault = true;
        window.Trailing(apply);
        window.KeyDown += (_, e) => { if (e.Key == Key.Space && Keyboard.FocusedElement is not TextBox) { PlaySelection(); e.Handled = true; } };
        Update();
        return window;
    }
}

/// <summary>Change Speed: a slider over the marked speeds, previewed at that speed; audio keeps its pitch.</summary>
public static class SpeedWindow
{
    private static readonly double[] Marks = [0.25, 0.5, 1, 1.5, 2, 4];

    /// <summary>Maps a 0…5 slider position onto the speeds marked under it, evenly spaced like the labels.</summary>
    public static double SpeedAt(double position)
    {
        var index = Math.Clamp(position, 0, Marks.Length - 1);
        var lower = (int)Math.Floor(index);
        var upper = Math.Min(lower + 1, Marks.Length - 1);
        var value = Marks[lower] + (Marks[upper] - Marks[lower]) * (index - lower);
        // Snap to a mark when close, so 1× is easy to hit again.
        foreach (var mark in Marks) if (Math.Abs(mark - value) < 0.04) value = mark;
        return Math.Round(value * 100) / 100;
    }

    public static double PositionOf(double speed)
    {
        for (var i = 0; i < Marks.Length - 1; i++)
            if (speed <= Marks[i + 1]) return i + (speed - Marks[i]) / (Marks[i + 1] - Marks[i]);
        return Marks.Length - 1;
    }

    private static string X(double speed) => speed.ToString("0.##", CultureInfo.InvariantCulture) + "×";

    public static Window? Make(IReadOnlyList<string> files) => MediaUI.Open(files, Build);

    private static ToolWindow Build(MediaSession media)
    {
        var video = media.Info.HasVideo;
        var speed = 1.0;
        var window = new ToolWindow(video ? "Change Video Speed" : "Change Speed", 560);
        var stack = new StackPanel();
        if (video) stack.Children.Add(MediaUI.Stage(media, 300));
        else { stack.Children.Add(MediaUI.AudioHost(media)); stack.Children.Add(new Timeline(media, 90)); }
        var header = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 12, 0, 2) };
        var label = UI.Text("Playback speed", 12);
        var value = UI.Text(X(1), 13, FontWeights.SemiBold);
        DockPanel.SetDock(label, Dock.Left);
        DockPanel.SetDock(value, Dock.Right);
        header.Children.Add(label);
        header.Children.Add(value);
        stack.Children.Add(header);
        var slider = new Slider { Minimum = 0, Maximum = Marks.Length - 1, Value = PositionOf(1), IsMoveToPointEnabled = true, FlowDirection = FlowDirection.LeftToRight };
        stack.Children.Add(slider);
        // Each label sits under its point on the track, which runs between the thumb's half-widths.
        var marks = new Grid { FlowDirection = FlowDirection.LeftToRight, Height = 18 };
        var markLabels = new List<TextBlock>();
        for (var i = 0; i < Marks.Length; i++)
        {
            var mark = Marks[i];
            var text = UI.Text(X(mark), 10, color: Theme.Muted);
            text.HorizontalAlignment = HorizontalAlignment.Left;
            text.Cursor = Cursors.Hand;
            text.MouseLeftButtonUp += (_, _) => slider.Value = PositionOf(mark);
            markLabels.Add(text);
            marks.Children.Add(text);
        }
        void Place()
        {
            const double thumb = 11;
            for (var i = 0; i < markLabels.Count; i++)
            {
                var center = thumb / 2 + (marks.ActualWidth - thumb) * i / (Marks.Length - 1);
                // DesiredSize counts the margin, so measure the label without it.
                markLabels[i].Margin = new Thickness(0);
                markLabels[i].Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var left = Math.Clamp(center - markLabels[i].DesiredSize.Width / 2, 0, Math.Max(0, marks.ActualWidth - markLabels[i].DesiredSize.Width));
                markLabels[i].Margin = new Thickness(left, 0, 0, 0);
            }
        }
        marks.SizeChanged += (_, _) => Place();
        stack.Children.Add(marks);
        stack.Children.Add(MediaUI.Transport(media, () => media.Play(rate: speed), frames: false).Pad(0, 6));
        var caption = UI.Caption("");
        stack.Children.Add(caption);
        var apply = UI.Button("Apply", () =>
        {
            var chosen = speed;
            window.Close();
            Runner.Run("Change Speed", [media.File], async (f, c) => [await MediaTools.ChangeSpeed(f[0], chosen, c)]);
        }, primary: true);
        void Update()
        {
            speed = SpeedAt(slider.Value);
            value.Text = X(speed);
            for (var i = 0; i < Marks.Length; i++)
            {
                var on = Math.Abs(Marks[i] - speed) < 0.001;
                markLabels[i].FontWeight = on ? FontWeights.Bold : FontWeights.Normal;
                markLabels[i].Foreground = on ? Theme.Ink : Theme.Muted;
            }
            caption.Text = L10n.T($"Audio keeps its pitch. The new length is {Format.Time(media.Duration / speed)}.");
            apply.IsEnabled = Math.Abs(speed - 1) > 0.001;
            if (media.IsPlaying) media.SetRate(speed);
        }
        slider.ValueChanged += (_, _) => Update();
        window.Body = stack;
        apply.IsDefault = true;
        window.Trailing(apply);
        Update();
        return window;
    }
}

/// <summary>Crop Video: the crop frame over a still that follows the scrubber, a ratio and exact pixel sizes.</summary>
public static class CropVideoWindow
{
    public static Window? Make(IReadOnlyList<string> files) => MediaUI.Open(files, Build, thumbnails: 0);

    private static ToolWindow Build(MediaSession media)
    {
        var first = Task.Run(() => media.Frame(0, 1080)).GetAwaiter().GetResult()
                    ?? throw new AdawatException($"Couldn't read a frame from {Path.GetFileName(media.File)}");
        // The crop is typed in the video's upright pixels; the preview frame keeps the same shape.
        var scale = (double)Math.Max(media.Info.Width, media.Info.Height) / Math.Max(first.PixelWidth, first.PixelHeight);
        if (scale <= 0) scale = 1;
        var width = (int)Math.Round(first.PixelWidth * scale);
        var height = (int)Math.Round(first.PixelHeight * scale);
        var window = new ToolWindow("Crop Video", 560);
        var editor = new CropEditor(360) { Source = first, PixelWidth = width, PixelHeight = height };
        var stack = new StackPanel();
        stack.Children.Add(editor);
        if (media.Player != null)
        {
            // The player sits under the crop frame and shows the frames itself once it has opened the file.
            var player = media.Player;
            editor.SetUnderlay(player, hidePicture: false);
        }
        var w = new TextBox { Width = 70, Height = 26, VerticalContentAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Right };
        var h = new TextBox { Width = 70, Height = 26, VerticalContentAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Right };
        var updating = false;
        void ShowSize()
        {
            updating = true;
            w.Text = Math.Round(editor.Crop.Width * width).ToString(CultureInfo.InvariantCulture);
            h.Text = Math.Round(editor.Crop.Height * height).ToString(CultureInfo.InvariantCulture);
            updating = false;
        }
        editor.Changed += ShowSize;
        void Typed()
        {
            if (updating || !int.TryParse(w.Text, out var pw) || !int.TryParse(h.Text, out var ph) || pw <= 0 || ph <= 0) return;
            var cw = Math.Min(1, (double)pw / width);
            var ch = Math.Min(1, (double)ph / height);
            editor.SetCrop(new Rect(Math.Min(editor.Crop.X, 1 - cw), Math.Min(editor.Crop.Y, 1 - ch), cw, ch));
        }
        w.LostFocus += (_, _) => Typed();
        h.LostFocus += (_, _) => Typed();
        stack.Children.Add(UI.Row("Aspect ratio", UI.Picker(CropWindow.Ratios.Select(r => (r.Value, r.Title)).ToList(), null, editor.SetRatio)).Pad(0, 10));
        var size = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
        size.Children.Add(UI.Text("W", 12, color: Theme.Muted).Pad(4, 0));
        size.Children.Add(w);
        size.Children.Add(UI.Text("H", 12, color: Theme.Muted).Pad(8, 0));
        size.Children.Add(h);
        size.Children.Add(UI.Text("px", 12, color: Theme.Muted).Pad(6, 0));
        stack.Children.Add(UI.Row("Size", size));

        var scrub = new Slider { Minimum = 0, Maximum = Math.Max(media.Duration, 0.01), IsMoveToPointEnabled = true, FlowDirection = FlowDirection.LeftToRight, Margin = new Thickness(0, 10, 0, 0) };
        var pending = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        var frameVersion = 0;
        var syncing = false;
        pending.Tick += async (_, _) =>
        {
            pending.Stop();
            if (media.IsPlaying) return;
            var version = ++frameVersion;
            var at = media.Current;
            if (await media.Frame(at, 1080) is { } frame && version == frameVersion && !media.IsPlaying) editor.Source = frame;
        };
        scrub.ValueChanged += (_, _) =>
        {
            if (syncing) return;
            media.Seek(scrub.Value);
        };
        media.Changed += () =>
        {
            if (media.IsPlaying)
            {
                editor.ShowPicture(false);
                pending.Stop();
            }
            else
            {
                editor.ShowPicture(true);
                pending.Stop();
                pending.Start();
            }
            if (syncing) return;
            syncing = true;
            scrub.Value = Math.Clamp(media.Current, scrub.Minimum, scrub.Maximum);
            syncing = false;
        };
        window.Closed += (_, _) => pending.Stop();
        stack.Children.Add(scrub);
        stack.Children.Add(MediaUI.Transport(media).Pad(0, 6));
        ShowSize();
        window.Body = stack;
        window.Leading(UI.Button("Reset", () => { editor.SetRatio(null); editor.SetCrop(new Rect(0, 0, 1, 1)); }));
        var apply = UI.Button("Apply", () =>
        {
            var crop = editor.Crop;
            window.Close();
            Runner.Run("Crop Video", [media.File], (f, c) => MediaTools.Crop(f, crop.X, crop.Y, crop.Width, crop.Height, c));
        }, primary: true);
        apply.IsDefault = true;
        window.Trailing(apply);
        return window;
    }
}

/// <summary>Split Video: split points on the timeline, clips to drop, and the rest exported apart or joined back.</summary>
public static class SplitWindow
{
    public static Window? Make(IReadOnlyList<string> files) => MediaUI.Open(files, Build);

    private static ToolWindow Build(MediaSession media)
    {
        var points = new List<double>();
        var removed = new HashSet<int>();
        int? selected = null;
        var equalClips = 2;
        var joinKept = true;
        List<double> Bounds() => [0, .. points.OrderBy(p => p), media.Duration];
        Action refresh = () => { };
        var window = new ToolWindow("Split Video", 580);
        var stack = new StackPanel();
        stack.Children.Add(MediaUI.Stage(media, 280));
        var header = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 10, 0, 6) };
        var count = UI.Text("", 11, color: Theme.Muted);
        bool CanSplit(double t) => t > 0.05 && t < media.Duration - 0.05 && points.All(p => Math.Abs(p - t) >= 0.05);
        var add = UI.Button("Add Split", () => { }, icon: "");
        DockPanel.SetDock(count, Dock.Left);
        DockPanel.SetDock(add, Dock.Right);
        header.Children.Add(count);
        header.Children.Add(add);
        stack.Children.Add(header);
        var timeline = new Timeline(media, 56);
        var fade = new SolidColorBrush(Color.FromArgb(0xBF, 0xFF, 0xFF, 0xFF));
        timeline.Overlay = (dc, w, h) =>
        {
            var bounds = Bounds();
            for (var i = 0; i < bounds.Count - 1; i++)
            {
                var x1 = timeline.XAt(bounds[i]);
                var x2 = timeline.XAt(bounds[i + 1]);
                if (removed.Contains(i)) dc.DrawRectangle(fade, null, new Rect(x1, 0, Math.Max(2, x2 - x1), h));
                if (selected == i) dc.DrawRoundedRectangle(null, new Pen(Theme.Accent, 3), new Rect(x1 + 1.5, 1.5, Math.Max(2, x2 - x1 - 3), h - 3), Theme.SmallRadiusValue, Theme.SmallRadiusValue);
            }
            foreach (var point in points)
            {
                var x = timeline.XAt(point);
                dc.DrawRoundedRectangle(Theme.OnAccent, new Pen(Theme.Accent, 1), new Rect(x - 1.5, 0, 3, h), 1.5, 1.5);
            }
        };
        timeline.Pressed = (t, _) =>
        {
            media.Seek(t);
            var bounds = Bounds();
            for (var i = 0; i < bounds.Count - 1; i++)
                if (t >= bounds[i] && t <= bounds[i + 1]) { selected = i; break; }
            refresh();
            return true;
        };
        timeline.Dragged = t => media.Seek(t);
        stack.Children.Add(timeline);
        stack.Children.Add(MediaUI.Transport(media));
        stack.Children.Add(UI.Divider());
        var equalRow = new StackPanel { Orientation = Orientation.Horizontal };
        var equalText = UI.Text("2", 13, FontWeights.SemiBold);
        equalText.MinWidth = 26;
        equalText.TextAlignment = TextAlignment.Center;
        equalText.Margin = new Thickness(4, 0, 4, 0);
        equalRow.Children.Add(UI.IconButton("", () => { equalClips = Math.Max(2, equalClips - 1); equalText.Text = equalClips.ToString(); }, "Fewer", 24).Pad(4, 0));
        equalRow.Children.Add(equalText);
        equalRow.Children.Add(UI.IconButton("", () => { equalClips = Math.Min(50, equalClips + 1); equalText.Text = equalClips.ToString(); }, "More", 24).Pad(4, 0));
        equalRow.Children.Add(new Border { Width = 10 });
        equalRow.Children.Add(UI.Button("Set", () =>
        {
            points = Enumerable.Range(1, equalClips - 1).Select(i => media.Duration * i / equalClips).ToList();
            removed.Clear();
            selected = null;
            refresh();
        }).Pad(6, 0));
        stack.Children.Add(UI.Row("Equal clips", equalRow, 34));
        var join = UI.Segmented([(true, "Join the rest into one video"), (false, "Export separate clips")], true, v => joinKept = v);
        join.Margin = new Thickness(0, 6, 0, 0);
        stack.Children.Add(join);
        var hint = UI.Caption("");
        stack.Children.Add(hint.Pad(0, 6));
        var reset = UI.Button("Reset", () => { points.Clear(); removed.Clear(); selected = null; refresh(); });
        var apply = UI.Button("Split Video", () =>
        {
            var (p, r, j) = (points.ToList(), removed.ToHashSet(), joinKept && removed.Count > 0);
            window.Close();
            Runner.Run("Split Video", [media.File], (f, c) => MediaTools.Split(f[0], p, r, j, c));
        }, primary: true);
        void Refresh()
        {
            count.Text = L10n.T(points.Count == 1 ? "1 split point" : $"{points.Count} split points");
            add.IsEnabled = CanSplit(media.Current);
            join.Visibility = removed.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            hint.Text = L10n.T(selected is not { } clip ? "Click or drag the timeline to move the playhead, and click a clip to select it. Delete removes the selected clip. Space plays or pauses."
                : removed.Contains(clip) ? "Press Delete again to keep this clip." : "Press Delete to remove this clip.");
            reset.IsEnabled = points.Count > 0;
            apply.IsEnabled = points.Count > 0 && removed.Count < points.Count + 1;
            timeline.InvalidateVisual();
        }
        refresh = Refresh;
        add.Click += (_, _) =>
        {
            if (!CanSplit(media.Current)) return;
            points.Add(media.Current);
            removed.Clear();
            selected = null;
            Refresh();
        };
        media.Changed += () => add.IsEnabled = CanSplit(media.Current);
        window.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is Key.Delete or Key.Back && selected is { } clip && Keyboard.FocusedElement is not TextBox)
            {
                if (!removed.Remove(clip)) removed.Add(clip);
                Refresh();
                e.Handled = true;
            }
            else if (e.Key == Key.Space && Keyboard.FocusedElement is not TextBox)
            {
                media.Play();
                e.Handled = true;
            }
        };
        window.Body = stack;
        window.Leading(reset);
        apply.IsDefault = true;
        window.Trailing(apply);
        Refresh();
        return window;
    }
}

/// <summary>Save Frames: pick moments while playing or stepping, then save each as a full-size picture.</summary>
public static class FramesWindow
{
    public static Window? Make(IReadOnlyList<string> files) => MediaUI.Open(files, Build);

    private static ToolWindow Build(MediaSession media)
    {
        var frames = new List<FrameEntry>();
        var closed = false;
        var window = new ToolWindow("Video Snapshots", 580);
        var stack = new StackPanel();
        stack.Children.Add(MediaUI.Stage(media, 300));
        stack.Children.Add(new Timeline(media, 44).Pad(0, 10));
        stack.Children.Add(MediaUI.Transport(media));
        stack.Children.Add(UI.Divider());
        var header = new DockPanel { LastChildFill = false };
        var count = UI.Text("", 11, color: Theme.Muted);
        var add = UI.Button("Add Frame", () => { });
        DockPanel.SetDock(count, Dock.Left);
        DockPanel.SetDock(add, Dock.Right);
        header.Children.Add(count);
        header.Children.Add(add);
        stack.Children.Add(header);
        var strip = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
        var scroller = new ScrollViewer { Content = strip, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Margin = new Thickness(0, 8, 0, 0) };
        stack.Children.Add(scroller);
        var save = UI.Button("Save 1 Frame", () => { }, primary: true);
        bool Taken() => frames.Any(f => Math.Abs(f.Time - media.Current) < Math.Max(media.FrameStep / 2, 0.001));
        void Build()
        {
            strip.Children.Clear();
            count.Text = L10n.T($"{frames.Count} selected");
            scroller.Visibility = frames.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            for (var i = 0; i < frames.Count; i++)
            {
                var index = i;
                var frame = frames[i];
                var tile = new Grid { Width = 96, Height = 60, Margin = new Thickness(0, 0, 8, 4), Cursor = Cursors.Hand };
                tile.Children.Add(new Border { CornerRadius = new CornerRadius(Theme.SmallRadiusValue), Background = frame.Image != null ? new ImageBrush(frame.Image) { Stretch = Stretch.UniformToFill } : new SolidColorBrush(Color.FromArgb(0xB3, 0, 0, 0)) });
                var badge = new Border { CornerRadius = new CornerRadius(8), Background = new SolidColorBrush(Color.FromArgb(0x99, 0, 0, 0)), Padding = new Thickness(5, 1, 5, 1), Margin = new Thickness(4),
                                         HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
                                         Child = new TextBlock { Text = Format.Time(frame.Time), FontSize = 9, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White } };
                tile.Children.Add(badge);
                var remove = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), Background = new SolidColorBrush(Color.FromArgb(0xA6, 0, 0, 0)), Margin = new Thickness(4),
                                          HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, ToolTip = L10n.T("Remove selected frame"),
                                          Child = new TextBlock { Text = "", FontFamily = Theme.Icons, FontSize = 7, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
                remove.MouseLeftButtonUp += (_, e) => { frames.RemoveAt(index); Build(); e.Handled = true; };
                tile.Children.Add(remove);
                tile.MouseLeftButtonUp += (_, _) => media.Seek(frame.Time);
                strip.Children.Add(tile);
            }
            ((TextBlock)((StackPanel)save.Content).Children[^1]).Text = L10n.T(frames.Count == 1 ? "Save 1 Frame" : $"Save {frames.Count} Frames");
            save.IsEnabled = frames.Count > 0;
            add.IsEnabled = !Taken();
        }
        add.Click += async (_, _) =>
        {
            if (Taken()) return;
            var time = media.Current;
            var entry = new FrameEntry { Time = time };
            frames.Add(entry);
            frames.Sort((a, b) => a.Time.CompareTo(b.Time));
            Build();
            var image = await media.Frame(time, 120);
            if (closed || !frames.Contains(entry)) return;
            entry.Image = image;
            Build();
        };
        media.Changed += () => add.IsEnabled = !Taken();
        window.Closed += (_, _) => closed = true;
        save.Click += (_, _) =>
        {
            var times = frames.Select(f => f.Time).ToList();
            window.Close();
            Runner.Run("Save Frames", [media.File], (f, c) => MediaTools.SaveFrames(f[0], times, c));
        };
        window.Body = stack;
        save.IsDefault = true;
        window.Trailing(save);
        Build();
        return window;
    }

    private sealed class FrameEntry { public double Time; public BitmapSource? Image; }
}

/// <summary>Redact Video: rectangles drawn on the video, each covering its own stretch of time and styled on its own.</summary>
public static class RedactVideoWindow
{
    public static Window? Make(IReadOnlyList<string> files) => MediaUI.Open(files, Build);

    private sealed class Range
    {
        public double Start, End;
        public RedactStyle Style = new();
    }

    private static ToolWindow Build(MediaSession media)
    {
        var first = Task.Run(() => media.Frame(0, 720)).GetAwaiter().GetResult()
                    ?? throw new AdawatException($"Couldn't read a frame from {Path.GetFileName(media.File)}");
        var defaultStyle = new RedactStyle();
        var window = new ToolWindow("Redact Video", 660);
        var editor = new BoxEditor(250) { Source = first };
        Range NewRange() => new() { Start = 0, End = media.Duration, Style = defaultStyle.Copy() };
        Range RangeOf(BoxEditor.Box box) => box.Tag as Range ?? (Range)(box.Tag = NewRange());
        RedactStyle StyleOf(BoxEditor.Box box) => RangeOf(box).Style;
        editor.NewTag = () => NewRange();
        editor.Visible = box => { var r = RangeOf(box); return r.Start <= media.Current + 0.001 && media.Current <= r.End + 0.001; };
        if (media.Player != null)
        {
            // The player sits under the boxes and plays the video; the FFmpeg frame stays visible while paused.
            var player = media.Player;
            editor.SetUnderlay(player, hidePicture: false);
        }
        var closed = false;
        var pending = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(110) };
        var streamRestart = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        var frameVersion = 0;
        var frameBusy = false;
        var frameDirty = false;
        var playing = false;
        var lastTime = media.Current;
        RedactPreviewStream? stream = null;
        List<VideoRedaction> Areas() => editor.Boxes.Select(b =>
        {
            var r = RangeOf(b);
            return new VideoRedaction(b.Rect.X, b.Rect.Y, b.Rect.Width, b.Rect.Height, r.Start, r.End)
            {
                Blur = r.Style.Blur,
                Color = r.Style.Color,
                BlurStrength = r.Style.Strength,
            };
        }).ToList();
        void StopStream()
        {
            var old = stream;
            stream = null;
            old?.Dispose();
        }
        void StartStream()
        {
            StopStream();
            if (closed || !media.IsPlaying) return;
            var at = media.Current;
            var created = RedactPreviewStream.Create(media.File, at, Areas(), defaultStyle.Blur, defaultStyle.Color, defaultStyle.Strength, first.PixelWidth, first.PixelHeight);
            if (created == null)
            {
                // Without a live stream, fall back to the player with the per-box overlay fill.
                editor.ShowPicture(false);
                Paint();
                editor.Draw();
                return;
            }
            stream = created;
            editor.ShowPicture(true);
            created.FrameReady += bytes =>
            {
                BitmapSource frame;
                try
                {
                    frame = BitmapSource.Create(created.Width, created.Height, 96, 96, PixelFormats.Bgra32, null, bytes, created.Width * 4);
                    frame.Freeze();
                }
                catch (Exception) { return; }
                window.Dispatcher.BeginInvoke(() =>
                {
                    if (closed || !media.IsPlaying || !ReferenceEquals(stream, created)) return;
                    editor.Source = frame;
                });
            };
            created.Start();
            Paint();
        }
        void QueueStreamRestart()
        {
            if (closed || !media.IsPlaying || streamRestart.IsEnabled) return;
            streamRestart.Start();
        }
        streamRestart.Tick += (_, _) =>
        {
            streamRestart.Stop();
            if (closed || !media.IsPlaying) return;
            StartStream();
            editor.Draw();
        };
        void ScheduleFrame()
        {
            if (closed) return;
            frameVersion++;
            frameDirty = true;
            if (media.IsPlaying)
            {
                QueueStreamRestart();
                return;
            }
            if (!frameBusy && !pending.IsEnabled) pending.Start();
        }
        async void TickFrame()
        {
            pending.Stop();
            if (closed || media.IsPlaying || frameBusy) return;
            frameDirty = false;
            frameBusy = true;
            var version = ++frameVersion;
            var at = media.Current;
            var areas = Areas();
            try
            {
                var bytes = await MediaTools.RedactPreview(media.File, at, areas, defaultStyle.Blur, defaultStyle.Color, defaultStyle.Strength, 720);
                if (!closed && !media.IsPlaying && version == frameVersion && Pictures.FromBytes(bytes) is { } frame) editor.Source = frame;
            }
            catch (Exception e)
            {
                Log.Write($"Redact preview failed: {e.Message}");
            }
            finally
            {
                frameBusy = false;
                if (frameDirty && !closed && !media.IsPlaying) pending.Start();
            }
        }
        pending.Tick += (_, _) => TickFrame();
        Action rows_ = () => { };
        void Paint()
        {
            // Filtered frames carry the real blur or solid fill; the overlay is only a fallback when no stream runs.
            editor.FillFor = box =>
            {
                if (!media.IsPlaying || stream != null) return Brushes.Transparent;
                var style = StyleOf(box);
                return style.Blur
                    ? new SolidColorBrush(Color.FromArgb(0x59, 0xFF, 0xFF, 0xFF))
                    : new SolidColorBrush(RedactStyle.ToColor(style.Color));
            };
        }
        Paint();
        var stack = new StackPanel();
        stack.Children.Add(editor);
        var syncingStyle = false;
        var bars = new List<RangeBar>();
        var colorWell = ColorWell.Make(RedactStyle.ToColor(defaultStyle.Color), c =>
        {
            defaultStyle.Color = MediaUI.Rgb(c);
            if (editor.Selected is { } box) StyleOf(box).Color = defaultStyle.Color;
            Paint();
            editor.Draw();
            ScheduleFrame();
        }, out var showColor);
        var colorRow = UI.Row("Color", colorWell, 34);
        var strengthControl = UI.Slider(0, 100, defaultStyle.Strength * 100, v =>
        {
            if (syncingStyle) return;
            defaultStyle.Strength = v / 100;
            if (editor.Selected is { } box) StyleOf(box).Strength = v / 100;
            ScheduleFrame();
        }, v => L10n.T($"{Math.Round(v)}%"));
        var strengthSlider = (Slider)strengthControl.Children[0];
        var blurRow = UI.Row("Blur strength", strengthControl, 34);
        var (stylePicker, selectStyle) = UI.SegmentedSelector([(false, "Solid"), (true, "Blur")], defaultStyle.Blur, v =>
        {
            defaultStyle.Blur = v;
            if (editor.Selected is { } box) StyleOf(box).Blur = v;
            colorRow.Visibility = v ? Visibility.Collapsed : Visibility.Visible;
            blurRow.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
            foreach (var bar in bars) bar.Refresh();
            Paint();
            editor.Draw();
            ScheduleFrame();
        });
        void SyncStyle()
        {
            var style = editor.Selected is { } box ? StyleOf(box) : defaultStyle;
            syncingStyle = true;
            try
            {
                selectStyle(style.Blur);
                strengthSlider.Value = Math.Round(style.Strength * 100);
                showColor(RedactStyle.ToColor(style.Color));
            }
            finally
            {
                syncingStyle = false;
            }
            colorRow.Visibility = style.Blur ? Visibility.Collapsed : Visibility.Visible;
            blurRow.Visibility = style.Blur ? Visibility.Visible : Visibility.Collapsed;
        }
        stack.Children.Add(UI.Row("Style", stylePicker, 38).Pad(0, 8));
        stack.Children.Add(colorRow);
        stack.Children.Add(blurRow);
        stack.Children.Add(UI.Divider());
        var header = new DockPanel { LastChildFill = false };
        var title = UI.Text("Redactions", 12, FontWeights.SemiBold);
        DockPanel.SetDock(title, Dock.Left);
        header.Children.Add(title);
        var trash = UI.IconButton("\uE74D", editor.DeleteSelected, "Delete Redaction", 28);
        var whole = UI.Button("Cover Entire Video", () =>
        {
            if (editor.Selected is not { } box) return;
            var r = RangeOf(box);
            r.Start = 0;
            r.End = media.Duration;
            rows_();
            ScheduleFrame();
        });
        whole.ToolTip = L10n.T("Extends the selected box from the start to the end of the video.");
        whole.Margin = new Thickness(0, 0, 6, 0);
        DockPanel.SetDock(trash, Dock.Right);
        DockPanel.SetDock(whole, Dock.Right);
        header.Children.Add(trash);
        header.Children.Add(whole);
        stack.Children.Add(header);
        var empty = UI.Caption("Draw rectangles on the video to cover areas. Each one gets its own time range here.");
        stack.Children.Add(empty.Pad(0, 6));
        var rows = new StackPanel();
        var rowsScroll = new ScrollViewer
        {
            Content = rows,
            MaxHeight = Math.Clamp(SystemParameters.WorkArea.Height - 690, 38, 114),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Margin = new Thickness(0, 6, 0, 6),
            Padding = new Thickness(0, 0, 8, 0),
        };
        stack.Children.Add(rowsScroll);
        stack.Children.Add(new Timeline(media, 36));
        stack.Children.Add(MediaUI.Transport(media));
        var save = UI.Button("Save Redacted Copy", () =>
        {
            var redactions = Areas();
            window.Close();
            Runner.Run("Redact Video", [media.File], async (f, c) => [await MediaTools.Redact(f[0], redactions, defaultStyle.Blur, defaultStyle.Color, defaultStyle.Strength, c)]);
        }, primary: true);

        void Rows()
        {
            rows.Children.Clear();
            bars.Clear();
            for (var i = 0; i < editor.Boxes.Count; i++)
            {
                var box = editor.Boxes[i];
                var range = RangeOf(box);
                var row = new Grid { Height = 32, Margin = new Thickness(0, 0, 0, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.Children.Add(UI.Text(L10n.T($"{i + 1}"), 11, color: Theme.Muted));
                var bar = new RangeBar(media, range, () => L10n.T($"Box {i + 1} · {(StyleOf(box).Blur ? "Blur" : "Solid")}"),
                    () => box == editor.Selected, () => editor.Select(box), () => media.Seek(range.Start));
                bars.Add(bar);
                Grid.SetColumn(bar, 1);
                row.Children.Add(bar);
                TextBox? startField = null, endField = null;
                void SyncFields()
                {
                    if (startField != null && !startField.IsKeyboardFocused) startField.Text = Format.Time(range.Start);
                    if (endField != null && !endField.IsKeyboardFocused) endField.Text = Format.Time(range.End);
                }
                void SetStart(double value)
                {
                    range.Start = Math.Clamp(value, 0, Math.Max(0, range.End - 0.1));
                    media.Seek(range.Start);
                    bar.InvalidateVisual();
                    editor.Draw();
                    SyncFields();
                }
                void SetEnd(double value)
                {
                    range.End = Math.Clamp(value, Math.Min(media.Duration, range.Start + 0.1), media.Duration);
                    media.Seek(range.End);
                    bar.InvalidateVisual();
                    editor.Draw();
                    SyncFields();
                }
                startField = MediaUI.TimeField(range.Start, SetStart);
                endField = MediaUI.TimeField(range.End, SetEnd);
                bar.RangeChanged = () => { SyncFields(); editor.Draw(); };
                StackPanel Field(string title, TextBox box)
                {
                    var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                    panel.Children.Add(UI.Text(title, 10, color: Theme.Muted).Pad(0, 0));
                    panel.Children.Add(new Border { Width = 4 });
                    panel.Children.Add(box);
                    return panel;
                }
                var startWrap = Field("Start", startField);
                Grid.SetColumn(startWrap, 2);
                row.Children.Add(startWrap);
                var endWrap = Field("End", endField);
                Grid.SetColumn(endWrap, 3);
                row.Children.Add(endWrap);
                rows.Children.Add(row);
            }
            empty.Visibility = editor.Boxes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            whole.IsEnabled = trash.IsEnabled = editor.Selected != null;
            save.IsEnabled = editor.Boxes.Count > 0;
            editor.Draw();
            if (editor.Selected is { } selected && editor.Boxes.Count > 0 && ReferenceEquals(selected, editor.Boxes[^1])) rowsScroll.ScrollToEnd();
        }
        rows_ = Rows;
        editor.Changed += () => { Rows(); ScheduleFrame(); };
        editor.LiveChanged += ScheduleFrame;
        editor.SelectionChanged += () =>
        {
            whole.IsEnabled = trash.IsEnabled = editor.Selected != null;
            foreach (var bar in bars) bar.Refresh();
            SyncStyle();
        };
        media.Changed += () =>
        {
            var now = media.Current;
            if (media.IsPlaying)
            {
                pending.Stop();
                frameVersion++;
                frameDirty = false;
                if (!playing)
                {
                    playing = true;
                    lastTime = now;
                    StartStream();
                }
                else if (now < lastTime - 0.05 || now > lastTime + 0.5)
                {
                    // The playhead jumped while playing (seek, range edit): rebuild the filtered stream there.
                    QueueStreamRestart();
                }
                lastTime = now;
            }
            else
            {
                if (playing)
                {
                    playing = false;
                    StopStream();
                }
                editor.ShowPicture(true);
                pending.Stop();
                frameVersion++;
                frameDirty = true;
                if (!frameBusy) pending.Start();
                Paint();
            }
            editor.Draw();
        };
        window.Closed += (_, _) =>
        {
            closed = true;
            playing = false;
            frameVersion++;
            frameDirty = false;
            pending.Stop();
            streamRestart.Stop();
            StopStream();
        };
        window.Body = stack;
        save.IsDefault = true;
        window.Trailing(save);
        SyncStyle();
        Rows();
        return window;
    }

    /// <summary>One redaction's time range: the bar selects and seeks; its two white edges drag.</summary>
    private sealed class RangeBar : FrameworkElement
    {
        private readonly MediaSession _media;
        private readonly Range _range;
        private readonly Func<string> _label;
        private readonly Func<bool> _selected;
        private readonly Action _select;
        private readonly Action _seek;
        public Action? RangeChanged { get; set; }
        private int _edge;

        public RangeBar(MediaSession media, Range range, Func<string> label, Func<bool> selected, Action select, Action seek)
        {
            (_media, _range, _label, _selected, _select, _seek) = (media, range, label, selected, select, seek);
            FlowDirection = FlowDirection.LeftToRight;
            Cursor = Cursors.Hand;
            media.Changed += InvalidateVisual;
        }

        public void Refresh() => InvalidateVisual();

        private double X(double t) => t / Math.Max(0.001, _media.Duration) * ActualWidth;

        protected override void OnRender(DrawingContext dc)
        {
            var (w, h) = (ActualWidth, ActualHeight);
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(0x0D, Theme.Ink.Color.R, Theme.Ink.Color.G, Theme.Ink.Color.B)), null, new Rect(0, 0, w, h), Theme.SmallRadiusValue, Theme.SmallRadiusValue);
            var x1 = X(_range.Start);
            var x2 = X(_range.End);
            var bar = new Rect(x1, 0, Math.Max(12, x2 - x1), h);
            var fill = Color.FromArgb((byte)(_selected() ? 0xBF : 0x73), Theme.AccentColor.R, Theme.AccentColor.G, Theme.AccentColor.B);
            dc.DrawRoundedRectangle(new SolidColorBrush(fill), null, bar, Theme.SmallRadiusValue, Theme.SmallRadiusValue);
            var text = new FormattedText(_label(), CultureInfo.CurrentUICulture, Theme.Direction, new Typeface(Theme.Font, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 10, Theme.OnAccent, 1.0);
            if (text.Width < bar.Width - 16) dc.DrawText(text, new Point(bar.X + (bar.Width - text.Width) / 2 + (Theme.Direction == FlowDirection.RightToLeft ? text.Width : 0), (h - text.Height) / 2));
            dc.DrawRoundedRectangle(Theme.OnAccent, null, new Rect(x1, h / 2 - 8, 6, 16), 3, 3);
            dc.DrawRoundedRectangle(Theme.OnAccent, null, new Rect(Math.Max(x1 + 6, x2 - 6), h / 2 - 8, 6, 16), 3, 3);
            var playhead = X(_media.Current);
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(0xB3, Theme.Ink.Color.R, Theme.Ink.Color.G, Theme.Ink.Color.B)), null, new Rect(playhead - 0.5, 0, 1, h));
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            _select();
            var x = e.GetPosition(this).X;
            _edge = Math.Abs(x - X(_range.Start) - 3) < 9 ? 1 : Math.Abs(x - X(_range.End) + 3) < 9 ? 2 : 0;
            if (_edge == 0) _seek();
            else CaptureMouse();
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_edge == 0 || e.LeftButton != MouseButtonState.Pressed) return;
            var t = Math.Clamp(e.GetPosition(this).X / Math.Max(1, ActualWidth), 0, 1) * _media.Duration;
            if (_edge == 1) _range.Start = Math.Clamp(t, 0, _range.End - 0.1);
            else _range.End = Math.Clamp(t, _range.Start + 0.1, _media.Duration);
            _media.Seek(_edge == 1 ? _range.Start : _range.End);
            RangeChanged?.Invoke();
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            _edge = 0;
            ReleaseMouseCapture();
        }
    }
}
