using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Adawat.Core;
using Adawat.Core.Images;
using Adawat.Core.Media;

namespace Adawat.App.Windows;

/// <summary>Shows a picture or video inside a framed stage with the chosen flips and clockwise turn, scaled to fit.</summary>
internal sealed class RotatePreview
{
    private readonly Grid _stage = new() { ClipToBounds = true };
    // RenderTransformOrigin rotates and flips around the host's own centre, so the picture stays in the frame.
    private readonly Grid _host = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        RenderTransformOrigin = new Point(0.5, 0.5),
    };
    private double _sourceWidth = 16, _sourceHeight = 9, _angle;
    private bool _flipHorizontal, _flipVertical;

    public RotatePreview(UIElement content, Brush? background = null)
    {
        _stage.Background = background ?? Brushes.Black;
        _host.Children.Add(content);
        _stage.Children.Add(_host);
        _stage.SizeChanged += (_, _) => Update();
    }

    public UIElement Stage => _stage;

    public void SetSourceSize(double width, double height)
    {
        if (width <= 0 || height <= 0) return;
        _sourceWidth = width;
        _sourceHeight = height;
        Update();
    }

    public void SetTransform(double angle, bool flipHorizontal, bool flipVertical)
    {
        _angle = angle;
        _flipHorizontal = flipHorizontal;
        _flipVertical = flipVertical;
        Update();
    }

    private void Update()
    {
        var width = _stage.ActualWidth;
        var height = _stage.ActualHeight;
        if (width <= 1 || height <= 1) return;
        // Clip the stage to the same rounded corners as the frame, so a white picture background stays rounded too.
        _stage.Clip = new RectangleGeometry(new Rect(0, 0, width, height), Theme.MediumRadiusValue, Theme.MediumRadiusValue);
        var fit = Math.Min(width / _sourceWidth, height / _sourceHeight);
        var fitWidth = Math.Max(1, _sourceWidth * fit);
        var fitHeight = Math.Max(1, _sourceHeight * fit);
        _host.Width = fitWidth;
        _host.Height = fitHeight;
        var radians = _angle * Math.PI / 180;
        var cos = Math.Cos(radians);
        var sin = Math.Sin(radians);
        var boundWidth = fitWidth * Math.Abs(cos) + fitHeight * Math.Abs(sin);
        var boundHeight = fitWidth * Math.Abs(sin) + fitHeight * Math.Abs(cos);
        // A free angle turns the picture into a larger bounding box; shrink it just enough to stay in the stage.
        var shrink = Math.Min(1, Math.Min(width / Math.Max(1, boundWidth), height / Math.Max(1, boundHeight)));
        var fx = _flipHorizontal ? -1 : 1;
        var fy = _flipVertical ? -1 : 1;
        var m11 = shrink * cos * fx;
        var m12 = shrink * sin * fx;
        var m21 = -shrink * sin * fy;
        var m22 = shrink * cos * fy;
        _host.RenderTransform = new MatrixTransform(m11, m12, m21, m22, 0, 0);
    }
}

/// <summary>The shared Rotate controls: quick 90° buttons, a free-angle slider and horizontal/vertical flips.</summary>
internal sealed class RotatePanel
{
    private readonly RotatePreview _preview;
    private readonly Slider _slider;
    private readonly TextBlock _angleLabel;
    private readonly ToggleButton _flipHorizontal;
    private readonly ToggleButton _flipVertical;
    private double _angle;
    private bool _syncing;

    public StackPanel View { get; } = new();
    public Button Apply { get; }
    public RotateOptions Options => new(_angle, _flipHorizontal.IsChecked == true, _flipVertical.IsChecked == true);

    public RotatePanel(RotatePreview preview, string applyTitle, Action<RotateOptions> apply, string caption)
    {
        _preview = preview;
        _slider = new Slider
        {
            Minimum = -180, Maximum = 180, Value = 0, Width = 300, TickFrequency = 1, SmallChange = 1, LargeChange = 15,
            IsSnapToTickEnabled = true, IsMoveToPointEnabled = true, VerticalAlignment = VerticalAlignment.Center,
        };
        _angleLabel = UI.Text("0°", 12, color: Theme.Muted);
        _angleLabel.MinWidth = 48;
        _angleLabel.TextAlignment = TextAlignment.Right;
        _slider.ValueChanged += (_, e) =>
        {
            if (_syncing) return;
            _angle = Wrap(e.NewValue);
            Update();
        };
        var angleRow = new StackPanel { Orientation = Orientation.Horizontal };
        angleRow.Children.Add(_slider);
        angleRow.Children.Add(_angleLabel);
        View.Children.Add(UI.Row("Angle", angleRow, 36));

        var quick = new StackPanel { Orientation = Orientation.Horizontal };
        quick.Children.Add(UI.Button("90° left", () => SetAngle(_angle - 90)));
        quick.Children.Add(UI.Button("180°", () => SetAngle(_angle + 180)).Pad(6, 0));
        quick.Children.Add(UI.Button("90° right", () => SetAngle(_angle + 90)));
        View.Children.Add(UI.Row("Quick rotate", quick, 38));

        var flips = new StackPanel { Orientation = Orientation.Horizontal };
        _flipHorizontal = UI.Switch("Horizontal", false, _ => Update());
        _flipVertical = UI.Switch("Vertical", false, _ => Update());
        _flipVertical.Margin = new Thickness(18, 0, 0, 0);
        flips.Children.Add(_flipHorizontal);
        flips.Children.Add(_flipVertical);
        View.Children.Add(UI.Row("Flip", flips, 36));

        View.Children.Add(UI.Caption(caption).Pad(0, 8));

        Apply = UI.Button(applyTitle, () =>
        {
            var chosen = Options;
            if (chosen.HasChanges) apply(chosen);
        }, primary: true);
        Update();
    }

    public void Reset()
    {
        _angle = 0;
        _syncing = true;
        _slider.Value = 0;
        _flipHorizontal.IsChecked = false;
        _flipVertical.IsChecked = false;
        _syncing = false;
        Update();
    }

    private void SetAngle(double angle)
    {
        _angle = Wrap(angle);
        _syncing = true;
        _slider.Value = _angle;
        _syncing = false;
        Update();
    }

    private static double Wrap(double angle)
    {
        var value = angle % 360;
        if (value > 180) value -= 360;
        if (value < -180) value += 360;
        return value;
    }

    private void Update()
    {
        var options = Options;
        var shown = Math.Abs(_angle) < 0.05 ? 0 : Math.Round(_angle);
        _angleLabel.Text = L10n.T($"{shown:0}°");
        _preview.SetTransform(_angle, options.FlipHorizontal, options.FlipVertical);
        Apply.IsEnabled = options.HasChanges;
    }
}

/// <summary>Rotate Image: 90° turns, a free angle and flips over a live preview of the first picture, applied to all chosen pictures.</summary>
public static class RotateImageWindow
{
    public static Window Make(IReadOnlyList<string> files)
    {
        var (preview, _, _) = Pictures.LoadPreview(files[0]);
        var hasAlpha = preview.HasAlpha;
        var bitmap = Pictures.ToBitmap(preview);
        preview.Dispose();
        var window = new ToolWindow("Rotate Image", 600);
        var stageContent = new Image { Source = bitmap, Stretch = Stretch.Uniform };
        // Opaque pictures get white corners when turned freely, matching the saved result; transparent ones show the stage through.
        var previewControl = new RotatePreview(stageContent, hasAlpha ? Brushes.Black : Brushes.White);
        previewControl.SetSourceSize(bitmap.PixelWidth, bitmap.PixelHeight);
        var caption = files.Count > 1
            ? $"The same rotation and flips are applied to all {files.Count} images. JPEGs keep full quality for 90° turns; free angles and flips are re-saved."
            : "JPEGs keep full quality for 90° turns; free angles and flips are re-saved. Free angles fill empty corners with transparency when the picture has it, otherwise white.";
        var panel = new RotatePanel(previewControl, "Rotate Image", options =>
        {
            window.Close();
            Runner.Run("Rotate Image", files, (f, c) => ImageOps.Rotate(f, options, c));
        }, caption);
        var stack = new StackPanel();
        stack.Children.Add(RotateFrames.Frame(previewControl, 340));
        stack.Children.Add(panel.View.Pad(0, 6));
        window.Body = stack;
        window.Leading(UI.Button("Reset", panel.Reset));
        panel.Apply.IsDefault = true;
        window.Trailing(panel.Apply);
        return window;
    }
}

/// <summary>Rotate Video: 90° turns, a free angle and flips with a live transformed preview during playback.</summary>
public static class RotateVideoWindow
{
    public static Window? Make(IReadOnlyList<string> files) => MediaUI.Open(files, media => Build(media, files), thumbnails: 0);

    private static ToolWindow Build(MediaSession media, IReadOnlyList<string> files)
    {
        var window = new ToolWindow("Rotate Video", 620);
        var view = new Grid { Background = Brushes.Black };
        if (media.Player != null) view.Children.Add(media.Player);
        view.Children.Add(media.Still);
        var previewControl = new RotatePreview(view);
        previewControl.SetSourceSize(media.Info.Width, media.Info.Height);
        var caption = files.Count > 1
            ? $"The same rotation and flips are applied to all {files.Count} videos. 90° turns are lossless; free angles and flips re-encode the video."
            : "90° turns are lossless. Free angles and flips re-encode the video and keep the audio untouched. Play to preview live.";
        var panel = new RotatePanel(previewControl, "Rotate Video", options =>
        {
            window.Close();
            Runner.Run("Rotate Video", files, (f, c) => MediaOps.Rotate(f, options, c));
        }, caption);
        var stack = new StackPanel();
        stack.Children.Add(RotateFrames.Frame(previewControl, 310));
        stack.Children.Add(MediaUI.Transport(media).Pad(0, 6));
        stack.Children.Add(panel.View.Pad(0, 4));
        window.Body = stack;
        window.Leading(UI.Button("Reset", panel.Reset));
        panel.Apply.IsDefault = true;
        window.Trailing(panel.Apply);
        return window;
    }
}

internal static class RotateFrames
{
    public static Border Frame(RotatePreview preview, double height)
    {
        var border = new Border { Height = height, Background = Brushes.Black, ClipToBounds = true, Child = preview.Stage };
        border.Radius("Theme.RadiusMedium");
        return border;
    }
}
