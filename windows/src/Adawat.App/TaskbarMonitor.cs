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
/// The taskbar companion strip: a real child window of the taskbar that carries the network rates,
/// the music transport, the CPU/GPU/memory readers and the accent dot. It is not a floating window
/// above the bar: Explorer clips, moves and hides it together with the bar, including when the bar
/// auto-hides. Explorer restart is handled by rebuilding the child.
/// </summary>
public static class TaskbarMonitor
{
    internal const double DotWidth = 30;
    internal const double BarHeight = 40;
    private const double MaxStripDip = 380;

    private static HwndSource? _source;
    private static TaskbarMonitorView? _view;
    private static DispatcherTimer? _watch;
    private static DispatcherTimer? _defer;
    private static IntPtr _taskbar;
    private static bool _floating;
    private static bool _fast;
    private static double _dipWidth = DotWidth;

    // The task-button strip is widened back into place when the readout leaves. The target width
    // comes from the tray-side edge of the bar, not from a width learned earlier: hiding a deskband
    // (NetBalancer) changes that edge while the app is running.
    private static IntPtr _task;
    private static bool _taskOnLeft;

    /// <summary>
    /// The strip lives in a bare <see cref="HwndSource"/> and not in a Window, so WPF never forwards
    /// Application-resource invalidation to it: after a theme switch its capsules and glyphs kept the
    /// old palette until Explorer rebuilt the strip. Rebuilding the view once the new snapshots are
    /// published makes every resource reference resolve against the new theme immediately.
    /// </summary>
    static TaskbarMonitor()
    {
        Theme.Changed += () =>
        {
            var app = Application.Current;
            if (app is null || app.Dispatcher.HasShutdownStarted) return;
            // Theme.Changed fires before Theme.Publish() swaps the snapshots; run after the current
            // dispatcher operation so a view built here already sees the new resources.
            app.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(RebuildForTheme));
        };
    }

    private static void RebuildForTheme()
    {
        var app = Application.Current;
        if (app is null || app.Dispatcher.HasShutdownStarted || _source is null) return;
        _view?.Stop();
        _view = new TaskbarMonitorView();
        try
        {
            _source.RootVisual = _view;
        }
        catch (Exception e)
        {
            // A source torn down in the meantime; let the next Refresh build both again.
            Log.Write($"taskbar strip theme rebuild: {e.Message}");
            DestroySource();
            _view = null;
            return;
        }
        Refresh();
    }

    public static bool IsVisible => _source is not null && Native.IsWindowVisible(_source.Handle);

    /// <summary>Rebuilds the strip to match the widget switches, then re-places and re-reserves it.</summary>
    public static void Refresh()
    {
        _view ??= new TaskbarMonitorView();
        // Apply sizes and widget switches before measuring, so the window is created (and the task
        // strip resized) at the width the new content actually needs.
        _view.Configure();
        _view.Update();

        var taskbar = Native.FindWindow("Shell_TrayWnd", null);
        var width = _view.Fit(MaxWidthDip(taskbar));
        _dipWidth = Math.Max(DotWidth, Math.Ceiling(width));

        if (taskbar == IntPtr.Zero)
        {
            // No taskbar to parent to (Explorer restarting, or a shell replacement). A small
            // floating copy in the work-area corner keeps the menu reachable instead of leaving
            // the app with no visible entrance at all.
            if (_source is null || !_floating || !Native.IsWindow(_source.Handle))
            {
                DestroySource();
                CreateFloating();
            }
            if (_source is null) { StartWatch(); return; }
            PlaceFloating();
            _view.Start();
            StartWatch();
            SetFast(Settings.Current.TaskbarNetwork);
            return;
        }

        if (_source is null || _floating || taskbar != _taskbar || !Native.IsWindow(_source.Handle))
        {
            DestroySource();
            RestoreTaskSpace();
            _taskbar = taskbar;
            CreateSource(taskbar);
        }

        if (_source is null)
        {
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
        StartWatch();
        SetFast(Settings.Current.TaskbarNetwork);
        if (placeMs + reserveMs >= 120)
            Log.Write($"taskbar strip timing: place={placeMs}ms reserve={reserveMs}ms width={_dipWidth:0}");
    }

    /// <summary>
    /// Waits for the menu that asked for the change to close before touching Explorer. Resizing the
    /// task strip from inside an open menu made the shell wait on its own window.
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

    /// <summary>The progression limit, keeping a healthy share of the bar for the task buttons.</summary>
    private static double MaxWidthDip(IntPtr taskbar)
    {
        if (taskbar == IntPtr.Zero || !Native.GetWindowRect(taskbar, out var bar)) return MaxStripDip;
        var dpi = Native.GetDpiForWindow(taskbar);
        var scale = dpi <= 0 ? 1 : dpi / 96.0;
        var dip = (bar.Right - bar.Left) / scale;
        return Math.Clamp(dip * 0.30, 180, MaxStripDip);
    }

    /// <summary>Removes the taskbar child and stops the live strip.</summary>
    public static void Stop()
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
        DestroySource();
    }

    /// <summary>
    /// Hides the child instead of destroying it, so a temporary teardown costs a ShowWindow instead
    /// of rebuilding the visual tree and the reservation.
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
            Log.Write($"taskbar strip hide: {e.Message}");
        }
    }

    private static void SetFast(bool fast)
    {
        if (_fast == fast) return;
        _fast = fast;
        NetworkMonitor.SetFastSampling(fast);
    }

    /// <summary>The visual used by the snapshot command, with the configured widgets or a layout override.</summary>
    internal static FrameworkElement Preview(TaskbarLayout? layout = null, double scroll = 0)
    {
        SystemMonitor.Start();
        var view = new TaskbarMonitorView(layout) { Height = BarHeight };
        view.Configure();
        view.Update();
        view.Width = Math.Max(DotWidth, Math.Ceiling(view.Fit(MaxStripDip)));
        view.Start();
        if (scroll > 0) view.PreviewScroll(scroll);
        return view;
    }

    /// <summary>The Smart Focus detail panel, detached for snapshot inspection.</summary>
    internal static FrameworkElement? PreviewFocusPanel()
    {
        SystemMonitor.Start();
        var view = new TaskbarMonitorView(TaskbarLayout.SmartFocus) { Height = BarHeight };
        view.Configure();
        view.Update();
        view.Fit(MaxStripDip);
        var panel = view.DetachFocusPanel();
        if (panel is null) return null;
        panel.Effect = null;
        var frame = new Border { Padding = new Thickness(16), Child = panel };
        frame.SetResourceReference(Border.BackgroundProperty, "Theme.Bg");
        return frame;
    }

    /// <summary>The network hover panel with live rates and top programs, detached for snapshot inspection.</summary>
    internal static FrameworkElement? PreviewNetworkPanel()
    {
        SystemMonitor.Start();
        FirewallStatusCache.Start();
        var started = !NetworkMonitor.IsRunning;
        if (started)
        {
            NetworkMonitor.SetFastSampling(true);
            NetworkMonitor.Start();
            // One baseline tick, then one delta tick so the panel shows live program rows.
            Snapshots.Pump(TimeSpan.FromSeconds(1.6));
        }
        else
        {
            Snapshots.Pump(TimeSpan.FromMilliseconds(300));
        }
        var view = new TaskbarMonitorView { Height = BarHeight };
        view.Configure();
        view.Update();
        view.Fit(MaxStripDip);
        var panel = view.DetachNetworkPanel();
        view.Stop();
        if (started)
        {
            NetworkMonitor.SetFastSampling(false);
            NetworkMonitor.Stop();
        }
        if (panel is null) return null;
        panel.Effect = null;
        var frame = new Border { Padding = new Thickness(16), Child = panel };
        frame.SetResourceReference(Border.BackgroundProperty, "Theme.Bg");
        return frame;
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

        var parameters = new HwndSourceParameters("AdawatTaskbarStrip")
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
            Log.Write($"taskbar strip: {e.Message}");
            DestroySource();
        }
    }

    /// <summary>A borderless, non-activating copy for when Explorer is not available to parent to.</summary>
    private static void CreateFloating()
    {
        var parameters = new HwndSourceParameters("AdawatTaskbarStrip")
        {
            WindowStyle = unchecked((int)0x80000000) | Native.WS_VISIBLE,
            ExtendedWindowStyle = Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST,
            PositionX = 0,
            PositionY = 0,
            Width = (int)Math.Round(_dipWidth * 1.25),
            Height = (int)Math.Round(BarHeight * 1.25),
        };
        try
        {
            _source = new HwndSource(parameters) { RootVisual = _view };
            _floating = true;
        }
        catch (Exception e)
        {
            Log.Write($"taskbar strip fallback: {e.Message}");
            DestroySource();
        }
    }

    private static void PlaceFloating()
    {
        var source = _source;
        if (source is null) return;
        var dpi = Native.GetDpiForWindow(source.Handle);
        var scale = dpi <= 0 ? 1 : dpi / 96.0;
        var area = SystemParameters.WorkArea;
        var width = (int)Math.Round(_dipWidth * scale);
        var height = (int)Math.Round(BarHeight * scale);
        var x = (int)Math.Round(area.Right * scale) - width - (int)Math.Round(12 * scale);
        var y = (int)Math.Round(area.Bottom * scale) - height - (int)Math.Round(10 * scale);
        Native.SetWindowPos(source.Handle, Native.HWND_TOP, x, y, width, height,
            Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
    }

    private static void DestroySource()
    {
        _view?.Stop();
        if (_source is null) return;
        try { _source.Dispose(); } catch { }
        _source = null;
        _floating = false;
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
    /// Finds the free strip on the tray side of the taskbar, after any deskband that is docked
    /// against the tray (NetBalancer, for example). The readout belongs next to the tray, not on
    /// the Start side: when such a deskband is hidden the strip must stay on the tray edge instead
    /// of jumping across the task list. The taskbar and its children use physical pixels, and the
    /// RTL taskbar mirrors child X coordinates, so the result is converted back for CreateWindowEx.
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
            // The tray edge is the left edge in an RTL bar and the right edge otherwise. Only
            // deskbands on that side push the readout inward; a toolbar dragged to the Start side
            // must not drag the readout with it.
            var edge = TraySideEdge(rebar, rtl, rb.Left, rb.Right);
            desired = rtl ? edge - bar.Left + 4 : edge - bar.Left - width - 4;
        }

        desired = Math.Clamp(desired, 0, Math.Max(0, barWidth - width));
        // A child of an RTL parent is mirrored: X is measured from the right edge.
        var x = rtl ? clientWidth - desired - width : desired;
        return (x, 0, width, height);
    }

    /// <summary>
    /// The physical edge where the tray-side deskband cluster ends. The task list is ignored: it is
    /// always present and must be pushed aside by <see cref="ReserveTaskSpace"/>, not mistaken for
    /// a deskband that owns the spot next to the tray.
    /// </summary>
    private static int TraySideEdge(IntPtr rebar, bool rtl, int rebarLeft, int rebarRight)
    {
        var trayEdge = rtl ? rebarLeft : rebarRight;
        var mid = rebarLeft + (rebarRight - rebarLeft) / 2;
        var task = Native.FindWindowEx(rebar, IntPtr.Zero, "MSTaskSwWClass", null);
        var edge = trayEdge;

        var child = IntPtr.Zero;
        while ((child = Native.FindWindowEx(rebar, child, null, null)) != IntPtr.Zero)
        {
            if (child == task || !Native.IsWindowVisible(child)) continue;
            if (!Native.GetWindowRect(child, out var r)) continue;
            if (r.Right - r.Left < 10) continue;
            // A wide deskband can cross the midpoint; classify it by its tray-side edge.
            if (rtl ? r.Left >= mid : r.Right <= mid) continue;
            if (rtl ? r.Right <= trayEdge : r.Left >= trayEdge) continue;

            var inner = rtl ? r.Right : r.Left;
            if (rtl ? inner > edge : inner < edge) edge = inner;
        }

        return edge;
    }

    /// <summary>
    /// Takes the strip under the readout away from the task-button list, so a task button cannot
    /// be drawn underneath it. The list keeps its far edge and gives up width on the side that
    /// meets the readout. The width it can grow back to is measured against the tray-side edge of
    /// the bar each time, so hiding or showing a deskband cannot leave a stale size behind.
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
        _task = task;
        _taskOnLeft = monitorOnLeft;

        var rtl = ((long)Native.GetWindowLongPtr(taskbar, Native.GWL_EXSTYLE) & Native.WS_EX_LAYOUTRTL) != 0;
        var trayEdge = TraySideEdge(rebar, rtl, rb.Left, rb.Right);
        var full = rtl ? tr.Right - (trayEdge + gap) : (trayEdge - gap) - tr.Left;
        if (full <= 0) return;

        var room = monitorOnLeft ? tr.Right - mr.Right - gap : mr.Left - tr.Left - gap;
        var newWidth = Math.Clamp(room, minWidth, Math.Max(minWidth, full));
        if (Math.Abs(width - newWidth) <= 2) return;

        var x = rtl
            ? (monitorOnLeft ? rb.Right - tr.Right : rb.Right - (tr.Left + newWidth))
            : (monitorOnLeft ? tr.Right - newWidth - rb.Left : tr.Left - rb.Left);
        Native.SetWindowPos(task, IntPtr.Zero, x, tr.Top - rb.Top, newWidth, height,
            Native.SWP_NOACTIVATE | Native.SWP_NOZORDER | Native.SWP_NOSENDCHANGING);
    }

    /// <summary>Gives the task-button list its width back when the readout is removed.</summary>
    private static void RestoreTaskSpace()
    {
        var task = _task;
        var onLeft = _taskOnLeft;
        _task = IntPtr.Zero;
        _taskOnLeft = false;

        if (task == IntPtr.Zero || !Native.IsWindow(task)) return;
        var taskbar = Native.FindWindow("Shell_TrayWnd", null);
        if (taskbar == IntPtr.Zero) return;
        var rebar = Native.FindWindowEx(taskbar, IntPtr.Zero, "ReBarWindow32", null);
        if (rebar == IntPtr.Zero) return;
        if (!Native.GetWindowRect(rebar, out var rb) || !Native.GetWindowRect(task, out var tr)) return;
        var height = tr.Bottom - tr.Top;
        if (height <= 0) return;

        var scale = DpiScale(taskbar);
        var gap = (int)Math.Round(6 * scale);
        var rtl = ((long)Native.GetWindowLongPtr(taskbar, Native.GWL_EXSTYLE) & Native.WS_EX_LAYOUTRTL) != 0;
        var trayEdge = TraySideEdge(rebar, rtl, rb.Left, rb.Right);
        var full = rtl ? tr.Right - (trayEdge + gap) : (trayEdge - gap) - tr.Left;
        if (full <= 0) return;

        var width = Math.Min(full, rb.Right - rb.Left);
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
