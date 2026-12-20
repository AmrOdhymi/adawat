using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Adawat.Core;
using Adawat.Core.Images;

namespace Adawat.App;

/// <summary>
/// Floating panel for long (vertical) and wide (horizontal) screenshots. It captures the selected
/// region from the live desktop, stitches overlapping frames, and can drive the page with a
/// simulated mouse wheel. The panel is non-layered so WDA_EXCLUDEFROMCAPTURE works, and it is
/// placed outside the capture region whenever the work area has room.
/// </summary>
public sealed class ScrollingCaptureWindow : Window
{
    private const int Gap = 10;

    private readonly Int32Rect _region;
    private readonly ScrollDirection _direction;
    private readonly Action<BitmapSource> _onCaptured;
    private readonly ScrollStitcher _stitcher;
    private readonly Image _preview = new() { Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _summary;
    private readonly TextBlock _status;
    private readonly Button _captureButton;
    private readonly Button _autoButton;
    private readonly Button _undoButton;
    private readonly Button _saveButton;
    private readonly Button _cancelButton;
    private IntPtr _hwnd;
    private CancellationTokenSource? _autoCts;
    private bool _excluded;
    private bool _autoRunning;
    private bool _busy;
    private bool _ready;
    private bool _closed;

    public ScrollingCaptureWindow(Int32Rect region, ScrollDirection direction, Action<BitmapSource> onCaptured)
    {
        _region = region;
        _direction = direction;
        _onCaptured = onCaptured;
        _stitcher = new ScrollStitcher(region.Width, region.Height, direction);
        WindowLifecycle.Track(this);

        Title = direction == ScrollDirection.Down ? "Long Screenshot" : "Wide Screenshot";
        WindowStyle = WindowStyle.None;
        // Deliberately non-layered: WDA_EXCLUDEFROMCAPTURE only works on non-layered windows.
        AllowsTransparency = false;
        Background = Theme.Surface;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Width = 380;
        SizeToContent = SizeToContent.Height;
        this.Font("Theme.Font");
        FlowDirection = Theme.Direction;

        var stack = new StackPanel();

        // Header: title on the left, live dimensions on the right; drag to move the panel.
        var header = new Grid { Margin = new Thickness(0, 0, 0, 8), Background = Brushes.Transparent };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(UI.Icon(Catalog.Icons.Camera, 14, Theme.Accent));
        titleRow.Children.Add(new Border { Width = 8 });
        titleRow.Children.Add(UI.Text(direction == ScrollDirection.Down ? "Long Screenshot" : "Wide Screenshot", 13.5, FontWeights.SemiBold, Theme.Ink));
        header.Children.Add(titleRow);
        _summary = UI.Text("", 11.5, FontWeights.Normal, Theme.Muted);
        _summary.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_summary, 1);
        header.Children.Add(_summary);
        header.MouseLeftButtonDown += (_, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            try { DragMove(); } catch (InvalidOperationException) { }
            e.Handled = true;
        };
        stack.Children.Add(header);

        // Preview of the most recently captured frame.
        var previewFrame = new Border
        {
            Background = Theme.Card,
            BorderBrush = Theme.Hairline,
            BorderThickness = new Thickness(1),
            Height = 140,
            Margin = new Thickness(0, 0, 0, 6),
            Child = _preview,
        }.Radius("Theme.RadiusSmall");
        stack.Children.Add(previewFrame);

        _status = UI.Text("", 11.5, FontWeights.Normal, Theme.Muted, wrap: true);
        _status.MinHeight = 32;
        _status.Margin = new Thickness(0, 0, 0, 4);
        stack.Children.Add(_status);

        _captureButton = UI.Button("Capture Frame", CaptureManual, primary: true, icon: Catalog.Icons.Camera);
        _autoButton = UI.Button("Auto Scroll", ToggleAuto, icon: "\uE768");
        _undoButton = UI.Button("Undo", Undo, icon: "\uE7A7");
        _saveButton = UI.Button("Save & Preview", SaveAndPreview, icon: "\uE74E");
        _cancelButton = UI.Button("Cancel", Cancel);

        var actions1 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        _captureButton.Margin = new Thickness(0, 0, 8, 0);
        actions1.Children.Add(_captureButton);
        actions1.Children.Add(_autoButton);
        stack.Children.Add(actions1);

        var actions2 = new StackPanel { Orientation = Orientation.Horizontal };
        _undoButton.Margin = new Thickness(0, 0, 8, 0);
        _saveButton.Margin = new Thickness(0, 0, 8, 0);
        actions2.Children.Add(_undoButton);
        actions2.Children.Add(_saveButton);
        actions2.Children.Add(_cancelButton);
        stack.Children.Add(actions2);

        var hint = UI.Caption(_direction == ScrollDirection.Down
            ? "Scroll the page down between captures. Keep some overlap so frames join cleanly."
            : "Scroll the page sideways between captures. Keep some overlap so frames join cleanly.");
        hint.Margin = new Thickness(0, 8, 0, 0);
        stack.Children.Add(hint);

        Content = new Border
        {
            Background = Theme.Surface,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12),
            Child = stack,
        };

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Cancel();
            }
            else if (e.Key is Key.Enter or Key.Space)
            {
                e.Handled = true;
                CaptureManual();
            }
        };

        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            Native.MakeActivatable(_hwnd);
            Native.RoundCorners(_hwnd, !Theme.IsGraphite);
            _excluded = Native.SetWindowDisplayAffinity(_hwnd, Native.WDA_EXCLUDEFROMCAPTURE);
        };

        Loaded += async (_, _) =>
        {
            UpdateLayout();
            PlacePanel();
            if (!_excluded && _hwnd != IntPtr.Zero)
                _excluded = Native.SetWindowDisplayAffinity(_hwnd, Native.WDA_EXCLUDEFROMCAPTURE);
            try { await Task.Delay(140); } catch { }
            if (_closed) return;
            CaptureInitial();
        };

        Closed += (_, _) =>
        {
            _closed = true;
            try { _autoCts?.Cancel(); } catch (ObjectDisposedException) { }
        };

        SetStatus("Capturing the first frame…", Theme.Muted);
        UpdateSummary();
        UpdateButtons();
    }

    private void PlacePanel()
    {
        if (_hwnd == IntPtr.Zero) return;
        var dpi = Native.GetDpiForWindow(_hwnd);
        var scale = dpi > 0 ? dpi / 96.0 : 1.0;
        var width = (int)Math.Ceiling(ActualWidth * scale);
        var height = (int)Math.Ceiling(ActualHeight * scale);
        var work = Native.WorkArea(_region.X + _region.Width / 2, _region.Y + _region.Height / 2);

        int x, y;
        if (_region.Y + _region.Height + Gap + height <= work.Bottom)
        {
            x = _region.X + (_region.Width - width) / 2;
            y = _region.Y + _region.Height + Gap;
        }
        else if (_region.Y - Gap - height >= work.Top)
        {
            x = _region.X + (_region.Width - width) / 2;
            y = _region.Y - Gap - height;
        }
        else if (_region.X + _region.Width + Gap + width <= work.Right)
        {
            x = _region.X + _region.Width + Gap;
            y = _region.Y + (_region.Height - height) / 2;
        }
        else if (_region.X - Gap - width >= work.Left)
        {
            x = _region.X - Gap - width;
            y = _region.Y + (_region.Height - height) / 2;
        }
        else
        {
            x = _region.X + (_region.Width - width) / 2;
            y = work.Top + 8;
        }

        x = Math.Clamp(x, work.Left + 4, Math.Max(work.Left + 4, work.Right - width - 4));
        y = Math.Clamp(y, work.Top + 4, Math.Max(work.Top + 4, work.Bottom - height - 4));
        Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, x, y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
    }

    private void CaptureInitial()
    {
        _busy = true;
        UpdateButtons();
        var bytes = CaptureFrameBytes(out var preview);
        _busy = false;
        if (_closed) return;
        if (bytes == null)
        {
            SetStatus("Could not capture the selected region.", Theme.Danger);
            _ready = false;
            UpdateButtons();
            return;
        }

        var outcome = _stitcher.Append(bytes, _region.Width, _region.Height);
        _ready = outcome == AppendOutcome.Added;
        if (_ready)
        {
            _preview.Source = preview;
            SetStatus(_direction == ScrollDirection.Down
                ? "First frame captured. Scroll the page down, then press Capture Frame."
                : "First frame captured. Scroll the page sideways, then press Capture Frame.", Theme.Muted);
        }
        UpdateSummary();
        UpdateButtons();
    }

    private byte[]? CaptureFrameBytes(out BitmapSource? preview)
    {
        preview = null;
        var captured = ScreenCapture.CaptureRegion(_region.X, _region.Y, _region.Width, _region.Height);
        if (captured == null)
        {
            Log.Write("Scrolling capture: region capture returned no image");
            return null;
        }
        if (captured.PixelWidth != _region.Width || captured.PixelHeight != _region.Height)
        {
            Log.Write($"Scrolling capture: size mismatch {captured.PixelWidth}x{captured.PixelHeight} for {_region.Width}x{_region.Height}");
            return null;
        }

        BitmapSource bgra;
        if (captured.Format == PixelFormats.Bgra32)
        {
            bgra = captured;
        }
        else
        {
            var converted = new FormatConvertedBitmap(captured, PixelFormats.Bgra32, null, 0);
            converted.Freeze();
            bgra = converted;
        }

        var stride = _region.Width * 4;
        var bytes = new byte[stride * _region.Height];
        bgra.CopyPixels(bytes, stride, 0);
        // The stitcher and renderer treat the buffer as Bgra32; make every pixel opaque.
        for (var i = 3; i < bytes.Length; i += 4) bytes[i] = 255;
        preview = captured;
        return bytes;
    }

    private AppendOutcome? CaptureOne()
    {
        var bytes = CaptureFrameBytes(out var preview);
        return AppendCaptured(bytes, preview);
    }

    private AppendOutcome? AppendCaptured(byte[]? bytes, BitmapSource? preview)
    {
        if (bytes == null)
        {
            SetStatus("Could not capture the selected region.", Theme.Danger);
            return null;
        }
        var outcome = _stitcher.Append(bytes, _region.Width, _region.Height);
        if (outcome == AppendOutcome.Added && preview != null) _preview.Source = preview;
        UpdateSummary();
        return outcome;
    }

    /// <summary>Waits for smooth scrolling to settle by requiring two identical captures.</summary>
    private async Task<(byte[]? Bytes, BitmapSource? Preview)> CaptureStableAsync(CancellationToken token, int maxWaitMs)
    {
        var previous = CaptureFrameBytes(out var preview);
        if (previous == null) return (null, null);
        var deadline = Environment.TickCount64 + maxWaitMs;
        while (Environment.TickCount64 < deadline)
        {
            await Task.Delay(90, token);
            var current = CaptureFrameBytes(out preview);
            if (current == null) return (null, null);
            if (ScrollStitcher.FrameLooksSame(previous, current, _region.Width, _region.Height))
                return (current, preview);
            previous = current;
        }
        return (previous, preview);
    }

    private void CaptureManual()
    {
        if (_closed || _busy || _autoRunning || _stitcher.FrameCount == 0) return;
        _busy = true;
        UpdateButtons();
        var outcome = CaptureOne();
        _busy = false;
        if (_closed) return;

        switch (outcome)
        {
            case AppendOutcome.Added:
                SetStatus("Frame added. Scroll further, then capture again.", Theme.Muted);
                break;
            case AppendOutcome.NoMovement:
                SetStatus("The view has not moved. Scroll a little, then capture again.", Theme.Muted);
                break;
            case AppendOutcome.NoOverlap:
                SetStatus("Could not find a clear overlap with the previous frame. Scroll a little less (avoid blank or repeating areas) and try again.", Theme.Danger);
                break;
            case AppendOutcome.LimitReached:
                SetStatus("Maximum image length reached. Save now or undo the last frame.", Theme.Danger);
                break;
            case null:
                break;
        }
        UpdateButtons();
    }

    private async void ToggleAuto()
    {
        if (_closed || _busy || _stitcher.FrameCount == 0) return;
        if (_autoRunning)
        {
            CancelAuto();
            return;
        }

        _autoRunning = true;
        _autoCts?.Dispose();
        _autoCts = new CancellationTokenSource();
        var token = _autoCts.Token;
        SetButtonTitle(_autoButton, "Stop Auto");
        SetStatus("Auto scrolling… press Stop Auto or Esc to stop.", Theme.Muted);
        UpdateButtons();

        var misses = 0;
        try
        {
            while (!token.IsCancellationRequested && !_closed)
            {
                FocusRegion();
                await Task.Delay(80, token);
                Native.SendMouseWheel(_direction == ScrollDirection.Right, _direction == ScrollDirection.Right ? 120 : -120);
                await Task.Delay(260, token);
                if (_closed) break;

                var stable = await CaptureStableAsync(token, 900);
                if (_closed) break;
                var outcome = AppendCaptured(stable.Bytes, stable.Preview);
                if (outcome == AppendOutcome.Added)
                {
                    misses = 0;
                    await Task.Delay(120, token);
                }
                else if (outcome is AppendOutcome.NoMovement or AppendOutcome.NoOverlap)
                {
                    misses++;
                    if (misses >= 2)
                    {
                        SetStatus(outcome == AppendOutcome.NoMovement
                            ? "Auto scroll stopped: no new content appeared. Scroll manually if there is more."
                            : "Auto scroll stopped: could not match the overlap. Scroll manually and capture.", Theme.Muted);
                        break;
                    }
                    await Task.Delay(300, token);
                }
                else if (outcome == AppendOutcome.LimitReached)
                {
                    SetStatus("Maximum image length reached. Save now or undo the last frame.", Theme.Danger);
                    break;
                }
                else if (outcome == null)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            var wasClosed = _closed;
            _autoRunning = false;
            try { _autoCts?.Dispose(); } catch (ObjectDisposedException) { }
            _autoCts = null;
            if (!wasClosed)
            {
                SetButtonTitle(_autoButton, "Auto Scroll");
                UpdateButtons();
                if (token.IsCancellationRequested)
                    SetStatus("Auto scroll stopped. Press Auto Scroll to continue or capture manually.", Theme.Muted);
            }
        }
    }

    private void FocusRegion()
    {
        // The panel is topmost and may overlap the region (a full-screen capture has no room
        // outside it), so probe a few points to find the page underneath rather than the panel.
        var fallback = new Native.POINT { X = _region.X + _region.Width / 2, Y = _region.Y + _region.Height / 2 };
        int[] xs = [50, 50, 20, 80, 35, 65, 50, 20, 80, 10, 90];
        int[] ys = [50, 85, 50, 50, 75, 75, 20, 85, 85, 50, 50];
        var target = fallback;
        var targetRoot = IntPtr.Zero;
        for (var i = 0; i < xs.Length; i++)
        {
            var point = new Native.POINT
            {
                X = _region.X + Math.Clamp(_region.Width * xs[i] / 100, 0, _region.Width - 1),
                Y = _region.Y + Math.Clamp(_region.Height * ys[i] / 100, 0, _region.Height - 1),
            };
            var window = Native.WindowFromPoint(point);
            if (window == IntPtr.Zero) continue;
            var root = Native.GetAncestor(window, Native.GA_ROOT);
            if (root == IntPtr.Zero) root = window;
            if (root == _hwnd) continue;
            target = point;
            targetRoot = root;
            break;
        }
        if (targetRoot != IntPtr.Zero && targetRoot != _hwnd)
            Native.SetForegroundWindow(targetRoot);
        Native.SetCursorPos(target.X, target.Y);
    }

    private void CancelAuto()
    {
        try { _autoCts?.Cancel(); } catch (ObjectDisposedException) { }
    }

    private void Undo()
    {
        if (_closed || _busy || _autoRunning) return;
        if (!_stitcher.Undo()) return;
        SetStatus("Removed the last frame strip.", Theme.Muted);
        UpdateSummary();
        UpdateButtons();
    }

    private void SaveAndPreview()
    {
        if (_closed || _busy || _stitcher.FrameCount == 0) return;
        CancelAuto();
        BitmapSource result;
        try
        {
            result = _stitcher.Render();
        }
        catch (Exception ex)
        {
            Log.Write($"Scrolling capture render error: {ex}");
            SetStatus("Could not build the image.", Theme.Danger);
            return;
        }
        _closed = true;
        Close();
        _onCaptured(result);
    }

    private void Cancel()
    {
        if (_closed) return;
        _closed = true;
        CancelAuto();
        Close();
    }

    private void UpdateSummary()
    {
        var frames = _stitcher.FrameCount;
        var label = frames == 1 ? "frame" : "frames";
        _summary.Text = frames == 0
            ? $"{_region.Width} × {_region.Height} px"
            : $"{frames} {label} • {_stitcher.Width} × {_stitcher.Height} px";
    }

    private void UpdateButtons()
    {
        var frames = _stitcher.FrameCount;
        _captureButton.IsEnabled = _ready && !_busy && !_autoRunning && frames > 0;
        _autoButton.IsEnabled = _ready && frames > 0;
        _undoButton.IsEnabled = _ready && !_busy && !_autoRunning && _stitcher.CanUndo;
        _saveButton.IsEnabled = _ready && frames > 0;
        _cancelButton.IsEnabled = true;
    }

    private void SetStatus(string text, Brush color)
    {
        _status.Text = L10n.T(text);
        _status.Foreground = color;
    }

    private static void SetButtonTitle(Button button, string title)
    {
        if (button.Content is not StackPanel panel) return;
        var label = panel.Children.OfType<TextBlock>().LastOrDefault();
        if (label != null) label.Text = L10n.T(title);
    }
}
