using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Adawat.Core;

namespace Adawat.App.Wheel;

/// <summary>Sizes of the wheel in device-independent pixels.</summary>
public static class WheelGeometry
{
    public const double Size = 300, OuterRadius = 119.5, InnerRadius = 48.6;
    public static double LabelRadius => (InnerRadius + OuterRadius) / 2;

    /// <summary>Text width that fits inside one petal at the label radius, with a gap at both edges.</summary>
    public static double LabelWidth(int count) =>
        Math.Clamp(2 * Math.PI * LabelRadius / Math.Max(count, 1) - 12, 30, 76);

    /// <summary>
    /// Device pixels per DIP for a window. Before the first Show there is no presentation source,
    /// so the window handle's real DPI is used. Falling back to an identity matrix made the first
    /// wheel open assume 100% and place itself partly below the screen on a 125% display.
    /// </summary>
    public static double Scale(Window window)
    {
        var source = PresentationSource.FromVisual(window);
        if (source?.CompositionTarget is { } target && target.TransformToDevice.M11 > 0)
            return target.TransformToDevice.M11;
        var handle = new WindowInteropHelper(window).Handle;
        if (handle != IntPtr.Zero)
        {
            var dpi = Native.GetDpiForWindow(handle);
            if (dpi > 0) return dpi / 96.0;
        }
        var visual = VisualTreeHelper.GetDpi(window);
        return visual.DpiScaleX > 0 ? visual.DpiScaleX : 1;
    }

    /// <summary>Shrinks a label just enough that long titles stay inside the petal instead of touching its edges.</summary>
    public static double LabelFontSize(string text, int count, double max = 9.5)
    {
        var width = LabelWidth(count);
        var characters = Math.Max(text.Length, 1);
        var estimated = characters * max * 0.56;
        return estimated <= width ? max : Math.Max(8.2, width / (characters * 0.56));
    }

    /// <summary>Centre of petal <paramref name="index"/> of <paramref name="count"/>, starting at the top and going clockwise.</summary>
    public static Point Position(int index, int count)
    {
        var angle = -Math.PI / 2 + (double)index / Math.Max(count, 1) * 2 * Math.PI;
        return new Point(Size / 2 + LabelRadius * Math.Cos(angle), Size / 2 + LabelRadius * Math.Sin(angle));
    }

    /// <summary>The petal under <paramref name="point"/> (top-left origin), or null over the centre label.</summary>
    public static int? Index(Point point, int count)
    {
        if (count <= 0) return null;
        double dx = point.X - Size / 2, dy = point.Y - Size / 2;
        var distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance <= InnerRadius - 8 || distance > OuterRadius + 18) return null;
        var angle = Math.Atan2(dy, dx) + Math.PI / 2;
        if (angle < 0) angle += 2 * Math.PI;
        var step = 2 * Math.PI / count;
        return (int)((angle + step / 2) / step) % count;
    }

    /// <summary>One rounded annular sector, separated from its neighbours by a small gap.</summary>
    public static Geometry Petal(int index, int count)
    {
        var center = new Point(Size / 2, Size / 2);
        const double ri = InnerRadius, ro = OuterRadius, gap = 2, innerCorner = 7, outerCorner = 20;
        if (count == 1)
        {
            var ring = new GeometryGroup { FillRule = FillRule.EvenOdd };
            ring.Children.Add(new EllipseGeometry(center, ro, ro));
            ring.Children.Add(new EllipseGeometry(center, ri, ri));
            ring.Freeze();
            return ring;
        }
        var step = 2 * Math.PI / count;
        var mid = -Math.PI / 2 + index * step;
        double start = mid - step / 2, end = mid + step / 2;
        Point P(double radius, double angle) => new(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));
        static Point Toward(Point from, Point to, double distance)
        {
            var length = (to - from).Length;
            if (length <= 0) return from;
            var t = Math.Min(distance / length, 0.5);
            return new Point(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);
        }
        double i0 = start + Math.Asin(gap / ri), o0 = start + Math.Asin(gap / ro), o1 = end - Math.Asin(gap / ro), i1 = end - Math.Asin(gap / ri);
        Point I0 = P(ri, i0), O0 = P(ro, o0), O1 = P(ro, o1), I1 = P(ri, i1);
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            void Arc(double radius, double a0, double a1)
            {
                const int segments = 28;
                for (var i = 1; i <= segments; i++) g.LineTo(P(radius, a0 + (a1 - a0) * i / segments), true, true);
            }
            g.BeginFigure(Toward(I0, O0, innerCorner), true, true);
            g.LineTo(Toward(O0, I0, outerCorner), true, true);
            g.QuadraticBezierTo(O0, P(ro, o0 + outerCorner / ro), true, true);
            Arc(ro, o0 + outerCorner / ro, o1 - outerCorner / ro);
            g.QuadraticBezierTo(O1, Toward(O1, I1, outerCorner), true, true);
            g.LineTo(Toward(I1, O1, innerCorner), true, true);
            g.QuadraticBezierTo(I1, P(ri, i1 - innerCorner / ri), true, true);
            Arc(ri, i1 - innerCorner / ri, i0 + innerCorner / ri);
            g.QuadraticBezierTo(I0, Toward(I0, O0, innerCorner), true, true);
        }
        geometry.Freeze();
        return geometry;
    }
}

/// <summary>
/// The wheel: a borderless window under the pointer. During a shell drag it stays unfocused, learns
/// the dragged files when they enter, lights the petal under the pointer, and runs that choice on
/// drop. A wheel opened by a taskbar file drop is instead activated and picked with a click.
/// </summary>
public sealed class WheelWindow : Window
{
    private readonly Grid _root = new() { Width = WheelGeometry.Size, Height = WheelGeometry.Size, Background = Brushes.Transparent };
    // Nudges the wheel down inside the same window so the mode keys keep a small gap above its rim.
    private const double WheelShift = 8;
    // Petals are redrawn as the hover moves; were they hit-testable, the element under the pointer would vanish mid-drag and
    // Windows would show "no drop". The steady background takes the drag, and the angle decides the petal.
    private readonly Canvas _petals = new() { Width = WheelGeometry.Size, Height = WheelGeometry.Size, IsHitTestVisible = false };
    private readonly TextBlock _center = new() { TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Foreground = Theme.Ink, MaxWidth = 64 };
    private readonly Border _centerPill;
    private readonly StackPanel _modeBar;
    private readonly List<ModeChip> _modeChips = [];
    private static readonly WheelMode[] Modes = [WheelMode.Convert, WheelMode.Tools, WheelMode.Actions];
    private readonly ScaleTransform _scale = new(0.9, 0.9, WheelGeometry.Size / 2, WheelGeometry.Size / 2);
    private IReadOnlyList<AdawatOperation> _operations = [];
    private IReadOnlyList<string> _files = [];
    private int? _hovered;
    private bool _isOverCenter;
    private bool _shown;
    private bool _clickMode;
    private bool _pressedInside;
    private bool _dragActive;
    private readonly DispatcherTimer _clickWatch;
    private readonly DispatcherTimer _saveWatch;
    private bool _savePending;
    private int _wheelDelta;

    private sealed record ModeChip(WheelMode Mode, Border Border, TextBlock Text);

    public WheelMode Mode { get; private set; }

    public WheelWindow()
    {
        WindowLifecycle.Track(this);
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        // Petals sit by angle; mirroring would swap them with their drop zones.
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
            Padding = new Thickness(8, 6, 8, 6), MinHeight = 32, MinWidth = 70, IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Effect = new DropShadowEffect { BlurRadius = 6, ShadowDepth = 2, Direction = 270, Opacity = 0.1 },
        };
        var shift = new TranslateTransform(0, WheelShift);
        disc.RenderTransform = shift;
        _petals.RenderTransform = shift;
        _center.VerticalAlignment = VerticalAlignment.Center;
        _centerPill.RenderTransform = shift;

        // Three key pills sit just above the rim. A shell drag owns the mouse button and the
        // wheel messages, so the pills answer to hover during a drag and to a click afterwards.
        _modeBar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 2, 0, 0),
            Background = Brushes.Transparent,
        };
        foreach (var mode in Modes)
        {
            var text = new TextBlock
            {
                FontFamily = Theme.LabelFont,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Muted,
                TextAlignment = TextAlignment.Center,
                IsHitTestVisible = false,
            };
            var chip = new Border
            {
                Child = text,
                Background = Theme.Surface,
                BorderBrush = Theme.Line,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(3, 0, 3, 0),
                MinWidth = 46,
                Cursor = Cursors.Hand,
                SnapsToDevicePixels = true,
                AllowDrop = true,
            };
            ToolTipService.SetToolTip(chip, L10n.T($"{ModeTitle(mode)} wheel"));
            var chosen = mode;
            chip.MouseEnter += (_, _) =>
            {
                if (_shown && _dragActive) SetMode(chosen);
            };
            chip.MouseLeftButtonDown += (_, e) => e.Handled = true;
            chip.MouseLeftButtonUp += (_, e) =>
            {
                if (_shown) SetMode(chosen);
                e.Handled = true;
            };
            chip.DragEnter += (_, e) => DragOverChip(e, chosen);
            chip.DragOver += (_, e) => DragOverChip(e, chosen);
            chip.Drop += (_, e) =>
            {
                e.Effects = DragDropEffects.None;
                e.Handled = true;
            };
            _modeBar.Children.Add(chip);
            _modeChips.Add(new ModeChip(chosen, chip, text));
        }

        _root.Children.Add(disc);
        _root.Children.Add(_petals);
        _root.Children.Add(_centerPill);
        _root.Children.Add(_modeBar);
        _root.RenderTransform = _scale;
        _root.AllowDrop = true;
        _root.DragEnter += (_, e) => OnDrag(e, entering: true);
        _root.DragOver += (_, e) => OnDrag(e, entering: false);
        _root.DragLeave += (_, e) =>
        {
            // Moving between the disc and the centre label also raises DragLeave; only leaving the wheel clears the hover.
            var p = e.GetPosition(_root);
            if (p.X <= 0 || p.Y <= 0 || p.X >= _root.ActualWidth || p.Y >= _root.ActualHeight) SetHovered(null);
        };
        _root.Drop += OnDrop;
        _root.MouseMove += (_, e) =>
        {
            if (_clickMode) Track(e.GetPosition(_root));
        };
        _root.MouseLeave += (_, _) =>
        {
            if (!_clickMode) return;
            _hovered = null;
            _isOverCenter = false;
            Draw();
        };
        _root.MouseLeftButtonUp += (_, _) =>
        {
            _pressedInside = false;
            OnClick();
        };
        _root.MouseLeftButtonDown += (_, _) =>
        {
            if (_clickMode) _pressedInside = true;
        };
        Content = _root;
        SourceInitialized += (_, _) =>
        {
            Native.MakeToolWindow(new WindowInteropHelper(this).Handle);
            if (PresentationSource.FromVisual(this) is HwndSource source) source.AddHook(WheelHook);
        };
        Deactivated += (_, _) =>
        {
            if (_clickMode) HideWheel();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (!_clickMode || e.Key != Key.Escape) return;
            HideWheel();
            e.Handled = true;
        };

        // Last wheel mode is written once the user stops switching, not on every notch: a file
        // write per mode change was visible while spinning the wheel quickly.
        _saveWatch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _saveWatch.Tick += (_, _) => FlushSettings();

        // Fallback dismissal if the window could not take focus: hide on a new outside click.
        _clickWatch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
        _clickWatch.Tick += (_, _) =>
        {
            if (!_clickMode || !_shown)
            {
                _clickWatch.Stop();
                return;
            }
            if (!Native.IsDown(Native.VK_LBUTTON))
            {
                _pressedInside = false;
                return;
            }
            if (_pressedInside) return;
            if (!Native.GetCursorPos(out var p) ||
                !Native.GetWindowRect(new WindowInteropHelper(this).Handle, out var rect)) return;
            if (p.X < rect.Left || p.X >= rect.Right || p.Y < rect.Top || p.Y >= rect.Bottom) HideWheel();
        };
    }

    private IntPtr WheelHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != Native.WM_MOUSEWHEEL || !_shown) return IntPtr.Zero;
        var delta = (short)((long)wParam >> 16);
        WheelTurned(delta);
        handled = true;
        return IntPtr.Zero;
    }

    /// <summary>
    /// One mode per notch, from a normal mouse or a high-resolution wheel/touchpad. The low-level
    /// hook in <see cref="DragMonitor"/> feeds this while a shell drag owns the wheel messages.
    /// </summary>
    public void WheelTurned(int delta)
    {
        if (!_shown || delta == 0) return;
        _wheelDelta += delta;
        var steps = _wheelDelta / 120;
        if (steps == 0) return;
        _wheelDelta -= steps * 120;
        var direction = steps > 0 ? 1 : -1;
        // A fast spin can deliver several notches at once; follow it instead of swallowing the rest.
        for (var i = 0; i < Math.Min(Math.Abs(steps), Modes.Length); i++) CycleMode(direction);
    }

    /// <summary>Switches to the next/previous drag wheel without a keyboard.</summary>
    public void CycleMode(int direction)
    {
        var index = Array.IndexOf(Modes, Mode);
        var next = Modes[(index + direction + Modes.Length) % Modes.Length];
        SetMode(next);
    }

    /// <summary>Switches the active wheel in place, without moving or re-showing the window.</summary>
    private void SetMode(WheelMode mode)
    {
        if (Mode == mode)
        {
            UpdateModeChips();
            return;
        }
        Mode = mode;
        RememberMode(mode);
        _operations = Catalog.For(mode, _files);
        _hovered = null;
        _isOverCenter = false;
        Draw();
        Sounds.Tick();
    }

    private void RememberMode(WheelMode mode)
    {
        Settings.Current.LastWheelMode = mode;
        _savePending = true;
        _saveWatch.Stop();
        _saveWatch.Start();
    }

    /// <summary>Writes a pending last-wheel-mode now; also called when the wheel closes.</summary>
    public void FlushSettings()
    {
        _saveWatch.Stop();
        if (!_savePending) return;
        _savePending = false;
        Settings.Current.Save();
    }

    private void DragOverChip(DragEventArgs e, WheelMode mode)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        _dragActive = true;
        if (_hovered is not null || _isOverCenter)
        {
            _hovered = null;
            _isOverCenter = false;
            Draw();
        }
        SetMode(mode);
        // A key pill is a switcher, never a drop target.
        e.Effects = DragDropEffects.None;
        e.Handled = true;
    }

    private void UpdateModeChips()
    {
        foreach (var chip in _modeChips)
        {
            var active = chip.Mode == Mode;
            chip.Text.Text = ModeKey(chip.Mode);
            chip.Text.Foreground = active ? Theme.OnAccent : Theme.Muted;
            chip.Border.Background = active ? Theme.Accent : Theme.Surface;
            chip.Border.BorderBrush = active ? Theme.Accent2 : Theme.Line;
        }
    }

    private static string ModeKey(WheelMode mode)
    {
        var settings = Settings.Current;
        var key = mode switch
        {
            WheelMode.Convert => settings.ConvertKey,
            WheelMode.Tools => settings.ToolsKey,
            _ => settings.ActionsKey,
        };
        return Tray.Key(key);
    }

    /// <summary>Opens (or switches) the wheel for <paramref name="mode"/> centred on <paramref name="screenPixels"/>.</summary>
    public void Show(WheelMode mode, Point screenPixels)
    {
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        _wheelDelta = 0;
        Mode = mode;
        if (!_shown)
        {
            _files = [];
            _operations = [];
            _hovered = null;
            _isOverCenter = false;
            _clickMode = false;
            _dragActive = false;
            Opacity = 0;

            // Create the handle and lay the wheel out while it is still hidden, so the first visible
            // frame is already drawn in place instead of flashing at the old position.
            new WindowInteropHelper(this).EnsureHandle();
            Native.MakeToolWindow(new WindowInteropHelper(this).Handle);
            Place(screenPixels);
            Draw();
            base.Show();
            _shown = true;

            BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(120)));
            var grow = new DoubleAnimation(0.9, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = new BackEase { Amplitude = 0.3, EasingMode = EasingMode.EaseOut } };
            _scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            _scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
        }
        else if (_files.Count > 0)
        {
            _operations = Catalog.For(mode, _files);
        }
        _hovered = null;
        Draw();
        Sounds.Tick();
    }

    /// <summary>
    /// Opens the drag wheel for files dropped on the taskbar readout, centred on the pointer.
    /// The shell drop has already finished, so the wheel stays open and a petal is chosen by click.
    /// </summary>
    public void ShowFiles(WheelMode mode, IReadOnlyList<string> files, Point screenPixels)
    {
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        if (!_shown) Show(mode, screenPixels);
        else
        {
            Mode = mode;
            Place(screenPixels);
        }
        _files = files;
        _operations = Catalog.For(mode, files);
        _hovered = null;
        _isOverCenter = false;
        _clickMode = true;
        _dragActive = false;
        _pressedInside = true;
        Draw();
        _clickWatch.Start();

        // The drop is over, so the wheel may take focus: it then receives mouse-wheel messages even
        // when Windows scrolls only the active window, Escape works, and clicking elsewhere dismisses it.
        Native.MakeActivatable(new WindowInteropHelper(this).Handle);
        if (!IsActive)
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                if (_clickMode && _shown) Activate();
            };
            timer.Start();
        }
    }

    /// <summary>Called when a shell drag ends; a wheel opened by a drop stays for the click.</summary>
    public void EndDrag()
    {
        _dragActive = false;
        if (_clickMode) return;
        HideWheel();
    }

    public void HideWheel()
    {
        _clickWatch.Stop();
        _dragActive = false;
        _wheelDelta = 0;
        FlushSettings();
        if (!_shown)
        {
            _clickMode = false;
            return;
        }
        var click = _clickMode;
        _shown = false;
        _clickMode = false;
        // Return to the non-activating drag behaviour after a click-driven menu closes.
        if (click) Native.MakeToolWindow(new WindowInteropHelper(this).Handle);
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(120));
        fade.Completed += (_, _) =>
        {
            if (!_shown) WindowLifecycle.HideOnce(this);
        };
        BeginAnimation(OpacityProperty, fade);
    }

    public bool IsWheelShown => _shown;

    /// <summary>Centres the window on the pointer, kept inside the work area of that screen.</summary>
    private void Place(Point screenPixels)
    {
        var scale = WheelGeometry.Scale(this);
        var screen = Native.WorkArea((int)screenPixels.X, (int)screenPixels.Y);
        var size = WheelGeometry.Size * scale;
        var x = Math.Clamp(screenPixels.X - size / 2, screen.Left, screen.Right - size);
        var y = Math.Clamp(screenPixels.Y - (WheelGeometry.Size / 2 + WheelShift) * scale, screen.Top, screen.Bottom - size);
        Left = x / scale;
        Top = y / scale;
    }

    private void OnDrag(DragEventArgs e, bool entering)
    {
        e.Handled = true;
        if (entering) _dragActive = true;
        if (entering && e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            _files = files;
            _operations = Catalog.For(Mode, _files);
            _hovered = null;
            _isOverCenter = false;
            _clickMode = false;
            Draw();
        }

        var pos = e.GetPosition(_root);
        Track(pos);
        var isCenter = _isOverCenter;
        var index = _hovered;

        // Never "move": Explorer would delete the originals after the drop.
        // If over center, effects is None to indicate cancel.
        e.Effects = isCenter ? DragDropEffects.None
                  : index != null && e.AllowedEffects.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy
                  : index != null && e.AllowedEffects.HasFlag(DragDropEffects.Link) ? DragDropEffects.Link : DragDropEffects.None;
    }

    /// <summary>Marks the petal or centre under a pointer position.</summary>
    private void Track(Point pos)
    {
        pos = new Point(pos.X, pos.Y - WheelShift);
        double dx = pos.X - WheelGeometry.Size / 2;
        double dy = pos.Y - WheelGeometry.Size / 2;
        var isCenter = Math.Sqrt(dx * dx + dy * dy) <= WheelGeometry.InnerRadius;
        var index = _operations.Count > 0 ? WheelGeometry.Index(pos, _operations.Count) : null;
        SetHoverState(index, isCenter);
    }

    /// <summary>Runs the petal clicked after a file drop; the centre cancels.</summary>
    private void OnClick()
    {
        if (!_clickMode) return;
        var operation = _hovered is { } index && index < _operations.Count ? _operations[index] : null;
        var files = _files.ToArray();
        var wasOverCenter = _isOverCenter;
        HideWheel();

        if (wasOverCenter || operation is null || files.Length == 0) return;
        Dispatcher.BeginInvoke(() => Runner.Start(operation, files), System.Windows.Threading.DispatcherPriority.Background);
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        _dragActive = false;
        var operation = _hovered is { } index && index < _operations.Count ? _operations[index] : null;
        var files = e.Data.GetData(DataFormats.FileDrop) as string[] ?? _files.ToArray();
        var wasOverCenter = _isOverCenter;
        HideWheel();

        // Dropping on the center cancels the drag cleanly without executing any tool
        if (wasOverCenter || operation == null || files.Length == 0) return;

        // Start after the drag has fully ended, so windows the operation opens can take focus.
        Dispatcher.BeginInvoke(() => Runner.Start(operation, files), System.Windows.Threading.DispatcherPriority.Background);
    }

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
        UpdateModeChips();
        _petals.Children.Clear();
        var count = _operations.Count;
        for (var index = 0; index < count; index++)
        {
            var hovered = index == _hovered;
            var operation = _operations[index];
            var petal = new System.Windows.Shapes.Path
            {
                Data = WheelGeometry.Petal(index, count), Fill = hovered ? Theme.Accent : Theme.PetalFill,
                Stroke = hovered ? Theme.Accent2 : Theme.PetalStroke, StrokeThickness = 0.75,
            };
            var group = new Canvas();
            group.Children.Add(petal);
            var label = Label(operation, hovered, count);
            var position = WheelGeometry.Position(index, count);
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(label, position.X - label.DesiredSize.Width / 2);
            Canvas.SetTop(label, position.Y - label.DesiredSize.Height / 2);
            group.Children.Add(label);
            if (hovered && count > 1)
            {
                // The hovered petal moves a few pixels outward along its centre line.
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
            _center.FontFamily = Theme.LabelFont;
            _center.FontSize = 11;
            _center.FontWeight = FontWeights.Bold;
        }
        else
        {
            var current = _hovered is { } h && h < count ? _operations[h] : null;
            var isTool = current is { Badge: null };
            _center.Text = current?.WheelLabel ?? (_files.Count > 0 && count == 0
                ? L10n.Upper(L10n.T("NO OPTIONS"))
                : $"{L10n.Upper(L10n.T(ModeTitle(Mode)))} {(int)Mode + 1}/3");
            _center.Foreground = Theme.Ink;
            _centerPill.Background = Theme.Hub;
            _centerPill.BorderBrush = Theme.Line;
            _center.FontFamily = Theme.LabelFont;
            _center.FontSize = isTool || current == null ? 10 : 13;
            _center.FontWeight = isTool || current == null ? FontWeights.SemiBold : FontWeights.Medium;
        }
    }

    /// <summary>The wheel's drawing for a given state, detached from any window, for snapshots and the welcome guide.</summary>
    public FrameworkElement Preview(WheelMode mode, IReadOnlyList<string> files, int? hovered)
    {
        Mode = mode;
        _files = files;
        _operations = Catalog.For(mode, files);
        _hovered = hovered;
        _scale.ScaleX = _scale.ScaleY = 1;
        Draw();
        Content = null;
        return _root;
    }

    public static string ModeTitle(WheelMode mode) => mode switch { WheelMode.Convert => "Convert", WheelMode.Tools => "Tools", _ => "Actions" };

    private static FrameworkElement Label(AdawatOperation operation, bool hovered, int count)
    {
        var color = hovered ? Theme.OnAccent : Theme.Ink;
        if (operation.Badge is { } badge)
        {
            var text = badge.ToUpperInvariant();
            var width = WheelGeometry.LabelWidth(count);
            return new Border
            {
                Padding = new Thickness(2, 1, 2, 1), IsHitTestVisible = false,
                Child = new TextBlock
                {
                    Text = text, FontFamily = Theme.LabelFont, FontWeight = FontWeights.SemiBold,
                    FontSize = WheelGeometry.LabelFontSize(text, count, count > 8 ? 12.5 : 14.5), Foreground = color,
                    HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center,
                    MaxWidth = width, TextTrimming = TextTrimming.CharacterEllipsis, FlowDirection = Theme.Direction,
                },
            };
        }
        // Icon-only petals: the operation name appears in the centre hub on hover, and a padded
        // tile keeps the glyph clear of the petal's edges even when a tool list is full.
        var fontSize = count > 9 ? 16.5 : count > 6 ? 18 : 20;
        var tile = new Grid { Width = 36, Height = 36, IsHitTestVisible = false };
        tile.Children.Add(new TextBlock
        {
            Text = operation.Icon, FontFamily = Theme.Icons, FontSize = fontSize, Foreground = color,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
        });
        return new Border { Padding = new Thickness(8), IsHitTestVisible = false, Child = tile };
    }
}

public static class WheelPreview
{
    public static FrameworkElement Make(WheelMode mode, IReadOnlyList<string> files, int? hovered) => new WheelWindow().Preview(mode, files, hovered);
}
