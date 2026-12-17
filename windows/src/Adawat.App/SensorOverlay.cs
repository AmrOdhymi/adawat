using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Adawat.Core;
using Path = System.Windows.Shapes.Path;

namespace Adawat.App;

/// <summary>
/// Owns the transparent always-on-top overlay. It stays off until enabled in Settings and sits
/// above games and other windows without taking focus when it is shown.
/// </summary>
public static class SensorOverlay
{
    private static SensorOverlayWindow? _window;
    private static bool _stopping;

    public static bool IsVisible => _window is { IsVisible: true };

    public static void Refresh()
    {
        if (_stopping) return;
        var settings = Settings.Current;
        if (!settings.SensorOverlayEnabled || !OverlayWidgets.AnyEnabled(settings))
        {
            if (_window is { } closing)
            {
                // Mark this as a host-driven close so the Closed handler does not mistake it for
                // the user dismissing the overlay and turn the Settings switch off.
                _stopping = true;
                try { WindowLifecycle.CloseOnce(closing); }
                finally { _stopping = false; }
            }
            return;
        }

        GameOverlayCompat.ApplyIfWanted();

        if (_window is { } window && !WindowLifecycle.IsClosingOrClosed(window))
        {
            window.Reconfigure();
            return;
        }

        window = new SensorOverlayWindow();
        _window = window;
        window.Closed += (_, _) =>
        {
            if (!ReferenceEquals(_window, window)) return;
            _window = null;
            if (_stopping || !Settings.Current.SensorOverlayEnabled) return;
            // Alt+F4 on the overlay turns its Settings switch off so the next start stays hidden.
            Settings.Current.SensorOverlayEnabled = false;
            Settings.Current.Save();
            SensorBridge.SyncFps();
        };
        window.Show();
    }

    public static void Stop()
    {
        _stopping = true;
        try
        {
            if (_window is { } window) WindowLifecycle.CloseOnce(window);
            _window = null;
        }
        finally
        {
            _stopping = false;
        }
    }

    /// <summary>An isolated preview of the overlay plate for snapshots, over the current theme background.</summary>
    internal static FrameworkElement Preview()
    {
        SystemMonitor.Start();
        var view = new SensorOverlayView();
        view.Configure();
        view.UpdateValues();
        return new Border
        {
            Padding = new Thickness(16),
            Background = Theme.Bg,
            Child = view,
        };
    }
}

/// <summary>One live widget on the overlay plate. New widgets extend <see cref="OverlayWidgets"/> and add a case here.</summary>
internal abstract class OverlayCell
{
    public abstract FrameworkElement View { get; }
    public abstract void Update();
}

/// <summary>The compact HUD plate itself: a dark translucent panel with the selected widgets.</summary>
internal sealed class SensorOverlayView : Border
{
    private readonly SolidColorBrush _panel = new();
    private readonly SolidColorBrush _outline = new();
    private readonly SolidColorBrush _divider = new();
    private readonly StackPanel _row = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    private readonly Dictionary<string, OverlayCell> _cells = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Border> _dividers = new(StringComparer.Ordinal);

    public SensorOverlayView()
    {
        FlowDirection = FlowDirection.LeftToRight;
        Margin = new Thickness(8);
        Padding = new Thickness(10, 5, 10, 5);
        BorderThickness = new Thickness(1);
        Background = _panel;
        BorderBrush = _outline;
        SnapsToDevicePixels = true;
        SetResourceReference(CornerRadiusProperty, "Theme.RadiusLarge");
        Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Direction = 270, Opacity = 0.26, Color = Colors.Black };

        var accent = new Border
        {
            Width = 3,
            Height = 16,
            CornerRadius = new CornerRadius(1.5),
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        accent.SetResourceReference(BackgroundProperty, "Theme.Accent2");

        foreach (var info in OverlayWidgets.All)
        {
            _cells[info.Id] = CreateCell(info.Id);
            _dividers[info.Id] = new Border
            {
                Width = 1,
                Height = 15,
                Margin = new Thickness(9, 0, 9, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Background = _divider,
            };
        }

        var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(accent);
        content.Children.Add(_row);
        Child = content;
        RefreshTheme();
    }

    /// <summary>Rebuilds the visible cells from the overlay widget switches.</summary>
    public void Configure()
    {
        var settings = Settings.Current;
        _row.Children.Clear();
        var first = true;
        foreach (var info in OverlayWidgets.All)
        {
            if (!info.IsEnabled(settings)) continue;
            if (!first) _row.Children.Add(_dividers[info.Id]);
            _row.Children.Add(_cells[info.Id].View);
            first = false;
        }
        RefreshTheme();
        UpdateValues();
    }

    /// <summary>Re-reads the live HUD palette after a theme switch.</summary>
    public void RefreshTheme()
    {
        _panel.Color = Alpha(Theme.HudBg.Color, 0xC8);
        _outline.Color = Alpha(Theme.OnHud.Color, 0x2E);
        _divider.Color = Alpha(Theme.OnHud.Color, 0x26);
        if (Effect is DropShadowEffect shadow)
        {
            shadow.Color = Theme.ShadowColor;
            shadow.Opacity = 0.26;
        }
    }

    public void UpdateValues()
    {
        var settings = Settings.Current;
        foreach (var info in OverlayWidgets.All)
        {
            if (info.IsEnabled(settings)) _cells[info.Id].Update();
        }
    }

    private static OverlayCell CreateCell(string id) => id switch
    {
        "storage" => new StorageCell(),
        "network" => new NetworkCell(),
        "music" => new MusicCell(),
        _ => new SensorCell(id),
    };

    private static Color Alpha(Color color, byte alpha) => Color.FromArgb(alpha, color.R, color.G, color.B);
}

/// <summary>CPU, RAM, GPU or FPS cell with its label, value and tooltip.</summary>
internal sealed class SensorCell : OverlayCell
{
    private readonly StackPanel _view = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    private readonly string _id;
    private readonly TextBlock _value;

    public SensorCell(string id)
    {
        _id = id;
        var label = new TextBlock
        {
            Text = id switch
            {
                "cpu" => "CPU",
                "ram" => "RAM",
                "gpu" => "GPU",
                _ => "FPS",
            },
            FontSize = 8.5,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 1, 5, 0),
        };
        label.SetResourceReference(TextBlock.ForegroundProperty, "Theme.HudMuted");
        label.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");

        _value = new TextBlock
        {
            Text = "—",
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _value.SetResourceReference(TextBlock.ForegroundProperty, "Theme.OnHud");
        _value.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");

        _view.Children.Add(label);
        _view.Children.Add(_value);
    }

    public override FrameworkElement View => _view;

    public override void Update()
    {
        var sample = SystemMonitor.Current;
        switch (_id)
        {
            case "cpu":
                SetValue(
                    sample.CpuTemperature is { } cpuTemperature ? $"{cpuTemperature:0}°" : $"{sample.CpuPercent:0}%",
                    sample.CpuTemperature >= 80 || sample.CpuPercent >= 90,
                    sample.CpuTemperature is { } cpuTemp
                        ? $"CPU {sample.CpuPercent:0}% · {cpuTemp:0}°C"
                        : $"CPU load {sample.CpuPercent:0}%");
                break;
            case "ram":
            {
                var mode = Settings.Current.TaskbarRamMode;
                var ram = mode switch
                {
                    TaskbarRamMode.UsedGb => Gigabytes(sample.RamUsed),
                    TaskbarRamMode.FreeGb => Gigabytes(sample.RamTotal - sample.RamUsed),
                    _ => $"{sample.RamPercent:0}%",
                };
                SetValue(
                    ram,
                    sample.RamPercent >= 90,
                    sample.RamTotal > 0
                        ? $"Memory {Gigabytes(sample.RamUsed)} used · {Gigabytes(sample.RamTotal - sample.RamUsed)} free of {Gigabytes(sample.RamTotal)} ({sample.RamPercent:0}%)"
                        : "Memory");
                break;
            }
            case "gpu":
                SetValue(
                    sample.GpuTemperature is { } gpuTemperature ? $"{gpuTemperature:0}°" : $"{sample.GpuPercent:0}%",
                    sample.GpuTemperature >= 80 || sample.GpuPercent >= 90,
                    sample.GpuTemperature is { } gpuTemp
                        ? $"GPU {sample.GpuPercent:0}% · {gpuTemp:0}°C"
                        : SystemMonitor.GpuAvailable
                            ? $"GPU load {sample.GpuPercent:0}%"
                            : "GPU counters are not available on this system.");
                break;
            default:
                SetValue(
                    sample.Fps is { } fps ? $"{fps:0}" : "—",
                    sample.Fps is { } fpsHot && fpsHot > 0 && fpsHot < 30,
                    sample.Fps is { } fpsValue
                        ? $"{fpsValue:0} frames per second (foreground window)"
                        : "FPS of the foreground window — needs the sensor helper");
                break;
        }
    }

    private void SetValue(string text, bool hot, string tip)
    {
        _value.Text = text;
        _value.SetResourceReference(TextBlock.ForegroundProperty, hot ? "Theme.Accent2" : "Theme.OnHud");
        _view.ToolTip = tip;
    }

    private static string Gigabytes(long bytes) =>
        bytes <= 0 ? "0.0 GB" : (bytes / 1024.0 / 1024.0 / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
}

/// <summary>Read/write throughput of the selected storage drive. Click opens This PC.</summary>
internal sealed class StorageCell : OverlayCell
{
    private readonly StackPanel _view = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
    private readonly TextBlock _label;
    private readonly TextBlock _read;
    private readonly TextBlock _write;

    public StorageCell()
    {
        _label = new TextBlock
        {
            Text = "DISK",
            FontSize = 8.5,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 1, 5, 0),
        };
        _label.SetResourceReference(TextBlock.ForegroundProperty, "Theme.HudMuted");
        _label.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");

        _read = RateText("R —");
        _write = RateText("W —");
        var pair = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        pair.Children.Add(_read);
        pair.Children.Add(_write);

        _view.Children.Add(_label);
        _view.Children.Add(pair);
        _view.MouseLeftButtonDown += (_, e) => e.Handled = true;
        _view.MouseLeftButtonUp += (_, e) => { OpenThisPc(); e.Handled = true; };
    }

    private static TextBlock RateText(string text)
    {
        var block = new TextBlock
        {
            Text = text,
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        };
        block.SetResourceReference(TextBlock.ForegroundProperty, "Theme.OnHud");
        block.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");
        return block;
    }

    public override FrameworkElement View => _view;

    public override void Update()
    {
        var settings = Settings.Current;
        var volume = StorageMonitor.Selected();
        if (volume is null)
        {
            _label.Text = "DISK";
            _read.Text = "R —";
            _write.Text = "W —";
            _view.ToolTip = "No storage drive found.";
            return;
        }

        _label.Text = StorageMonitor.DisplayName(volume);
        var (read, write) = StorageMonitor.Live(volume.Id);
        _read.Text = $"R {NetworkFormat.CompactMegabytes(read)}";
        _write.Text = $"W {NetworkFormat.CompactMegabytes(write)}";
        var foreground = volume.UsedPercent >= 90 ? "Theme.Accent2" : "Theme.OnHud";
        _read.SetResourceReference(TextBlock.ForegroundProperty, foreground);
        _write.SetResourceReference(TextBlock.ForegroundProperty, foreground);
        var basis = settings.TaskbarByteBase;
        var title = volume.Parts.Count > 0
            ? $"{volume.Label} · whole disk ({string.Join(", ", volume.Parts)})"
            : $"{volume.Id} {volume.Label}";
        _view.ToolTip =
            $"{title}\n" +
            $"Read  {NetworkFormat.Rate(read, RateUnit.Megabytes)}\n" +
            $"Write  {NetworkFormat.Rate(write, RateUnit.Megabytes)}\n" +
            $"Used  {NetworkFormat.Bytes(volume.Total - volume.Free, basis)} of {NetworkFormat.Bytes(volume.Total, basis)} ({volume.UsedPercent:0}%)\n" +
            "Click to open This PC";
    }

    private static void OpenThisPc()
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", "shell:MyComputerFolder") { UseShellExecute = true });
        }
        catch (Exception e)
        {
            Log.Write($"overlay: open This PC failed: {e.Message}");
        }
    }
}

/// <summary>Compact network speeds. Click opens the Network Usage window.</summary>
internal sealed class NetworkCell : OverlayCell
{
    private readonly StackPanel _view = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
    private readonly TextBlock _down = new() { FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _up = new() { FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };

    public NetworkCell()
    {
        var label = new TextBlock
        {
            Text = "NET",
            FontSize = 8.5,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 1, 5, 0),
        };
        label.SetResourceReference(TextBlock.ForegroundProperty, "Theme.HudMuted");
        label.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");

        foreach (var block in new[] { _down, _up })
        {
            block.SetResourceReference(TextBlock.ForegroundProperty, "Theme.OnHud");
            block.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");
        }

        _view.Children.Add(label);
        _view.Children.Add(Arrow(up: false));
        _view.Children.Add(_down);
        _view.Children.Add(new Border { Width = 6 });
        _view.Children.Add(Arrow(up: true));
        _view.Children.Add(_up);
        _view.MouseLeftButtonDown += (_, e) => e.Handled = true;
        _view.MouseLeftButtonUp += (_, e) => { NetworkWindow.Present(); e.Handled = true; };
    }

    public override FrameworkElement View => _view;

    public override void Update()
    {
        var settings = Settings.Current;
        var selected = NetworkMonitor.Selected();
        var (down, up) = selected is null ? default : NetworkMonitor.LiveRate(selected.Id);
        _down.Text = NetworkFormat.CompactRate(down, settings.TaskbarRateUnit, settings.TaskbarByteBase);
        _up.Text = NetworkFormat.CompactRate(up, settings.TaskbarRateUnit, settings.TaskbarByteBase);

        if (selected is null)
        {
            _view.ToolTip = "No network adapter";
            return;
        }

        var today = NetworkMonitor.UsageFor(selected.Id, DateTime.Today, DateTime.Today);
        _view.ToolTip =
            $"{selected.Name}\nDownload  {NetworkFormat.Rate(down, settings.TaskbarRateUnit, settings.TaskbarByteBase)}\nUpload  {NetworkFormat.Rate(up, settings.TaskbarRateUnit, settings.TaskbarByteBase)}\nToday  ↓ {NetworkFormat.Bytes(today.Down, settings.TaskbarByteBase)}  ↑ {NetworkFormat.Bytes(today.Up, settings.TaskbarByteBase)}";
    }

    private static Shape Arrow(bool up)
    {
        var arrow = new Path
        {
            Data = Geometry.Parse(up ? "M 0 6 L 4 0 L 8 6 Z" : "M 0 0 L 8 0 L 4 6 Z"),
            Width = 6,
            Height = 5,
            Stretch = Stretch.Fill,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 2, 0),
        };
        arrow.SetResourceReference(Shape.FillProperty, up ? "Theme.Accent2" : "Theme.Accent");
        return arrow;
    }
}

/// <summary>Compact music transport and current track title. Click the cell to open the player.</summary>
internal sealed class MusicCell : OverlayCell
{
    private readonly StackPanel _view = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand };
    private readonly TextBlock _playGlyph;
    private readonly TextBlock _track;

    public MusicCell()
    {
        var label = new TextBlock
        {
            Text = "MUSIC",
            FontSize = 8.5,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 1, 5, 0),
        };
        label.SetResourceReference(TextBlock.ForegroundProperty, "Theme.HudMuted");
        label.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");

        var previous = TinyButton("\uE892", "Previous track", () => { MusicPlayer.Previous(); Update(); });
        var play = TinyButton("\uE768", "Play or pause", () => { MusicPlayer.PlayPause(); Update(); });
        _playGlyph = play.Glyph;
        _playGlyph.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Accent");
        var next = TinyButton("\uE893", "Next track", () => { MusicPlayer.Next(); Update(); });

        _track = new TextBlock
        {
            Text = "—",
            FontSize = 11.5,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(3, 0, 0, 0),
            MaxWidth = 96,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        _track.SetResourceReference(TextBlock.ForegroundProperty, "Theme.OnHud");
        _track.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");

        _view.Children.Add(label);
        _view.Children.Add(previous.Button);
        _view.Children.Add(play.Button);
        _view.Children.Add(next.Button);
        _view.Children.Add(_track);
        // Transport buttons mark their own events handled, so a click anywhere else opens the window.
        _view.MouseLeftButtonDown += (_, e) => e.Handled = true;
        _view.MouseLeftButtonUp += (_, e) => { MusicWindow.Present(); e.Handled = true; };
    }

    public override FrameworkElement View => _view;

    public override void Update()
    {
        var queue = MusicLibrary.ActiveQueue;
        var state = MusicLibrary.State;
        var count = queue?.Tracks.Count ?? 0;
        var index = count == 0 ? 0 : Math.Clamp(state.Index, 0, count - 1);
        var path = MusicLibrary.CurrentTrack;
        _playGlyph.Text = MusicPlayer.IsPlaying ? "\uE769" : "\uE768";
        _track.Text = path is null ? "—" : System.IO.Path.GetFileNameWithoutExtension(path);
        _view.ToolTip = path is null
            ? "Music — click to open the player, or drop audio or video files on the taskbar strip"
            : $"{System.IO.Path.GetFileNameWithoutExtension(path)}\n{queue?.Name ?? ""} · {index + 1}/{count} · {(MusicPlayer.IsPlaying ? "Playing" : "Paused")}";
    }

    private static (Border Button, TextBlock Glyph) TinyButton(string glyph, string help, Action click)
    {
        var text = new TextBlock
        {
            Text = glyph,
            FontFamily = Theme.Icons,
            FontSize = 9.5,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        text.SetResourceReference(TextBlock.ForegroundProperty, "Theme.OnHud");
        var button = new Border
        {
            Width = 15,
            Height = 18,
            Child = text,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            ToolTip = help,
        };
        button.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusSmall");
        button.MouseLeftButtonDown += (_, e) => e.Handled = true;
        button.MouseLeftButtonUp += (_, e) => { click(); e.Handled = true; };
        button.MouseEnter += (_, _) => button.SetResourceReference(Border.BackgroundProperty, "Theme.AccentSoft");
        button.MouseLeave += (_, _) => button.Background = Brushes.Transparent;
        return (button, text);
    }
}

/// <summary>The borderless, transparent, draggable and non-activating overlay window.</summary>
internal sealed class SensorOverlayWindow : Window
{
    private const int WM_DISPLAYCHANGE = 0x007E;
    private const int WM_DPICHANGED = 0x02E0;

    private readonly SensorOverlayView _view = new();
    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _topmostTimer;
    private readonly DispatcherTimer _compatTimer;
    private readonly Native.WinEventProc _foregroundEvent;
    private HwndSource? _source;
    private IntPtr _foregroundHook;
    private Point? _dragStart;
    private double _dragLeft;
    private double _dragTop;
    private bool _dragging;
    private bool _positioned;

    public SensorOverlayWindow()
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
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = -10000;
        Top = -10000;
        FlowDirection = Theme.Direction;
        FontFamily = Theme.Font;
        Title = "Adawat Sensor Overlay";
        Content = _view;

        _view.MouseLeftButtonDown += OnMouseDown;
        _view.MouseMove += OnMouseMove;
        _view.MouseLeftButtonUp += OnMouseUp;
        _view.LostMouseCapture += (_, _) => { if (_dragging) FinishDrag(); };
        _view.ContextMenu = BuildMenu();
        _foregroundEvent = OnForegroundChanged;

        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            Native.MakeToolWindow(handle, clickThrough: false);
            _source = HwndSource.FromHwnd(handle);
            _source?.AddHook(WndProc);
            // Z-order is last-writer-wins among topmost windows. Re-assert as soon as another app
            // (or a game) takes the foreground instead of waiting for the next timer tick.
            _foregroundHook = Native.SetWinEventHook(
                Native.EVENT_SYSTEM_FOREGROUND,
                Native.EVENT_SYSTEM_FOREGROUND,
                IntPtr.Zero,
                _foregroundEvent,
                0,
                0,
                Native.WINEVENT_OUTOFCONTEXT);
            ForceTopmost();
        };
        Loaded += (_, _) =>
        {
            if (!_positioned)
            {
                _positioned = true;
                RestoreOrPlace();
            }
            ForceTopmost();
        };
        SizeChanged += (_, _) => { if (_positioned) ClampIntoView(); };
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _timer.Tick += (_, _) => _view.UpdateValues();
        // Games and other topmost windows can push an overlay behind them; re-assert our z-order
        // without activating the window so it stays visible above borderless games.
        _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _topmostTimer.Tick += (_, _) => ForceTopmost();
        _topmostTimer.Start();
        // GTA V's fullscreen mode owns the display, so keep its settings file in Borderless while
        // the overlay is enabled. The check is skipped while the game is running.
        _compatTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _compatTimer.Tick += (_, _) => GameOverlayCompat.ApplyIfWanted();
        _compatTimer.Start();
        Theme.Changed += OnThemeChanged;
        Closed += (_, _) =>
        {
            _timer.Stop();
            _topmostTimer.Stop();
            _compatTimer.Stop();
            Theme.Changed -= OnThemeChanged;
            if (_foregroundHook != IntPtr.Zero)
            {
                Native.UnhookWinEvent(_foregroundHook);
                _foregroundHook = IntPtr.Zero;
            }
            if (_source is not null)
            {
                _source.RemoveHook(WndProc);
                _source = null;
            }
        };

        _timer.Start();
        _view.Configure();
        _view.UpdateValues();
    }

    public void Reconfigure() => _view.Configure();

    private void ForceTopmost()
    {
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;

        var style = Native.GetWindowLongPtr(handle, Native.GWL_EXSTYLE).ToInt64();
        var wanted = (style | Native.WS_EX_TOPMOST | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW) & ~(long)Native.WS_EX_TRANSPARENT;
        if (style != wanted) Native.SetWindowLongPtr(handle, Native.GWL_EXSTYLE, new IntPtr(wanted));
        // Do not raise the plate over its own open right-click menu.
        if (_view.ContextMenu?.IsOpen == true) return;
        Native.SetWindowPos(
            handle,
            Native.HWND_TOPMOST,
            0,
            0,
            0,
            0,
            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
    }

    private void OnForegroundChanged(
        IntPtr hook,
        uint eventType,
        IntPtr window,
        int objectId,
        int childId,
        uint threadId,
        uint eventTime)
    {
        var app = Application.Current;
        if (app is null || app.Dispatcher.HasShutdownStarted) return;
        app.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            if (!WindowLifecycle.IsClosingOrClosed(this)) ForceTopmost();
        }));
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg is WM_DISPLAYCHANGE or WM_DPICHANGED)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                if (WindowLifecycle.IsClosingOrClosed(this)) return;
                ClampIntoView();
                ForceTopmost();
            }));
        }
        return IntPtr.Zero;
    }

    private void OnThemeChanged()
    {
        var app = Application.Current;
        if (app is null || app.Dispatcher.HasShutdownStarted) return;
        // Theme.Changed fires before Theme.Publish() swaps the snapshots; refresh after that turn.
        app.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            if (WindowLifecycle.IsClosingOrClosed(this)) return;
            _view.RefreshTheme();
            _view.UpdateValues();
        }));
    }

    private void RestoreOrPlace()
    {
        var settings = Settings.Current;
        if (settings.SensorOverlayLeft is { } left && settings.SensorOverlayTop is { } top &&
            double.IsFinite(left) && double.IsFinite(top) && IsReachable(left, top))
        {
            Left = left;
            Top = top;
            ClampIntoView();
            return;
        }
        PlaceDefault();
    }

    private bool IsReachable(double left, double top)
    {
        var width = WindowWidth;
        var height = WindowHeight;
        var vLeft = SystemParameters.VirtualScreenLeft;
        var vTop = SystemParameters.VirtualScreenTop;
        var vWidth = SystemParameters.VirtualScreenWidth;
        var vHeight = SystemParameters.VirtualScreenHeight;
        if (vWidth <= 0 || vHeight <= 0) return false;
        return left < vLeft + vWidth - 36 && left + width > vLeft + 36 &&
               top < vTop + vHeight - 18 && top + height > vTop + 18;
    }

    private void PlaceDefault()
    {
        var area = SystemParameters.WorkArea;
        var width = WindowWidth;
        var height = WindowHeight;
        Left = Math.Max(area.Left, area.Right - width - 20);
        Top = Math.Max(area.Top, area.Top + 20);
        ClampIntoView();
    }

    private double WindowWidth => ActualWidth > 0 ? ActualWidth : DesiredSize.Width;
    private double WindowHeight => ActualHeight > 0 ? ActualHeight : DesiredSize.Height;

    private void ClampIntoView()
    {
        if (!_positioned || double.IsNaN(Left) || double.IsNaN(Top)) return;
        var vLeft = SystemParameters.VirtualScreenLeft;
        var vTop = SystemParameters.VirtualScreenTop;
        var vWidth = SystemParameters.VirtualScreenWidth;
        var vHeight = SystemParameters.VirtualScreenHeight;
        if (vWidth <= 0 || vHeight <= 0) return;
        var maxLeft = Math.Max(vLeft, vLeft + vWidth - WindowWidth);
        var maxTop = Math.Max(vTop, vTop + vHeight - WindowHeight);
        Left = Math.Clamp(Left, vLeft, maxLeft);
        Top = Math.Clamp(Top, vTop, maxTop);
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        if (!Native.GetCursorPos(out var cursor)) return;
        _dragStart = new Point(cursor.X, cursor.Y);
        _dragLeft = Left;
        _dragTop = Top;
        _dragging = true;
        _view.CaptureMouse();
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging || _dragStart is not { } start) return;
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            FinishDrag();
            return;
        }
        if (!Native.GetCursorPos(out var cursor)) return;
        var dpi = VisualTreeHelper.GetDpi(this);
        var scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1;
        var scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1;
        Left = _dragLeft + (cursor.X - start.X) / scaleX;
        Top = _dragTop + (cursor.Y - start.Y) / scaleY;
        ClampIntoView();
        e.Handled = true;
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging || e.ChangedButton != MouseButton.Left) return;
        FinishDrag();
        e.Handled = true;
    }

    private void FinishDrag()
    {
        if (!_dragging) return;
        _dragging = false;
        _dragStart = null;
        if (_view.IsMouseCaptured) _view.ReleaseMouseCapture();
        ClampIntoView();
        var settings = Settings.Current;
        settings.SensorOverlayLeft = Left;
        settings.SensorOverlayTop = Top;
        settings.Save();
    }

    private ContextMenu BuildMenu()
    {
        var menu = UI.Menu();
        menu.Items.Add(UI.MenuEntry("Sensor overlay settings…", () => SettingsWindow.Present(3), "\uE713"));
        menu.Items.Add(UI.MenuEntry("Undo fullscreen compatibility fixes", () =>
        {
            var removed = GameOverlayCompat.Undo();
            Hud.Shared.ShowMessage(
                removed == 0 ? "No fullscreen compatibility fix to undo." : $"Removed {removed} compatibility flag{(removed == 1 ? "" : "s")}.",
                removed == 0 ? Hud.Style.Working : Hud.Style.Success);
        }, "\uE7A7"));
        menu.Items.Add(UI.MenuEntry("Reset position", ResetPosition));
        menu.Items.Add(new Separator());
        menu.Items.Add(UI.MenuEntry("Hide sensor overlay", () =>
        {
            // Let the context menu finish its click before closing the window it belongs to.
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                Settings.Current.SensorOverlayEnabled = false;
                Settings.Current.Save();
                SensorBridge.SyncFps();
                SensorOverlay.Refresh();
            }));
        }, "\uE8BB"));
        return menu;
    }

    private void ResetPosition()
    {
        var settings = Settings.Current;
        settings.SensorOverlayLeft = null;
        settings.SensorOverlayTop = null;
        settings.Save();
        PlaceDefault();
    }
}
