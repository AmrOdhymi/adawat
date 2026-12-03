using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Adawat.Core;

namespace Adawat.App.Documents;

/// <summary>
/// One slice of a long document. The text is used only to skip slices that cannot hold a search
/// term; <see cref="Build"/> runs on the UI thread the first time the slice scrolls into view.
/// </summary>
internal sealed class FlowChunk
{
    public required string Text { get; init; }
    public required Func<FlowDocument> Build { get; init; }

    private string? _search;

    /// <summary>Letters and digits only, used to skip slices during a search. Markdown markers
    /// between words ("**bold**") disappear, so a query still matches the rendered sentence.</summary>
    public string SearchText => _search ??= FlowChunksView.Letters(Text);
}

/// <summary>
/// A read-only reader for long text. Instead of measuring one huge <see cref="FlowDocument"/> on the
/// UI thread (which freezes for seconds on a large file), it keeps a virtualized list of small
/// documents and builds only the slices around the viewport. Scrolling, zooming and opening are then
/// bounded by the size of a slice, not of the whole file.
/// </summary>
internal sealed class FlowChunksView : Grid
{
    private const double MinZoomValue = 60;
    private const double MaxZoomValue = 250;

    private readonly ItemsControl _items;
    private readonly List<FlowChunk> _chunks = new();
    private readonly Dictionary<FlowChunk, int> _chunkIndex = new();
    private readonly List<double> _chunkStarts = new();
    private double _totalChars;
    private ScrollViewer? _scroller;
    private double _zoom = 100;
    private bool _rightToLeft;
    private int _foundChunk = -1;
    private int _foundLocal = -1;
    private string _foundQuery = "";
    private bool _hasFound;
    private TextRange? _foundRange;

    public FlowChunksView(IReadOnlyList<FlowChunk> chunks, double zoom = 100, bool rightToLeft = false)
    {
        _zoom = Math.Clamp(zoom, MinZoomValue, MaxZoomValue);
        _rightToLeft = rightToLeft;

        Background = Brushes.Transparent;

        var panel = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
        panel.SetValue(VirtualizingPanel.IsVirtualizingProperty, true);
        panel.SetValue(VirtualizingPanel.VirtualizationModeProperty, VirtualizationMode.Recycling);
        panel.SetValue(VirtualizingPanel.ScrollUnitProperty, ScrollUnit.Pixel);

        var template = new DataTemplate();
        var host = new FrameworkElementFactory(typeof(ChunkHost));
        host.SetBinding(ChunkHost.ChunkProperty, new System.Windows.Data.Binding());
        template.VisualTree = host;

        _items = new ItemsControl
        {
            Focusable = false,
            ItemTemplate = template,
            ItemsPanel = new ItemsPanelTemplate(panel),
            Template = new ControlTemplate(typeof(ItemsControl)) { VisualTree = ScrollerTemplate() },
        };

        Children.Add(_items);
        VirtualizingPanel.SetIsVirtualizing(_items, true);
        VirtualizingPanel.SetVirtualizationMode(_items, VirtualizationMode.Recycling);
        VirtualizingPanel.SetScrollUnit(_items, ScrollUnit.Pixel);
        PreviewMouseWheel += OnWheel;
        SetChunks(chunks);
    }

    /// <summary>Replaces the content after it has been parsed in the background.</summary>
    public void SetChunks(IReadOnlyList<FlowChunk> chunks)
    {
        ClearFind();
        _hasFound = false;
        _foundChunk = -1;
        _foundLocal = -1;
        _foundQuery = "";

        _chunks.Clear();
        if (chunks.Count > 0) _chunks.AddRange(chunks);
        else _chunks.Add(new FlowChunk { Text = "", Build = () => { var d = FlowKit.NewDocument(false); d.Blocks.Add(FlowKit.Note("Nothing to show.")); return d; } });

        // Character offsets let a search jump near a slice without asking the panel to measure
        // every slice before it (which would rebuild the whole document).
        _chunkIndex.Clear();
        _chunkStarts.Clear();
        _totalChars = 0;
        for (var i = 0; i < _chunks.Count; i++)
        {
            _chunkIndex[_chunks[i]] = i;
            _chunkStarts.Add(_totalChars);
            _totalChars += Math.Max(1, _chunks[i].Text.Length);
        }

        _items.ItemsSource = null;
        _items.ItemsSource = _chunks;
        if (Scroller() is { } scroller) scroller.ScrollToTop();
    }

    public double Zoom
    {
        get => _zoom;
        set
        {
            var next = Math.Clamp(value, MinZoomValue, MaxZoomValue);
            if (Math.Abs(next - _zoom) < 0.01) return;
            var ratio = ScrollRatio();
            _zoom = next;
            foreach (var host in Hosts()) host.Zoom = _zoom;
            _ = Dispatcher.BeginInvoke(new Action(() => ScrollToRatio(ratio)), DispatcherPriority.Loaded);
        }
    }

    public double MinZoom => MinZoomValue;

    public double MaxZoom => MaxZoomValue;

    public bool RightToLeft => _rightToLeft;

    public void ToggleDirection()
    {
        _rightToLeft = !_rightToLeft;
        foreach (var host in Hosts()) host.ApplyDirection(_rightToLeft);
    }

    public ScrollViewer? Scroller()
    {
        EnsureScroller();
        return _scroller;
    }

    public double ScrollRatio()
    {
        if (Scroller() is not { } scroller || scroller.ScrollableHeight <= 0) return 0;
        return scroller.VerticalOffset / scroller.ScrollableHeight;
    }

    public void ScrollToRatio(double ratio)
    {
        if (Scroller() is not { } scroller) return;
        scroller.ScrollToVerticalOffset(Math.Clamp(ratio, 0, 1) * Math.Max(0, scroller.ScrollableHeight));
    }

    /// <summary>Selects the next or previous occurrence of <paramref name="query"/>.</summary>
    public bool Find(string query, bool forward)
    {
        if (query.Length == 0) return false;
        ClearFind();

        if (!string.Equals(_foundQuery, query, StringComparison.Ordinal))
        {
            _foundQuery = query;
            _hasFound = false;
            _foundChunk = -1;
            _foundLocal = -1;
        }

        var count = _chunks.Count;
        var start = _hasFound ? _foundChunk : (forward ? 0 : count - 1);
        for (var step = 0; step < count; step++)
        {
            var index = forward
                ? ((start + step) % count + count) % count
                : ((start - step) % count + count) % count;
            if (!CouldContain(_chunks[index], query)) continue;

            if (!Reveal(index)) continue;
            var host = HostFor(index);
            if (host == null) continue;

            var from = 0;
            if (index == _foundChunk && _hasFound)
                from = forward ? _foundLocal + query.Length : _foundLocal - 1;
            else if (!forward)
                from = int.MaxValue;

            if (!host.Find(query, from, forward, out var range)) continue;

            _foundRange = range;
            _foundChunk = index;
            _foundLocal = host.LastFoundOffset;
            _hasFound = true;
            ScrollToRange(host, range);
            return true;
        }

        _hasFound = false;
        _foundChunk = -1;
        _foundLocal = -1;
        return false;
    }

    public void ClearFind()
    {
        if (_foundRange == null) return;
        try { _foundRange.ApplyPropertyValue(TextElement.BackgroundProperty, Brushes.Transparent); }
        catch { }
        _foundRange = null;
    }

    public void RefreshTheme()
    {
        foreach (var host in Hosts()) host.ApplyFontFamily();
    }

    /// <summary>Searching the source skips slices with Markdown markers in the way, so both the
    /// slice and the query are reduced to letters and digits before comparing.</summary>
    private static bool CouldContain(FlowChunk chunk, string query)
    {
        var needle = Letters(query);
        return needle.Length == 0 || chunk.SearchText.Contains(needle, StringComparison.Ordinal);
    }

    internal static string Letters(string value)
    {
        var builder = new System.Text.StringBuilder(value.Length);
        foreach (var c in value)
            if (char.IsLetterOrDigit(c)) builder.Append(char.ToLowerInvariant(c));
        return builder.ToString();
    }

    private ScrollViewer? EnsureScroller()
    {
        if (_scroller != null) return _scroller;
        _items.ApplyTemplate();
        _scroller = _items.Template?.FindName("PART_Scroller", _items) as ScrollViewer;
        return _scroller;
    }

    /// <summary>
    /// Brings a slice near the viewport by estimating its pixel offset from the character offset,
    /// then nudging until the virtualizing panel has realized it. Unlike the panel's own
    /// "bring index into view", this never measures the slices that come before it.
    /// </summary>
    private bool Reveal(int index)
    {
        if (HostFor(index) != null) return true;
        if (EnsureScroller() is not { } scroller) return false;

        var ratio = _totalChars > 0 ? _chunkStarts[index] / _totalChars : 0;
        ScrollToRatio(ratio);
        _items.UpdateLayout();

        for (var attempt = 0; attempt < 16; attempt++)
        {
            if (HostFor(index) != null) return true;

            var (first, last) = RealizedRange();
            if (last < 0) return false;

            var average = Math.Max(1, scroller.ExtentHeight / _chunks.Count);
            var missing = index < first ? index - first : index - last;
            var offset = scroller.VerticalOffset + missing * average;
            scroller.ScrollToVerticalOffset(Math.Clamp(offset, 0, scroller.ScrollableHeight));
            _items.UpdateLayout();
        }
        return HostFor(index) != null;
    }

    private (int First, int Last) RealizedRange()
    {
        var first = int.MaxValue;
        var last = -1;
        foreach (var host in Hosts())
        {
            if (host.Chunk is not { } chunk || !_chunkIndex.TryGetValue(chunk, out var index)) continue;
            if (index < first) first = index;
            if (index > last) last = index;
        }
        return last < 0 ? (-1, -1) : (first, last);
    }

    private ChunkHost? HostFor(int index)
    {
        if (EnsureScroller() == null) return null;
        return _items.ItemContainerGenerator.ContainerFromIndex(index) is ContentPresenter container
            ? FindChild<ChunkHost>(container)
            : null;
    }

    private void ScrollToRange(ChunkHost host, TextRange range)
    {
        if (Scroller() is not { } scroller) return;
        try
        {
            var rect = range.Start.GetCharacterRect(LogicalDirection.Forward);
            var point = host.TranslatePoint(new Point(0, rect.Top), scroller);
            if (point.Y < 40 || point.Y > scroller.ViewportHeight - 60)
                scroller.ScrollToVerticalOffset(Math.Max(0, scroller.VerticalOffset + point.Y - 100));
        }
        catch { }
    }

    private IEnumerable<ChunkHost> Hosts() => Descendants<ChunkHost>(_items);

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }

    private static T? FindChild<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) return match;
            if (FindChild<T>(child) is { } nested) return nested;
        }
        return null;
    }

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        if (Scroller() is not { } scroller) return;
        scroller.ScrollToVerticalOffset(Math.Max(0, scroller.VerticalOffset - e.Delta));
        e.Handled = true;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (Keyboard.Modifiers != ModifierKeys.None) return;
        if (Scroller() is not { } scroller) return;

        var page = Math.Max(1, scroller.ViewportHeight * 0.9);
        switch (e.Key)
        {
            case Key.PageDown:
                scroller.ScrollToVerticalOffset(scroller.VerticalOffset + page);
                break;
            case Key.PageUp:
                scroller.ScrollToVerticalOffset(Math.Max(0, scroller.VerticalOffset - page));
                break;
            case Key.Down:
                scroller.LineDown();
                break;
            case Key.Up:
                scroller.LineUp();
                break;
            case Key.Home:
                scroller.ScrollToTop();
                break;
            case Key.End:
                scroller.ScrollToBottom();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private static FrameworkElementFactory ScrollerTemplate()
    {
        var scroll = new FrameworkElementFactory(typeof(ScrollViewer), "PART_Scroller");
        scroll.SetValue(ScrollViewer.CanContentScrollProperty, true);
        scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        scroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        scroll.SetValue(ScrollViewer.FocusableProperty, false);
        scroll.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));
        return scroll;
    }

    /// <summary>Hosts one slice. It is rebuilt when the virtualizing list reuses the container.</summary>
    private sealed class ChunkHost : FlowDocumentScrollViewer
    {
        public static readonly DependencyProperty ChunkProperty = DependencyProperty.Register(
            nameof(Chunk), typeof(FlowChunk), typeof(ChunkHost),
            new PropertyMetadata(null, (d, _) => ((ChunkHost)d).Rebuild()));

        private FlowChunksView? _owner;

        public ChunkHost()
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            IsToolBarVisible = false;
            Background = Brushes.Transparent;
            BorderThickness = new Thickness(0);
            Padding = new Thickness(0);
            IsSelectionEnabled = true;
            MinZoom = MinZoomValue;
            MaxZoom = MaxZoomValue;
            ZoomIncrement = 10;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            Loaded += (_, _) => _owner = FindOwner();
        }

        public FlowChunk? Chunk
        {
            get => (FlowChunk?)GetValue(ChunkProperty);
            set => SetValue(ChunkProperty, value);
        }

        public int LastFoundOffset { get; private set; } = -1;

        private FlowChunksView? Owner
        {
            get
            {
                if (_owner != null) return _owner;
                _owner = FindOwner();
                return _owner;
            }
        }

        private FlowChunksView? FindOwner()
        {
            for (var node = VisualTreeHelper.GetParent(this); node != null; node = VisualTreeHelper.GetParent(node))
                if (node is FlowChunksView view) return view;
            return null;
        }

        private void Rebuild()
        {
            ClearSelectionInternal();
            if (Chunk == null) { Document = null; return; }

            try
            {
                var document = Chunk.Build();
                document.PagePadding = new Thickness(20, 0, 20, 0);
                document.FlowDirection = (Owner?.RightToLeft ?? false) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
                Document = document;
                Zoom = Owner?.Zoom ?? 100;
            }
            catch (Exception ex)
            {
                Log.Write($"Chunk render error: {ex}");
                var document = FlowKit.NewDocument(false);
                document.Blocks.Add(FlowKit.Note(L10n.T("This part of the document could not be shown.")));
                Document = document;
            }
        }

        public void ApplyDirection(bool rightToLeft)
        {
            if (Document is { } document)
                document.FlowDirection = rightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        }

        public void ApplyFontFamily()
        {
            if (Document is { } document) document.FontFamily = Theme.Font;
        }

        public bool Find(string query, int from, bool forward, out TextRange range)
        {
            range = null!;
            if (Document is not { } document) return false;

            var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
            if (text.Length == 0) return false;

            var compare = StringComparison.OrdinalIgnoreCase;
            int at;
            if (forward)
            {
                at = text.IndexOf(query, Math.Clamp(from, 0, text.Length), compare);
                if (at < 0) at = text.IndexOf(query, 0, compare);
            }
            else
            {
                var begin = Math.Clamp(from, 0, Math.Max(0, text.Length - 1));
                at = text.LastIndexOf(query, begin, compare);
                if (at < 0) at = text.LastIndexOf(query, text.Length - 1, compare);
            }
            if (at < 0) return false;

            var start = OffsetToPointer(document.ContentStart, at);
            var end = OffsetToPointer(start ?? document.ContentStart, query.Length);
            if (start == null || end == null) return false;

            var found = new TextRange(start, end);
            found.ApplyPropertyValue(TextElement.BackgroundProperty, Theme.AccentSoft);
            Selection.Select(start, end);
            LastFoundOffset = at;
            range = found;
            return true;
        }

        private void ClearSelectionInternal()
        {
            try { Selection.Select(Document?.ContentStart, Document?.ContentStart); } catch { }
        }

        private static TextPointer? OffsetToPointer(TextPointer start, int offset)
        {
            var navigator = start;
            var remaining = Math.Max(0, offset);
            while (navigator != null)
            {
                if (navigator.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text)
                {
                    var text = navigator.GetTextInRun(LogicalDirection.Forward);
                    if (remaining <= text.Length)
                        return navigator.GetPositionAtOffset(remaining, LogicalDirection.Forward);
                    remaining -= text.Length;
                    navigator = navigator.GetPositionAtOffset(text.Length, LogicalDirection.Forward);
                }
                else
                {
                    var next = navigator.GetNextContextPosition(LogicalDirection.Forward);
                    if (next == null) break;
                    navigator = next;
                }
            }
            return navigator;
        }
    }
}
