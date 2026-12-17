using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Adawat.Core;
using Adawat.Core.Translation;

namespace Adawat.App;

/// <summary>
/// A semi-transparent, always-on-top box that keeps translating the part of the screen underneath it.
/// It is created from a drag selection inside Translate Screen, excludes itself from the capture so it
/// never reads its own overlay, and only re-runs OCR when the pixels under it actually change.
/// </summary>
public sealed class LiveTranslateBoxWindow : Window
{
    private const int IntervalMs = 700;

    private readonly Int32Rect _initialBounds;
    private readonly string _source;
    private readonly string _target;
    private readonly string? _ocrLanguage;
    private readonly TextBox _output;
    private readonly TextBlock _status;
    private readonly Border _header;
    private readonly ImageBrush _backdrop = new() { Stretch = Stretch.Fill };

    private CancellationTokenSource? _cts;
    private IntPtr _hwnd;
    private bool _excluded;
    private Int32Rect _placedBounds;
    private int[]? _lastGrid;
    private string _lastSourceText = "";
    private string _lastErrorMessage = "";

    private Point _dragCursor;
    private double _dragLeft, _dragTop;
    private bool _dragging;
    private Point _resizeCursor;
    private double _resizeWidth, _resizeHeight;
    private bool _resizing;

    public LiveTranslateBoxWindow(Int32Rect initialBounds, Rect initialDipBounds, string source, string target, string? ocrLanguage)
    {
        _initialBounds = initialBounds;
        _source = source;
        _target = target;
        _ocrLanguage = ocrLanguage;

        Title = "Live translation";
        WindowStyle = WindowStyle.None;
        // Deliberately non-layered (AllowsTransparency=false): layered WPF windows cannot use
        // WDA_EXCLUDEFROMCAPTURE, and the acrylic backdrop path renders opaque/white on Windows 10
        // and stalls the window. The card is opaque; translucency is simulated by painting the
        // captured desktop behind the card under a translucent theme tint.
        AllowsTransparency = false;
        Background = Theme.Surface;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        MinWidth = 220;
        MinHeight = 96;
        Width = Math.Max(MinWidth, initialDipBounds.Width);
        Height = Math.Max(MinHeight, initialDipBounds.Height);
        Left = Math.Clamp(
            initialDipBounds.X,
            SystemParameters.VirtualScreenLeft,
            Math.Max(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - Width));
        Top = Math.Clamp(
            initialDipBounds.Y,
            SystemParameters.VirtualScreenTop,
            Math.Max(SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - Height));
        _placedBounds = new Int32Rect(
            (int)Math.Round(Left), (int)Math.Round(Top),
            Math.Max((int)Math.Ceiling(MinWidth), _initialBounds.Width),
            Math.Max((int)Math.Ceiling(MinHeight), _initialBounds.Height));

        var rtl = TranslationCatalog.IsRtl(target);
        _output = new TextBox
        {
            IsReadOnly = true,
            IsReadOnlyCaretVisible = false,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(10, 8, 10, 12),
            Foreground = Theme.Ink,
            CaretBrush = Theme.Accent,
            SelectionBrush = Theme.Accent,
            FontFamily = Theme.Font,
            FontSize = 14.5,
            MinHeight = 0,
            VerticalContentAlignment = VerticalAlignment.Top,
            FlowDirection = rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
            TextAlignment = TextAlignment.Left,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            IsTabStop = false,
        };

        var pairName = $"{TranslationCatalog.Name(source)} → {TranslationCatalog.Name(target)}";
        var pairLabel = new TextBlock
        {
            Text = pairName,
            FontFamily = Theme.Font,
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.Ink,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            ToolTip = pairName,
        };
        _status = new TextBlock
        {
            Text = L10n.T("Reading…"),
            FontFamily = Theme.Font,
            FontSize = 9.5,
            Foreground = Theme.Muted,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 4, 0),
        };

        var accent = Theme.AccentColor;
        var liveDot = new Ellipse
        {
            Width = 7,
            Height = 7,
            Fill = Theme.Accent,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(2, 0, 7, 0),
        };
        var copyButton = TinyButton("\uE8C8", "Copy translation", CopyTranslation);
        var closeButton = TinyButton("\uE711", "Close live translation", Close);

        var headerGrid = new Grid();
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerGrid.Children.Add(liveDot);
        Grid.SetColumn(pairLabel, 1);
        headerGrid.Children.Add(pairLabel);
        Grid.SetColumn(_status, 2);
        headerGrid.Children.Add(_status);
        Grid.SetColumn(copyButton, 3);
        headerGrid.Children.Add(copyButton);
        Grid.SetColumn(closeButton, 4);
        headerGrid.Children.Add(closeButton);

        _header = new Border
        {
            Child = headerGrid,
            Background = new SolidColorBrush(Color.FromArgb(0x2E, accent.R, accent.G, accent.B)),
            Padding = new Thickness(8, 5, 5, 5),
            Cursor = Cursors.SizeAll,
            ToolTip = L10n.T("Drag to move the live box"),
        };

        var gripLines = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M 0,11 L 11,0 M 4,11 L 11,4 M 8,11 L 11,8"),
            Stroke = Theme.Muted,
            StrokeThickness = 1.2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Width = 12,
            Height = 12,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 2, 2),
            IsHitTestVisible = false,
        };
        var grip = new Grid
        {
            Width = 18,
            Height = 18,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = Brushes.Transparent,
            Cursor = Cursors.SizeNWSE,
            ToolTip = L10n.T("Drag to resize the live box"),
        };
        grip.Children.Add(gripLines);
        Panel.SetZIndex(grip, 5);

        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.Children.Add(_header);
        Grid.SetRow(_output, 1);
        layout.Children.Add(_output);
        Grid.SetRowSpan(grip, 2);
        layout.Children.Add(grip);

        var surface = Theme.Surface.Color;
        var surfaceTint = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xD2, surface.R, surface.G, surface.B)),
            Child = layout,
        };

        Content = new Border
        {
            Background = _backdrop,
            BorderBrush = Theme.Accent,
            BorderThickness = new Thickness(1.5),
            CornerRadius = Theme.MediumRadius,
            ClipToBounds = true,
            Child = surfaceTint,
        };

        _header.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Left || IsHeaderButton(e.OriginalSource as DependencyObject)) return;
            if (!Native.GetCursorPos(out var cursor)) return;
            _dragging = true;
            _dragCursor = new Point(cursor.X, cursor.Y);
            _dragLeft = Left;
            _dragTop = Top;
            _backdrop.ImageSource = null;
            _header.CaptureMouse();
            e.Handled = true;
        };
        _header.MouseMove += (_, e) =>
        {
            if (!_dragging || e.LeftButton != MouseButtonState.Pressed) return;
            if (!Native.GetCursorPos(out var cursor)) return;
            var dpi = VisualTreeHelper.GetDpi(this);
            var sx = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1;
            var sy = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1;
            Left = _dragLeft + (cursor.X - _dragCursor.X) / sx;
            Top = _dragTop + (cursor.Y - _dragCursor.Y) / sy;
            e.Handled = true;
        };
        _header.MouseLeftButtonUp += (_, e) =>
        {
            if (!_dragging) return;
            _dragging = false;
            if (_header.IsMouseCaptured) _header.ReleaseMouseCapture();
            _lastGrid = null;
            e.Handled = true;
        };
        _header.LostMouseCapture += (_, _) => _dragging = false;

        grip.MouseLeftButtonDown += (_, e) =>
        {
            if (!Native.GetCursorPos(out var cursor)) return;
            _resizing = true;
            _resizeCursor = new Point(cursor.X, cursor.Y);
            _resizeWidth = Width;
            _resizeHeight = Height;
            _backdrop.ImageSource = null;
            grip.CaptureMouse();
            e.Handled = true;
        };
        grip.MouseMove += (_, e) =>
        {
            if (!_resizing || e.LeftButton != MouseButtonState.Pressed) return;
            if (!Native.GetCursorPos(out var cursor)) return;
            var dpi = VisualTreeHelper.GetDpi(this);
            var sx = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1;
            var sy = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1;
            Width = Math.Max(MinWidth, _resizeWidth + (cursor.X - _resizeCursor.X) / sx);
            Height = Math.Max(MinHeight, _resizeHeight + (cursor.Y - _resizeCursor.Y) / sy);
            e.Handled = true;
        };
        grip.MouseLeftButtonUp += (_, e) =>
        {
            if (!_resizing) return;
            _resizing = false;
            if (grip.IsMouseCaptured) grip.ReleaseMouseCapture();
            _lastGrid = null;
            e.Handled = true;
        };
        grip.LostMouseCapture += (_, _) => _resizing = false;

        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            Native.MakeToolWindow(_hwnd);
            PlaceWindow();
            Native.SetWindowPos(
                _hwnd, Native.HWND_TOPMOST,
                _placedBounds.X, _placedBounds.Y, _placedBounds.Width, _placedBounds.Height,
                Native.SWP_NOACTIVATE);
            _excluded = Native.SetWindowDisplayAffinity(_hwnd, Native.WDA_EXCLUDEFROMCAPTURE);
        };

        Loaded += async (_, _) =>
        {
            // WPF's own show pass can reapply its DIP placement after SourceInitialized; correct
            // the physical rectangle once more before the first capture so mixed-DPI setups land right.
            if (_hwnd != IntPtr.Zero)
            {
                PlaceWindow();
                Native.SetWindowPos(
                    _hwnd, Native.HWND_TOPMOST,
                    _placedBounds.X, _placedBounds.Y, _placedBounds.Width, _placedBounds.Height,
                    Native.SWP_NOACTIVATE);
                if (!_excluded)
                    _excluded = Native.SetWindowDisplayAffinity(_hwnd, Native.WDA_EXCLUDEFROMCAPTURE);
            }

            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            SetStatus("Loading…", Theme.Muted);
            try
            {
                await TranslationRuntime.Shared.WarmupAsync(_source, _target, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                Log.Write($"live translation warmup failed: {ex}");
            }
            await RunLoopAsync(token);
        };

        Closed += (_, _) =>
        {
            try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
            _cts?.Dispose();
            _cts = null;
        };
    }

    private void PlaceWindow()
    {
        if (_hwnd == IntPtr.Zero) return;
        var dpi = Native.GetDpiForWindow(_hwnd);
        var scale = dpi > 0 ? dpi / 96.0 : 1.0;
        var width = Math.Max(_initialBounds.Width, (int)Math.Ceiling(MinWidth * scale));
        var height = Math.Max(_initialBounds.Height, (int)Math.Ceiling(MinHeight * scale));
        var x = _initialBounds.X;
        var y = _initialBounds.Y;
        var vx = Native.GetSystemMetrics(Native.SM_XVIRTUALSCREEN);
        var vy = Native.GetSystemMetrics(Native.SM_YVIRTUALSCREEN);
        var vw = Native.GetSystemMetrics(Native.SM_CXVIRTUALSCREEN);
        var vh = Native.GetSystemMetrics(Native.SM_CYVIRTUALSCREEN);
        if (vw > 0)
        {
            width = Math.Min(width, vw);
            x = Math.Clamp(x, vx, Math.Max(vx, vx + vw - width));
        }
        if (vh > 0)
        {
            height = Math.Min(height, vh);
            y = Math.Clamp(y, vy, Math.Max(vy, vy + vh - height));
        }
        _placedBounds = new Int32Rect(x, y, width, height);
    }

    /// <summary>Renders the box chrome and a sample translation for snapshot checks.</summary>
    internal static FrameworkElement Preview()
    {
        var window = new LiveTranslateBoxWindow(
            new Int32Rect(0, 0, 440, 150),
            new Rect(0, 0, 440, 150),
            "en", "ar", "auto");
        window._output.Text = "الطقس لطيف اليوم";
        window.SetStatus("Live", Theme.Accent);
        var content = (FrameworkElement)window.Content;
        content.Width = 440;
        content.Height = 150;
        return content;
    }

    private async Task RunLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                var watch = Stopwatch.StartNew();
                try
                {
                    await UpdateOnceAsync(token);
                    _lastErrorMessage = "";
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    if (ex.Message != _lastErrorMessage)
                    {
                        _lastErrorMessage = ex.Message;
                        Log.Write($"live translation failed: {ex}");
                    }
                    _lastGrid = null;
                    SetStatus("Error", Theme.Danger);
                }
                var wait = Math.Max(150, IntervalMs - (int)watch.ElapsedMilliseconds);
                await Task.Delay(wait, token);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task UpdateOnceAsync(CancellationToken token)
    {
        if (_hwnd == IntPtr.Zero || !Native.IsWindowVisible(_hwnd)) return;
        if (_dragging || _resizing) return;
        if (!Native.GetWindowRect(_hwnd, out var rect)) return;
        var width = rect.Right - rect.Left;
        var height = rect.Bottom - rect.Top;
        if (width < 16 || height < 16) return;

        // Non-layered (AllowsTransparency=false) so WDA_EXCLUDEFROMCAPTURE works: layered WPF
        // windows reject it. On systems where exclusion still fails, hide the window synchronously
        // for the capture call and restore it immediately (no dispatcher round-trip).
        BitmapSource? bitmap;
        if (_excluded)
        {
            bitmap = ScreenCapture.CaptureRegion(rect.Left, rect.Top, width, height);
        }
        else
        {
            Native.ShowWindow(_hwnd, Native.SW_HIDE);
            try { bitmap = ScreenCapture.CaptureRegion(rect.Left, rect.Top, width, height); }
            finally { Native.ShowWindow(_hwnd, Native.SW_SHOWNOACTIVATE); }
        }
        if (bitmap == null) return;

        var grid = BuildFingerprint(bitmap);
        if (grid == null || !HasMeaningfulChange(grid)) return;
        _lastGrid = grid;
        // Show the captured desktop behind the tinted card to mimic a translucent live box
        // without relying on layered-window transparency or DWM acrylic.
        _backdrop.ImageSource = bitmap;

        token.ThrowIfCancellationRequested();
        SetStatus("Reading…", Theme.Muted);
        var regions = await ScreenTextExtractor.ExtractAsync(bitmap, _ocrLanguage, token);
        var blocks = ScreenTextExtractor.GroupIntoParagraphs(regions, TranslationCatalog.IsRtl(_source));
        if (blocks.Count == 0)
        {
            if (_lastSourceText.Length > 0 || _output.Text.Length > 0)
            {
                _lastSourceText = "";
                _output.Text = "";
            }
            SetStatus("No text", Theme.Muted);
            return;
        }

        var joined = NormalizeForCompare(string.Join("\n", blocks));
        if (joined == _lastSourceText)
        {
            SetStatus("Live", Theme.Accent);
            return;
        }

        SetStatus("Translating…", Theme.Muted);
        IReadOnlyList<string> translated;
        try
        {
            translated = await TranslationRuntime.Shared.TranslateBatchAsync(blocks, _source, _target, null, token);
        }
        catch (TranslationPackMissingException)
        {
            SetStatus("Pack missing", Theme.Danger);
            _output.Text = L10n.T("The language pack is not installed.");
            return;
        }
        token.ThrowIfCancellationRequested();
        _lastSourceText = joined;
        var lines = translated.Where(line => !string.IsNullOrWhiteSpace(line)).ToList();
        _output.Text = string.Join(Environment.NewLine + Environment.NewLine, lines);
        SetStatus("Live", Theme.Accent);
    }

    private bool HasMeaningfulChange(int[] grid)
    {
        if (_lastGrid is null || _lastGrid.Length != grid.Length) return true;
        var changed = 0;
        for (var i = 0; i < grid.Length; i++)
        {
            if (Math.Abs(grid[i] - _lastGrid[i]) > 20) changed++;
        }
        // One cell is roughly an 8px block; text changes touch many cells while a moving cursor
        // or a blinking caret stays well below this threshold.
        return changed >= Math.Max(8, grid.Length / 80);
    }

    private static string NormalizeForCompare(string text)
    {
        var sb = new StringBuilder(text.Length);
        var pendingSpace = false;
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                if (sb.Length > 0) pendingSpace = true;
                continue;
            }
            if (pendingSpace)
            {
                sb.Append(' ');
                pendingSpace = false;
            }
            sb.Append(ch);
        }
        return sb.ToString();
    }

    private static int[]? BuildFingerprint(BitmapSource bitmap)
    {
        BitmapSource source = bitmap;
        if (source.Format != PixelFormats.Bgra32)
        {
            var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
            converted.Freeze();
            source = converted;
        }
        var width = source.PixelWidth;
        var height = source.PixelHeight;
        if (width <= 0 || height <= 0) return null;
        var stride = width * 4;
        var pixels = new byte[stride * height];
        source.CopyPixels(pixels, stride, 0);

        var cols = Math.Clamp(width / 8, 12, 64);
        var rows = Math.Clamp(height / 8, 8, 48);
        var grid = new int[cols * rows];
        for (var r = 0; r < rows; r++)
        {
            var y0 = r * height / rows;
            var y1 = Math.Max(y0 + 1, (r + 1) * height / rows);
            var stepY = Math.Max(1, (y1 - y0) / 4);
            for (var c = 0; c < cols; c++)
            {
                var x0 = c * width / cols;
                var x1 = Math.Max(x0 + 1, (c + 1) * width / cols);
                var stepX = Math.Max(1, (x1 - x0) / 4);
                var sum = 0;
                var count = 0;
                for (var y = y0; y < y1; y += stepY)
                {
                    var rowOffset = y * stride;
                    for (var x = x0; x < x1; x += stepX)
                    {
                        var i = rowOffset + x * 4;
                        sum += (pixels[i + 2] * 77 + pixels[i + 1] * 150 + pixels[i] * 29) >> 8;
                        count++;
                    }
                }
                grid[r * cols + c] = count > 0 ? sum / count : 0;
            }
        }
        return grid;
    }

    private bool IsHeaderButton(DependencyObject? source)
    {
        while (source != null && !ReferenceEquals(source, _header))
        {
            if (source is FrameworkElement { Tag: "header-button" }) return true;
            source = source switch
            {
                Visual => VisualTreeHelper.GetParent(source),
                FrameworkContentElement content => content.Parent,
                _ => null,
            };
        }
        return false;
    }

    private static Border TinyButton(string glyph, string help, Action click)
    {
        var text = new TextBlock
        {
            Text = glyph,
            FontFamily = Theme.Icons,
            FontSize = 10.5,
            Foreground = Theme.Ink,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var button = new Border
        {
            Width = 24,
            Height = 22,
            Background = Brushes.Transparent,
            CornerRadius = Theme.SmallRadius,
            Cursor = Cursors.Hand,
            ToolTip = L10n.T(help),
            Child = text,
            Tag = "header-button",
            Margin = new Thickness(2, 0, 0, 0),
        };
        button.MouseEnter += (_, _) => button.Background = Theme.AccentSoft;
        button.MouseLeave += (_, _) => button.Background = Brushes.Transparent;
        button.MouseLeftButtonDown += (_, e) => { button.CaptureMouse(); e.Handled = true; };
        button.MouseLeftButtonUp += (_, e) =>
        {
            if (button.IsMouseCaptured) button.ReleaseMouseCapture();
            e.Handled = true;
            if (button.IsMouseOver) click();
        };
        button.LostMouseCapture += (_, _) => { };
        return button;
    }

    private void CopyTranslation()
    {
        if (string.IsNullOrWhiteSpace(_output.Text)) return;
        Adawat.Core.Clipboard.CopyText(_output.Text);
        Sounds.Tick();
        SetStatus("Copied", Theme.Accent);
    }

    private void SetStatus(string text, Brush color)
    {
        _status.Text = L10n.T(text);
        _status.Foreground = color;
    }
}
