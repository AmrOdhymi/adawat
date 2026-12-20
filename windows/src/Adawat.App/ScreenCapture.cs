using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Adawat.Core;
using Adawat.Core.Images;

namespace Adawat.App;

public static class ScreenCapture
{
    /// <summary>The virtual desktop bounds across every monitor, in physical screen pixels.</summary>
    public static Int32Rect VirtualScreenBounds()
    {
        var left = Native.GetSystemMetrics(Native.SM_XVIRTUALSCREEN);
        var top = Native.GetSystemMetrics(Native.SM_YVIRTUALSCREEN);
        var width = Native.GetSystemMetrics(Native.SM_CXVIRTUALSCREEN);
        var height = Native.GetSystemMetrics(Native.SM_CYVIRTUALSCREEN);
        if (width <= 0 || height <= 0)
        {
            width = Math.Max(1, (int)SystemParameters.PrimaryScreenWidth);
            height = Math.Max(1, (int)SystemParameters.PrimaryScreenHeight);
            left = 0;
            top = 0;
        }
        return new Int32Rect(left, top, width, height);
    }

    /// <summary>Captures the entire virtual desktop across all monitors into a BitmapSource.</summary>
    public static BitmapSource? CaptureVirtualScreen()
    {
        try
        {
            var bounds = VirtualScreenBounds();
            var left = bounds.X;
            var top = bounds.Y;
            var width = bounds.Width;
            var height = bounds.Height;

            var hdcSrc = Native.GetDC(IntPtr.Zero);
            if (hdcSrc == IntPtr.Zero) return null;
            var hdcDest = IntPtr.Zero;
            var hBitmap = IntPtr.Zero;
            var hOld = IntPtr.Zero;
            try
            {
                hdcDest = Native.CreateCompatibleDC(hdcSrc);
                if (hdcDest == IntPtr.Zero) throw new InvalidOperationException("Could not create a capture device context.");
                hBitmap = Native.CreateCompatibleBitmap(hdcSrc, width, height);
                if (hBitmap == IntPtr.Zero) throw new InvalidOperationException("Could not create a capture bitmap.");
                hOld = Native.SelectObject(hdcDest, hBitmap);

                Native.BitBlt(hdcDest, 0, 0, width, height, hdcSrc, left, top, Native.SRCCOPY | Native.CAPTUREBLT);

                var source = Imaging.CreateBitmapSourceFromHBitmap(
                    hBitmap,
                    IntPtr.Zero,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                return source;
            }
            finally
            {
                if (hdcDest != IntPtr.Zero && hOld != IntPtr.Zero) Native.SelectObject(hdcDest, hOld);
                if (hBitmap != IntPtr.Zero) Native.DeleteObject(hBitmap);
                if (hdcDest != IntPtr.Zero) Native.DeleteDC(hdcDest);
                Native.ReleaseDC(IntPtr.Zero, hdcSrc);
            }
        }
        catch (Exception ex)
        {
            Log.Write($"Failed to capture screen: {ex.Message}");
            return null;
        }
    }

    /// <summary>Captures a rectangular region of the desktop, in physical screen pixels, into a BitmapSource.</summary>
    public static BitmapSource? CaptureRegion(int x, int y, int width, int height)
    {
        if (width <= 0 || height <= 0) return null;
        try
        {
            var hdcSrc = Native.GetDC(IntPtr.Zero);
            if (hdcSrc == IntPtr.Zero) return null;
            var hdcDest = IntPtr.Zero;
            var hBitmap = IntPtr.Zero;
            var hOld = IntPtr.Zero;
            try
            {
                hdcDest = Native.CreateCompatibleDC(hdcSrc);
                if (hdcDest == IntPtr.Zero) throw new InvalidOperationException("Could not create a capture device context.");
                hBitmap = Native.CreateCompatibleBitmap(hdcSrc, width, height);
                if (hBitmap == IntPtr.Zero) throw new InvalidOperationException("Could not create a capture bitmap.");
                hOld = Native.SelectObject(hdcDest, hBitmap);

                var copied = Native.BitBlt(hdcDest, 0, 0, width, height, hdcSrc, x, y, Native.SRCCOPY | Native.CAPTUREBLT);

                BitmapSource? source = null;
                if (copied)
                {
                    source = Imaging.CreateBitmapSourceFromHBitmap(
                        hBitmap,
                        IntPtr.Zero,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                    source.Freeze();
                }
                return source;
            }
            finally
            {
                if (hdcDest != IntPtr.Zero && hOld != IntPtr.Zero) Native.SelectObject(hdcDest, hOld);
                if (hBitmap != IntPtr.Zero) Native.DeleteObject(hBitmap);
                if (hdcDest != IntPtr.Zero) Native.DeleteDC(hdcDest);
                Native.ReleaseDC(IntPtr.Zero, hdcSrc);
            }
        }
        catch (Exception ex)
        {
            Log.Write($"Failed to capture screen region: {ex.Message}");
            return null;
        }
    }

    /// <summary>Saves the bitmap as PNG to Downloads folder, copies it to clipboard, and alerts the user.</summary>
    public static void SaveScreenshot(BitmapSource bitmap)
    {
        _ = SaveScreenshotAsync(bitmap);
    }

    public static async Task<string?> SaveScreenshotAsync(BitmapSource bitmap)
    {
        try
        {
            var frozen = bitmap;
            if (!frozen.IsFrozen && frozen.CanFreeze) frozen.Freeze();
            var folder = Output.Downloads;
            var target = Output.Unique(System.IO.Path.Combine(folder, $"Screenshot {DateTime.Now:yyyy-MM-dd HHmmss}.png"));
            await Task.Run(() =>
            {
                Directory.CreateDirectory(folder);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(frozen));
                using var stream = File.Create(target);
                encoder.Save(stream);
            }).ConfigureAwait(false);

            void Finish()
            {
                try { System.Windows.Clipboard.SetImage(frozen); } catch { }
                Sounds.Tick();
                Hud.Shared.ShowMessage(L10n.T("Screenshot saved to Downloads"), Hud.Style.Success);
                if (Settings.Current.ShowResultsInFloat) Floats.ShowResults([target]);
            }

            var app = Application.Current;
            if (app?.Dispatcher == null || app.Dispatcher.CheckAccess()) Finish();
            else await app.Dispatcher.InvokeAsync(Finish);
            return target;
        }
        catch (Exception ex)
        {
            Log.Write($"Save screenshot error: {ex}");
            Application.Current?.Dispatcher?.InvokeAsync(() => Hud.Shared.ShowMessage(ex.Message, Hud.Style.Failure));
            return null;
        }
    }

    /// <summary>Copies the captured bitmap directly to clipboard with user feedback.</summary>
    public static void CopyToClipboard(BitmapSource bitmap)
    {
        try
        {
            System.Windows.Clipboard.SetImage(bitmap);
            Sounds.Tick();
            Hud.Shared.ShowMessage(L10n.T("Screenshot copied to clipboard"), Hud.Style.Success);
        }
        catch (Exception ex)
        {
            Log.Write($"Copy screenshot error: {ex}");
            Hud.Shared.ShowMessage(L10n.T("Could not copy screenshot"), Hud.Style.Failure);
        }
    }

    /// <summary>Saves screenshot to a temp file and opens it with the default image editor (or MS Paint).</summary>
    public static void OpenInEditor(BitmapSource bitmap)
    {
        try
        {
            var tempFile = SaveTempScreenshot(bitmap);

            try
            {
                Process.Start(new ProcessStartInfo(tempFile) { UseShellExecute = true, Verb = "edit" });
            }
            catch
            {
                Process.Start(new ProcessStartInfo(tempFile) { UseShellExecute = true });
            }

            Sounds.Tick();
        }
        catch (Exception ex)
        {
            Log.Write($"Open editor error: {ex}");
            Hud.Shared.ShowMessage(L10n.T("Could not open editor"), Hud.Style.Failure);
        }
    }

    /// <summary>Saves the screenshot to a temp PNG and opens the named in-app image tool on it.</summary>
    public static void OpenWithTool(BitmapSource bitmap, string toolName)
    {
        try
        {
            var tempFile = SaveTempScreenshot(bitmap);
            if (!ToolWindows.Open(toolName, [tempFile]))
                Hud.Shared.ShowMessage(L10n.T("This image tool isn't available."), Hud.Style.Failure);
        }
        catch (Exception ex)
        {
            Log.Write($"Open image tool '{toolName}' error: {ex}");
            Hud.Shared.ShowMessage(L10n.T("Could not open the image tool"), Hud.Style.Failure);
        }
    }

    private static string SaveTempScreenshot(BitmapSource bitmap)
    {
        var tempFolder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Adawat");
        Directory.CreateDirectory(tempFolder);
        Output.MaybeCleanStaleTemp();
        var tempFile = Output.Unique(System.IO.Path.Combine(tempFolder, $"Screenshot_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png"));
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(tempFile);
        encoder.Save(stream);
        return tempFile;
    }

    /// <summary>
    /// Launches the modern interactive snipping overlay.
    /// If onCaptured is provided, it receives the captured bitmap (e.g. for QR scanning).
    /// Otherwise, it shows the ScreenshotPreviewWindow for confirmation.
    /// </summary>
    public static void StartSnipping(Action<BitmapSource>? onCaptured = null, string? prompt = null)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            // Close any open wheel first
            Wheel.QuickWheel.Close();

            // Give a tiny moment for wheels/popups to fade before grabbing the screen
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                var snapshot = CaptureVirtualScreen();
                if (snapshot == null)
                {
                    Hud.Shared.ShowMessage(L10n.T("Could not capture screen"), Hud.Style.Failure);
                    return;
                }

                var overlay = new SnippingOverlayWindow(snapshot, onCaptured ?? (img => ScreenshotPreviewWindow.Present(img)), prompt);
                overlay.Show();
            };
            timer.Start();
        });
    }

    /// <summary>Lets the user drag (or pick the full screen as) a physical-pixel region, without capturing a picture.</summary>
    public static void PickRegion(Action<Int32Rect> onPicked, Action? onCancelled = null, string? prompt = null)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Wheel.QuickWheel.Close();
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                var snapshot = CaptureVirtualScreen();
                if (snapshot == null)
                {
                    Hud.Shared.ShowMessage(L10n.T("Could not capture screen"), Hud.Style.Failure);
                    onCancelled?.Invoke();
                    return;
                }

                var overlay = SnippingOverlayWindow.ForRegionPicker(snapshot, onPicked, onCancelled, prompt);
                overlay.Show();
            };
            timer.Start();
        });
    }
}

/// <summary>
/// Full-screen transparent overlay for selecting a region of the screen or capturing full screen.
/// In the screenshot tool it also offers Normal, Long (scroll down) and Wide (scroll right) modes.
/// </summary>
public sealed class SnippingOverlayWindow : Window
{
    private enum CaptureMode { Normal, Long, Wide }

    private readonly BitmapSource _snapshot;
    private readonly Action<BitmapSource>? _onCaptured;
    private readonly Action<Int32Rect>? _onRegionPicked;
    private readonly Action? _onCancelled;
    private readonly bool _regionPicker;
    private readonly string? _prompt;
    private readonly Canvas _canvas = new() { Background = Brushes.Transparent };
    private readonly System.Windows.Shapes.Path _dimMask = new();
    private readonly Border _selectionBorder = new();
    private TextBlock _promptLabel = null!;
    private FrameworkElement _toolbar = null!;
    private Point? _startPoint;
    private Rect _selectedRect;
    private CaptureMode _mode = CaptureMode.Normal;
    private bool _finished;

    public SnippingOverlayWindow(BitmapSource snapshot, Action<BitmapSource> onCaptured, string? prompt = null)
        : this(snapshot, onCaptured, null, null, prompt, false)
    {
    }

    private SnippingOverlayWindow(BitmapSource snapshot, Action<BitmapSource>? onCaptured, Action<Int32Rect>? onRegionPicked,
        Action? onCancelled, string? prompt, bool regionPicker)
    {
        _snapshot = snapshot;
        _onCaptured = onCaptured;
        _onRegionPicked = onRegionPicked;
        _onCancelled = onCancelled;
        _regionPicker = regionPicker;
        _prompt = prompt;

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        Cursor = Cursors.Cross;

        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;

        // The captured frame stays on screen, so the desktop behind the overlay is frozen exactly as
        // it looked when the shortcut was pressed (the system snipping tool works the same way).
        var frozen = new Image
        {
            Source = _snapshot,
            Stretch = Stretch.Fill,
            Width = Width,
            Height = Height,
            IsHitTestVisible = false,
        };
        RenderOptions.SetBitmapScalingMode(frozen, BitmapScalingMode.HighQuality);
        _canvas.Children.Add(frozen);

        // Dim overlay background with exclusion for selection
        _dimMask.Fill = new SolidColorBrush(Color.FromArgb(0x50, 0, 0, 0));
        _canvas.Children.Add(_dimMask);

        // Selection highlight rectangle: a transparent interior so the live screen shows through,
        // with only the accent outline marking the region.
        _selectionBorder.BorderBrush = Theme.Accent;
        _selectionBorder.BorderThickness = new Thickness(1.5);
        _selectionBorder.Background = Brushes.Transparent;
        _selectionBorder.IsHitTestVisible = false;
        _selectionBorder.Visibility = Visibility.Collapsed;
        _canvas.Children.Add(_selectionBorder);

        // Top Control Bar (Pill)
        _toolbar = BuildToolbar();
        _canvas.Children.Add(_toolbar);

        Content = _canvas;

        Closed += (_, _) =>
        {
            if (_finished) return;
            _finished = true;
            _onCancelled?.Invoke();
        };

        Loaded += (_, _) => UpdateMask();
        SizeChanged += (_, _) =>
        {
            frozen.Width = ActualWidth;
            frozen.Height = ActualHeight;
            Canvas.SetLeft(_toolbar, (ActualWidth - _toolbar.DesiredSize.Width) / 2);
            Canvas.SetTop(_toolbar, 24);
            UpdateMask();
        };

        MouseDown += OnMouseDown;
        MouseMove += OnMouseMove;
        MouseUp += OnMouseUp;

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
            else if (e.Key is Key.Enter or Key.Space)
            {
                CaptureFull();
            }
        };
    }

    internal static SnippingOverlayWindow ForRegionPicker(BitmapSource snapshot, Action<Int32Rect> onPicked, Action? onCancelled, string? prompt) =>
        new(snapshot, null, onPicked, onCancelled, prompt, true);

    private string CurrentPrompt()
    {
        if (!string.IsNullOrWhiteSpace(_prompt)) return _prompt;
        if (_regionPicker) return "Select the area to record";
        return _mode switch
        {
            CaptureMode.Long => "Select a region to capture scrolling down",
            CaptureMode.Wide => "Select a region to capture scrolling right",
            _ => "Select region or click Full Screen",
        };
    }

    private FrameworkElement BuildToolbar()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Cursor = Cursors.Arrow,
            Margin = new Thickness(6, 4, 6, 4)
        };

        _promptLabel = UI.Text(CurrentPrompt(), 11.5, FontWeights.Medium, Theme.Ink);
        _promptLabel.Margin = new Thickness(10, 6, 12, 6);
        _promptLabel.VerticalAlignment = VerticalAlignment.Center;
        panel.Children.Add(_promptLabel);

        if (!_regionPicker)
        {
            var modes = UI.Segmented<CaptureMode>([
                (CaptureMode.Normal, "Normal"),
                (CaptureMode.Long, "Long"),
                (CaptureMode.Wide, "Wide"),
            ], _mode, mode =>
            {
                _mode = mode;
                _promptLabel.Text = L10n.T(CurrentPrompt());
            });
            modes.Margin = new Thickness(4, 0, 6, 0);
            modes.VerticalAlignment = VerticalAlignment.Center;
            panel.Children.Add(modes);
        }

        var fullBtn = UI.Button(L10n.T("Full Screen"), CaptureFull);
        fullBtn.Margin = new Thickness(4, 2, 4, 2);
        panel.Children.Add(fullBtn);

        var cancelBtn = UI.Button(L10n.T("Cancel"), Close);
        cancelBtn.Margin = new Thickness(4, 2, 4, 2);
        panel.Children.Add(cancelBtn);

        var pill = new Border
        {
            Child = panel,
            Background = Theme.Surface,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(6, 4, 6, 4),
            Effect = new DropShadowEffect
            {
                BlurRadius = 16,
                ShadowDepth = 4,
                Direction = 270,
                Opacity = 0.22,
                Color = Theme.ShadowColor
            }
        }.Radius("Theme.RadiusXl");

        pill.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return pill;
    }

    private void CaptureFull()
    {
        if (_finished) return;
        _finished = true;
        Close();
        if (_onRegionPicked != null)
        {
            _onRegionPicked(ScreenCapture.VirtualScreenBounds());
            return;
        }
        if (_onCaptured == null) return;
        if (_mode != CaptureMode.Normal)
        {
            var direction = _mode == CaptureMode.Long ? ScrollDirection.Down : ScrollDirection.Right;
            new ScrollingCaptureWindow(ScreenCapture.VirtualScreenBounds(), direction, _onCaptured).Show();
            return;
        }
        _onCaptured(_snapshot);
    }

    private bool InsideToolbar(object? source)
    {
        var node = source as DependencyObject;
        while (node != null)
        {
            if (ReferenceEquals(node, _toolbar)) return true;
            node = node is Visual ? VisualTreeHelper.GetParent(node)
                : node is FrameworkContentElement content ? content.Parent : null;
        }
        return false;
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && !InsideToolbar(e.OriginalSource))
        {
            _startPoint = e.GetPosition(_canvas);
            _selectionBorder.Visibility = Visibility.Visible;
            Canvas.SetLeft(_selectionBorder, _startPoint.Value.X);
            Canvas.SetTop(_selectionBorder, _startPoint.Value.Y);
            _selectionBorder.Width = 0;
            _selectionBorder.Height = 0;
            CaptureMouse();
        }
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_startPoint == null) return;

        var current = e.GetPosition(_canvas);
        var x = Math.Min(_startPoint.Value.X, current.X);
        var y = Math.Min(_startPoint.Value.Y, current.Y);
        var w = Math.Abs(current.X - _startPoint.Value.X);
        var h = Math.Abs(current.Y - _startPoint.Value.Y);

        _selectedRect = new Rect(x, y, w, h);

        Canvas.SetLeft(_selectionBorder, x);
        Canvas.SetTop(_selectionBorder, y);
        _selectionBorder.Width = w;
        _selectionBorder.Height = h;

        UpdateMask();
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_startPoint == null) return;
        ReleaseMouseCapture();
        _startPoint = null;

        if (_selectedRect.Width > 5 && _selectedRect.Height > 5)
        {
            _finished = true;
            Close();

            // Convert canvas DIPs to snapshot pixels
            var scaleX = (double)_snapshot.PixelWidth / ActualWidth;
            var scaleY = (double)_snapshot.PixelHeight / ActualHeight;

            var px = Math.Clamp((int)(_selectedRect.X * scaleX), 0, _snapshot.PixelWidth - 1);
            var py = Math.Clamp((int)(_selectedRect.Y * scaleY), 0, _snapshot.PixelHeight - 1);
            var pw = Math.Clamp((int)(_selectedRect.Width * scaleX), 1, _snapshot.PixelWidth - px);
            var ph = Math.Clamp((int)(_selectedRect.Height * scaleY), 1, _snapshot.PixelHeight - py);

            var screen = ScreenCapture.VirtualScreenBounds();
            if (_onRegionPicked != null)
            {
                _onRegionPicked(new Int32Rect(screen.X + px, screen.Y + py, pw, ph));
                return;
            }
            if (_onCaptured == null) return;

            if (_mode != CaptureMode.Normal)
            {
                var region = new Int32Rect(screen.X + px, screen.Y + py, pw, ph);
                var direction = _mode == CaptureMode.Long ? ScrollDirection.Down : ScrollDirection.Right;
                new ScrollingCaptureWindow(region, direction, _onCaptured).Show();
                return;
            }

            try
            {
                var cropped = new CroppedBitmap(_snapshot, new Int32Rect(px, py, pw, ph));
                cropped.Freeze();
                _onCaptured(cropped);
            }
            catch (Exception ex)
            {
                Log.Write($"Crop error: {ex}");
                _onCaptured(_snapshot);
            }
        }
        else
        {
            _selectionBorder.Visibility = Visibility.Collapsed;
            _selectedRect = Rect.Empty;
            UpdateMask();
        }
    }

    private void UpdateMask()
    {
        var full = new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight));
        if (_selectedRect.Width > 0 && _selectedRect.Height > 0)
        {
            var selectGeo = new RectangleGeometry(_selectedRect);
            _dimMask.Data = new CombinedGeometry(GeometryCombineMode.Exclude, full, selectGeo);
        }
        else
        {
            _dimMask.Data = full;
        }
    }
}
