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

/// <summary>Normalize Volume: the file's loudness now, and targets for loudness, range and true peak.</summary>
public static class NormalizeWindow
{
    public static Window? Make(IReadOnlyList<string> files) => MediaUI.Open(files, Build);

    private static ToolWindow Build(MediaSession media)
    {
        double target = -16, range = 11, peak = -1.5;
        var window = new ToolWindow("Normalize Volume", 480);
        var stack = new StackPanel();
        stack.Children.Add(MediaUI.AudioHost(media));
        var header = new DockPanel { LastChildFill = false };
        var name = UI.Text("", 11, color: Theme.Muted);
        name.Text = Path.GetFileName(media.File);
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.MaxWidth = 340;
        var length = UI.Text(Format.Time(media.Duration), 11, color: Theme.Muted);
        DockPanel.SetDock(name, Dock.Left);
        DockPanel.SetDock(length, Dock.Right);
        header.Children.Add(name);
        header.Children.Add(length);
        stack.Children.Add(header);
        var timeline = new Timeline(media, 150) { Margin = new Thickness(0, 8, 0, 4) };
        if (media.Info.HasVideo) timeline.Levels = [];
        stack.Children.Add(timeline);
        stack.Children.Add(MediaUI.Transport(media, frames: false));
        var measured = UI.Text("", 11, color: Theme.Muted);
        measured.Visibility = Visibility.Collapsed;
        stack.Children.Add(measured.Pad(0, 6));
        var sliders = new List<System.Windows.Controls.Slider>();
        StackPanel Setting(string title, double value, double min, double max, double step, string unit, Action<double> set)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            var row = new DockPanel { LastChildFill = false };
            var label = UI.Text(title, 12);
            string Show(double v) => $"{v.ToString(step < 1 ? "0.0" : "0", CultureInfo.InvariantCulture)} {unit}";
            var shown = UI.Text(Show(value), 12);
            DockPanel.SetDock(label, Dock.Left);
            DockPanel.SetDock(shown, Dock.Right);
            row.Children.Add(label);
            row.Children.Add(shown);
            var slider = new System.Windows.Controls.Slider { Minimum = min, Maximum = max, Value = value, TickFrequency = step, IsSnapToTickEnabled = true, IsMoveToPointEnabled = true, Margin = new Thickness(0, 4, 0, 0) };
            slider.ValueChanged += (_, e) => { set(e.NewValue); shown.Text = Show(e.NewValue); };
            sliders.Add(slider);
            panel.Children.Add(row);
            panel.Children.Add(slider);
            return panel;
        }
        stack.Children.Add(Setting("Target loudness", target, -24, -5, 1, "LUFS", v => target = v));
        stack.Children.Add(Setting("Loudness range", range, 1, 20, 1, "LU", v => range = v));
        stack.Children.Add(Setting("True peak limit", peak, -9, 0, 0.5, "dBTP", v => peak = v));
        stack.Children.Add(UI.Caption("−16 LUFS is a balanced default for spoken audio and music. The true peak limit helps prevent clipping after encoding.").Pad(0, 10));
        window.Body = stack;
        window.Leading(UI.Button("Restore Defaults", () => { sliders[0].Value = -16; sliders[1].Value = 11; sliders[2].Value = -1.5; }));
        var apply = UI.Button("Normalize Audio", () =>
        {
            var (t, r, p) = (target, range, peak);
            window.Close();
            Runner.Run("Normalize Volume", [media.File], (f, c) => MediaOps.Normalize(f, t, r, p, c));
        }, primary: true);
        apply.IsDefault = true;
        window.Trailing(apply);
        window.Loaded += async (_, _) =>
        {
            if (await Task.Run(() => MediaOps.MeasureLoudness(media.File)) is not { } loudness) return;
            measured.Text = L10n.T($"Now: {loudness.I} LUFS · peak {loudness.Tp} dBTP · range {loudness.Lra} LU");
            measured.Visibility = Visibility.Visible;
        };
        return window;
    }
}

/// <summary>Audio Visualizer: a video of the sound as a moving waveform, or over a still picture, in a chosen shape.</summary>
public static class VisualizerWindow
{
    public static Window? Make(IReadOnlyList<string> files) => MediaUI.Open(files, Build, bars: 90);

    private static ToolWindow Build(MediaSession media)
    {
        var still = false;
        string? image = null;
        BitmapSource? picture = null;
        var shape = VisualizerShape.Landscape;
        var colorPicked = false;
        var color = Theme.AccentColor;
        var window = new ToolWindow("Audio Visualizer", 480);
        var stack = new StackPanel();
        stack.Children.Add(MediaUI.AudioHost(media));
        var preview = new PreviewFrame(media) { Height = 300 };
        stack.Children.Add(preview);
        var create = UI.Button("Create Visualization", () => { }, primary: true);
        void Update()
        {
            preview.Shape = shape;
            preview.Color = color;
            preview.Picture = still ? picture : null;
            preview.Still = still;
            preview.InvalidateVisual();
            create.IsEnabled = !still || image != null;
        }
        var imageButton = UI.Button("Choose Image…", () => { });
        var imageRow = UI.Row("Image", imageButton, 34);
        imageRow.Visibility = Visibility.Collapsed;
        var colorWell = ColorWell.Make(color, c => { color = c; colorPicked = true; Update(); });
        var colorRow = UI.Row("Color", colorWell, 34);
        void SyncColorToTheme()
        {
            if (colorPicked) return;
            color = Theme.AccentColor;
            if (colorWell.Background is SolidColorBrush swatch) swatch.Color = color;
            Update();
        }
        Theme.Changed += SyncColorToTheme;
        window.Closed += (_, _) => Theme.Changed -= SyncColorToTheme;
        stack.Children.Add(UI.Row("Style", UI.Picker([(false, "Waveform"), (true, "Still image")], false, v =>
        {
            still = v;
            imageRow.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
            colorRow.Visibility = v ? Visibility.Collapsed : Visibility.Visible;
            Update();
        }), 36).Pad(0, 10));
        stack.Children.Add(imageRow);
        stack.Children.Add(colorRow);
        stack.Children.Add(UI.Row("Shape", UI.Picker(Enum.GetValues<VisualizerShape>().Select(s => (s, s.Title())).ToList(), shape, s => { shape = s; Update(); }), 36));
        imageButton.Click += (_, _) =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Title = L10n.T("Choose an image for the visualization."), Filter = "Images|*.png;*.jpg;*.jpeg;*.webp;*.heic;*.bmp;*.gif;*.tif;*.tiff" };
            if (dialog.ShowDialog(window) != true) return;
            try
            {
                var (loaded, _, _) = Pictures.LoadPreview(dialog.FileName, 800);
                using (loaded) picture = Pictures.ToBitmap(loaded);
                image = dialog.FileName;
                ((TextBlock)((StackPanel)imageButton.Content).Children[^1]).Text = Path.GetFileName(image);
            }
            catch (Exception) { Hud.Shared.ShowMessage(L10n.T($"Could not read {Path.GetFileName(dialog.FileName)}"), Hud.Style.Failure); }
            Update();
        };
        media.StripLoaded += preview.InvalidateVisual;
        window.Body = stack;
        create.Click += (_, _) =>
        {
            var (file, s, rgb) = (still ? image : null, shape, MediaUI.Rgb(color));
            window.Close();
            Runner.Run("Create Visualization", [media.File], async (f, c) => [await MediaTools.Visualize(f[0], file, s, rgb, c)]);
        };
        create.IsDefault = true;
        window.Trailing(create);
        Update();
        return window;
    }

    /// <summary>The result's frame: black in the chosen shape, with the waveform or the picture.</summary>
    private sealed class PreviewFrame(MediaSession media) : FrameworkElement
    {
        public VisualizerShape Shape { get; set; }
        public Color Color { get; set; }
        public BitmapSource? Picture { get; set; }
        public bool Still { get; set; }

        protected override void OnRender(DrawingContext dc)
        {
            var (pw, ph) = Shape.Size();
            var scale = Math.Min(ActualWidth / pw, ActualHeight / ph);
            var size = new Size(pw * scale, ph * scale);
            var frame = new Rect((ActualWidth - size.Width) / 2, (ActualHeight - size.Height) / 2, size.Width, size.Height);
            dc.PushClip(new RectangleGeometry(frame, Theme.MediumRadiusValue, Theme.MediumRadiusValue));
            dc.DrawRectangle(Brushes.Black, null, frame);
            if (Still && Picture != null)
            {
                var fit = Math.Min(frame.Width / Picture.PixelWidth, frame.Height / Picture.PixelHeight);
                var shown = new Size(Picture.PixelWidth * fit, Picture.PixelHeight * fit);
                dc.DrawImage(Picture, new Rect(frame.X + (frame.Width - shown.Width) / 2, frame.Y + (frame.Height - shown.Height) / 2, shown.Width, shown.Height));
            }
            else if (!Still && media.Waveform.Length > 0)
            {
                var band = Math.Min(120, frame.Height * 0.6);
                Timeline.DrawWave(dc, media.Waveform, new Rect(frame.X + 18, frame.Y + (frame.Height - band) / 2, frame.Width - 36, band), new SolidColorBrush(Color));
            }
            dc.Pop();
        }
    }
}

/// <summary>Convert Channels: every channel's waveform with a solo preview, then mono or stereo with per-side volume.</summary>
public static class ChannelsWindow
{
    public static Window? Make(IReadOnlyList<string> files) => MediaUI.Open(files, Build, bars: 160);

    private static ToolWindow Build(MediaSession media)
    {
        var video = media.Info.HasVideo;
        var channels = Math.Max(1, media.Info.AudioChannels);
        var mono = false;
        double left = 1, right = 1;
        var stereo = channels >= 2;
        var preview = new PreviewPlayer();
        var closed = false;
        var window = new ToolWindow("Convert Channels", video ? 600 : 540);
        var stack = new StackPanel();
        if (video) stack.Children.Add(MediaUI.Stage(media, 240));
        else stack.Children.Add(MediaUI.AudioHost(media));
        var timeline = new Timeline(media, video ? 60 : 72) { Margin = new Thickness(0, 8, 0, 0) };
        if (video) timeline.Levels = [];
        stack.Children.Add(timeline);
        stack.Children.Add(MediaUI.Transport(media, frames: false).Pad(0, 4));
        stack.Children.Add(UI.Divider());
        stack.Children.Add(UI.Text("Channel previews", 11, color: Theme.Muted).Pad(0, 4));
        var waves = new List<Timeline>();
        var soloButtons = new List<Button>();
        var names = MediaTools.ChannelNames(media.Info);
        for (var channel = 0; channel < channels; channel++)
        {
            var index = channel;
            var row = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
            var name = names[channel];
            var badge = new Border { Width = 30, Height = 24, CornerRadius = new CornerRadius(12), Background = Theme.AccentSoft, HorizontalAlignment = HorizontalAlignment.Left,
                                     Child = new TextBlock { Text = name, FontSize = name.Length > 2 ? 8.5 : 10, FontWeight = FontWeights.SemiBold, Foreground = Theme.Ink, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            row.Children.Add(badge);
            var wave = new Timeline(media, 40) { Levels = [], WaveBrush = Theme.InkTint(0x59), ShowPlayhead = false };
            wave.Pressed = (t, _) => { media.Seek(t); return true; };
            wave.Dragged = t => media.Seek(t);
            Grid.SetColumn(wave, 1);
            row.Children.Add(wave);
            waves.Add(wave);
            var solo = UI.IconButton("\uE768", () => preview.Toggle($"solo{index}", token =>
                MediaTools.PreviewAudio(media.File, MediaTools.ChannelFilter(media.Info, true, 1, 1, index), false, token, media.Current, 10)), "Play this channel on its own", 28);
            solo.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(solo, 2);
            row.Children.Add(solo);
            soloButtons.Add(solo);
            stack.Children.Add(row);
        }
        void PlayOutput(bool restart)
        {
            var render = OutputRender();
            if (restart) preview.Restart("output", render);
            else preview.Toggle("output", render);
        }
        Func<CancellationToken, Task<string>> OutputRender()
        {
            var filter = MediaTools.ChannelFilter(media.Info, mono, left, right);
            var start = media.Current;
            return token => MediaTools.PreviewAudio(media.File, filter, false, token, start, 10);
        }
        var pendingOutput = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        pendingOutput.Tick += (_, _) =>
        {
            pendingOutput.Stop();
            if (preview.Playing == "output") PlayOutput(restart: true);
        };
        void ScheduleOutput()
        {
            if (preview.Playing != "output") return;
            pendingOutput.Stop();
            pendingOutput.Start();
        }
        stack.Children.Add(UI.Divider());
        stack.Children.Add(UI.Row("Output", UI.Segmented([(true, "Mono"), (false, "Stereo")], false, v => { mono = v; ScheduleOutput(); }), 36));
        string Percent(double v) => L10n.T($"{Math.Round(v * 100)}%");
        stack.Children.Add(UI.Row("Left volume", UI.Slider(0, 1.5, 1, v => { left = v; ScheduleOutput(); }, Percent, width: 200)));
        stack.Children.Add(UI.Row("Right volume", UI.Slider(0, 1.5, 1, v => { right = v; ScheduleOutput(); }, Percent, width: 200)));
        var playOutput = UI.Button("Play Output", () => PlayOutput(restart: false), icon: "\uE768");
        stack.Children.Add(UI.Row("Preview", playOutput, 36));
        preview.Changed += () =>
        {
            for (var i = 0; i < soloButtons.Count; i++) ((TextBlock)soloButtons[i].Content).Text = preview.Playing == $"solo{i}" ? "\uE71A" : "\uE768";
            var content = (StackPanel)playOutput.Content;
            ((TextBlock)content.Children[0]).Text = preview.Playing == "output" ? "\uE71A" : "\uE768";
            ((TextBlock)content.Children[^1]).Text = L10n.T(preview.Playing == "output" ? "Stop" : "Play Output");
        };
        window.Closed += (_, _) => { closed = true; pendingOutput.Stop(); preview.Dispose(); };
        window.Loaded += async (_, _) =>
        {
            for (var channel = 0; channel < channels; channel++)
            {
                if (closed) return;
                var index = channel;
                waves[index].Levels = await Task.Run(() => MediaOps.Waveform(media.File, 160, channels > 1 ? index : null));
                waves[index].InvalidateVisual();
            }
        };
        window.Body = stack;
        var apply = UI.Button("Apply", () =>
        {
            var (m, l, r) = (mono, left, right);
            window.Close();
            Runner.Run("Convert Channels", [media.File], async (f, c) => [await MediaTools.ConvertChannels(f[0], m, l, r, c)]);
        }, primary: true);
        apply.IsDefault = true;
        window.Trailing(apply);
        return window;
    }
}

/// <summary>Bleep: a dedicated bleep lane, a waveform or video timeline, a preview of the bleeped sound, then save.</summary>
public static class BleepWindow
{
    public static Window? Make(IReadOnlyList<string> files) => MediaUI.Open(files, Build);

    private sealed class Section { public double Start, End; }

    private static ToolWindow Build(MediaSession media)
    {
        var sections = new List<Section>();
        Section? selected = null;
        var video = media.Info.HasVideo;
        var name = video ? "Bleep Video" : "Bleep Audio";
        var kind = video ? "Video" : "Audio";
        var minLength = Math.Min(0.05, Math.Max(0.001, media.Duration / 4));
        var preview = new PreviewPlayer();
        var window = new ToolWindow(name, video ? 620 : 560);
        var stack = new StackPanel();
        if (video) stack.Children.Add(MediaUI.Stage(media, 240));
        else stack.Children.Add(MediaUI.AudioHost(media));

        void StopPreview() { if (preview.Playing != null) preview.Stop(); }
        // The normal transport plays the original sound; stop the bleeped preview so the two never overlap.
        stack.Children.Add(MediaUI.Transport(media, () => { StopPreview(); media.Play(); }, frames: video).Pad(0, video ? 6 : 4));

        var header = new DockPanel { LastChildFill = false, Margin = new Thickness(0, video ? 4 : 2, 0, 0) };
        var title = new StackPanel { Orientation = Orientation.Horizontal };
        title.Children.Add(UI.Text("Bleeps", 12, FontWeights.SemiBold));
        var count = UI.Text("0", 12, color: Theme.Muted).Pad(6, 0);
        title.Children.Add(count);
        DockPanel.SetDock(title, Dock.Left);
        header.Children.Add(title);
        var entire = UI.Button($"Bleep Entire {kind}", () => { });
        DockPanel.SetDock(entire, Dock.Right);
        header.Children.Add(entire);
        stack.Children.Add(header);

        var grid = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var labels = new StackPanel();
        labels.Children.Add(new Border { Height = 46, Child = UI.Text("Bleeps", 11, color: Theme.Muted) });
        labels.Children.Add(new Border { Height = video ? 58 : 68, Child = UI.Text(kind, 11, color: Theme.Muted) });
        grid.Children.Add(labels);
        var lanes = new StackPanel();
        Grid.SetColumn(lanes, 1);
        grid.Children.Add(lanes);

        // A plain lane with no thumbnails or waveform: only bleep sections live here.
        var layer = new Timeline(media, 46) { Levels = [], ShowMedia = false, ShowPlayhead = true, Margin = new Thickness(0, 2, 0, 2) };
        lanes.Children.Add(layer);
        var track = new Timeline(media, video ? 58 : 68);
        lanes.Children.Add(track.Pad(0, 2));
        var ends = new DockPanel { LastChildFill = false, FlowDirection = FlowDirection.LeftToRight };
        var zero = UI.Text("0:00.00", 10, color: Theme.Muted);
        var total = UI.Text(Format.Time(media.Duration), 10, color: Theme.Muted);
        DockPanel.SetDock(zero, Dock.Left);
        DockPanel.SetDock(total, Dock.Right);
        ends.Children.Add(zero);
        ends.Children.Add(total);
        lanes.Children.Add(ends);
        stack.Children.Add(grid);

        // Exact time fields for the selected bleep; always present so the window does not jump when selection changes.
        var previewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        Button remove = null!, bleeped = null!, reset = null!, save = null!;
        TextBox startField = null!, endField = null!;
        var selectedRow = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 8, 0, 0) };
        startField = MediaUI.TimeField(0, t => SetSelectedStart(t));
        endField = MediaUI.TimeField(0, t => SetSelectedEnd(t));
        var fields = new StackPanel { Orientation = Orientation.Horizontal };
        fields.Children.Add(UI.Text("Bleep", 12, color: Theme.Muted));
        fields.Children.Add(new Border { Width = 8 });
        fields.Children.Add(UI.Text("Start", 12, color: Theme.Muted));
        fields.Children.Add(new Border { Width = 6 });
        fields.Children.Add(startField);
        fields.Children.Add(new Border { Width = 10 });
        fields.Children.Add(UI.Text("End", 12, color: Theme.Muted));
        fields.Children.Add(new Border { Width = 6 });
        fields.Children.Add(endField);
        DockPanel.SetDock(fields, Dock.Left);
        selectedRow.Children.Add(fields);
        remove = UI.IconButton("\uE74D", () => { }, "Remove selected bleep", 28);
        DockPanel.SetDock(remove, Dock.Right);
        selectedRow.Children.Add(remove);
        stack.Children.Add(selectedRow);

        stack.Children.Add(UI.Caption("Drag across the Bleeps lane to add a bleep. Drag a bleep to move it, or either end to resize it; click empty space to move the playhead. Delete removes the selected bleep. With Bleeps previews 12 seconds of the bleeped audio from the playhead.").Pad(0, 6));
        stack.Children.Add(UI.Divider());

        Func<CancellationToken, Task<string>> RenderBleeped()
        {
            var offset = Math.Clamp(media.Current, 0, Math.Max(0, media.Duration - 0.5));
            var length = Math.Min(12, Math.Max(0.5, media.Duration - offset));
            var ranges = sections.Select(s => (s.Start, s.End)).OrderBy(r => r.Start).ToList();
            var filter = MediaTools.BleepFilter(ranges, media.Duration, offset, length, media.Info.AudioChannels, media.Info.AudioLayout);
            return token => MediaTools.PreviewAudio(media.File, filter, true, token, offset, length);
        }
        bleeped = UI.Button("With Bleeps", () => { }, icon: "\uE768");
        bleeped.Click += (_, _) =>
        {
            if (preview.Playing == "bleeped") { preview.Stop(); return; }
            media.Pause();
            preview.Toggle("bleeped", RenderBleeped());
        };
        previewTimer.Tick += (_, _) =>
        {
            previewTimer.Stop();
            if (preview.Playing == "bleeped") preview.Restart("bleeped", RenderBleeped());
        };
        stack.Children.Add(UI.Row("Preview", bleeped, 36));
        reset = UI.Button("Reset", () => { });
        save = UI.Button("Save Bleeped Copy", () => { }, primary: true);

        void RemoveSelected()
        {
            if (selected == null) return;
            sections.Remove(selected);
            selected = null;
            Refresh();
        }

        void SetSelectedStart(double t)
        {
            if (selected == null) return;
            selected.Start = Math.Clamp(t, 0, Math.Max(0, selected.End - minLength));
            if (selected.End - selected.Start < minLength) selected.End = Math.Min(media.Duration, selected.Start + minLength);
            Refresh();
        }

        void SetSelectedEnd(double t)
        {
            if (selected == null) return;
            var lower = Math.Min(media.Duration, selected.Start + minLength);
            selected.End = Math.Clamp(t, lower, media.Duration);
            if (selected.End - selected.Start < minLength) selected.Start = Math.Max(0, selected.End - minLength);
            Refresh();
        }

        void Refresh()
        {
            if (selected != null && !sections.Contains(selected)) selected = null;
            count.Text = L10n.T($"{sections.Count}");
            selectedRow.IsEnabled = selected != null;
            remove.IsEnabled = selected != null;
            reset.IsEnabled = save.IsEnabled = bleeped.IsEnabled = sections.Count > 0;
            if (selected != null)
            {
                if (!startField.IsKeyboardFocused) startField.Text = Format.Time(selected.Start);
                if (!endField.IsKeyboardFocused) endField.Text = Format.Time(selected.End);
            }
            else if (!startField.IsKeyboardFocused && !endField.IsKeyboardFocused)
            {
                startField.Text = Format.Time(0);
                endField.Text = Format.Time(0);
            }
            if (sections.Count == 0 && preview.Playing == "bleeped") preview.Stop();
            layer.InvalidateVisual();
            if (preview.Playing == "bleeped" && sections.Count > 0) { previewTimer.Stop(); previewTimer.Start(); }
        }

        var trackBrush = Theme.InkTint(0x10);
        layer.Overlay = (dc, w, h) =>
        {
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), Theme.SmallRadiusValue, Theme.SmallRadiusValue));
            dc.DrawRoundedRectangle(trackBrush, null, new Rect(0, 0, w, h), Theme.SmallRadiusValue, Theme.SmallRadiusValue);
            if (sections.Count == 0)
            {
                var hint = new FormattedText(L10n.T("Drag here to add a bleep"), CultureInfo.CurrentUICulture, Theme.Direction,
                    new Typeface(Theme.Font, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 11, Theme.Muted, 1.0);
                dc.DrawText(hint, new Point((w - hint.Width) / 2, (h - hint.Height) / 2));
                dc.Pop();
                return;
            }
            foreach (var s in sections)
            {
                var x1 = layer.XAt(s.Start);
                var x2 = layer.XAt(s.End);
                var rect = new Rect(Math.Min(x1, w - 1), 0, Math.Max(6, x2 - x1), h);
                var fill = Color.FromArgb((byte)(s == selected ? 0xDD : 0xA6), Theme.AccentColor.R, Theme.AccentColor.G, Theme.AccentColor.B);
                dc.DrawRoundedRectangle(new SolidColorBrush(fill), null, rect, Theme.SmallRadiusValue, Theme.SmallRadiusValue);
                if (s == selected)
                    dc.DrawRoundedRectangle(null, new Pen(Theme.Ink, 1.5), new Rect(rect.X + 0.75, 0.75, Math.Max(1, rect.Width - 1.5), Math.Max(1, h - 1.5)), Theme.SmallRadiusValue, Theme.SmallRadiusValue);
                dc.DrawRoundedRectangle(Theme.OnAccent, null, new Rect(rect.X + 4, h / 2 - 8, 2.5, 16), 1.25, 1.25);
                dc.DrawRoundedRectangle(Theme.OnAccent, null, new Rect(rect.Right - 6.5, h / 2 - 8, 2.5, 16), 1.25, 1.25);
                var text = new FormattedText(L10n.T("Bleep"), CultureInfo.CurrentUICulture, Theme.Direction,
                    new Typeface(Theme.Font, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 10, Theme.OnAccent, 1.0);
                if (text.Width < rect.Width - 20)
                    dc.DrawText(text, new Point(rect.X + (rect.Width - text.Width) / 2 + (Theme.Direction == FlowDirection.RightToLeft ? text.Width : 0), (h - text.Height) / 2));
            }
            dc.Pop();
        };
        // 0 none, 1 move, 2 resize start, 3 resize end, 4 draw a new section.
        var mode = 0;
        double pressTime = 0;
        (double Start, double End) origin = default;
        Section? previous = null;
        var newSection = false;
        layer.Pressed = (t, p) =>
        {
            pressTime = t;
            previous = selected;
            var edge = Math.Max(0.001, 7 * media.Duration / Math.Max(1, layer.ActualWidth));
            bool NearStart(Section s) => Math.Abs(s.Start - t) <= edge;
            bool NearEnd(Section s) => Math.Abs(s.End - t) <= edge;
            bool Covers(Section s) => s.Start <= t && t <= s.End;
            Section? hit = null;
            // Prefer the selected bleep, then the last one in the list, so overlapping sections remain reachable.
            if (selected != null && sections.Contains(selected) && (NearStart(selected) || NearEnd(selected) || Covers(selected))) hit = selected;
            if (hit == null)
            {
                for (var i = sections.Count - 1; i >= 0; i--)
                    if (NearStart(sections[i]) || NearEnd(sections[i]) || Covers(sections[i])) { hit = sections[i]; break; }
            }
            if (hit == null)
            {
                selected = new Section { Start = t, End = t };
                sections.Add(selected);
                mode = 4;
                newSection = true;
                origin = (t, t);
                Refresh();
                return true;
            }
            selected = hit;
            origin = (hit.Start, hit.End);
            newSection = false;
            if (NearStart(hit) && (!NearEnd(hit) || Math.Abs(hit.Start - t) <= Math.Abs(hit.End - t))) mode = 2;
            else if (NearEnd(hit)) mode = 3;
            else mode = 1;
            Refresh();
            return true;
        };
        layer.Dragged = t =>
        {
            if (selected == null) return;
            var delta = t - pressTime;
            switch (mode)
            {
                case 1:
                    var length = origin.End - origin.Start;
                    selected.Start = Math.Clamp(origin.Start + delta, 0, Math.Max(0, media.Duration - length));
                    selected.End = selected.Start + length;
                    break;
                case 2:
                    selected.Start = Math.Clamp(t, 0, Math.Max(0, origin.End - minLength));
                    if (selected.End - selected.Start < minLength) selected.End = Math.Min(media.Duration, selected.Start + minLength);
                    break;
                case 3:
                    selected.End = Math.Clamp(t, Math.Min(media.Duration, origin.Start + minLength), media.Duration);
                    if (selected.End - selected.Start < minLength) selected.Start = Math.Max(0, selected.End - minLength);
                    break;
                case 4:
                    selected.Start = Math.Min(pressTime, t);
                    selected.End = Math.Max(pressTime, t);
                    break;
            }
            Refresh();
        };
        layer.Released = () =>
        {
            if (selected != null && newSection && selected.End - selected.Start < minLength)
            {
                // A click on empty space just moves the playhead; keep whatever bleep was selected before.
                sections.Remove(selected);
                selected = previous != null && sections.Contains(previous) ? previous : null;
                media.Seek(pressTime);
            }
            newSection = false;
            mode = 0;
            Refresh();
        };
        entire.Click += (_, _) =>
        {
            sections.Clear();
            selected = new Section { Start = 0, End = media.Duration };
            sections.Add(selected);
            Refresh();
        };
        remove.Click += (_, _) => RemoveSelected();
        reset.Click += (_, _) => { sections.Clear(); selected = null; Refresh(); };
        window.KeyDown += (_, e) =>
        {
            if (Keyboard.FocusedElement is TextBox) return;
            if (e.Key is Key.Delete or Key.Back)
            {
                if (selected != null) { RemoveSelected(); e.Handled = true; }
            }
            else if (e.Key == Key.Space)
            {
                StopPreview();
                media.Play();
                e.Handled = true;
            }
        };
        preview.Changed += () =>
        {
            var content = (StackPanel)bleeped.Content;
            var playing = preview.Playing == "bleeped";
            ((TextBlock)content.Children[0]).Text = playing ? "\uE71A" : "\uE768";
            ((TextBlock)content.Children[^1]).Text = L10n.T(playing ? "Stop" : "With Bleeps");
        };
        window.Closed += (_, _) => { previewTimer.Stop(); preview.Dispose(); };
        save.Click += (_, _) =>
        {
            if (sections.Count == 0) return;
            var ranges = sections.Select(s => (s.Start, s.End)).OrderBy(r => r.Start).ToList();
            window.Close();
            Runner.Run(name, [media.File], async (f, c) => [await MediaTools.Bleep(f[0], ranges, c)]);
        };
        window.Body = stack;
        window.Leading(reset);
        save.IsDefault = true;
        window.Trailing(save);
        Refresh();
        return window;
    }
}