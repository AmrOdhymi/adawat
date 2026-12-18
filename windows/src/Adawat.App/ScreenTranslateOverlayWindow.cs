using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Adawat.Core;
using Adawat.Core.Translation;

namespace Adawat.App;

/// <summary>
/// The Translate Screen overlay. It first asks the user what to translate (whole screen, a live
/// floating box, or one selected region), then captures/reads only what that choice needs.
/// Closing the overlay simply returns to the untouched desktop: nothing on screen is modified.
/// </summary>
public sealed class ScreenTranslateOverlayWindow : Window
{
    private enum Stage { Choose, FullScreen, LiveSelect, RegionSelect, RegionBusy }

    private readonly BitmapSource _snapshot;
    private readonly Canvas _canvas;
    private readonly Canvas _boxes;
    private readonly Border _toolbar;
    private readonly Border _chooser;
    private readonly Border _notice;
    private readonly TextBlock _status;
    private readonly TextBlock _spinner;
    private readonly Button _settingsButton;
    private readonly Button _copyAllButton;
    private readonly Button _liveButton;
    private readonly Border _liveSelection;
    private readonly List<UIElement> _boxElements = [];
    private double _scaleX = 1, _scaleY = 1;
    private string _source;
    private string _target;
    private CancellationTokenSource? _cts;
    private CancellationTokenSource? _regionCts;
    private int _generation;
    private bool _ready;
    private bool _fullScreenWorking;
    private Stage _stage = Stage.Choose;
    private Stage _returnStage = Stage.Choose;
    private Point? _selectStart;
    private string? _preSelectStatus;
    private Brush? _preSelectStatusBrush;

    public ScreenTranslateOverlayWindow(BitmapSource snapshot)
    {
        _snapshot = snapshot;
        var settings = Settings.Current;
        (_source, _target) = TranslationCatalog.NormalizePair(settings.TranslationSource, settings.TranslationTarget);

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = true;
        ResizeMode = ResizeMode.NoResize;
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;
        Cursor = Cursors.Arrow;

        _canvas = new Canvas { Background = Brushes.Transparent, ClipToBounds = true };
        var bg = new Image
        {
            Source = snapshot,
            Width = SystemParameters.VirtualScreenWidth,
            Height = SystemParameters.VirtualScreenHeight,
            Stretch = Stretch.Fill,
            Opacity = 0.9,
            IsHitTestVisible = false,
        };
        _canvas.Children.Add(bg);
        _canvas.Children.Add(new System.Windows.Shapes.Rectangle
        {
            Width = SystemParameters.VirtualScreenWidth,
            Height = SystemParameters.VirtualScreenHeight,
            Fill = new SolidColorBrush(Color.FromArgb(0x30, 0, 0, 0)),
            IsHitTestVisible = false,
        });
        _boxes = new Canvas
        {
            Background = Brushes.Transparent,
            ClipToBounds = true,
            Width = SystemParameters.VirtualScreenWidth,
            Height = SystemParameters.VirtualScreenHeight,
        };
        _canvas.Children.Add(_boxes);
        _liveSelection = new Border
        {
            BorderBrush = Theme.Accent,
            BorderThickness = new Thickness(2),
            Background = new SolidColorBrush(Color.FromArgb(0x28, Theme.AccentColor.R, Theme.AccentColor.G, Theme.AccentColor.B)),
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
        }.Radius("Theme.RadiusSmall");
        _canvas.Children.Add(_liveSelection);

        // Toolbar
        _spinner = new TextBlock
        {
            Text = "\uE117", FontFamily = Theme.Icons, FontSize = 13, Foreground = Theme.Accent,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 6, 6, 6),
        };
        _status = UI.Text("Choose a mode", 11.5, FontWeights.Medium, Theme.Muted);
        _status.Margin = new Thickness(2, 6, 10, 6);
        _status.VerticalAlignment = VerticalAlignment.Center;

        static List<(string Value, string Title)> LanguageOptions(IEnumerable<TranslationLanguage> languages) =>
            languages.Select(l => (Value: l.Code, Title: $"{l.Name} ({l.Code})")).ToList();

        var sourceOptions = LanguageOptions(TranslationCatalog.SourceLanguages);
        var targetOptions = LanguageOptions(TranslationCatalog.TargetLanguages(_source));
        var updatingPickers = false;
        Button swap = null!;
        ComboBox targetPicker = null!;

        void RefreshSwap() => swap.IsEnabled = TranslationCatalog.CanSwap(_source, _target);

        void FillTargetPicker()
        {
            var fresh = LanguageOptions(TranslationCatalog.TargetLanguages(_source));
            targetOptions.Clear();
            targetOptions.AddRange(fresh);
            updatingPickers = true;
            targetPicker.Items.Clear();
            foreach (var option in fresh) targetPicker.Items.Add(L10n.T(option.Title));
            var index = fresh.FindIndex(option => option.Value == _target);
            targetPicker.SelectedIndex = index >= 0 ? index : 0;
            updatingPickers = false;
        }

        var sourcePicker = UI.Picker(sourceOptions, _source, value =>
        {
            if (updatingPickers || _source == value) return;
            (_source, _target) = TranslationCatalog.NormalizePair(value, _target);
            Settings.Current.TranslationSource = _source;
            Settings.Current.TranslationTarget = _target;
            Settings.Current.Save();
            FillTargetPicker();
            RefreshSwap();
            OnPairChanged();
        });
        sourcePicker.MinWidth = 128;
        sourcePicker.Margin = new Thickness(4, 2, 4, 2);

        swap = UI.IconButton("\uE8AB", () =>
        {
            if (!TranslationCatalog.CanSwap(_source, _target)) return;
            (_source, _target) = (_target, _source);
            Settings.Current.TranslationSource = _source;
            Settings.Current.TranslationTarget = _target;
            Settings.Current.Save();
            updatingPickers = true;
            sourcePicker.SelectedIndex = sourceOptions.FindIndex(l => l.Value == _source);
            updatingPickers = false;
            FillTargetPicker();
            RefreshSwap();
            OnPairChanged();
        }, "Swap languages", 28);
        swap.Margin = new Thickness(2, 2, 2, 2);

        targetPicker = UI.Picker(targetOptions, _target, value =>
        {
            if (updatingPickers || _target == value) return;
            var normalized = TranslationCatalog.NormalizePair(_source, value);
            _target = normalized.Target;
            Settings.Current.TranslationTarget = _target;
            Settings.Current.Save();
            RefreshSwap();
            OnPairChanged();
        });
        targetPicker.MinWidth = 128;
        targetPicker.Margin = new Thickness(4, 2, 4, 2);
        RefreshSwap();

        _settingsButton = UI.Button("Get language pack…", () =>
        {
            Close();
            SettingsWindow.Present(10);
        }, primary: true, icon: "\uE896");
        _settingsButton.Visibility = Visibility.Collapsed;
        _settingsButton.Margin = new Thickness(4, 2, 4, 2);

        _copyAllButton = UI.Button("Copy All", CopyAll, icon: "\uE8C8");
        _copyAllButton.Margin = new Thickness(4, 2, 4, 2);
        _copyAllButton.Visibility = Visibility.Collapsed;

        _liveButton = UI.Button("Live Box", OnLiveButtonClick, icon: "\uE7F4");
        _liveButton.ToolTip = L10n.T("Keep a translucent live translation box over a chosen area");
        _liveButton.Margin = new Thickness(4, 2, 4, 2);
        _liveButton.Visibility = Visibility.Collapsed;

        var close = UI.Button("Close", () =>
        {
            Close();
        }, primary: true);
        close.Margin = new Thickness(4, 2, 4, 2);

        var toolbarPanel = new StackPanel { Orientation = Orientation.Horizontal, Cursor = Cursors.Arrow };
        toolbarPanel.Children.Add(_spinner);
        toolbarPanel.Children.Add(_status);
        toolbarPanel.Children.Add(sourcePicker);
        toolbarPanel.Children.Add(swap);
        toolbarPanel.Children.Add(targetPicker);
        toolbarPanel.Children.Add(_settingsButton);
        toolbarPanel.Children.Add(_copyAllButton);
        toolbarPanel.Children.Add(_liveButton);
        toolbarPanel.Children.Add(close);

        _toolbar = new Border
        {
            Child = toolbarPanel,
            Background = Theme.Surface,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(6, 4, 6, 4),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 16, 0, 0),
            Effect = new DropShadowEffect
            {
                BlurRadius = 16, ShadowDepth = 4, Direction = 270, Opacity = 0.22, Color = Theme.ShadowColor,
            },
            FlowDirection = FlowDirection.LeftToRight,
        }.Radius("Theme.RadiusXl");

        // Mode chooser shown when Translate Screen opens; nothing is read until one option is clicked.
        _chooser = BuildChooser(StartFullScreen,
            () => BeginSelection(Stage.LiveSelect),
            () => BeginSelection(Stage.RegionSelect));

        _notice = new Border
        {
            Background = Theme.Surface,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(16, 10, 16, 10),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MaxWidth = 520,
            Visibility = Visibility.Collapsed,
            FlowDirection = FlowDirection.LeftToRight,
            Child = UI.Text("", 13, FontWeights.Medium, Theme.Ink, wrap: true),
            Effect = new DropShadowEffect
            {
                BlurRadius = 16, ShadowDepth = 4, Direction = 270, Opacity = 0.18, Color = Theme.ShadowColor,
            },
        }.Radius("Theme.RadiusMedium");

        var root = new Grid();
        root.Children.Add(_canvas);
        root.Children.Add(_toolbar);
        root.Children.Add(_chooser);
        root.Children.Add(_notice);
        Content = root;

        Loaded += (_, _) =>
        {
            _scaleX = ActualWidth / Math.Max(1, _snapshot.PixelWidth);
            _scaleY = ActualHeight / Math.Max(1, _snapshot.PixelHeight);
            _ready = true;
            EnterChooseMode();
        };

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                HandleBack();
                e.Handled = true;
            }
        };
        MouseRightButtonUp += (_, e) =>
        {
            HandleBack();
            e.Handled = true;
        };
        PreviewMouseLeftButtonDown += OnSelectPreviewMouseDown;
        PreviewMouseMove += OnSelectPreviewMouseMove;
        PreviewMouseLeftButtonUp += OnSelectPreviewMouseUp;
        Closed += (_, _) =>
        {
            try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
            try { _regionCts?.Cancel(); } catch (ObjectDisposedException) { }
        };
    }

    private static Border BuildChooser(Action fullScreen, Action liveBox, Action selectRegion)
    {
        var chooseFull = UI.Button("Full Screen", fullScreen, icon: "\uE774");
        chooseFull.HorizontalAlignment = HorizontalAlignment.Stretch;
        chooseFull.MinHeight = 38;
        chooseFull.Margin = new Thickness(0, 8, 0, 0);
        var chooseLive = UI.Button("Live Box", liveBox, icon: "\uE7F4");
        chooseLive.HorizontalAlignment = HorizontalAlignment.Stretch;
        chooseLive.MinHeight = 38;
        chooseLive.Margin = new Thickness(0, 8, 0, 0);
        var chooseRegion = UI.Button("Select Region", selectRegion, icon: Catalog.Icons.TextScan);
        chooseRegion.HorizontalAlignment = HorizontalAlignment.Stretch;
        chooseRegion.MinHeight = 38;
        chooseRegion.Margin = new Thickness(0, 8, 0, 0);
        var chooserPanel = new StackPanel { Width = 260 };
        chooserPanel.Children.Add(UI.Text("Translate Screen", 15, FontWeights.SemiBold, Theme.Ink));
        chooserPanel.Children.Add(chooseFull);
        chooserPanel.Children.Add(chooseLive);
        chooserPanel.Children.Add(chooseRegion);
        return new Border
        {
            Child = chooserPanel,
            Background = Theme.Surface,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(18, 16, 18, 18),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed,
            Effect = new DropShadowEffect
            {
                BlurRadius = 18, ShadowDepth = 5, Direction = 270, Opacity = 0.24, Color = Theme.ShadowColor,
            },
            FlowDirection = FlowDirection.LeftToRight,
        }.Radius("Theme.RadiusMedium");
    }

    /// <summary>Renders the mode chooser card for snapshot checks.</summary>
    internal static FrameworkElement PreviewChooser()
    {
        var chooser = BuildChooser(() => { }, () => { }, () => { });
        chooser.Visibility = Visibility.Visible;
        chooser.HorizontalAlignment = HorizontalAlignment.Left;
        chooser.VerticalAlignment = VerticalAlignment.Top;
        chooser.Margin = new Thickness(10);
        return chooser;
    }

    private void HandleBack()
    {
        if (_stage is Stage.LiveSelect or Stage.RegionSelect)
        {
            CancelSelection();
            return;
        }
        if (_stage == Stage.RegionBusy)
        {
            try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
            try { _regionCts?.Cancel(); } catch (ObjectDisposedException) { }
            Close();
            return;
        }
        Close();
    }

    private void EnterChooseMode()
    {
        if (!_ready) return;
        _stage = Stage.Choose;
        _returnStage = Stage.Choose;
        _selectStart = null;
        if (IsMouseCaptured) ReleaseMouseCapture();
        ClearBoxes();
        _liveSelection.Visibility = Visibility.Collapsed;
        _boxes.IsHitTestVisible = false;
        _chooser.Visibility = Visibility.Visible;
        _spinner.Visibility = Visibility.Collapsed;
        _settingsButton.Visibility = Visibility.Collapsed;
        _copyAllButton.Visibility = Visibility.Collapsed;
        _liveButton.Visibility = Visibility.Collapsed;
        _notice.Visibility = Visibility.Collapsed;
        Cursor = Cursors.Arrow;
        SetStatus("Choose a mode", Theme.Muted);
    }

    private void OnPairChanged()
    {
        if (!_ready) return;
        if (_stage == Stage.FullScreen)
        {
            _notice.Visibility = Visibility.Collapsed;
            _settingsButton.Visibility = Visibility.Collapsed;
            _ = RunAsync();
            return;
        }
        if (_stage == Stage.Choose)
        {
            _notice.Visibility = Visibility.Collapsed;
            _chooser.Visibility = Visibility.Visible;
            _settingsButton.Visibility = Visibility.Collapsed;
            _spinner.Visibility = Visibility.Collapsed;
            SetStatus("Choose a mode", Theme.Muted);
        }
        else if (_stage == Stage.LiveSelect)
        {
            SetStatus("Drag over the area to translate live · Esc to cancel", Theme.Ink);
        }
        else if (_stage == Stage.RegionSelect)
        {
            SetStatus("Drag over the area to translate · Esc to cancel", Theme.Ink);
        }
    }

    private bool EnsurePack(string usage = "screen translation")
    {
        var pack = TranslationCatalog.Find(_source, _target);
        if (pack == null)
        {
            ShowNotice($"There is no offline language pack for {TranslationCatalog.Name(_source)} → {TranslationCatalog.Name(_target)}. Choose a different pair or swap the languages.");
            SetStatus("No pack for this pair", Theme.Danger);
            _spinner.Visibility = Visibility.Collapsed;
            _settingsButton.Visibility = Visibility.Collapsed;
            return false;
        }
        if (!TranslationRuntime.Packs.IsInstalled(pack.Id))
        {
            ShowNotice($"The {pack.Title} language pack is not installed yet. Download it once in Settings → Translation, then {usage} works offline.");
            SetStatus("Language pack not installed", Theme.Danger);
            _settingsButton.Visibility = Visibility.Visible;
            _spinner.Visibility = Visibility.Collapsed;
            return false;
        }
        return true;
    }

    private void StartFullScreen()
    {
        if (!_ready || _stage != Stage.Choose) return;
        if (!EnsurePack()) return;
        _stage = Stage.FullScreen;
        _chooser.Visibility = Visibility.Collapsed;
        _notice.Visibility = Visibility.Collapsed;
        _settingsButton.Visibility = Visibility.Collapsed;
        _copyAllButton.Visibility = Visibility.Visible;
        _liveButton.Visibility = Visibility.Visible;
        _boxes.IsHitTestVisible = true;
        Cursor = Cursors.Arrow;
        UpdateLiveButton();
        _ = RunAsync();
    }

    private void BeginSelection(Stage selectionStage)
    {
        if (!_ready) return;
        if (_stage is Stage.LiveSelect or Stage.RegionSelect or Stage.RegionBusy) return;
        var previous = _stage;
        if (previous != Stage.Choose && previous != Stage.FullScreen) return;
        if (!EnsurePack(selectionStage == Stage.LiveSelect ? "the live box" : "selected-area translation")) return;
        // A full-screen OCR/translation that is still running must not keep updating the status
        // or drawing boxes while the user is dragging out a selection.
        if (previous == Stage.FullScreen && _fullScreenWorking)
        {
            _fullScreenWorking = false;
            _generation++;
            try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
        }
        _returnStage = previous;
        _stage = selectionStage;
        _selectStart = null;
        _preSelectStatus = _status.Text;
        _preSelectStatusBrush = _status.Foreground;
        _chooser.Visibility = Visibility.Collapsed;
        _notice.Visibility = Visibility.Collapsed;
        _settingsButton.Visibility = Visibility.Collapsed;
        _liveSelection.Visibility = Visibility.Collapsed;
        _boxes.IsHitTestVisible = false;
        _spinner.Visibility = Visibility.Collapsed;
        _copyAllButton.Visibility = previous == Stage.FullScreen ? Visibility.Visible : Visibility.Collapsed;
        _liveButton.Visibility = selectionStage == Stage.LiveSelect ? Visibility.Visible : Visibility.Collapsed;
        UpdateLiveButton();
        Cursor = Cursors.Cross;
        SetStatus(selectionStage == Stage.LiveSelect
            ? "Drag over the area to translate live · Esc to cancel"
            : "Drag over the area to translate · Esc to cancel", Theme.Ink);
    }

    private void CancelSelection()
    {
        if (_stage is not (Stage.LiveSelect or Stage.RegionSelect)) return;
        _stage = Stage.Choose;
        _selectStart = null;
        if (IsMouseCaptured) ReleaseMouseCapture();
        _liveSelection.Visibility = Visibility.Collapsed;
        if (_returnStage == Stage.FullScreen)
        {
            _stage = Stage.FullScreen;
            _chooser.Visibility = Visibility.Collapsed;
            _boxes.IsHitTestVisible = true;
            _copyAllButton.Visibility = Visibility.Visible;
            _liveButton.Visibility = Visibility.Visible;
            Cursor = Cursors.Arrow;
            UpdateLiveButton();
            if (_preSelectStatus is not null)
            {
                _status.Text = _preSelectStatus;
                if (_preSelectStatusBrush is not null) _status.Foreground = _preSelectStatusBrush;
            }
            _preSelectStatus = null;
            _preSelectStatusBrush = null;
            if (!_fullScreenWorking && _boxElements.Count == 0) _ = RunAsync();
        }
        else
        {
            _preSelectStatus = null;
            _preSelectStatusBrush = null;
            EnterChooseMode();
        }
    }

    private void OnLiveButtonClick()
    {
        if (_stage == Stage.LiveSelect)
        {
            CancelSelection();
            return;
        }
        if (_stage == Stage.FullScreen) BeginSelection(Stage.LiveSelect);
    }

    private void UpdateLiveButton()
    {
        if (_liveButton.Content is StackPanel panel &&
            panel.Children.OfType<TextBlock>().LastOrDefault() is { } label)
        {
            label.Text = L10n.T(_stage == Stage.LiveSelect ? "Cancel" : "Live Box");
        }
    }

    private async Task RunAsync()
    {
        if (!_ready || _stage != Stage.FullScreen) return;
        var generation = ++_generation;
        _fullScreenWorking = true;
        try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        ClearBoxes();
        _notice.Visibility = Visibility.Collapsed;
        _settingsButton.Visibility = Visibility.Collapsed;
        _boxes.IsHitTestVisible = true;

        var pack = TranslationCatalog.Find(_source, _target);
        if (pack == null)
        {
            ShowNotice($"There is no offline language pack for {TranslationCatalog.Name(_source)} → {TranslationCatalog.Name(_target)}. Choose a different pair or swap the languages.");
            SetStatus("No pack for this pair", Theme.Danger);
            _spinner.Visibility = Visibility.Collapsed;
            return;
        }
        if (!TranslationRuntime.Packs.IsInstalled(pack.Id))
        {
            ShowNotice($"The {pack.Title} language pack is not installed yet. Download it once in Settings → Translation, then screen translation works offline.");
            SetStatus("Language pack not installed", Theme.Danger);
            _settingsButton.Visibility = Visibility.Visible;
            _spinner.Visibility = Visibility.Collapsed;
            return;
        }

        _spinner.Visibility = Visibility.Visible;
        SetStatus("Reading text on screen…", Theme.Ink);
        try
        {
            var ocrLanguage = ResolveOcrLanguage(_source);
            var regions = await ScreenTextExtractor.ExtractAsync(_snapshot, ocrLanguage, token);
            if (generation != _generation) return;
            if (regions.Count == 0)
            {
                SetStatus("No text found on screen", Theme.Muted);
                _spinner.Visibility = Visibility.Collapsed;
                ShowNotice("No readable text was found on screen. Try a clearer view or choose the source language that matches the text.");
                return;
            }

            var progress = new Progress<int>(count =>
            {
                if (generation == _generation)
                    SetStatus($"Translating offline… {count} of {regions.Count}", Theme.Ink);
            });
            IReadOnlyList<string> translations;
            try
            {
                translations = await TranslationRuntime.Shared.TranslateBatchAsync(
                    regions.Select(region => region.Text).ToList(), _source, _target, progress, token);
            }
            catch (TranslationPackMissingException)
            {
                ShowNotice($"The {pack.Title} language pack was removed. Download it again in Settings → Translation.");
                SetStatus("Language pack not installed", Theme.Danger);
                _settingsButton.Visibility = Visibility.Visible;
                return;
            }
            if (generation != _generation) return;

            var done = 0;
            for (var i = 0; i < regions.Count; i++)
            {
                var translated = translations[i];
                if (string.IsNullOrWhiteSpace(translated)) continue;
                AddTranslationBox(regions[i], translated, regions[i].Text);
                done++;
            }
            SetStatus($"Translated {done} line{(done == 1 ? "" : "s")} offline · click a line to copy it", Theme.Ink);
        }
        catch (OperationCanceledException)
        {
            if (generation == _generation) SetStatus("Translation cancelled", Theme.Muted);
        }
        catch (Exception ex)
        {
            Log.Write($"screen translation failed: {ex}");
            if (generation == _generation)
            {
                SetStatus("Screen translation failed", Theme.Danger);
                ShowNotice(ex.Message);
            }
        }
        finally
        {
            if (generation == _generation)
            {
                _spinner.Visibility = Visibility.Collapsed;
                _fullScreenWorking = false;
            }
        }
    }

    private string ResolveOcrLanguage(string source)
    {
        try
        {
            var installed = ScreenTextExtractor.GetInstalledLanguages();
            return installed.Any(l => l.Tag.StartsWith(source, StringComparison.OrdinalIgnoreCase)) ? source : "auto";
        }
        catch
        {
            return "auto";
        }
    }

    private void AddTranslationBox(ScreenTextExtractor.TextRegion region, string translated, string original)
    {
        var left = region.Bounds.X * _scaleX;
        var top = region.Bounds.Y * _scaleY;
        var width = Math.Max(region.Bounds.Width * _scaleX, 60);
        var height = Math.Max(region.Bounds.Height * _scaleY, 18);
        var rtl = TranslationCatalog.IsRtl(_target);

        var text = new TextBlock
        {
            Text = translated,
            FontFamily = Theme.Font,
            FontSize = Math.Clamp(height * 0.62, 11, 22),
            FontWeight = FontWeights.Medium,
            Foreground = Theme.Ink,
            TextWrapping = TextWrapping.Wrap,
            FlowDirection = rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
            TextAlignment = TextAlignment.Left,
            LineHeight = Math.Clamp(height * 0.82, 14, 28),
        };
        var box = new Border
        {
            Child = text,
            Width = width,
            MinHeight = height,
            MaxHeight = 220,
            Padding = new Thickness(4, 2, 4, 2),
            Background = Theme.Surface,
            BorderBrush = Theme.Accent,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3),
            ToolTip = original,
            Cursor = Cursors.Hand,
            Effect = new DropShadowEffect
            {
                BlurRadius = 6, ShadowDepth = 1, Direction = 270, Opacity = 0.18, Color = Theme.ShadowColor,
            },
            Tag = translated,
        };
        box.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            Adawat.Core.Clipboard.CopyText((string)box.Tag);
            Sounds.Tick();
            SetStatus("Line copied to clipboard", Theme.Accent);
        };
        Canvas.SetLeft(box, left);
        Canvas.SetTop(box, top);
        _boxes.Children.Add(box);
        _boxElements.Add(box);
    }

    private void OnSelectPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!_ready || _stage is not (Stage.LiveSelect or Stage.RegionSelect) || e.ChangedButton != MouseButton.Left) return;
        if (IsInsideToolbar(e.OriginalSource as DependencyObject)) return;
        var pos = e.GetPosition(_canvas);
        _notice.Visibility = Visibility.Collapsed;
        _settingsButton.Visibility = Visibility.Collapsed;
        _selectStart = pos;
        UpdateSelection(pos, pos);
        _liveSelection.Visibility = Visibility.Visible;
        CaptureMouse();
        e.Handled = true;
    }

    private void OnSelectPreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_stage is not (Stage.LiveSelect or Stage.RegionSelect) || _selectStart is not { } start) return;
        UpdateSelection(start, e.GetPosition(_canvas));
        e.Handled = true;
    }

    private void OnSelectPreviewMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_stage is not (Stage.LiveSelect or Stage.RegionSelect) || _selectStart is not { } start) return;
        if (IsMouseCaptured) ReleaseMouseCapture();
        _selectStart = null;
        var pos = e.GetPosition(_canvas);
        e.Handled = true;
        var rect = SelectionRect(start, pos);
        var live = _stage == Stage.LiveSelect;
        var minimumWidth = live ? 140 : 30;
        var minimumHeight = live ? 64 : 20;
        if (rect.Width >= minimumWidth && rect.Height >= minimumHeight)
        {
            if (live) FinishLiveSelection(rect);
            else FinishRegionSelection(rect);
        }
        else
        {
            _liveSelection.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateSelection(Point a, Point b)
    {
        var rect = SelectionRect(a, b);
        Canvas.SetLeft(_liveSelection, rect.X);
        Canvas.SetTop(_liveSelection, rect.Y);
        _liveSelection.Width = rect.Width;
        _liveSelection.Height = rect.Height;
    }

    private Rect SelectionRect(Point a, Point b)
    {
        var x = Math.Clamp(Math.Min(a.X, b.X), 0, Math.Max(0, ActualWidth));
        var y = Math.Clamp(Math.Min(a.Y, b.Y), 0, Math.Max(0, ActualHeight));
        var right = Math.Clamp(Math.Max(a.X, b.X), 0, Math.Max(0, ActualWidth));
        var bottom = Math.Clamp(Math.Max(a.Y, b.Y), 0, Math.Max(0, ActualHeight));
        return new Rect(x, y, right - x, bottom - y);
    }

    private bool IsInsideToolbar(DependencyObject? source)
    {
        while (source != null)
        {
            if (ReferenceEquals(source, _toolbar)) return true;
            source = source switch
            {
                Visual => VisualTreeHelper.GetParent(source),
                FrameworkContentElement content => content.Parent,
                _ => null,
            };
        }
        return false;
    }

    private Int32Rect SelectionToSnapshotPixels(Rect rect)
    {
        var px = Math.Clamp((int)Math.Round(rect.X * (_snapshot.PixelWidth / Math.Max(1.0, ActualWidth))), 0, Math.Max(0, _snapshot.PixelWidth - 1));
        var py = Math.Clamp((int)Math.Round(rect.Y * (_snapshot.PixelHeight / Math.Max(1.0, ActualHeight))), 0, Math.Max(0, _snapshot.PixelHeight - 1));
        var pw = Math.Clamp((int)Math.Round(rect.Width * (_snapshot.PixelWidth / Math.Max(1.0, ActualWidth))), 1, _snapshot.PixelWidth - px);
        var ph = Math.Clamp((int)Math.Round(rect.Height * (_snapshot.PixelHeight / Math.Max(1.0, ActualHeight))), 1, _snapshot.PixelHeight - py);
        return new Int32Rect(px, py, pw, ph);
    }

    private void FinishLiveSelection(Rect rect)
    {
        var pack = TranslationCatalog.Find(_source, _target);
        if (pack == null || !TranslationRuntime.Packs.IsInstalled(pack.Id))
        {
            CancelSelection();
            EnsurePack("the live box");
            return;
        }

        var left = Native.GetSystemMetrics(Native.SM_XVIRTUALSCREEN);
        var top = Native.GetSystemMetrics(Native.SM_YVIRTUALSCREEN);
        var crop = SelectionToSnapshotPixels(rect);

        var bounds = new Int32Rect(left + crop.X, top + crop.Y, crop.Width, crop.Height);
        var dipBounds = new Rect(
            SystemParameters.VirtualScreenLeft + rect.X,
            SystemParameters.VirtualScreenTop + rect.Y,
            rect.Width,
            rect.Height);
        var source = _source;
        var target = _target;
        var ocrLanguage = ResolveOcrLanguage(source);

        _stage = Stage.Choose;
        _selectStart = null;
        if (IsMouseCaptured) ReleaseMouseCapture();
        _liveSelection.Visibility = Visibility.Collapsed;
        Close();
        var live = new LiveTranslateBoxWindow(bounds, dipBounds, source, target, ocrLanguage);
        live.Show();
    }

    private void FinishRegionSelection(Rect rect)
    {
        var pack = TranslationCatalog.Find(_source, _target);
        if (pack == null || !TranslationRuntime.Packs.IsInstalled(pack.Id))
        {
            CancelSelection();
            EnsurePack("selected-area translation");
            return;
        }

        var crop = SelectionToSnapshotPixels(rect);
        var source = _source;
        var target = _target;
        var ocrLanguage = ResolveOcrLanguage(source);

        _stage = Stage.RegionBusy;
        if (IsMouseCaptured) ReleaseMouseCapture();
        _selectStart = null;
        Cursor = Cursors.Arrow;
        _notice.Visibility = Visibility.Collapsed;
        _settingsButton.Visibility = Visibility.Collapsed;
        _copyAllButton.Visibility = Visibility.Collapsed;
        _liveButton.Visibility = Visibility.Collapsed;
        _chooser.Visibility = Visibility.Collapsed;
        _spinner.Visibility = Visibility.Visible;
        SetStatus("Reading selected area…", Theme.Ink);

        try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
        _fullScreenWorking = false;
        try { _regionCts?.Cancel(); } catch (ObjectDisposedException) { }
        _regionCts?.Dispose();
        _regionCts = new CancellationTokenSource();
        var generation = ++_generation;
        var token = _regionCts.Token;
        _ = TranslateRegionAsync(generation, token, rect, crop, source, target, ocrLanguage);
    }

    private async Task TranslateRegionAsync(int generation, CancellationToken token, Rect dipRect, Int32Rect crop,
        string source, string target, string ocrLanguage)
    {
        try
        {
            var cropped = new CroppedBitmap(_snapshot, crop);
            cropped.Freeze();
            var regions = await ScreenTextExtractor.ExtractAsync(cropped, ocrLanguage, token);
            if (generation != _generation) return;
            var blocks = ScreenTextExtractor.GroupIntoParagraphs(regions, TranslationCatalog.IsRtl(source));
            if (blocks.Count == 0)
            {
                if (generation == _generation)
                {
                    ShowNotice("No readable text was found in the selected area.");
                    ReturnToRegionSelect();
                }
                return;
            }

            SetStatus("Translating selected area…", Theme.Ink);
            var translations = await TranslationRuntime.Shared.TranslateBatchAsync(blocks, source, target, null, token);
            if (generation != _generation) return;
            var lines = translations.Where(line => !string.IsNullOrWhiteSpace(line)).ToList();
            if (lines.Count == 0)
            {
                ShowNotice("No readable text was found in the selected area.");
                ReturnToRegionSelect();
                return;
            }

            var translated = string.Join(Environment.NewLine + Environment.NewLine, lines);
            var anchor = new Rect(
                SystemParameters.VirtualScreenLeft + dipRect.X,
                SystemParameters.VirtualScreenTop + dipRect.Y,
                dipRect.Width,
                dipRect.Height);
            _stage = Stage.Choose;
            _selectStart = null;
            Close();
            RegionTranslateWindow.ShowResult(translated, source, target, anchor);
        }
        catch (OperationCanceledException)
        {
        }
        catch (TranslationPackMissingException)
        {
            if (generation == _generation)
            {
                ShowNotice("The language pack was removed. Download it again in Settings → Translation.");
                _settingsButton.Visibility = Visibility.Visible;
                ReturnToRegionSelect();
            }
        }
        catch (Exception ex)
        {
            Log.Write($"region translation failed: {ex}");
            if (generation == _generation)
            {
                ShowNotice(ex.Message);
                ReturnToRegionSelect();
            }
        }
        finally
        {
            if (generation == _generation) _spinner.Visibility = Visibility.Collapsed;
        }
    }

    private void ReturnToRegionSelect()
    {
        if (!_ready || !IsLoaded) return;
        _stage = Stage.RegionSelect;
        _selectStart = null;
        _liveSelection.Visibility = Visibility.Collapsed;
        _boxes.IsHitTestVisible = false;
        _chooser.Visibility = Visibility.Collapsed;
        _copyAllButton.Visibility = Visibility.Collapsed;
        _liveButton.Visibility = Visibility.Collapsed;
        _spinner.Visibility = Visibility.Collapsed;
        Cursor = Cursors.Cross;
        SetStatus("Drag over the area to translate · Esc to cancel", Theme.Ink);
    }

    private void ClearBoxes()
    {
        foreach (var element in _boxElements) _boxes.Children.Remove(element);
        _boxElements.Clear();
    }

    private void ShowNotice(string message)
    {
        if (_notice.Child is TextBlock text) text.Text = L10n.T(message);
        // Keep the pack notice from covering the mode buttons: once the toolbar or the chosen
        // language changes, the chooser returns.
        if (_stage == Stage.Choose) _chooser.Visibility = Visibility.Collapsed;
        _notice.Visibility = Visibility.Visible;
    }

    private void SetStatus(string text, Brush? color = null)
    {
        _status.Text = L10n.T(text);
        _status.Foreground = color ?? Theme.Ink;
    }

    private void CopyAll()
    {
        var lines = _boxElements.OfType<Border>().Select(b => b.Tag as string).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        if (lines.Count == 0) return;
        Adawat.Core.Clipboard.CopyText(string.Join(Environment.NewLine, lines));
        Sounds.Tick();
        SetStatus($"Copied {lines.Count} translated line{(lines.Count == 1 ? "" : "s")}", Theme.Accent);
    }

    /// <summary>Captures the screen and opens the translation overlay. Called from the Quick Wheel.</summary>
    public static void Launch()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Wheel.QuickWheel.Close();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                var snapshot = ScreenCapture.CaptureVirtualScreen();
                if (snapshot == null)
                {
                    Hud.Shared.ShowMessage(L10n.T("Could not capture screen"), Hud.Style.Failure);
                    return;
                }
                var overlay = new ScreenTranslateOverlayWindow(snapshot);
                overlay.Show();
                overlay.Activate();
            };
            timer.Start();
        });
    }
}
