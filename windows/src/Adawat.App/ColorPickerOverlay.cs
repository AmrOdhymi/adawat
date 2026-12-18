using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// Screen color picker: freezes the desktop on a full-screen overlay, shows a loupe and the
/// hovered color's HEX/RGB values, and copies the HEX value when a point is clicked.
/// </summary>
public static class ColorPicker
{
    public static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    public static void Launch()
    {
        Application.Current?.Dispatcher.Invoke(() =>
        {
            // Close the quick wheel first so it is not part of the frozen screen.
            Wheel.QuickWheel.Close();

            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                var snapshot = ScreenCapture.CaptureVirtualScreen();
                if (snapshot == null)
                {
                    Hud.Shared.ShowMessage(L10n.T("Could not capture screen"), Hud.Style.Failure);
                    return;
                }

                new ColorPickerOverlayWindow(snapshot).Show();
            };
            timer.Start();
        });
    }
}

public sealed class ColorPickerOverlayWindow : Window
{
    private readonly ColorPickerSurface _surface;
    private bool _finished;

    public ColorPickerOverlayWindow(BitmapSource snapshot)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Cursor = Cursors.None;

        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;

        _surface = new ColorPickerSurface(snapshot) { Width = Width, Height = Height };
        _surface.Picked += OnPicked;
        _surface.Cancelled += Cancel;
        Content = _surface;

        Loaded += (_, _) =>
        {
            _surface.UpdateHover(Mouse.GetPosition(_surface));
            Activate();
            Focus();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Cancel();
            }
            else if (e.Key == Key.Enter)
            {
                e.Handled = true;
                if (_surface.HasPoint) OnPicked(_surface.CurrentHex, _surface.CurrentColor);
            }
        };
    }

    private void OnPicked(string hex, Color color)
    {
        if (_finished) return;
        _finished = true;
        Close();
        try
        {
            Adawat.Core.Clipboard.CopyText(hex);
        }
        catch (Exception ex)
        {
            Log.Write($"Color picker clipboard error: {ex.Message}");
            Hud.Shared.ShowMessage(L10n.T("Could not copy the color"), Hud.Style.Failure);
            return;
        }
        Sounds.Tick();
        Hud.Shared.ShowMessage(L10n.T($"Copied {hex}"), Hud.Style.Success);
    }

    private void Cancel()
    {
        if (_finished) return;
        _finished = true;
        Close();
    }

    /// <summary>Renders the overlay against a synthetic desktop for the snapshot test.</summary>
    internal static FrameworkElement MakePreview()
    {
        var snapshot = PreviewDesktop(720, 440);
        var surface = new ColorPickerSurface(snapshot) { Width = 720, Height = 440 };
        surface.UpdateHover(new Point(362, 228));
        return surface;
    }

    private static BitmapSource PreviewDesktop(int width, int height)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            var background = new LinearGradientBrush(Color.FromRgb(0x1E, 0x29, 0x3B), Color.FromRgb(0xE9, 0xE2, 0xD5), 30);
            dc.DrawRectangle(background, null, new Rect(0, 0, width, height));

            void Tile(Color color, double x, double y, double w, double h)
            {
                dc.DrawRoundedRectangle(new SolidColorBrush(color), null, new Rect(x, y, w, h), 14, 14);
            }

            Tile(Color.FromRgb(0x2A, 0x9D, 0x8F), 70, 120, 250, 180);
            Tile(Color.FromRgb(0xE7, 0x6F, 0x51), 360, 105, 140, 150);
            Tile(Color.FromRgb(0xF4, 0xA2, 0x61), 520, 150, 130, 190);
            Tile(Color.FromRgb(0x26, 0x46, 0x53), 360, 290, 290, 85);
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0xEC, 0xE4, 0xD8)), null, new Point(120, 340), 34, 34);
        }

        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }
}

/// <summary>The interactive full-screen surface shared by the live picker and the snapshot preview.</summary>
internal sealed class ColorPickerSurface : Canvas
{
    private const int LoupeRadius = 4;
    private const int LoupeSize = LoupeRadius * 2 + 1;
    private const int LoupeCell = 10;

    private readonly int _pixelWidth;
    private readonly int _pixelHeight;
    private readonly int _stride;
    private readonly byte[] _pixels;
    private readonly Image _frozen;
    private readonly Canvas _reticle;
    private readonly Border _panel;
    private readonly Border _swatch;
    private readonly TextBlock _hexText;
    private readonly TextBlock _rgbText;
    private readonly WriteableBitmap _loupe;
    private readonly byte[] _loupePixels = new byte[LoupeSize * LoupeSize * 4];
    private readonly Border _hintPill;
    private Point _point;
    private bool _hasPoint;

    public ColorPickerSurface(BitmapSource snapshot)
    {
        Background = Brushes.Transparent;
        ClipToBounds = true;
        Focusable = true;
        Cursor = Cursors.None;

        _pixelWidth = snapshot.PixelWidth;
        _pixelHeight = snapshot.PixelHeight;
        _stride = _pixelWidth * 4;
        var converted = snapshot.Format == PixelFormats.Bgra32
            ? snapshot
            : new FormatConvertedBitmap(snapshot, PixelFormats.Bgra32, null, 0);
        _pixels = new byte[_stride * _pixelHeight];
        converted.CopyPixels(_pixels, _stride, 0);

        _frozen = new Image
        {
            Source = snapshot,
            Stretch = Stretch.Fill,
            IsHitTestVisible = false,
        };
        RenderOptions.SetBitmapScalingMode(_frozen, BitmapScalingMode.HighQuality);
        Children.Add(_frozen);

        _reticle = BuildReticle();
        _reticle.Visibility = Visibility.Collapsed;
        Children.Add(_reticle);

        _loupe = new WriteableBitmap(LoupeSize, LoupeSize, 96, 96, PixelFormats.Bgra32, null);
        var loupeImage = new Image
        {
            Source = _loupe,
            Width = LoupeSize * LoupeCell,
            Height = LoupeSize * LoupeCell,
            Stretch = Stretch.Fill,
            SnapsToDevicePixels = true,
            IsHitTestVisible = false,
        };
        RenderOptions.SetBitmapScalingMode(loupeImage, BitmapScalingMode.NearestNeighbor);
        var loupeGrid = new Grid { Width = LoupeSize * LoupeCell, Height = LoupeSize * LoupeCell };
        loupeGrid.Children.Add(loupeImage);
        loupeGrid.Children.Add(new Border
        {
            Width = LoupeCell + 2,
            Height = LoupeCell + 2,
            BorderBrush = Brushes.Black,
            BorderThickness = new Thickness(2),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        });
        loupeGrid.Children.Add(new Border
        {
            Width = LoupeCell,
            Height = LoupeCell,
            BorderBrush = Brushes.White,
            BorderThickness = new Thickness(1.5),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        });
        var loupeFrame = new Border
        {
            Child = loupeGrid,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            Background = Theme.Field,
            IsHitTestVisible = false,
        }.Radius("Theme.RadiusSmall");

        _swatch = new Border
        {
            Width = 22,
            Height = 22,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        }.Radius("Theme.RadiusSmall");

        _hexText = new TextBlock
        {
            FontFamily = Theme.Mono,
            FontSize = 17,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Ink,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var colorRow = new StackPanel { Orientation = Orientation.Horizontal };
        colorRow.Children.Add(_swatch);
        colorRow.Children.Add(_hexText);

        _rgbText = UI.Text("RGB 0, 0, 0", 11, color: Theme.Muted);
        _rgbText.Margin = new Thickness(0, 4, 0, 0);

        var details = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        details.Children.Add(UI.Text("HEX COLOR", 9.5, FontWeights.SemiBold, Theme.Muted));
        details.Children.Add(colorRow);
        details.Children.Add(_rgbText);
        details.Children.Add(UI.Text("Click to copy · Esc cancels", 10, color: Theme.Muted).Pad(0, 6));

        var body = new StackPanel { Orientation = Orientation.Horizontal };
        body.Children.Add(loupeFrame);
        body.Children.Add(details);

        _panel = new Border
        {
            Child = body,
            Background = Theme.Surface,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(8),
            IsHitTestVisible = false,
            Effect = new DropShadowEffect
            {
                BlurRadius = 18,
                ShadowDepth = 4,
                Direction = 270,
                Opacity = 0.28,
                Color = Theme.ShadowColor,
            },
        }.Radius("Theme.RadiusXl");
        _panel.Visibility = Visibility.Collapsed;
        Children.Add(_panel);

        _hintPill = BuildHint();
        Children.Add(_hintPill);

        MouseMove += (_, e) => UpdateHover(e.GetPosition(this));
        MouseLeave += (_, _) =>
        {
            _hasPoint = false;
            _panel.Visibility = Visibility.Collapsed;
            _reticle.Visibility = Visibility.Collapsed;
        };
        MouseDown += (_, e) =>
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                e.Handled = true;
                UpdateHover(e.GetPosition(this));
                if (_hasPoint) Picked?.Invoke(CurrentHex, CurrentColor);
            }
            else if (e.ChangedButton == MouseButton.Right)
            {
                e.Handled = true;
                Cancelled?.Invoke();
            }
        };
    }

    public event Action<string, Color>? Picked;
    public event Action? Cancelled;

    public bool HasPoint => _hasPoint;
    public Color CurrentColor { get; private set; }
    public string CurrentHex => ColorPicker.ToHex(CurrentColor);

    private static Canvas BuildReticle()
    {
        var canvas = new Canvas { Width = 36, Height = 36, IsHitTestVisible = false };

        void Tick(double x1, double y1, double x2, double y2)
        {
            canvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = Brushes.White, StrokeThickness = 3.2, SnapsToDevicePixels = true });
            canvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = Brushes.Black, StrokeThickness = 1.2, SnapsToDevicePixels = true });
        }

        Tick(18, 0, 18, 10);
        Tick(18, 26, 18, 36);
        Tick(0, 18, 10, 18);
        Tick(26, 18, 36, 18);

        var whiteBox = new Rectangle { Width = 11, Height = 11, Stroke = Brushes.White, StrokeThickness = 2.6 };
        Canvas.SetLeft(whiteBox, 12.5);
        Canvas.SetTop(whiteBox, 12.5);
        canvas.Children.Add(whiteBox);
        var blackBox = new Rectangle { Width = 11, Height = 11, Stroke = Brushes.Black, StrokeThickness = 1.1 };
        Canvas.SetLeft(blackBox, 12.5);
        Canvas.SetTop(blackBox, 12.5);
        canvas.Children.Add(blackBox);
        return canvas;
    }

    private static Border BuildHint()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 5, 12, 5), IsHitTestVisible = false };
        row.Children.Add(UI.Icon(Catalog.Icons.Eyedropper, 14, Theme.Accent));
        row.Children.Add(new Border { Width = 8 });
        row.Children.Add(UI.Text("Pick a color on screen — click to copy HEX", 12, FontWeights.Medium, Theme.Ink));
        return new Border
        {
            Child = row,
            Background = Theme.Surface,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            IsHitTestVisible = false,
            Effect = new DropShadowEffect
            {
                BlurRadius = 14,
                ShadowDepth = 3,
                Direction = 270,
                Opacity = 0.20,
                Color = Theme.ShadowColor,
            },
        }.Radius("Theme.RadiusXl");
    }

    public void UpdateHover(Point local)
    {
        if (_pixelWidth <= 0 || _pixelHeight <= 0 || Width <= 0 || Height <= 0) return;

        var x = Math.Clamp((int)Math.Floor(local.X * _pixelWidth / Width), 0, _pixelWidth - 1);
        var y = Math.Clamp((int)Math.Floor(local.Y * _pixelHeight / Height), 0, _pixelHeight - 1);
        var color = PixelAt(x, y);
        var center = new Point((x + 0.5) * Width / _pixelWidth, (y + 0.5) * Height / _pixelHeight);

        _point = local;
        _hasPoint = true;
        CurrentColor = color;
        _swatch.Background = FrozenBrush(color);
        _hexText.Text = CurrentHex;
        _rgbText.Text = $"RGB {color.R}, {color.G}, {color.B}";

        Canvas.SetLeft(_reticle, center.X - 18);
        Canvas.SetTop(_reticle, center.Y - 18);
        _reticle.Visibility = Visibility.Visible;
        _panel.Visibility = Visibility.Visible;

        UpdateLoupe(x, y);
        PositionPanel(local);
    }

    private Color PixelAt(int x, int y)
    {
        var index = y * _stride + x * 4;
        return Color.FromRgb(_pixels[index + 2], _pixels[index + 1], _pixels[index]);
    }

    private void UpdateLoupe(int x, int y)
    {
        for (var dy = -LoupeRadius; dy <= LoupeRadius; dy++)
        {
            var sy = Math.Clamp(y + dy, 0, _pixelHeight - 1);
            for (var dx = -LoupeRadius; dx <= LoupeRadius; dx++)
            {
                var sx = Math.Clamp(x + dx, 0, _pixelWidth - 1);
                var source = sy * _stride + sx * 4;
                var target = ((dy + LoupeRadius) * LoupeSize + (dx + LoupeRadius)) * 4;
                _loupePixels[target] = _pixels[source];
                _loupePixels[target + 1] = _pixels[source + 1];
                _loupePixels[target + 2] = _pixels[source + 2];
                _loupePixels[target + 3] = 0xFF;
            }
        }
        _loupe.WritePixels(new Int32Rect(0, 0, LoupeSize, LoupeSize), _loupePixels, LoupeSize * 4, 0);
    }

    private static SolidColorBrush FrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private void PositionPanel(Point at)
    {
        _panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = _panel.DesiredSize;
        const double gap = 24;
        const double margin = 10;
        var x = at.X + gap;
        var y = at.Y + gap;
        if (x + size.Width + margin > Width) x = at.X - gap - size.Width;
        if (y + size.Height + margin > Height) y = at.Y - gap - size.Height;
        x = Math.Clamp(x, margin, Math.Max(margin, Width - size.Width - margin));
        y = Math.Clamp(y, margin, Math.Max(margin, Height - size.Height - margin));
        Canvas.SetLeft(_panel, x);
        Canvas.SetTop(_panel, y);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _frozen.Width = finalSize.Width;
        _frozen.Height = finalSize.Height;
        _hintPill.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(_hintPill, Math.Max(10, (finalSize.Width - _hintPill.DesiredSize.Width) / 2));
        Canvas.SetTop(_hintPill, 22);
        if (_hasPoint) PositionPanel(_point);
        return base.ArrangeOverride(finalSize);
    }
}
