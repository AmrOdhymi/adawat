using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Adawat.App.Wheel;
using Adawat.Core;
using Path = System.Windows.Shapes.Path;

namespace Adawat.App;

/// <summary>
/// The two-line upload/download readout. It is a real child window of the taskbar, not a floating
/// window above it: Explorer clips, moves and hides it together with the bar, including when the
/// bar auto-hides or the screen layout changes. Explorer restart is handled by rebuilding the child.
/// </summary>
public static class TaskbarMonitor
{
    private const int DefaultDipWidth = 104;
    internal const double WidthChrome = 54;

    private static HwndSource? _source;
    private static TaskbarMonitorView? _view;
    private static DispatcherTimer? _watch;
    private static DispatcherTimer? _defer;
    private static IntPtr _taskbar;
    private static bool _fast;
    private static double _dipWidth = DefaultDipWidth;

    // The task-button strip is widened back into place when the readout leaves. These values are
    // learned from Explorer, not assumed: task-button widths change with the number of buttons.
    private static IntPtr _task;
    private static int _taskBaseWidth;
    private static int _taskAppliedWidth;
    private static bool _taskOnLeft;

    public static bool IsVisible => _source is not null && Native.IsWindowVisible(_source.Handle);

    /// <summary>Adds or removes the child to match <see cref="Settings.ShowTaskbarMonitor"/>.</summary>
    public static void Refresh()
    {
        if (!Settings.Current.ShowTaskbarMonitor)
        {
            Stop();
            return;
        }

        var taskbar = Native.FindWindow("Shell_TrayWnd", null);
        if (taskbar == IntPtr.Zero)
        {
            HideSource();
            RestoreTaskSpace();
            Tray.SyncMonitor(false);
            StartWatch();
            return;
        }

        _view ??= new TaskbarMonitorView();
        // Apply the selected text size and unit before measuring, so the window is created (and the
        // task strip is resized) at the width the new text actually needs instead of the old 104 dip.
        _view.Configure();
        _view.Update();
        _dipWidth = NextWidth(_view.RequiredWidth());

        if (_source is null || taskbar != _taskbar || !Native.IsWindow(_source.Handle))
        {
            DestroySource();
            RestoreTaskSpace();
            _taskbar = taskbar;
            CreateSource(taskbar);
        }

        if (_source is null)
        {
            Tray.SyncMonitor(false);
            StartWatch();
            return;
        }

        var watch = Stopwatch.StartNew();
        Place(taskbar);
        var placeMs = watch.ElapsedMilliseconds;

        watch.Restart();
        ReserveTaskSpace(taskbar);
        var reserveMs = watch.ElapsedMilliseconds;

        _view.Start();

        // Start the follow-up timer and the fast sampler before touching the tray icon. A tray
        // failure used to throw here and skip both, which froze the rates and left the readout
        // covering the task buttons; neither may depend on the icon any more.
        StartWatch();
        SetFast(true);

        watch.Restart();
        // Enforce the icon state on every refresh, not only on a change: Explorer restores the
        // icon by itself after a taskbar restart, and the next tick must hide it again. This runs
        // last so a slow shell call cannot delay the readout or its reservation.
        Tray.SyncMonitor(true);
        var trayMs = watch.ElapsedMilliseconds;
        if (placeMs + reserveMs + trayMs >= 120)
            Log.Write($"taskbar monitor timing: place={placeMs}ms reserve={reserveMs}ms tray={trayMs}ms width={_dipWidth:0}");
    }

    /// <summary>
    /// Waits for the menu that asked for the change to close before touching Explorer or the
    /// notification icon. Removing the icon from inside its own tray menu makes Shell_NotifyIcon
    /// wait on the same window that is still handling the click, which froze the switch.
    /// </summary>
    public static void RefreshDeferred()
    {
        var app = Application.Current;
        if (app is null) { Refresh(); return; }
        _defer?.Stop();
        var timer = new DispatcherTimer(DispatcherPriority.Background, app.Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(180),
        };
        _defer = timer;
        timer.Tick += (_, _) =>
        {
            if (!ReferenceEquals(_defer, timer)) return;
            timer.Stop();
            _defer = null;
            Refresh();
        };
        timer.Start();
    }

    /// <summary>Grows to fit the widest line at once, but requires a few dipped pixels before shrinking.</summary>
    private static double NextWidth(double required)
    {
        var width = Math.Clamp(Math.Ceiling(required), 84, 220);
        if (_dipWidth <= 0) return width;
        if (width > _dipWidth + 0.5) return width;
        if (width + 8 < _dipWidth) return width;
        return _dipWidth;
    }

    /// <summary>Removes the taskbar child and stops the live readout.</summary>
    /// <param name="restoreTray">
    /// False while the app is exiting: briefly adding the icon then disposing it leaves a ghost.
    /// </param>
    public static void Stop(bool restoreTray = true)
    {
        if (_defer is not null)
        {
            _defer.Stop();
            _defer = null;
        }
        HideSource();
        RestoreTaskSpace();
        SetFast(false);
        if (_watch is not null)
        {
            _watch.Stop();
            _watch = null;
        }
        if (restoreTray) Tray.SyncMonitor(false);
    }

    /// <summary>
    /// Hides the child instead of destroying it. Recreating the HwndSource, its WPF visual tree and
    /// the reservation on every tray/readout switch was the visible part of the mode-switch lag;
    /// hiding keeps the switch to a ShowWindow and a SetWindowPos.
    /// </summary>
    private static void HideSource()
    {
        _view?.Stop();
        var source = _source;
        if (source is null) return;
        try
        {
            if (Native.IsWindow(source.Handle)) Native.ShowWindow(source.Handle, Native.SW_HIDE);
        }
        catch (Exception e)
        {
            Log.Write($"taskbar monitor hide: {e.Message}");
        }
    }

    private static void SetFast(bool fast)
    {
        if (_fast == fast) return;
        _fast = fast;
        NetworkMonitor.SetFastSampling(fast);
    }

    /// <summary>The visual used by the snapshot command, with the configured size.</summary>
    internal static FrameworkElement Preview()
    {
        var view = new TaskbarMonitorView { Height = 40 };
        view.Configure();
        view.Width = Math.Max(DefaultDipWidth, Math.Ceiling(view.RequiredWidth()));
        return view;
    }

    private static void StartWatch()
    {
        if (_watch is not null) return;
        _watch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000) };
        _watch.Tick += (_, _) => Refresh();
        _watch.Start();
    }

    private static void CreateSource(IntPtr taskbar)
    {
        var (x, y, width, height) = Measure(taskbar);
        if (width <= 0 || height <= 0) return;

        var parameters = new HwndSourceParameters("AdawatTaskbarMonitor")
        {
            ParentWindow = taskbar,
            WindowStyle = Native.WS_CHILD | Native.WS_VISIBLE | Native.WS_CLIPSIBLINGS,
            ExtendedWindowStyle = Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW,
            PositionX = x,
            PositionY = y,
            Width = width,
            Height = height,
        };

        try
        {
            _source = new HwndSource(parameters) { RootVisual = _view };
            Native.SetWindowPos(_source.Handle, Native.HWND_TOP, x, y, width, height,
                Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        }
        catch (Exception e)
        {
            Log.Write($"taskbar monitor: {e.Message}");
            DestroySource();
        }
    }

    private static void DestroySource()
    {
        _view?.Stop();
        if (_source is null) return;
        try { _source.Dispose(); } catch { }
        _source = null;
    }

    private static void Place(IntPtr taskbar)
    {
        var (x, y, width, height) = Measure(taskbar);
        if (width <= 0 || height <= 0) return;
        var source = _source;
        if (source is null) return;
        Native.SetWindowPos(source.Handle, Native.HWND_TOP, x, y, width, height,
            Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
    }

    /// <summary>
    /// Finds the free strip next to the tray, after the leading taskbar child (another deskband
    /// such as NetBalancer's). The taskbar and its children use physical pixels, and the RTL
    /// taskbar mirrors child X coordinates, so the result is converted back for CreateWindowEx.
    /// </summary>
    private static (int X, int Y, int Width, int Height) Measure(IntPtr taskbar)
    {
        if (!Native.GetWindowRect(taskbar, out var bar) || !Native.GetClientRect(taskbar, out var client))
            return default;

        var barWidth = bar.Right - bar.Left;
        var clientWidth = client.Right - client.Left;
        var height = bar.Bottom - bar.Top;
        var dpi = Native.GetDpiForWindow(taskbar);
        var scale = dpi <= 0 ? 1 : dpi / 96.0;
        var width = (int)Math.Round(_dipWidth * scale);
        var rtl = ((long)Native.GetWindowLongPtr(taskbar, Native.GWL_EXSTYLE) & Native.WS_EX_LAYOUTRTL) != 0;

        var desired = rtl ? 6 : Math.Max(6, barWidth - width - 6);
        var rebar = Native.FindWindowEx(taskbar, IntPtr.Zero, "ReBarWindow32", null);
        if (rebar != IntPtr.Zero && Native.GetWindowRect(rebar, out var rb))
        {
            var sibling = LeadingSibling(rebar, rtl);
            if (sibling != IntPtr.Zero && Native.GetWindowRect(sibling, out var sr))
            {
                desired = rtl ? sr.Right - bar.Left + 4 : sr.Left - bar.Left - width - 4;
            }
            else
            {
                desired = rtl ? rb.Left - bar.Left + 4 : rb.Right - bar.Left - width - 4;
            }
        }

        desired = Math.Clamp(desired, 0, Math.Max(0, barWidth - width));
        // A child of an RTL parent is mirrored: X is measured from the right edge.
        var x = rtl ? clientWidth - desired - width : desired;
        return (x, 0, width, height);
    }

    private static IntPtr LeadingSibling(IntPtr parent, bool rtl)
    {
        var best = IntPtr.Zero;
        var edge = rtl ? int.MaxValue : int.MinValue;
        var child = IntPtr.Zero;
        while ((child = Native.FindWindowEx(parent, child, null, null)) != IntPtr.Zero)
        {
            if (!Native.IsWindowVisible(child) || !Native.GetWindowRect(child, out var r)) continue;
            if (r.Right - r.Left < 10) continue;
            var candidate = rtl ? r.Left : r.Right;
            if ((rtl && candidate < edge) || (!rtl && candidate > edge))
            {
                best = child;
                edge = candidate;
            }
        }
        return best;
    }

    /// <summary>
    /// Takes the strip under the readout away from the task-button list, so a task button cannot
    /// be drawn underneath it. The list keeps its outer edge and gives up width on the side that
    /// meets the readout. Explorer may reset that width when buttons change or when it rebuilds
    /// the bar, in which case the next refresh reserves it again.
    /// </summary>
    private static void ReserveTaskSpace(IntPtr taskbar)
    {
        if (_source is null) return;
        var rebar = Native.FindWindowEx(taskbar, IntPtr.Zero, "ReBarWindow32", null);
        if (rebar == IntPtr.Zero) return;
        var task = Native.FindWindowEx(rebar, IntPtr.Zero, "MSTaskSwWClass", null);
        if (task == IntPtr.Zero) return;
        if (!Native.GetWindowRect(rebar, out var rb) ||
            !Native.GetWindowRect(task, out var tr) ||
            !Native.GetWindowRect(_source.Handle, out var mr)) return;
        var width = tr.Right - tr.Left;
        var height = tr.Bottom - tr.Top;
        if (width <= 0 || height <= 0) return;

        var scale = DpiScale(taskbar);
        var gap = (int)Math.Round(6 * scale);
        var minWidth = (int)Math.Round(120 * scale);
        var monitorOnLeft = (mr.Left + mr.Right) / 2 < (tr.Left + tr.Right) / 2;

        if (_task != task)
        {
            _task = task;
            _taskBaseWidth = width;
            _taskAppliedWidth = width;
        }
        else if (width > _taskBaseWidth + 2)
        {
            // Explorer widened the list for new buttons while we were away; that is the new base.
            _taskBaseWidth = width;
        }
        _taskOnLeft = monitorOnLeft;

        // The strip keeps its far edge, so the free room on the readout side sets its width. Capping
        // at the learned base width lets the buttons grow back when the readout or its font shrinks.
        var room = monitorOnLeft ? tr.Right - mr.Right - gap : mr.Left - tr.Left - gap;
        var newWidth = Math.Clamp(room, minWidth, Math.Max(minWidth, _taskBaseWidth));
        if (newWidth <= 0) return;

        if (Math.Abs(width - newWidth) <= 2) return;
        var rtl = ((long)Native.GetWindowLongPtr(taskbar, Native.GWL_EXSTYLE) & Native.WS_EX_LAYOUTRTL) != 0;
        var x = rtl
            ? (monitorOnLeft ? rb.Right - tr.Right : rb.Right - (tr.Left + newWidth))
            : (monitorOnLeft ? tr.Right - newWidth - rb.Left : tr.Left - rb.Left);
        Native.SetWindowPos(task, IntPtr.Zero, x, tr.Top - rb.Top, newWidth, height,
            Native.SWP_NOACTIVATE | Native.SWP_NOZORDER | Native.SWP_NOSENDCHANGING);
        _taskAppliedWidth = newWidth;
    }

    /// <summary>Gives the task-button list its width back when the readout is removed.</summary>
    private static void RestoreTaskSpace()
    {
        var task = _task;
        var baseWidth = _taskBaseWidth;
        var applied = _taskAppliedWidth;
        var onLeft = _taskOnLeft;
        _task = IntPtr.Zero;
        _taskBaseWidth = 0;
        _taskAppliedWidth = 0;
        _taskOnLeft = false;

        if (task == IntPtr.Zero || baseWidth <= applied + 2 || !Native.IsWindow(task)) return;
        var taskbar = Native.FindWindow("Shell_TrayWnd", null);
        if (taskbar == IntPtr.Zero) return;
        var rebar = Native.FindWindowEx(taskbar, IntPtr.Zero, "ReBarWindow32", null);
        if (rebar == IntPtr.Zero) return;
        if (!Native.GetWindowRect(rebar, out var rb) || !Native.GetWindowRect(task, out var tr)) return;
        var height = tr.Bottom - tr.Top;
        if (height <= 0) return;

        var width = Math.Min(baseWidth, rb.Right - rb.Left);
        var rtl = ((long)Native.GetWindowLongPtr(taskbar, Native.GWL_EXSTYLE) & Native.WS_EX_LAYOUTRTL) != 0;
        var x = rtl
            ? (onLeft ? rb.Right - tr.Right : rb.Right - (tr.Left + width))
            : (onLeft ? tr.Right - width - rb.Left : tr.Left - rb.Left);
        Native.SetWindowPos(task, IntPtr.Zero, x, tr.Top - rb.Top, width, height,
            Native.SWP_NOACTIVATE | Native.SWP_NOZORDER | Native.SWP_NOSENDCHANGING);
    }

    private static double DpiScale(IntPtr window)
    {
        var dpi = Native.GetDpiForWindow(window);
        return dpi <= 0 ? 1 : dpi / 96.0;
    }
}

/// <summary>The two-row readout drawn inside the taskbar child.</summary>
internal sealed class TaskbarMonitorView : Grid
{
    private const double DragUp = 18;

    private readonly Border _pill;
    private readonly Ellipse _dot;
    private readonly Path _upArrow;
    private readonly Path _downArrow;
    private readonly TextBlock _upText;
    private readonly TextBlock _downText;
    private readonly DispatcherTimer _timer;
    private Point? _pressed;
    private bool _dragged;
    private bool _hover;
    private string _tip = "";

    public TaskbarMonitorView()
    {
        FlowDirection = FlowDirection.LeftToRight;
        Background = Brushes.Transparent;
        AllowDrop = true;

        _dot = new Ellipse
        {
            Width = 10, Height = 10,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0),
        };

        _upArrow = Arrow(up: true);
        _downArrow = Arrow(up: false);

        _upText = Small();
        _downText = Small();

        var rows = new Grid();
        rows.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        rows.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        AddRow(rows, 0, _upArrow, _upText);
        AddRow(rows, 1, _downArrow, _downText);

        var content = new Grid { Margin = new Thickness(7, 2, 7, 2) };
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        content.Children.Add(_dot);
        Grid.SetColumn(rows, 1);
        content.Children.Add(rows);

        _pill = new Border
        {
            Child = content,
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(2),
            SnapsToDevicePixels = true,
        };
        Children.Add(_pill);

        // Two updates a second, matching the fast sampler, so the readout follows NetBalancer
        // instead of showing a three-second average.
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _timer.Tick += (_, _) => Update();

        Theme.Changed += ApplyTheme;
        ApplyTheme();
        Update();

        MouseLeftButtonDown += OnLeftDown;
        MouseMove += OnMouseMove;
        MouseLeftButtonUp += OnLeftUp;
        MouseRightButtonUp += (_, e) => { OpenMenu(); e.Handled = true; };

        DragEnter += (_, e) => HandleDragEnter(e);
        DragOver += (_, e) =>
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        };
        DragLeave += (_, _) => SetHover(false);
        Drop += (_, e) => HandleDrop(e);
    }

    public void Start()
    {
        Update();
        if (!_timer.IsEnabled) _timer.Start();
    }

    public void Stop() => _timer.Stop();

    /// <summary>Applies the chosen text size before the window is measured or shown.</summary>
    public void Configure()
    {
        var size = Math.Clamp(Settings.Current.TaskbarReadoutFontSize, 8, 13);
        _upText.FontSize = size;
        _downText.FontSize = size;
        // The two rows share the bar's height; tighter margins keep the largest sizes from clipping.
        _pill.Padding = new Thickness(0, size >= 12 ? 0 : 1, 0, size >= 12 ? 0 : 1);
    }

    /// <summary>
    /// Width the readout needs so neither speed is trimmed, including the dot, arrows and padding.
    /// Measured from representative values because the live numbers change twice a second.
    /// </summary>
    public double RequiredWidth(double pixelsPerDip = 0)
    {
        var typeface = new Typeface(Theme.Font, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        var dip = pixelsPerDip;
        if (dip <= 0)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            dip = dpi.PixelsPerDip > 0 ? dpi.PixelsPerDip : 1.0;
        }
        var widest = 0.0;
        foreach (var sample in new[] { "888.8 MB/s", "88.88 KB/s", "99.99 MiB/s", "999 B/s", "888.8 KiB/s" })
        {
            var text = new FormattedText(sample, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                typeface, _upText.FontSize, Brushes.Black, dip);
            widest = Math.Max(widest, text.WidthIncludingTrailingWhitespace);
        }
        return Math.Ceiling(widest) + TaskbarMonitor.WidthChrome;
    }

    public void Update()
    {
        var settings = Settings.Current;
        var selected = NetworkMonitor.Selected();
        var (down, up) = selected is null ? default : NetworkMonitor.LiveRate(selected.Id);
        _upText.Text = NetworkFormat.Rate(up, settings.TaskbarRateUnit, settings.TaskbarByteBase);
        _downText.Text = NetworkFormat.Rate(down, settings.TaskbarRateUnit, settings.TaskbarByteBase);

        if (selected is null)
        {
            _tip = "No network adapter";
        }
        else
        {
            var today = NetworkMonitor.UsageFor(selected.Id, DateTime.Today, DateTime.Today);
            _tip = $"{selected.Name}\nDownload today  {NetworkFormat.Bytes(today.Down, settings.TaskbarByteBase)}\nUpload today  {NetworkFormat.Bytes(today.Up, settings.TaskbarByteBase)}";
        }
        ToolTipService.SetToolTip(_pill, _tip);
    }

    private void ApplyTheme()
    {
        _pill.Background = _hover ? Theme.AccentSoft : Theme.Surface;
        _pill.BorderBrush = _hover ? Theme.Accent : Theme.Line;
        _dot.Fill = Theme.Accent;
        _upArrow.Fill = Theme.Accent;
        _downArrow.Fill = Theme.Accent2;
        _upText.Foreground = Theme.Ink;
        _downText.Foreground = Theme.Muted;
        _pill.CornerRadius = Theme.SmallRadius;
    }

    private static TextBlock Small()
    {
        var size = Math.Clamp(Settings.Current.TaskbarReadoutFontSize, 8, 13);
        var text = UI.Text("0 B/s", size, FontWeights.SemiBold, Theme.Ink);
        text.TextTrimming = TextTrimming.CharacterEllipsis;
        text.VerticalAlignment = VerticalAlignment.Center;
        text.Margin = new Thickness(0, 0, 0, 0);
        return text;
    }

    private static Path Arrow(bool up) => new()
    {
        Data = System.Windows.Media.Geometry.Parse(up ? "M 0 6 L 4 0 L 8 6 Z" : "M 0 0 L 8 0 L 4 6 Z"),
        Width = 8,
        Height = 6,
        Stretch = Stretch.Fill,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(0, 0, 3, 0),
    };

    private static void AddRow(Grid rows, int index, Path arrow, TextBlock text)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        row.Children.Add(arrow);
        row.Children.Add(text);
        Grid.SetRow(row, index);
        rows.Children.Add(row);
    }

    private void OnLeftDown(object sender, MouseButtonEventArgs e)
    {
        _pressed = e.GetPosition(this);
        _dragged = false;
        CaptureMouse();
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_pressed is not { } start || e.LeftButton != MouseButtonState.Pressed) return;
        var point = e.GetPosition(this);
        if (start.Y - point.Y < DragUp) return;

        // Remember the gesture but keep the capture: the wheel opens on release, otherwise the
        // button-up that ends this drag would land on the freshly shown wheel and close it.
        _dragged = true;
        _pressed = null;
        e.Handled = true;
    }

    private void OnLeftUp(object sender, MouseButtonEventArgs e)
    {
        var dragged = _dragged;
        _dragged = false;
        _pressed = null;
        ReleaseMouseCapture();
        if (dragged)
        {
            if (Native.GetCursorPos(out var cursor))
                QuickWheel.ShowAt(new Point(cursor.X, cursor.Y));
        }
        else
        {
            NetworkWindow.Present();
        }
        e.Handled = true;
    }

    private void HandleDragEnter(DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;
        SetHover(true);
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
    }

    private void HandleDrop(DragEventArgs e)
    {
        SetHover(false);
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            ShowWheel(files);
            e.Effects = DragDropEffects.Copy;
        }
        e.Handled = true;
    }

    private void SetHover(bool hover)
    {
        if (_hover == hover) return;
        _hover = hover;
        ApplyTheme();
    }

    private static void ShowWheel(IReadOnlyList<string> files)
    {
        if (AdawatApp.SharedWheel is not { } wheel) return;
        if (!Native.GetCursorPos(out var cursor)) return;
        wheel.ShowFiles(Settings.Current.LastWheelMode, files, new Point(cursor.X, cursor.Y));
    }

    private static void OpenMenu()
    {
        // The readout replaces the notification icon while it is visible, so it carries the same
        // complete menu instead of a reduced copy that would leave commands unreachable.
        var menu = Tray.AppMenu(monitorActive: true);
        menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
    }
}
