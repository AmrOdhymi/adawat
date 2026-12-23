using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Adawat.Core;
using Adawat.Core.Images;
using ImageMagick;

using Orientation = System.Windows.Controls.Orientation;
using TextAlignment = System.Windows.TextAlignment;

namespace Adawat.App.Windows;

/// <summary>Which part of the unified image editor is open.</summary>
public enum EditorTab { Adjust, Annotate, Redact, Crop, Background }

/// <summary>
/// One window for the five photo editors. Adjust, Annotate, Redact, Crop and Background keep their
/// own controls and state, and one Save renders every change as a single new copy, in this order:
/// adjustments, redaction, annotations, crop, then the background. Every position is a share of the
/// upright original (0…1), so each stage applies identically to the preview and the full-size photo.
/// </summary>
public sealed class ImageEditorWindow
{
    private const double StageHeight = 320;
    private const double OptionsHeight = 170;

    private readonly string _file;
    private int _width;
    private int _height;
    private MagickImage? _preview;
    private double _previewScale = 1;
    private BitmapSource? _originalBitmap;
    private readonly ToolWindow _window;
    private readonly Button _saveButton;
    private Border _loading = null!;
    private TextBlock _loadingText = null!;
    private readonly AnnotationLayer _annotationLayer;
    private bool _ready;

    private readonly Grid _stageHost = new() { Height = StageHeight };
    private readonly ScrollViewer _optionsScroll = new()
    {
        Height = OptionsHeight,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
    };
    private readonly DispatcherTimer _pending = new() { Interval = TimeSpan.FromMilliseconds(90) };
    private int _previewVersion;
    private bool _previewDirty;
    private bool _previewRendering;
    private bool _closed;

    private readonly PictureStage _adjustStage;
    private readonly Border _adjustBadge;
    private readonly TextBlock _adjustBadgeText;
    private readonly Grid _annotateHost;
    private readonly AnnotationCanvas _canvas;
    private readonly BoxEditor _redactEditor;
    private readonly CropEditor _cropEditor;
    private readonly PictureStage _frameStage;

    private readonly StackPanel _adjustPanel = new();
    private readonly StackPanel _annotatePanel = new();
    private readonly StackPanel _redactPanel = new();
    private readonly StackPanel _cropPanel = new();
    private readonly StackPanel _backgroundPanel = new();

    private EditorTab _tab;
    private PhotoAdjustments _adjustments = new();
    private BitmapSource? _adjustBitmap;
    private bool _holdingOriginal;

    private TextBlock _annotationHint = null!;
    private TextBox _annotationTextBox = null!;
    private readonly List<Border> _annotationTools = [];
    private readonly List<Border> _annotationDots = [];

    private readonly RedactStyle _redactDefault = new();
    private Action<bool>? _selectRedactStyle;
    private Slider? _redactStrengthSlider;
    private Grid? _redactStrengthRow;
    private bool _syncingRedact;
    private TextBlock _redactHint = null!;

    private TextBox _cropW = null!;
    private TextBox _cropH = null!;
    private bool _updatingCropSize;
    private bool _cropTouched;

    private FrameOptions _frame = new();
    private double _frameBlurStrength = 0.5;
    private bool _frameEnabled;
    private ToggleButton _frameSwitch = null!;
    private bool _syncingFrame;

    private ImageEditorWindow(string file, EditorTab tab)
    {
        _file = file;
        _tab = tab;
        _window = new ToolWindow("Edit Image", 800);

        // Stages: each tool's own editor sits in the same area and is shown one at a time.
        _adjustStage = new PictureStage(StageHeight);
        _adjustBadgeText = UI.Text("Original", 11, FontWeights.SemiBold, Brushes.White);
        _adjustBadge = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xCC, 0, 0, 0)),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(8, 2, 8, 2),
            Margin = new Thickness(10),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Child = _adjustBadgeText,
        };
        _adjustStage.Children.Add(_adjustBadge);
        _adjustStage.MouseLeftButtonDown += (_, e) =>
        {
            _holdingOriginal = true;
            _adjustStage.Source = _originalBitmap;
            _adjustBadgeText.Text = L10n.T("Original");
            _adjustStage.CaptureMouse();
            e.Handled = true;
        };
        _adjustStage.MouseLeftButtonUp += (_, _) => ReleaseCompare();
        _adjustStage.LostMouseCapture += (_, _) => ReleaseCompare();
        _adjustStage.ToolTip = L10n.T("Hold to compare with the original");

        _annotateHost = new Grid
        {
            Height = StageHeight,
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x20)),
            FlowDirection = FlowDirection.LeftToRight,
        };
        _canvas = new AnnotationCanvas
        {
            Focusable = true,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8),
        };
        _annotateHost.Children.Add(_canvas);

        _redactEditor = new BoxEditor(StageHeight)
        {
            Fill = Brushes.Transparent,
            NewTag = () => _redactDefault.Copy(),
        };
        _redactEditor.Changed += SchedulePreview;
        _redactEditor.LiveChanged += SchedulePreview;
        // Annotations are applied after redaction, so draw them over the redaction boxes here too.
        _annotationLayer = new AnnotationLayer(_redactEditor, () => _canvas.Annotations);
        _redactEditor.Children.Add(_annotationLayer);
        _redactEditor.SizeChanged += (_, _) => _annotationLayer.InvalidateVisual();
        _cropEditor = new CropEditor(StageHeight);
        _frameStage = new PictureStage(StageHeight) { Background = Theme.Card };

        foreach (var stage in new FrameworkElement[] { _adjustStage, _annotateHost, _redactEditor, _cropEditor, _frameStage })
            _stageHost.Children.Add(stage);

        _loadingText = UI.Caption("Opening image…");
        _loadingText.TextAlignment = TextAlignment.Center;
        _loadingText.HorizontalAlignment = HorizontalAlignment.Center;
        _loadingText.VerticalAlignment = VerticalAlignment.Center;
        _loadingText.MaxWidth = 560;
        _loading = new Border { Background = Theme.Card, Child = _loadingText, Visibility = Visibility.Visible };
        Panel.SetZIndex(_loading, 10);
        _stageHost.Children.Add(_loading);

        BuildAdjustPanel();
        BuildAnnotatePanel();
        BuildRedactPanel();
        BuildCropPanel();
        BuildBackgroundPanel();
        _redactEditor.SelectionChanged += SyncRedactStyle;

        var tabs = UI.Segmented<EditorTab>(
        [
            (EditorTab.Adjust, "Adjust"), (EditorTab.Annotate, "Annotate"), (EditorTab.Redact, "Redact"),
            (EditorTab.Crop, "Crop"), (EditorTab.Background, "Background"),
        ], _tab, tab =>
        {
            ShowTab(tab);
            PreviewNow();
        });

        var stack = new StackPanel();
        stack.Children.Add(tabs);
        stack.Children.Add(_stageHost.Pad(0, 8));
        stack.Children.Add(_optionsScroll);
        stack.Children.Add(UI.Caption("Save applies every change as one new copy. The original stays unchanged.").Pad(0, 6));
        _window.Body = stack;
        _window.Leading(UI.Button("Reset", ResetActiveTool), UI.Button("Cancel", _window.CloseOnce));
        _saveButton = UI.Button("Save Copy", Save, primary: true);
        _saveButton.IsEnabled = false;
        _window.Trailing(_saveButton);
        _window.KeyDown += OnWindowKeyDown;
        _window.Closed += (_, _) =>
        {
            _closed = true;
            _previewVersion++;
            _previewDirty = false;
            _pending.Stop();
            _preview?.Dispose();
            _preview = null;
        };
        _window.Loaded += async (_, _) => await LoadAsync();
        _pending.Tick += (_, _) => TickPreview();

        ShowTab(_tab);
        UpdateAdjustBadge();
    }

    public static Window? Make(IReadOnlyList<string> files) => Make(files, EditorTab.Adjust);

    public static Window? Make(IReadOnlyList<string> files, EditorTab tab) =>
        files.Count == 0 ? null : new ImageEditorWindow(files[0], tab)._window;

    /// <summary>Reads the preview on a worker thread so a large photo never blocks the window from opening.</summary>
    private async Task LoadAsync()
    {
        if (_ready || _closed) return;
        (MagickImage Preview, int Width, int Height) loaded;
        try
        {
            loaded = await Task.Run(() => Pictures.LoadPreview(_file, 1200));
        }
        catch (Exception e)
        {
            Log.Write($"Image editor load failed: {e.Message}");
            if (!_closed) _loadingText.Text = e.Message;
            return;
        }
        if (_closed)
        {
            loaded.Preview.Dispose();
            return;
        }
        _preview = loaded.Preview;
        _width = loaded.Width;
        _height = loaded.Height;
        _previewScale = (double)_preview.Width / Math.Max(1, _width);
        var original = Pictures.ToBitmap(_preview);
        _originalBitmap = original;
        _adjustStage.Source = original;
        _canvas.Photo = original;
        _canvas.InvalidateMeasure();
        _canvas.InvalidateVisual();
        _redactEditor.Source = original;
        _annotationLayer.InvalidateVisual();
        _cropEditor.PixelWidth = _width;
        _cropEditor.PixelHeight = _height;
        _cropEditor.Source = original;
        _frameStage.Source = original;
        _loading.Visibility = Visibility.Collapsed;
        _ready = true;
        _saveButton.IsEnabled = true;
        ShowCropSize();
        UpdateAdjustBadge();
        PreviewNow();
    }

    // MARK: Panels

    private void BuildAdjustPanel()
    {
        _adjustPanel.Children.Clear();
        foreach (var (title, items) in PhotoAdjustments.Sections)
        {
            _adjustPanel.Children.Add(UI.Text(title, 11.5, FontWeights.SemiBold, Theme.Muted).Pad(0, 6));
            foreach (var item in items)
            {
                var key = item.Key;
                var control = UI.Slider(item.Min, item.Max, _adjustments[key],
                    v => { _adjustments[key] = key == Adjust.Exposure ? Math.Round(v, 2) : Math.Round(v); SchedulePreview(); },
                    v => key == Adjust.Exposure ? v.ToString("0.00", CultureInfo.InvariantCulture) + item.Unit : Math.Round(v) + item.Unit,
                    reset: 0, width: 300);
                _adjustPanel.Children.Add(UI.Row(item.Title, control, 28));
            }
        }
    }

    private void BuildAnnotatePanel()
    {
        _annotationHint = UI.Caption(AnnotateWindow.Tools[0].Hint);
        _annotationTextBox = new TextBox { Height = 28, VerticalContentAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 6, 0, 0) };
        _annotationTextBox.TextChanged += (_, _) => { if (_canvas.Selected is { Tool: AnnotationTool.Text } t) { t.Text = _annotationTextBox.Text; _canvas.InvalidateVisual(); } };
        _canvas.SelectionChanged += SyncAnnotationSelection;

        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        for (var i = 0; i < AnnotateWindow.Tools.Length; i++)
        {
            var index = i;
            var button = new Border
            {
                Width = 34, Height = 28, Margin = new Thickness(0, 0, 6, 0), Cursor = Cursors.Hand,
                ToolTip = L10n.T(AnnotateWindow.Tools[i].Title),
                Child = UI.Icon(AnnotateWindow.Tools[i].Glyph, 14),
            }.Radius("Theme.RadiusSmall");
            ((TextBlock)button.Child).HorizontalAlignment = HorizontalAlignment.Center;
            button.MouseLeftButtonUp += (_, _) => PickAnnotationTool(index);
            _annotationTools.Add(button);
            toolbar.Children.Add(button);
        }

        var colors = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var color in AnnotateWindow.Palette)
        {
            var dot = new Border
            {
                Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Background = new SolidColorBrush(color),
                Margin = new Thickness(0, 0, 6, 0), BorderBrush = Theme.Hairline, BorderThickness = new Thickness(1), Cursor = Cursors.Hand,
            };
            dot.MouseLeftButtonUp += (_, _) =>
            {
                _canvas.Color = color;
                if (_canvas.Selected != null) { _canvas.Selected.Color = color; _canvas.InvalidateVisual(); }
                foreach (var d in _annotationDots) d.BorderBrush = d == dot ? Theme.Accent : Theme.Hairline;
                foreach (var d in _annotationDots) d.BorderThickness = new Thickness(d == dot ? 2.5 : 1);
            };
            _annotationDots.Add(dot);
            colors.Children.Add(dot);
        }
        colors.Children.Add(UI.IconButton("\uE7A7", () =>
        {
            if (_canvas.Annotations.Count == 0) return;
            _canvas.Annotations.RemoveAt(_canvas.Annotations.Count - 1);
            _canvas.Selected = null;
            _canvas.InvalidateVisual();
            SyncAnnotationSelection();
        }, "Undo last annotation").Pad(12, 0));
        colors.Children.Add(UI.IconButton("\uE74D", () =>
        {
            if (_canvas.Selected == null) return;
            _canvas.Annotations.Remove(_canvas.Selected);
            _canvas.Selected = null;
            _canvas.InvalidateVisual();
            SyncAnnotationSelection();
        }, "Delete selected annotation"));

        _annotatePanel.Children.Add(toolbar);
        _annotatePanel.Children.Add(colors);
        _annotatePanel.Children.Add(_annotationTextBox);
        _annotatePanel.Children.Add(_annotationHint.Pad(0, 6));

        PickAnnotationTool(0);
        _annotationDots[0].BorderBrush = Theme.Accent;
        _annotationDots[0].BorderThickness = new Thickness(2.5);
    }

    private RedactStyle RedactStyleOf(BoxEditor.Box box)
    {
        if (box.Tag is RedactStyle style) return style;
        style = _redactDefault.Copy();
        box.Tag = style;
        return style;
    }

    private List<ImageRedaction.Box> RedactionBoxes() => _redactEditor.Boxes.Select(b =>
    {
        var style = RedactStyleOf(b);
        return new ImageRedaction.Box(b.Rect.X, b.Rect.Y, b.Rect.Width, b.Rect.Height, style.Blur, style.Color, style.Strength);
    }).ToList();

    private void BuildRedactPanel()
    {
        _redactHint = UI.Caption("Draw rectangles over the areas to hide. Drag a box to move it, or its corners to resize.");
        var strengthControl = UI.Slider(0, 100, _redactDefault.Strength * 100, v =>
        {
            if (_syncingRedact) return;
            _redactDefault.Strength = v / 100;
            if (_redactEditor.Selected is { } box) RedactStyleOf(box).Strength = v / 100;
            SchedulePreview();
        }, v => L10n.T($"{Math.Round(v)}%"));
        _redactStrengthSlider = (Slider)strengthControl.Children[0];
        var strengthRow = UI.Row("Blur strength", strengthControl, 34);
        _redactStrengthRow = strengthRow;
        var (stylePicker, selectStyle) = UI.SegmentedSelector([(false, "Solid"), (true, "Blur")], _redactDefault.Blur, v =>
        {
            _redactDefault.Blur = v;
            if (_redactEditor.Selected is { } box) RedactStyleOf(box).Blur = v;
            strengthRow.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
            _redactHint.Text = L10n.T(v ? "Blur softens details. Use Solid for sensitive information." : "Draw rectangles over the areas to hide. Drag a box to move it, or its corners to resize.");
            _redactEditor.Draw();
            SchedulePreview();
        });
        _selectRedactStyle = selectStyle;
        _redactPanel.Children.Add(UI.Row("Style", stylePicker).Pad(0, 6));
        _redactPanel.Children.Add(strengthRow);
        var detect = new StackPanel { Orientation = Orientation.Horizontal };
        detect.Children.Add(UI.Button("Faces", () => DetectRedactions(true), icon: "\uE77B"));
        detect.Children.Add(UI.Button("Text", () => DetectRedactions(false), icon: "\uE8D2").Pad(6, 0));
        _redactPanel.Children.Add(UI.Row("Detect", detect));
        _redactPanel.Children.Add(_redactHint.Pad(0, 6));
        SyncRedactStyle();
    }

    private void SyncRedactStyle()
    {
        if (_selectRedactStyle == null || _redactStrengthSlider == null || _redactStrengthRow == null) return;
        var style = _redactEditor.Selected is { } box ? RedactStyleOf(box) : _redactDefault;
        _syncingRedact = true;
        try
        {
            _selectRedactStyle(style.Blur);
            _redactStrengthSlider.Value = Math.Round(style.Strength * 100);
            _redactStrengthRow.Visibility = style.Blur ? Visibility.Visible : Visibility.Collapsed;
            _redactHint.Text = L10n.T(style.Blur ? "Blur softens details. Use Solid for sensitive information." : "Draw rectangles over the areas to hide. Drag a box to move it, or its corners to resize.");
        }
        finally
        {
            _syncingRedact = false;
        }
    }

    private void BuildCropPanel()
    {
        _cropW = new TextBox { Width = 70, Height = 26, VerticalContentAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Right };
        _cropH = new TextBox { Width = 70, Height = 26, VerticalContentAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Right };
        _cropEditor.Changed += () => { _cropTouched = true; ShowCropSize(); };
        _cropW.LostFocus += (_, _) => TypedCrop();
        _cropH.LostFocus += (_, _) => TypedCrop();

        var ratio = UI.Picker(CropWindow.Ratios.Select(r => (r.Value, r.Title)).ToList(), null, _cropEditor.SetRatio);
        _cropPanel.Children.Add(UI.Row("Aspect ratio", ratio).Pad(0, 4));
        var size = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = FlowDirection.LeftToRight };
        size.Children.Add(UI.Text("W", 12, color: Theme.Muted).Pad(4, 0));
        size.Children.Add(_cropW);
        size.Children.Add(UI.Text("H", 12, color: Theme.Muted).Pad(8, 0));
        size.Children.Add(_cropH);
        size.Children.Add(UI.Text("px", 12, color: Theme.Muted).Pad(6, 0));
        _cropPanel.Children.Add(UI.Row("Size", size));
        _cropPanel.Children.Add(UI.Caption("Drag the frame or its corners. On Save the crop is applied after adjustments, redactions and annotations.").Pad(0, 6));
        ShowCropSize();
    }

    private void BuildBackgroundPanel()
    {
        _backgroundPanel.Children.Clear();
        _syncingFrame = false;
        _frameSwitch = UI.Switch(L10n.T("Add background"), _frameEnabled, v =>
        {
            if (_syncingFrame) return;
            _frameEnabled = v;
            SchedulePreview();
        });
        _backgroundPanel.Children.Add(_frameSwitch.Pad(0, 6));

        var swatches = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        var blurRow = UI.Row("Blur strength", UI.Slider(0, 100, _frameBlurStrength * 100, v =>
        {
            _frameBlurStrength = v / 100;
            if (_frame.Background is FrameBackground.Blurred) { _frame = _frame with { Background = new FrameBackground.Blurred(_frameBlurStrength) }; FrameEdited(); }
        }, v => L10n.T($"{Math.Round(v)}%")), 34);
        blurRow.Visibility = _frame.Background is FrameBackground.Blurred ? Visibility.Visible : Visibility.Collapsed;
        void Swatch(Brush fill, FrameBackground background, string? glyph = null)
        {
            var dot = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = fill, Margin = new Thickness(3),
                BorderBrush = Theme.Hairline, BorderThickness = new Thickness(1), Cursor = Cursors.Hand,
            };
            if (glyph != null) dot.Child = new TextBlock { Text = glyph, FontFamily = Theme.Icons, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = Theme.Ink };
            dot.MouseLeftButtonUp += (_, _) =>
            {
                if (background is FrameBackground.Picture)
                {
                    var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.heic;*.webp;*.avif;*.tif;*.tiff;*.bmp;*.gif", Title = L10n.T("Choose a background image") };
                    if (dialog.ShowDialog() != true) return;
                    background = new FrameBackground.Picture(dialog.FileName);
                }
                if (background is FrameBackground.Blurred) background = new FrameBackground.Blurred(_frameBlurStrength);
                _frame = _frame with { Background = background };
                blurRow.Visibility = background is FrameBackground.Blurred ? Visibility.Visible : Visibility.Collapsed;
                FrameEdited();
            };
            swatches.Children.Add(dot);
        }
        for (var i = 0; i < FrameBackground.Gradients.Length; i++)
        {
            var stops = FrameBackground.Gradients[i];
            Swatch(new LinearGradientBrush(Color.FromRgb((byte)(stops[0].R * 255), (byte)(stops[0].G * 255), (byte)(stops[0].B * 255)),
                                           Color.FromRgb((byte)(stops[1].R * 255), (byte)(stops[1].G * 255), (byte)(stops[1].B * 255)), 45), new FrameBackground.Gradient(i));
        }
        foreach (var color in FrameBackground.Solids)
            Swatch(new SolidColorBrush(Color.FromRgb((byte)(color.R * 255), (byte)(color.G * 255), (byte)(color.B * 255))), new FrameBackground.Solid(color));
        Swatch(Brushes.White, new FrameBackground.Blurred(_frameBlurStrength), "\uE727");
        Swatch(Brushes.White, new FrameBackground.Picture(""), "\uEB9F");

        _backgroundPanel.Children.Add(UI.Row("Background", swatches));
        _backgroundPanel.Children.Add(blurRow);
        _backgroundPanel.Children.Add(UI.Row("Padding", UI.Slider(0, 600, _frame.Padding, v => { _frame = _frame with { Padding = v }; FrameEdited(); }, v => $"{Math.Round(v)} px")));
        _backgroundPanel.Children.Add(UI.Row("Corners", UI.Slider(0, 200, _frame.Corners, v => { _frame = _frame with { Corners = v }; FrameEdited(); }, v => $"{Math.Round(v)} px")));
        _backgroundPanel.Children.Add(UI.Row("Shadow", UI.Slider(0, 120, _frame.Shadow, v => { _frame = _frame with { Shadow = v }; FrameEdited(); }, v => $"{Math.Round(v)} px")));
        _backgroundPanel.Children.Add(UI.Row("Ratio", UI.Segmented(Enum.GetValues<FrameRatio>().Select(r => (r, r.Title())).ToList(), _frame.Ratio, r => { _frame = _frame with { Ratio = r }; FrameEdited(); })));
    }

    // MARK: Tool actions

    private void PickAnnotationTool(int index)
    {
        _canvas.Tool = AnnotateWindow.Tools[index].Tool;
        _annotationHint.Text = L10n.T(AnnotateWindow.Tools[index].Hint);
        for (var i = 0; i < _annotationTools.Count; i++) _annotationTools[i].Background = i == index ? Theme.Accent : Theme.ButtonFill;
        for (var i = 0; i < _annotationTools.Count; i++) ((TextBlock)_annotationTools[i].Child).Foreground = i == index ? Theme.OnAccent : Theme.Ink;
        if (AnnotateWindow.Tools[index].Tool == AnnotationTool.Image) AddAnnotationImage(null);
    }

    private void SyncAnnotationSelection()
    {
        var isText = _canvas.Selected is { Tool: AnnotationTool.Text };
        _annotationTextBox.Visibility = isText ? Visibility.Visible : Visibility.Collapsed;
        if (isText && _annotationTextBox.Text != _canvas.Selected!.Text)
        {
            _annotationTextBox.Text = _canvas.Selected.Text;
            _annotationTextBox.Focus();
        }
    }

    private void AddAnnotationImage(BitmapSource? image)
    {
        if (image == null)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.webp;*.gif;*.bmp" };
            if (dialog.ShowDialog() != true) return;
            image = new BitmapImage(new Uri(dialog.FileName));
        }
        var aspect = _canvas.Photo == null ? 1 : (double)_canvas.Photo.PixelWidth / _canvas.Photo.PixelHeight;
        var w = 0.3;
        var h = w * aspect * image.PixelHeight / Math.Max(1, image.PixelWidth);
        _canvas.Annotations.Add(new Annotation { Tool = AnnotationTool.Image, Image = image, A = new Point(0.35, 0.35), B = new Point(0.35 + w, 0.35 + h) });
        _canvas.InvalidateVisual();
    }

    private async void DetectRedactions(bool faces)
    {
        Hud.Shared.ShowMessage(faces ? "Detecting faces…" : "Detecting text…", Hud.Style.Working);
        try
        {
            using var image = await ImageEngine.LoadAsync(_file, 2400);
            var boxes = faces ? await Recognition.Faces(image) : await Recognition.TextBoxes(image);
            if (_closed) return;
            foreach (var (x, y, w, h) in boxes) _redactEditor.Add(new Rect(x / image.Width, y / image.Height, w / image.Width, h / image.Height));
            Hud.Shared.ShowMessage(boxes.Count == 0 ? (faces ? "No faces found" : "No text found") : faces ? $"Covered {boxes.Count} face{(boxes.Count == 1 ? "" : "s")}" : $"Covered {boxes.Count} text area{(boxes.Count == 1 ? "" : "s")}", Hud.Style.Success);
        }
        catch (Exception e)
        {
            Hud.Shared.ShowMessage(e.Message, Hud.Style.Failure);
        }
    }

    private void ShowCropSize()
    {
        if (_width <= 0 || _height <= 0)
        {
            _cropW.Text = "";
            _cropH.Text = "";
            return;
        }
        _updatingCropSize = true;
        _cropW.Text = Math.Round(_cropEditor.Crop.Width * _width).ToString(CultureInfo.InvariantCulture);
        _cropH.Text = Math.Round(_cropEditor.Crop.Height * _height).ToString(CultureInfo.InvariantCulture);
        _updatingCropSize = false;
    }

    private void TypedCrop()
    {
        if (_updatingCropSize || !_ready || !int.TryParse(_cropW.Text, out var pw) || !int.TryParse(_cropH.Text, out var ph) || pw <= 0 || ph <= 0) return;
        var cw = Math.Min(1, (double)pw / _width);
        var ch = Math.Min(1, (double)ph / _height);
        _cropEditor.SetCrop(new Rect(Math.Min(_cropEditor.Crop.X, 1 - cw), Math.Min(_cropEditor.Crop.Y, 1 - ch), cw, ch));
    }

    private void FrameEdited()
    {
        if (!_frameEnabled) SetFrameEnabled(true);
        SchedulePreview();
    }

    private void SetFrameEnabled(bool value)
    {
        if (_frameEnabled == value) return;
        _frameEnabled = value;
        _syncingFrame = true;
        try { _frameSwitch.IsChecked = value; }
        finally { _syncingFrame = false; }
    }

    private void ResetActiveTool()
    {
        switch (_tab)
        {
            case EditorTab.Adjust:
                _adjustments = new PhotoAdjustments();
                BuildAdjustPanel();
                SchedulePreview();
                break;
            case EditorTab.Annotate:
                _canvas.Annotations.Clear();
                _canvas.Selected = null;
                _canvas.InvalidateVisual();
                SyncAnnotationSelection();
                break;
            case EditorTab.Redact:
                _redactEditor.Boxes.Clear();
                _redactEditor.Select(null);
                _redactEditor.Draw();
                SchedulePreview();
                break;
            case EditorTab.Crop:
                _cropEditor.SetRatio(null);
                _cropEditor.SetCrop(new Rect(0, 0, 1, 1));
                _cropTouched = false;
                ShowCropSize();
                break;
            case EditorTab.Background:
                _frame = new FrameOptions();
                _frameBlurStrength = 0.5;
                _frameEnabled = false;
                BuildBackgroundPanel();
                SchedulePreview();
                break;
        }
    }

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (_tab != EditorTab.Annotate) return;
        if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control && System.Windows.Clipboard.ContainsImage())
        {
            AddAnnotationImage(System.Windows.Clipboard.GetImage());
            e.Handled = true;
        }
        if (e.Key == Key.Delete && !_annotationTextBox.IsKeyboardFocused && _canvas.Selected != null)
        {
            _canvas.Annotations.Remove(_canvas.Selected);
            _canvas.Selected = null;
            _canvas.InvalidateVisual();
            SyncAnnotationSelection();
            e.Handled = true;
        }
    }

    private void UpdateAdjustBadge()
    {
        if (_holdingOriginal) { _adjustBadgeText.Text = L10n.T("Original"); return; }
        var edited = !_adjustments.IsNeutral || _redactEditor.Boxes.Count > 0 || _canvas.Annotations.Count > 0 || _cropTouched || _frameEnabled;
        _adjustBadgeText.Text = L10n.T(edited ? "Edited" : "Original");
    }

    private void ReleaseCompare()
    {
        if (!_holdingOriginal) return;
        _holdingOriginal = false;
        _adjustStage.Source = _adjustBitmap ?? _originalBitmap;
        UpdateAdjustBadge();
        if (_adjustStage.IsMouseCaptured) _adjustStage.ReleaseMouseCapture();
    }

    // MARK: Preview

    private void ShowTab(EditorTab tab)
    {
        _tab = tab;
        _adjustStage.Visibility = tab == EditorTab.Adjust ? Visibility.Visible : Visibility.Collapsed;
        _annotateHost.Visibility = tab == EditorTab.Annotate ? Visibility.Visible : Visibility.Collapsed;
        _redactEditor.Visibility = tab == EditorTab.Redact ? Visibility.Visible : Visibility.Collapsed;
        _cropEditor.Visibility = tab == EditorTab.Crop ? Visibility.Visible : Visibility.Collapsed;
        _frameStage.Visibility = tab == EditorTab.Background ? Visibility.Visible : Visibility.Collapsed;
        _optionsScroll.Content = tab switch
        {
            EditorTab.Adjust => _adjustPanel,
            EditorTab.Annotate => _annotatePanel,
            EditorTab.Redact => _redactPanel,
            EditorTab.Crop => _cropPanel,
            _ => _backgroundPanel,
        };
        _optionsScroll.ScrollToTop();
        if (tab == EditorTab.Redact)
        {
            SyncRedactStyle();
            _annotationLayer.InvalidateVisual();
        }
    }

    private void SchedulePreview()
    {
        if (_closed) return;
        _previewVersion++;
        _previewDirty = true;
        if (!_pending.IsEnabled) _pending.Start();
    }

    /// <summary>Runs the latest preview immediately, replacing any older request still rendering.</summary>
    private void PreviewNow()
    {
        if (_closed) return;
        _previewVersion++;
        _previewDirty = true;
        _pending.Stop();
        TickPreview();
    }

    private async void TickPreview()
    {
        _pending.Stop();
        if (_closed || !_ready || _previewRendering) return;
        _previewDirty = false;
        _previewRendering = true;
        try { await RefreshPreview(); }
        finally
        {
            _previewRendering = false;
            if (_previewDirty && !_closed) _pending.Start();
        }
    }

    private async Task RefreshPreview()
    {
        if (_closed || !_ready) return;
        var preview = _preview;
        if (preview == null) return;
        var version = _previewVersion;
        var tab = _tab;
        var state = TakeSnapshot();
        var kind = tab switch
        {
            EditorTab.Annotate or EditorTab.Redact => PreviewKind.BeforeAnnotations,
            EditorTab.Crop => PreviewKind.BeforeCrop,
            _ => PreviewKind.Full,
        };
        MagickImage working;
        try { working = (MagickImage)preview.Clone(); }
        catch (ObjectDisposedException) { return; }
        try
        {
            var bitmap = await Task.Run(() => RenderPreview(kind, state, working, _previewScale));
            if (version != _previewVersion || _closed) return;
            ApplyPreview(tab, state, bitmap);
        }
        catch (Exception e)
        {
            Log.Write($"Image editor preview failed: {e.Message}");
        }
        finally
        {
            working.Dispose();
        }
    }

    private void ApplyPreview(EditorTab tab, Snapshot state, BitmapSource bitmap)
    {
        switch (tab)
        {
            case EditorTab.Adjust:
                _adjustBitmap = bitmap;
                if (!_holdingOriginal)
                {
                    _adjustStage.Source = bitmap;
                    _adjustBadgeText.Text = L10n.T(state.HasEdits ? "Edited" : "Original");
                }
                break;
            case EditorTab.Annotate:
                _canvas.Photo = bitmap;
                _canvas.InvalidateMeasure();
                _canvas.InvalidateVisual();
                break;
            case EditorTab.Redact:
                _redactEditor.Source = bitmap;
                _annotationLayer.InvalidateVisual();
                break;
            case EditorTab.Crop:
                _cropEditor.Source = bitmap;
                break;
            case EditorTab.Background:
                _frameStage.Source = bitmap;
                break;
        }
    }

    private enum PreviewKind { Full, BeforeAnnotations, BeforeCrop }

    private static BitmapSource RenderPreview(PreviewKind kind, Snapshot state, MagickImage image, double scale)
    {
        switch (kind)
        {
            case PreviewKind.BeforeAnnotations:
                state.Adjustments.Apply(image, scale);
                ApplyRedactions(image, state);
                return Pictures.ToBitmap(image);
            case PreviewKind.BeforeCrop:
                ApplyAdjustRedactAnnotate(image, state, scale);
                return Pictures.ToBitmap(image);
            default:
                ApplyAdjustRedactAnnotate(image, state, scale);
                if (state.CropTouched) ApplyCrop(image, state.Crop, null);
                if (state.FrameEnabled)
                {
                    using var framed = Frames.Render(image, state.Frame, scale);
                    return Pictures.ToBitmap(framed);
                }
                return Pictures.ToBitmap(image);
        }
    }

    private static void ApplyAdjustRedactAnnotate(MagickImage image, Snapshot state, double scale)
    {
        state.Adjustments.Apply(image, scale);
        ApplyRedactions(image, state);
        ApplyAnnotations(image, state.Annotations);
    }

    private static void ApplyRedactions(MagickImage image, Snapshot state)
    {
        if (state.Redactions.Count > 0) ImageRedaction.Apply(image, state.Redactions);
    }

    private static void ApplyAnnotations(MagickImage image, IReadOnlyList<Annotation> annotations)
    {
        if (annotations.Count == 0) return;
        var png = image.ToByteArray(MagickFormat.Png);
        var annotated = Application.Current.Dispatcher.Invoke(() => AnnotationRenderer.Render(Pictures.FromBytes(png)!, annotations));
        image.Read(annotated);
        image.ResetPage();
    }

    private static void ApplyCrop(MagickImage image, Rect rect, (int Width, int Height)? exact)
    {
        var geometry = new MagickGeometry((int)Math.Round(rect.X * image.Width), (int)Math.Round(rect.Y * image.Height),
                                          (uint)Math.Max(1, Math.Round(rect.Width * image.Width)), (uint)Math.Max(1, Math.Round(rect.Height * image.Height)));
        image.Crop(geometry);
        image.ResetPage();
        if (exact is { } size) image.Resize(new MagickGeometry((uint)size.Width, (uint)size.Height) { IgnoreAspectRatio = true });
    }

    /// <summary>Draws annotations over the redaction boxes so the Redact tab keeps every edit visible.</summary>
    private sealed class AnnotationLayer : FrameworkElement
    {
        private readonly PictureStage _stage;
        private readonly Func<IReadOnlyList<Annotation>> _marks;

        public AnnotationLayer(PictureStage stage, Func<IReadOnlyList<Annotation>> marks)
        {
            _stage = stage;
            _marks = marks;
            IsHitTestVisible = false;
            ClipToBounds = true;
            FlowDirection = FlowDirection.LeftToRight;
        }

        protected override void OnRender(DrawingContext dc)
        {
            var photo = _stage.Source;
            var marks = _marks();
            if (photo == null || marks.Count == 0) return;
            var shown = _stage.Shown;
            if (shown.Width <= 1 || shown.Height <= 1) return;
            var x = (_stage.ActualWidth - shown.Width) / 2;
            var y = (_stage.ActualHeight - shown.Height) / 2;
            dc.PushTransform(new TranslateTransform(x, y));
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, shown.Width, shown.Height)));
            AnnotationRenderer.Draw(dc, marks, shown, photo);
            dc.Pop();
            dc.Pop();
        }
    }

    // MARK: Save

    private sealed record Snapshot(
        PhotoAdjustments Adjustments,
        IReadOnlyList<ImageRedaction.Box> Redactions,
        IReadOnlyList<Annotation> Annotations,
        Rect Crop, bool CropTouched, (int Width, int Height)? ExactSize,
        FrameOptions Frame, bool FrameEnabled)
    {
        public bool HasEdits => !Adjustments.IsNeutral || Redactions.Count > 0 || Annotations.Count > 0 || CropTouched || FrameEnabled;
    }

    private Snapshot TakeSnapshot()
    {
        (int Width, int Height)? exact = null;
        if (_cropTouched && int.TryParse(_cropW.Text, out var pw) && int.TryParse(_cropH.Text, out var ph) && pw > 0 && ph > 0) exact = (pw, ph);
        return new Snapshot(
            _adjustments.Copy(),
            RedactionBoxes(),
            _canvas.Annotations.ToList(),
            _cropEditor.Crop, _cropTouched, exact,
            _frame, _frameEnabled);
    }

    private void Save()
    {
        if (!_ready || _preview == null) return;
        var state = TakeSnapshot();
        _window.Close();
        Runner.Run("Edit Image", [_file], (f, c) => SaveAsync(f[0], state, c));
    }

    private static async Task<IReadOnlyList<string>> SaveAsync(string file, Snapshot state, OperationContext context)
    {
        context.Report("Saving edited copy");
        var format = ImageOps.EditedFormat(file);
        var output = Output.PathFor(file, format.Ext, "edited");
        await Task.Run(() =>
        {
            using var image = ImageEngine.Load(file);
            state.Adjustments.Apply(image);
            var keepMetadata = true;
            if (state.Redactions.Count > 0)
            {
                ImageRedaction.Apply(image, state.Redactions);
                image.RemoveProfile("exif");
                image.RemoveProfile("xmp");
                image.RemoveProfile("iptc");
                keepMetadata = false;
            }
            ApplyAnnotations(image, state.Annotations);
            if (state.CropTouched) ApplyCrop(image, state.Crop, state.ExactSize);
            if (state.FrameEnabled)
            {
                using var framed = Frames.Render(image, state.Frame);
                ImageEngine.Save(framed, format, output, 0.92, keepMetadata);
            }
            else
            {
                ImageEngine.Save(image, format, output, 0.92, keepMetadata);
            }
        });
        return [output];
    }
}
