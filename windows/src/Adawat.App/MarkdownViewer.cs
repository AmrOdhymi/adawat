using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using Adawat.App.Documents;
using Adawat.Core;
using Microsoft.Win32;
using DocumentViewer = Adawat.App.Documents.DocumentViewer;

namespace Adawat.App;

/// <summary>
/// The read-only preview shared by the clipboard and the notepad. It shows exactly the text it was
/// given, with Markdown drawn formatted, and there is no way to open another file from it. Tabs,
/// Open and drag and drop belong to <see cref="DocumentViewer"/>.
/// </summary>
public static class MarkdownViewer
{
    public static void OpenPreview(string title, string text, Window? owner = null) =>
        new PreviewWindow(title, text, owner).Present();

    /// <summary>Kept for callers that already have a path; documents with tabs open in the viewer.</summary>
    public static void OpenFile(string path, Window? owner = null) => DocumentViewer.Present([path]);

    public static FlowDocument BuildFlowDocument(string title, string text)
    {
        if (TexFlow.LooksLikeLatex(text)) return TexFlow.FromLatex(text);
        if (LooksLikeHtml(text))
            return DocFlow.FromDoc(Adawat.Core.Documents.HtmlReader.Read(text, title));
        return MarkdownFlow.LooksLikeMarkdown(text)
            ? MarkdownFlow.FromMarkdown(text)
            : MarkdownFlow.FromPlain(text);
    }

    private static bool LooksLikeHtml(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var trimmed = text.TrimStart();
        if (trimmed.StartsWith("<!doctype html", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("<html", StringComparison.OrdinalIgnoreCase))
            return true;

        // Markdown can carry an HTML sample in a fence; it stays Markdown.
        if (MarkdownFlow.LooksLikeMarkdown(text)) return false;

        if (text.Contains("<body", StringComparison.OrdinalIgnoreCase)) return true;

        var blocks = 0;
        foreach (var tag in new[] { "<p>", "<p ", "<div", "<h1", "<h2", "<h3", "<ul", "<ol", "<table", "<blockquote" })
            if (text.Contains(tag, StringComparison.OrdinalIgnoreCase)) blocks++;
        return blocks >= 2;
    }

    public static void Export(string title, string content, Window owner)
    {
        var defaultName = string.IsNullOrWhiteSpace(title) ? "Document" : title;
        foreach (var c in Path.GetInvalidFileNameChars()) defaultName = defaultName.Replace(c, '_');

        var dialog = new SaveFileDialog
        {
            Title = L10n.T("Export Document"),
            FileName = defaultName,
            Filter = "Markdown Document (*.md)|*.md|Text Document (*.txt)|*.txt",
            DefaultExt = ".md",
        };

        bool? picked;
        using (WindowLifecycle.HoldAutoClose(owner)) picked = dialog.ShowDialog(owner);
        if (picked != true) return;

        try
        {
            File.WriteAllText(dialog.FileName, content, System.Text.Encoding.UTF8);
            Sounds.Tick();
            Hud.Shared.ShowMessage(L10n.T("Exported successfully"), Hud.Style.Success);
        }
        catch (Exception ex)
        {
            Log.Write($"Export error: {ex}");
            Hud.Shared.ShowMessage(ex.Message, Hud.Style.Failure);
        }
    }

    private sealed class PreviewWindow : ToolWindow
    {
        private readonly FlowChunksView _viewer;
        private readonly ProgressBar _loading;
        private readonly TextBlock _zoom;
        private readonly Border _findBar;
        private readonly TextBox _findBox;
        private readonly TextBlock _findStatus;
        private readonly string _heading;
        private string _source = "";
        private bool _started;
        private bool _fullyLoaded;

        public PreviewWindow(string heading, string text, Window? owner) : base($"Preview: {heading}", 880)
        {
            _heading = heading;
            ShowInTaskbar = false;
            if (owner != null) Owner = owner;

            SizeToContent = SizeToContent.Manual;
            Height = 640;
            MinWidth = 500;
            MinHeight = 360;
            MaxWidth = 1280;
            ResizeMode = ResizeMode.CanResize;
            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = 44,
                ResizeBorderThickness = new Thickness(6),
                GlassFrameThickness = new Thickness(0, 0, 0, 1),
                UseAeroCaptionButtons = false,
            });

            _viewer = new FlowChunksView([], 100);
            _viewer.PreviewKeyDown += OnViewerKeyDown;
            PreviewKeyDown += OnViewerKeyDown;

            _zoom = new TextBlock
            {
                Text = "100%",
                FontSize = 12,
                Foreground = Theme.Muted,
                VerticalAlignment = VerticalAlignment.Center,
                MinWidth = 42,
                TextAlignment = TextAlignment.Center,
            };

            var findIcon = UI.Icon("\uE721", 12);
            findIcon.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Muted");
            findIcon.Margin = new Thickness(0, 0, 8, 0);

            _findBox = new TextBox
            {
                Width = 220,
                MinHeight = 26,
                FontSize = 12.5,
                FontFamily = Theme.Font,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(0, 0, 8, 0),
            };
            _findBox.SetResourceReference(TextBox.BackgroundProperty, "Theme.Field");
            _findBox.SetResourceReference(TextBox.ForegroundProperty, "Theme.Ink");
            _findBox.SetResourceReference(TextBox.BorderBrushProperty, "Theme.LineStrong");
            _findBox.PreviewKeyDown += OnFindKeyDown;

            _findStatus = new TextBlock
            {
                Text = "",
                FontSize = 12,
                MinWidth = 80,
                MaxWidth = 180,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 6, 0),
            };
            _findStatus.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Muted");
            _findBox.TextChanged += (_, _) =>
            {
                _findStatus.Text = "";
                ClearFind();
            };

            var previousMatch = UI.IconButton("\uE70E", () => FindNext(false), "Previous match", 24);
            previousMatch.Margin = new Thickness(2, 0, 2, 0);
            var nextMatch = UI.IconButton("\uE70D", () => FindNext(true), "Next match", 24);
            nextMatch.Margin = new Thickness(2, 0, 2, 0);
            var closeFind = UI.IconButton("\uE711", CloseFind, "Close find", 24);

            var findPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            findPanel.Children.Add(findIcon);
            findPanel.Children.Add(_findBox);
            findPanel.Children.Add(_findStatus);
            findPanel.Children.Add(previousMatch);
            findPanel.Children.Add(nextMatch);
            findPanel.Children.Add(closeFind);

            _findBar = new Border
            {
                Visibility = Visibility.Collapsed,
                Padding = new Thickness(10, 6, 6, 6),
                Margin = new Thickness(0, 0, 0, 10),
                BorderThickness = new Thickness(1),
                Child = findPanel,
            }.Radius("Theme.RadiusSmall");
            _findBar.SetResourceReference(Border.BackgroundProperty, "Theme.Surface2");
            _findBar.SetResourceReference(Border.BorderBrushProperty, "Theme.Line");

            var content = new Grid();
            content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Grid.SetRow(_findBar, 0);
            Grid.SetRow(_viewer, 1);
            content.Children.Add(_findBar);
            content.Children.Add(_viewer);

            _loading = new ProgressBar
            {
                IsIndeterminate = true,
                Height = 3,
                VerticalAlignment = VerticalAlignment.Top,
                Visibility = Visibility.Visible,
            };
            Grid.SetRow(_loading, 1);
            content.Children.Add(_loading);

            Body = content;
            BuildLeading();
            Trailing(
                UI.Button("Find", ToggleFind, primary: false),
                UI.Button("Copy", Copy, primary: false),
                UI.Button("Export...", () => Export(_heading, _source, this), primary: false),
                UI.Button("Close", CloseOnce, primary: true));

            // Build the document after the window is visible: doing it in the constructor blocked
            // the caller and the pointer until a long note was fully measured and laid out.
            _source = text;
            Loaded += async (_, _) =>
            {
                if (_started) return;
                _started = true;
                await ShowTextAsync(text);
            };
        }

        private void BuildLeading()
        {
            ClearLeading();
            var rightToLeft = _viewer.RightToLeft;
            Leading(
                UI.Button("-", () => ZoomBy(-10), primary: false),
                _zoom,
                UI.Button("+", () => ZoomBy(10), primary: false),
                UI.Button(rightToLeft ? "LTR" : "RTL", ToggleDirection, primary: false));
        }

        private void ZoomBy(double delta)
        {
            _viewer.Zoom = Math.Clamp(_viewer.Zoom + delta, _viewer.MinZoom, _viewer.MaxZoom);
            _zoom.Text = $"{_viewer.Zoom:0}%";
        }

        private void ToggleDirection()
        {
            _viewer.ToggleDirection();
            BuildLeading();
        }

        private async Task ShowTextAsync(string text)
        {
            _source = text;
            ClearFind();
            _loading.Visibility = Visibility.Visible;
            _fullyLoaded = false;
            try
            {
                var chunks = await BuildChunksAsync(text);
                if (WindowLifecycle.IsClosingOrClosed(this)) return;
                _viewer.SetChunks(chunks);
                _fullyLoaded = true;
            }
            catch (Exception ex)
            {
                Log.Write($"Preview render error: {ex}");
                if (WindowLifecycle.IsClosingOrClosed(this)) return;
                _viewer.SetChunks([new FlowChunk { Text = text, Build = () => MarkdownFlow.FromPlain(text) }]);
                _fullyLoaded = true;
            }
            _viewer.Zoom = 100;
            _zoom.Text = "100%";
            _findStatus.Text = "";
            _loading.Visibility = Visibility.Collapsed;
            BuildLeading();
        }

        private async Task<IReadOnlyList<FlowChunk>> BuildChunksAsync(string text)
        {
            if (TexFlow.LooksLikeLatex(text))
                return [new FlowChunk { Text = text, Build = () => TexFlow.FromLatex(text, null, OpenTarget) }];

            if (LooksLikeHtml(text))
            {
                var doc = await Task.Run(() => Adawat.Core.Documents.HtmlReader.Read(text, _heading)).ConfigureAwait(true);
                return await Task.Run(() => DocFlow.Chunk(doc, null, OpenTarget)).ConfigureAwait(true);
            }

            return await Task.Run(() => MarkdownFlow.Chunk(text, null, OpenTarget)).ConfigureAwait(true);
        }

        private void ToggleFind()
        {
            _findBar.Visibility = Visibility.Visible;
            _findBox.Focus();
            _findBox.SelectAll();
        }

        private void CloseFind()
        {
            _findBar.Visibility = Visibility.Collapsed;
            _findStatus.Text = "";
            ClearFind();
        }

        private void FindNext(bool forward)
        {
            var query = _findBox.Text;
            if (query.Trim().Length == 0)
            {
                _viewer.ClearFind();
                _findStatus.Text = "";
                return;
            }

            if (!_fullyLoaded)
            {
                _findStatus.Text = L10n.T("Loading document...");
                return;
            }

            _findStatus.Text = _viewer.Find(query, forward) ? L10n.T("Match") : L10n.T("No matches");
        }

        private void ClearFind() => _viewer.ClearFind();

        private void OnFindKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                FindNext((Keyboard.Modifiers & ModifierKeys.Shift) == 0);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                CloseFind();
                e.Handled = true;
            }
        }

        private void OnViewerKeyDown(object sender, KeyEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0 && e.Key == Key.F)
            {
                ToggleFind();
                e.Handled = true;
            }
            else if (e.Key == Key.F3 && _findBar.Visibility == Visibility.Visible)
            {
                FindNext((Keyboard.Modifiers & ModifierKeys.Shift) == 0);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && _findBar.Visibility == Visibility.Visible)
            {
                CloseFind();
                e.Handled = true;
            }
        }

        private void Copy()
        {
            Adawat.Core.Clipboard.CopyText(_source);
            Sounds.Tick();
            Hud.Shared.ShowMessage(L10n.T("Copied to clipboard"), Hud.Style.Success);
        }

        /// <summary>Web links stay clickable; a link to another local document is ignored on purpose.</summary>
        private void OpenTarget(string url)
        {
            try
            {
                if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                    url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                {
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                Log.Write($"Preview link error: {ex}");
            }
        }
    }
}
