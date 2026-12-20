using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Adawat.App.Documents;
using Adawat.Core;
using Adawat.App;
using DocumentViewer = Adawat.App.Documents.DocumentViewer;

namespace Adawat.App.Wheel;

public sealed record QuickToolItem(string Id, string Title, string Icon, Action Action);

public static class QuickWheel
{
    private static QuickWheelWindow? _instance;

    public static void ToggleOrShow()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            _instance ??= new QuickWheelWindow();
            if (_instance.IsWheelShown)
            {
                _instance.HideWheel();
            }
            else
            {
                if (Native.GetCursorPos(out var pt))
                    _instance.ShowWheel(new Point(pt.X, pt.Y));
                else
                    _instance.ShowWheel(new Point(SystemParameters.PrimaryScreenWidth / 2, SystemParameters.PrimaryScreenHeight / 2));
            }
        });
    }

    /// <summary>Shows the quick wheel at a screen point without going through the hotkey.</summary>
    public static void ShowAt(Point screenPixels)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            _instance ??= new QuickWheelWindow();
            _instance.ShowWheel(screenPixels);
        });
    }

    public static void Close() => _instance?.HideWheel();

    /// <summary>Closes and forgets the singleton when Adawat exits.</summary>
    public static void Shutdown()
    {
        var instance = _instance;
        _instance = null;
        if (instance is not null) WindowLifecycle.CloseOnce(instance);
    }
}

/// <summary>
/// A standalone radial wheel invoked by a global hotkey (e.g. Ctrl+Space) at the current mouse position.
/// Does not require dragging files; items are selected by clicking with the mouse.
/// </summary>
public sealed class QuickWheelWindow : Window
{
    private readonly Grid _root = new() { Width = WheelGeometry.Size, Height = WheelGeometry.Size, Background = Brushes.Transparent };
    private readonly Canvas _petals = new() { Width = WheelGeometry.Size, Height = WheelGeometry.Size, IsHitTestVisible = false };
    private readonly TextBlock _center = new TextBlock() { TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Foreground = Theme.Ink, MaxWidth = 72 }.Font("Theme.LabelFont");
    private readonly Border _centerPill;
    private readonly ScaleTransform _scale = new(0.9, 0.9, WheelGeometry.Size / 2, WheelGeometry.Size / 2);
    private List<QuickToolItem> _items = [];
    private int? _hovered;
    private bool _isOverCenter;
    private bool _shown;
    private long _shownAt;

    public bool IsWheelShown => _shown;

    public QuickWheelWindow()
    {
        WindowLifecycle.Track(this);
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = true;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        FlowDirection = FlowDirection.LeftToRight;

        var disc = new Ellipse
        {
            Width = (WheelGeometry.OuterRadius + 6.5) * 2, Height = (WheelGeometry.OuterRadius + 6.5) * 2,
            Stroke = Theme.LineStrong, StrokeThickness = 1,
            Fill = Theme.Disc, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false,
            Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 5, Direction = 270, Opacity = 0.18, Color = Theme.ShadowColor },
        };
        var hole = new EllipseGeometry(new Point(WheelGeometry.Size / 2, WheelGeometry.Size / 2), WheelGeometry.InnerRadius - 6, WheelGeometry.InnerRadius - 6);
        disc.OpacityMask = new DrawingBrush(new GeometryDrawing(Brushes.Black, null,
            new CombinedGeometry(GeometryCombineMode.Exclude, new EllipseGeometry(new Point(WheelGeometry.Size / 2, WheelGeometry.Size / 2), WheelGeometry.OuterRadius + 6.5, WheelGeometry.OuterRadius + 6.5), hole)))
        { Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(WheelGeometry.Size / 2 - WheelGeometry.OuterRadius - 6.5, WheelGeometry.Size / 2 - WheelGeometry.OuterRadius - 6.5, (WheelGeometry.OuterRadius + 6.5) * 2, (WheelGeometry.OuterRadius + 6.5) * 2) };

        _centerPill = new Border
        {
            Child = _center, Background = Theme.Hub, CornerRadius = new CornerRadius(24),
            BorderBrush = Theme.Line, BorderThickness = new Thickness(1),
            Padding = new Thickness(10, 7, 10, 7), MinHeight = 32, MinWidth = 70, IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Effect = new DropShadowEffect { BlurRadius = 6, ShadowDepth = 2, Direction = 270, Opacity = 0.1 },
        };
        _center.VerticalAlignment = VerticalAlignment.Center;

        _root.Children.Add(disc);
        _root.Children.Add(_petals);
        _root.Children.Add(_centerPill);
        _root.RenderTransform = _scale;

        _root.MouseMove += (_, e) =>
        {
            var p = e.GetPosition(_root);
            double dx = p.X - WheelGeometry.Size / 2;
            double dy = p.Y - WheelGeometry.Size / 2;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            var isCenter = dist <= WheelGeometry.InnerRadius;

            var index = _items.Count > 0 ? WheelGeometry.Index(p, _items.Count) : null;
            SetHoverState(index, isCenter);
        };

        _root.MouseLeave += (_, _) => SetHoverState(null, false);

        _root.MouseLeftButtonUp += (_, _) =>
        {
            if (_isOverCenter)
            {
                HideWheel();
                return;
            }

            if (_hovered is { } index && index < _items.Count)
            {
                var action = _items[index].Action;
                HideWheel();
                Dispatcher.BeginInvoke(action, System.Windows.Threading.DispatcherPriority.Background);
            }
            else
            {
                HideWheel();
            }
        };

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                HideWheel();
                e.Handled = true;
            }
            else if (e.Key is Key.Right or Key.Down)
            {
                if (_items.Count > 0)
                {
                    var next = _hovered == null ? 0 : (_hovered.Value + 1) % _items.Count;
                    SetHoverState(next, false);
                }
                e.Handled = true;
            }
            else if (e.Key is Key.Left or Key.Up)
            {
                if (_items.Count > 0)
                {
                    var prev = _hovered == null ? _items.Count - 1 : (_hovered.Value - 1 + _items.Count) % _items.Count;
                    SetHoverState(prev, false);
                }
                e.Handled = true;
            }
            else if (e.Key is Key.Enter or Key.Space)
            {
                if (_hovered is { } index && index < _items.Count)
                {
                    var action = _items[index].Action;
                    HideWheel();
                    Dispatcher.BeginInvoke(action, System.Windows.Threading.DispatcherPriority.Background);
                }
                e.Handled = true;
            }
        };

        Deactivated += (_, _) =>
        {
            // Showing the wheel from the taskbar strip changes the foreground window, and the
            // shell can bounce activation back for a moment. Hiding on that first bounce made the
            // wheel flash and vanish when it was opened by a dot drag.
            if (Environment.TickCount64 - _shownAt < 300) return;
            HideWheel();
        };

        Content = _root;
        SourceInitialized += (_, _) => Native.MakeToolWindow(new WindowInteropHelper(this).Handle);
    }

    public void ShowWheel(Point screenPixels)
    {
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        _items = LoadActiveItems();
        _hovered = null;
        _shownAt = Environment.TickCount64;

        if (!_shown)
        {
            Opacity = 0;

            // Create the handle and lay the wheel out while it is still hidden, so the first visible
            // frame is already drawn in place instead of flashing at the old position.
            new WindowInteropHelper(this).EnsureHandle();
            Place(screenPixels);
            Draw();
            base.Show();
            Activate();
            _shown = true;

            BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(120)));
            var grow = new DoubleAnimation(0.9, 1, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new BackEase { Amplitude = 0.3, EasingMode = EasingMode.EaseOut }
            };
            _scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            _scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
        }
        else
        {
            Place(screenPixels);
        }

        Draw();
        Sounds.Tick();
    }

    public void HideWheel()
    {
        if (!_shown) return;
        _shown = false;
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(120));
        fade.Completed += (_, _) =>
        {
            if (!_shown) WindowLifecycle.HideOnce(this);
        };
        BeginAnimation(OpacityProperty, fade);
    }

    private void Place(Point screenPixels)
    {
        var scale = WheelGeometry.Scale(this);
        var screen = Native.WorkArea((int)screenPixels.X, (int)screenPixels.Y);
        var size = WheelGeometry.Size * scale;
        var x = Math.Clamp(screenPixels.X - size / 2, screen.Left, screen.Right - size);
        var y = Math.Clamp(screenPixels.Y - size / 2, screen.Top, screen.Bottom - size);
        Left = x / scale;
        Top = y / scale;
    }

    /// <summary>The quick wheel's drawing for snapshots, detached from any window.</summary>
    public FrameworkElement Preview(int? hovered)
    {
        _items = LoadActiveItems();
        _hovered = hovered is { } index && index >= 0 && index < _items.Count ? index : null;
        _scale.ScaleX = _scale.ScaleY = 1;
        Draw();
        Content = null;
        return _root;
    }

    public static FrameworkElement Make(int? hovered = null) => new QuickWheelWindow().Preview(hovered);

    private void SetHovered(int? index) => SetHoverState(index, false);

    private void SetHoverState(int? index, bool isCenter)
    {
        if (index == _hovered && isCenter == _isOverCenter) return;
        _hovered = index;
        _isOverCenter = isCenter;
        Draw();
        if (index != null || isCenter) Sounds.Tick();
    }

    private void Draw()
    {
        _petals.Children.Clear();
        var count = _items.Count;
        for (var index = 0; index < count; index++)
        {
            var hovered = index == _hovered;
            var item = _items[index];
            var petal = new System.Windows.Shapes.Path
            {
                Data = WheelGeometry.Petal(index, count),
                Fill = hovered ? Theme.Accent : Theme.PetalFill,
                Stroke = hovered ? Theme.Accent2 : Theme.PetalStroke,
                StrokeThickness = 0.75,
            };
            var group = new Canvas();
            group.Children.Add(petal);
            var label = RenderIcon(item, hovered, count);
            var position = WheelGeometry.Position(index, count);
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(label, position.X - label.DesiredSize.Width / 2);
            Canvas.SetTop(label, position.Y - label.DesiredSize.Height / 2);
            group.Children.Add(label);

            if (hovered && count > 1)
            {
                var angle = -Math.PI / 2 + (double)index / count * 2 * Math.PI;
                group.RenderTransform = new TranslateTransform(Math.Cos(angle) * 5, Math.Sin(angle) * 5);
                group.Effect = new DropShadowEffect { Color = Theme.AccentColor, BlurRadius = 12, ShadowDepth = 3, Direction = 270, Opacity = 0.35 };
            }
            else
            {
                group.Effect = new DropShadowEffect { BlurRadius = 10, ShadowDepth = 3, Direction = 270, Opacity = 0.12, Color = Theme.ShadowColor };
            }
            _petals.Children.Add(group);
        }

        if (_isOverCenter)
        {
            _center.Text = L10n.Upper(L10n.T("CANCEL"));
            _center.Foreground = Theme.Danger;
            _centerPill.Background = Theme.DangerSoft;
            _centerPill.BorderBrush = Theme.Danger;
            _center.FontSize = 11;
            _center.FontWeight = FontWeights.Bold;
        }
        else
        {
            var current = _hovered is { } h && h < count ? _items[h] : null;
            _center.Text = current != null ? current.Title : (count == 0 ? L10n.Upper(L10n.T("NO OPTIONS")) : L10n.Upper(L10n.T("Tools")));
            _center.Foreground = Theme.Ink;
            _centerPill.Background = Theme.Hub;
            _centerPill.BorderBrush = Theme.Line;
            _center.FontSize = current == null ? 11 : 10;
            _center.FontWeight = FontWeights.SemiBold;
        }
    }

    private static FrameworkElement RenderIcon(QuickToolItem item, bool hovered, int count)
    {
        var color = hovered ? Theme.OnAccent : Theme.Ink;
        // Icon-only petals: the tool name appears in the centre hub on hover, and a padded tile keeps the
        // glyph clear of the petal's edges even when all fourteen tools are enabled.
        var fontSize = count > 9 ? 16.5 : count > 6 ? 18 : 20;
        var tile = new Grid { Width = 36, Height = 36, IsHitTestVisible = false };
        tile.Children.Add(new TextBlock
        {
            Text = item.Icon,
            FontFamily = Theme.Icons,
            FontSize = fontSize,
            Foreground = color,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
        });
        return new Border { Padding = new Thickness(8), IsHitTestVisible = false, Child = tile };
    }

    private static List<QuickToolItem> LoadActiveItems()
    {
        var settings = Settings.Current;
        var all = new List<QuickToolItem>
        {
            new("screenshot", L10n.T("Screenshot"), Catalog.Icons.Camera, () => ScreenCapture.StartSnipping()),
            new("bluetooth", L10n.T("Bluetooth"), "\uE702", () => BluetoothSender.OpenBluetoothTransfer()),
            new("make_qr", L10n.T("Make QR"), Catalog.Icons.Qr, () => ToolWindows.Open("qr", [])),
            new("read_qr", L10n.T("Scan QR"), Catalog.Icons.Crop, () => QrScanner.StartScan()),
            new("keyboard_swap", L10n.T("Fix Layout"), "\uE765", () => KeyboardTypoFixer.FixClipboard()),
            new("launcher", L10n.T("Launcher"), "\uE71D", () => QuickLauncherWindow.Present()),
            new("notepad", L10n.T("Notepad"), Catalog.Icons.Edit, () => NotepadWindow.Present()),
            new("clipboard", L10n.T("Clipboard"), "\uE77F", () => ClipboardWindow.Present()),
            new("documents", L10n.T("Documents"), Catalog.Icons.Document, () => DocumentViewer.PickOrPresent()),
            new("screen_text", L10n.T("Extract Text"), Catalog.Icons.TextScan, () => TextOverlayWindow.Launch()),
            new("translate", L10n.T("Translate"), "\uE8C1", () => TranslationWindow.Present()),
            new("screen_translate", L10n.T("Translate Screen"), "\uE774", () => ScreenTranslateOverlayWindow.Launch()),
            new("spellcheck", L10n.T("Spell Check"), "\uE73E", () => SpellCheckWindow.Present()),
            new("color_picker", L10n.T("Color Picker"), Catalog.Icons.Eyedropper, () => ColorPicker.Launch()),
            new("record_screen", L10n.T("Record Screen"), Catalog.Icons.Record, () => ScreenRecording.Launch()),
        };

        var order = settings.QuickToolsOrder ?? [];
        return all
            .Where(item => settings.IsQuickToolEnabled(item.Id))
            .OrderBy(item => order.IndexOf(item.Id) is var index && index >= 0 ? index : int.MaxValue)
            .ToList();
    }
}
