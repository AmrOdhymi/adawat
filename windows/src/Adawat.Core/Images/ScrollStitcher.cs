using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Adawat.Core.Images;

/// <summary>Which way the content moves as the user scrolls: a long page goes down, a wide page goes right.</summary>
public enum ScrollDirection
{
    Down,
    Right,
}

public enum AppendOutcome
{
    Added,
    NoMovement,
    NoOverlap,
    LimitReached,
}

/// <summary>
/// Stitches captured viewport frames into one long or wide picture. Each new frame is matched
/// against the end of the previous one by sampled pixel comparison, so only the new strip is
/// appended. Fixed leading/trailing bands (a sticky header/footer, or a fixed left/right sidebar)
/// are detected on the first scroll step and ignored so they neither block the match nor repeat.
/// Frames are Bgra32 in physical pixels and all have the same size.
/// </summary>
public sealed class ScrollStitcher
{
    public const int DefaultMaxDimension = 30000;

    private readonly ScrollDirection _direction;
    private readonly int _maxDimension;
    private readonly List<int> _shifts = [];
    private readonly int _frameWidth;
    private readonly int _frameHeight;
    private byte[] _pixels = [];
    private int _width;
    private int _height;
    private int _lead;
    private int _trail;
    private int _baseExtent;
    private bool _marginsKnown;

    public ScrollStitcher(int frameWidth, int frameHeight, ScrollDirection direction, int maxDimension = DefaultMaxDimension)
    {
        if (frameWidth <= 0 || frameHeight <= 0) throw new ArgumentOutOfRangeException(nameof(frameWidth));
        _frameWidth = frameWidth;
        _frameHeight = frameHeight;
        _direction = direction;
        _maxDimension = Math.Max(direction == ScrollDirection.Down ? frameHeight : frameWidth, maxDimension);
    }

    public ScrollDirection Direction => _direction;
    public int Width => _width;
    public int Height => _height;
    public int FrameCount => _width == 0 ? 0 : _shifts.Count + 1;
    public bool CanUndo => _shifts.Count > 0;

    /// <summary>Appends a frame. Returns why nothing was appended when the result is not <see cref="AppendOutcome.Added"/>.</summary>
    public AppendOutcome Append(byte[] frame, int width, int height)
    {
        if (width != _frameWidth || height != _frameHeight) throw new ArgumentException("Frame size changed while stitching.");
        if (frame.Length != checked(width * height * 4)) throw new ArgumentException("Frame buffer is not Bgra32 for its size.", nameof(frame));

        if (_width == 0)
        {
            _width = width;
            _height = height;
            _baseExtent = FrameExtent;
            _pixels = (byte[])frame.Clone();
            return AppendOutcome.Added;
        }

        if (LooksSameContent(frame))
            return AppendOutcome.NoMovement;

        if (!_marginsKnown)
        {
            var (lead, trail) = DetectMargins(frame);
            ApplyMargins(lead, trail);
        }

        var shift = FindShift(frame);
        if (shift is not { } delta)
            return AppendOutcome.NoOverlap;

        // The content moved by delta pixels, so that many rows/columns are new beyond the old end.
        var added = delta;
        var current = _direction == ScrollDirection.Down ? _height : _width;
        if (current + added > _maxDimension)
            return AppendOutcome.LimitReached;

        if (_direction == ScrollDirection.Down)
        {
            var newHeight = _height + added;
            var next = new byte[checked(_width * newHeight * 4)];
            Buffer.BlockCopy(_pixels, 0, next, 0, _pixels.Length);
            var rowBytes = _width * 4;
            var cut = height - _trail - delta;
            for (var row = cut; row < height - _trail; row++)
                Buffer.BlockCopy(frame, row * rowBytes, next, (_height + row - cut) * rowBytes, rowBytes);
            _pixels = next;
            _height = newHeight;
        }
        else
        {
            var newWidth = _width + added;
            var next = new byte[checked(newWidth * height * 4)];
            var oldStride = _width * 4;
            var newStride = newWidth * 4;
            for (var row = 0; row < height; row++)
                Buffer.BlockCopy(_pixels, row * oldStride, next, row * newStride, oldStride);
            var stripBytes = added * 4;
            var cut = width - _trail - delta;
            for (var row = 0; row < height; row++)
                Buffer.BlockCopy(frame, row * width * 4 + cut * 4, next, row * newStride + _width * 4, stripBytes);
            _pixels = next;
            _width = newWidth;
        }

        _shifts.Add(delta);
        return AppendOutcome.Added;
    }

    /// <summary>Removes the last appended frame strip; the first frame always stays.</summary>
    public bool Undo()
    {
        if (_shifts.Count == 0) return false;
        var delta = _shifts[^1];
        _shifts.RemoveAt(_shifts.Count - 1);
        if (_direction == ScrollDirection.Down)
        {
            var previousHeight = _height - delta;
            var next = new byte[checked(_width * previousHeight * 4)];
            Buffer.BlockCopy(_pixels, 0, next, 0, next.Length);
            _pixels = next;
            _height = previousHeight;
        }
        else
        {
            var previousWidth = _width - delta;
            var next = new byte[checked(previousWidth * _height * 4)];
            var oldStride = _width * 4;
            var newStride = previousWidth * 4;
            for (var row = 0; row < _height; row++)
                Buffer.BlockCopy(_pixels, row * oldStride, next, row * newStride, newStride);
            _pixels = next;
            _width = previousWidth;
        }
        return true;
    }

    public BitmapSource Render()
    {
        if (_width <= 0 || _height <= 0) throw new InvalidOperationException("No frames have been captured.");
        var image = BitmapSource.Create(_width, _height, 96, 96, PixelFormats.Bgra32, null, _pixels, _width * 4);
        image.Freeze();
        return image;
    }

    /// <summary>True when two equal-sized frames look identical on a fine sample grid (ignores a blinking caret).</summary>
    public static bool FrameLooksSame(byte[] a, byte[] b, int width, int height)
    {
        if (a.Length != b.Length || a.Length != width * height * 4) return false;
        const int cols = 48, rows = 48;
        var changed = 0;
        var total = 0;
        for (var iy = 0; iy < rows; iy++)
        {
            var y = (int)((long)iy * (height - 1) / (rows - 1));
            for (var ix = 0; ix < cols; ix++)
            {
                var x = (int)((long)ix * (width - 1) / (cols - 1));
                var index = (y * width + x) * 4;
                var diff = Math.Abs(a[index] - b[index]) + Math.Abs(a[index + 1] - b[index + 1]) + Math.Abs(a[index + 2] - b[index + 2]);
                if (diff > 24) changed++;
                total++;
            }
        }
        return changed <= Math.Max(2, total / 300);
    }

    private int FrameExtent => _direction == ScrollDirection.Down ? _frameHeight : _frameWidth;

    /// <summary>True when the new frame's movable content matches the tail of the stitched image.</summary>
    private bool LooksSameContent(byte[] frame)
    {
        const int cols = 48, rows = 48;
        var extent = FrameExtent - _lead - _trail;
        if (extent <= 0) return false;
        var offset = _direction == ScrollDirection.Down ? _height - _baseExtent : _width - _baseExtent;
        if (offset < 0) offset = 0;
        var changed = 0;
        var total = 0;
        for (var iy = 0; iy < rows; iy++)
        {
            for (var ix = 0; ix < cols; ix++)
            {
                int a, b;
                if (_direction == ScrollDirection.Down)
                {
                    var y = _lead + (int)((long)iy * (extent - 1) / (rows - 1));
                    var x = (int)((long)ix * (_frameWidth - 1) / (cols - 1));
                    a = (y * _frameWidth + x) * 4;
                    b = ((offset + y) * _width + x) * 4;
                }
                else
                {
                    var x = _lead + (int)((long)ix * (extent - 1) / (cols - 1));
                    var y = (int)((long)iy * (_frameHeight - 1) / (rows - 1));
                    a = (y * _frameWidth + x) * 4;
                    b = (y * _width + offset + x) * 4;
                }
                if (a < 0 || b < 0 || a + 3 >= frame.Length || b + 3 >= _pixels.Length) return false;
                var diff = Math.Abs(_pixels[b] - frame[a]) + Math.Abs(_pixels[b + 1] - frame[a + 1]) + Math.Abs(_pixels[b + 2] - frame[a + 2]);
                if (diff > 24) changed++;
                total++;
            }
        }
        return changed <= Math.Max(2, total / 300);
    }

    /// <summary>
    /// Finds fixed chrome along the scroll axis by comparing the first two frames at the same
    /// screen positions: a sticky header/footer (or a fixed left/right sidebar) stays put while
    /// the page moves. A fixed band may contain small live details (clock, CPU/readout digits)
    /// and is accepted when most of its real edges (icons, labels, borders) stay in place; flat
    /// blank rows are not treated as chrome on their own.
    /// </summary>
    private (int Lead, int Trail) DetectMargins(byte[] frame)
    {
        var extent = FrameExtent;
        var maxBand = Math.Max(0, extent * 35 / 100);
        if (maxBand < 4) return (0, 0);

        var lead = ScanBand(frame, maxBand, fromStart: true);
        if (lead > 0 && (!BandHasContrast(frame, 0, lead) || !BandHasFixedDetail(frame, 0, lead)))
            lead = 0;

        var trail = ScanBand(frame, maxBand, fromStart: false);
        if (trail > 0 && (!BandHasContrast(frame, extent - trail, trail) || !BandHasFixedDetail(frame, extent - trail, trail)))
            trail = 0;

        var maxChrome = Math.Max(0, extent - Math.Max(16, extent / 5));
        while (lead + trail > maxChrome)
        {
            if (trail > 0) trail--;
            else if (lead > 0) lead--;
            else break;
        }
        return (lead, trail);
    }

    private readonly record struct LineStats(int Detail, int Matched, int Changed);

    private int ScanBand(byte[] frame, int maxBand, bool fromStart)
    {
        var extent = FrameExtent;
        var crossExtent = _direction == ScrollDirection.Down ? _frameWidth : _frameHeight;
        const int maxBridge = 48;
        const int maxTrailingPadding = 24;

        var count = 0;
        var sawEvidence = false;
        var rowsSinceEvidence = int.MaxValue;
        while (count < maxBand)
        {
            var line = fromStart ? count : extent - 1 - count;
            var stats = MeasureLine(frame, line, crossExtent);
            if (IsPersistentDetail(stats))
            {
                count++;
                sawEvidence = true;
                rowsSinceEvidence = 0;
                continue;
            }

            if (IsQuietLine(stats, crossExtent))
            {
                // Blank padding and mostly unchanged chrome rows belong to the band: at the
                // screen edge unconditionally, and after fixed detail only for a short run
                // (taskbar padding or a few dynamic-only rows next to the icons). A blank row
                // that does not look like the band (page background above the taskbar) is not
                // swallowed, otherwise later strips could lose content in those rows.
                if (!sawEvidence)
                {
                    count++;
                    continue;
                }
                if (rowsSinceEvidence < maxTrailingPadding &&
                    (stats.Detail > 0 || stats.Changed > 0 ||
                     LooksLikeBandEdge(line, fromStart, extent, crossExtent)))
                {
                    count++;
                    rowsSinceEvidence++;
                    continue;
                }
            }

            // Bridge a short gap inside fixed chrome (for example rows between icons that
            // contain changing readouts). Stop at dense moving page content.
            var bridged = 0;
            var found = false;
            for (var skip = 1; skip <= maxBridge && count + skip < maxBand; skip++)
            {
                var aheadLine = fromStart ? count + skip : extent - 1 - (count + skip);
                var ahead = MeasureLine(frame, aheadLine, crossExtent);
                if (IsDenseMovingContent(ahead)) break;
                if (IsStrongPersistent(ahead))
                {
                    bridged = skip;
                    found = true;
                    break;
                }
            }
            if (!found) break;

            count += bridged + 1;
            sawEvidence = true;
            rowsSinceEvidence = 0;
        }
        return count;
    }

    /// <summary>
    /// True when a blank candidate row/column shares most of its background with the outside of
    /// the band (a few lines from the screen edge). Padding within a taskbar/header matches the
    /// bar; blank page rows in front of it do not, so they are not swallowed as fixed chrome.
    /// </summary>
    private bool LooksLikeBandEdge(int line, bool fromStart, int extent, int crossExtent)
    {
        for (var d = 0; d < 3; d++)
        {
            var edge = fromStart ? d : extent - 1 - d;
            if (edge < 0 || edge >= extent || edge == line) continue;
            var similar = 0;
            for (var i = 0; i < crossExtent; i++)
            {
                int a, b;
                if (_direction == ScrollDirection.Down)
                {
                    a = (line * _width + i) * 4;
                    b = (edge * _width + i) * 4;
                }
                else
                {
                    a = (i * _width + line) * 4;
                    b = (i * _width + edge) * 4;
                }
                var diff = Math.Abs(_pixels[a] - _pixels[b])
                    + Math.Abs(_pixels[a + 1] - _pixels[b + 1])
                    + Math.Abs(_pixels[a + 2] - _pixels[b + 2]);
                if (diff <= 60) similar++;
            }
            if (similar * 100 >= crossExtent * 50) return true;
        }
        return false;
    }

    private LineStats MeasureLine(byte[] frame, int line, int crossExtent)
    {
        var detail = 0;
        var matched = 0;
        var changed = 0;
        for (var i = 0; i < crossExtent; i++)
        {
            int oldIndex, newIndex;
            if (_direction == ScrollDirection.Down)
            {
                oldIndex = (line * _width + i) * 4;
                newIndex = (line * _frameWidth + i) * 4;
            }
            else
            {
                oldIndex = (i * _width + line) * 4;
                newIndex = (i * _frameWidth + line) * 4;
            }

            var diff = Math.Abs(_pixels[oldIndex] - frame[newIndex])
                + Math.Abs(_pixels[oldIndex + 1] - frame[newIndex + 1])
                + Math.Abs(_pixels[oldIndex + 2] - frame[newIndex + 2]);
            if (diff > 24) changed++;

            if (i == 0) continue;
            // Vertical scrolling: compare horizontally adjacent pixels (text strokes).
            // Horizontal scrolling: compare vertically adjacent pixels in the same column.
            var previous = oldIndex - (_direction == ScrollDirection.Down ? 4 : _width * 4);
            var edge = Math.Abs(_pixels[oldIndex] - _pixels[previous])
                + Math.Abs(_pixels[oldIndex + 1] - _pixels[previous + 1])
                + Math.Abs(_pixels[oldIndex + 2] - _pixels[previous + 2]);
            if (edge <= 30) continue;
            detail++;
            if (diff <= 30) matched++;
        }
        return new LineStats(detail, matched, changed);
    }

    private static bool IsPersistentDetail(LineStats stats)
        => stats.Detail >= 2 && stats.Matched * 100 >= stats.Detail * 60;

    private static bool IsStrongPersistent(LineStats stats)
        => stats.Detail >= 24 && stats.Matched * 100 >= stats.Detail * 60;

    private static bool IsDenseMovingContent(LineStats stats)
        => stats.Detail >= 32 && stats.Matched * 100 < stats.Detail * 60;

    // Rows that barely changed between the two frames: blank padding, or fixed chrome that
    // only holds small live readouts (taskbar clock/CPU digits change well under 2% of a row).
    private static bool IsQuietLine(LineStats stats, int crossExtent)
        => stats.Changed * 100 <= crossExtent * 2;

    /// <summary>
    /// A real fixed band keeps most of its edges (icons, labels, borders) in place between the
    /// two frames; scrolled page content does not. A blank band with no fixed detail at all is
    /// rejected, which keeps sparse dark pages from being mistaken for chrome.
    /// </summary>
    private bool BandHasFixedDetail(byte[] frame, int start, int count)
    {
        var crossExtent = _direction == ScrollDirection.Down ? _frameWidth : _frameHeight;
        var detail = 0;
        var matched = 0;
        for (var line = start; line < start + count; line++)
        {
            var stats = MeasureLine(frame, line, crossExtent);
            detail += stats.Detail;
            matched += stats.Matched;
        }
        return detail >= 24 && matched * 100 >= detail * 55;
    }

    private bool BandHasContrast(byte[] frame, int start, int count)
    {
        const int grid = 16;
        var values = new List<double>(grid * grid);
        for (var iy = 0; iy < grid; iy++)
        {
            for (var ix = 0; ix < grid; ix++)
            {
                var along = start + (count <= 1 ? 0 : (int)((long)iy * (count - 1) / (grid - 1)));
                var cross = _direction == ScrollDirection.Down
                    ? (int)((long)ix * (_frameWidth - 1) / (grid - 1))
                    : (int)((long)ix * (_frameHeight - 1) / (grid - 1));
                var index = _direction == ScrollDirection.Down
                    ? (along * _frameWidth + cross) * 4
                    : (cross * _frameWidth + along) * 4;
                values.Add(frame[index] * 0.114 + frame[index + 1] * 0.587 + frame[index + 2] * 0.299);
            }
        }
        var mean = values.Average();
        var variance = values.Sum(value => (value - mean) * (value - mean)) / values.Count;
        return variance >= 16;
    }

    private void ApplyMargins(int lead, int trail)
    {
        _lead = lead;
        _trail = trail;
        _marginsKnown = true;
        if (_direction == ScrollDirection.Down)
        {
            _baseExtent = _frameHeight - trail;
            if (trail > 0)
            {
                var trimmed = _height - trail;
                var next = new byte[checked(_width * trimmed * 4)];
                Buffer.BlockCopy(_pixels, 0, next, 0, next.Length);
                _pixels = next;
                _height = trimmed;
            }
        }
        else
        {
            _baseExtent = _frameWidth - trail;
            if (trail > 0)
            {
                var trimmed = _width - trail;
                var next = new byte[checked(trimmed * _height * 4)];
                var oldStride = _width * 4;
                var newStride = trimmed * 4;
                for (var row = 0; row < _height; row++)
                    Buffer.BlockCopy(_pixels, row * oldStride, next, row * newStride, newStride);
                _pixels = next;
                _width = trimmed;
            }
        }
    }

    private int? FindShift(byte[] frame)
    {
        var frameExtent = FrameExtent;
        var contentExtent = frameExtent - _lead - _trail;
        var minOverlap = Math.Max(8, Math.Min(48, frameExtent / 6));
        var maxShift = contentExtent - minOverlap;
        if (maxShift < 1) return null;

        // Coarse scan over every possible shift; keep the few best matches and verify them densely.
        var best = new List<(int Shift, double Score)>(6);
        for (var shift = 1; shift <= maxShift; shift++)
        {
            var length = contentExtent - shift;
            var score = Score(frame, _lead, length, shift, 12);
            if (best.Count == 6 && score >= best[^1].Score) continue;
            var at = best.FindIndex(item => item.Score > score);
            if (at < 0)
            {
                if (best.Count < 6) best.Add((shift, score));
            }
            else
            {
                best.Insert(at, (shift, score));
                if (best.Count > 6) best.RemoveAt(best.Count - 1);
            }
        }

        var accepted = new List<(int Shift, double Dense)>();
        foreach (var (shift, coarse) in best)
        {
            if (coarse > 30) continue;
            var length = contentExtent - shift;
            if (!HasVariety(frame, _lead, length)) continue;
            var crossSamples = Math.Clamp(4096 / length, 16, 48);
            var dense = Score(frame, _lead, length, shift, crossSamples);
            if (dense <= 7.5) accepted.Add((shift, dense));
        }
        if (accepted.Count == 0) return null;

        accepted.Sort((a, b) => a.Dense != b.Dense ? a.Dense.CompareTo(b.Dense) : a.Shift.CompareTo(b.Shift));
        var winner = accepted[0];
        foreach (var other in accepted.Skip(1))
        {
            if (Math.Abs(other.Shift - winner.Shift) < 8) continue;
            // Two separate positions fit almost equally well (repeating layout): refuse rather than guess.
            if (other.Dense <= winner.Dense + 0.75) return null;
        }
        return winner.Shift;
    }

    /// <summary>
    /// Mean absolute channel difference between the new frame and the previous frame shifted by
    /// <paramref name="shift"/>, sampling every position along the scroll axis so thin lines of
    /// text cannot fall between samples. Coarse scans use a few columns; dense checks use more.
    /// </summary>
    private double Score(byte[] frame, int start, int length, int shift, int crossSamples)
    {
        if (length < 1) return double.MaxValue;
        var crossExtent = _direction == ScrollDirection.Down ? _frameWidth : _frameHeight;
        crossSamples = Math.Clamp(crossSamples, 1, Math.Max(1, crossExtent));
        var offset = _direction == ScrollDirection.Down ? _height - _baseExtent : _width - _baseExtent;
        if (offset < 0) offset = 0;
        var total = 0L;
        var count = 0;

        if (_direction == ScrollDirection.Down)
        {
            var newStride = _frameWidth * 4;
            var oldStride = _width * 4;
            for (var y = start; y < start + length; y++)
            {
                var newRow = y * newStride;
                var oldRow = (offset + shift + y) * oldStride;
                if (oldRow < 0 || oldRow + newStride > _pixels.Length) return double.MaxValue;
                for (var ic = 0; ic < crossSamples; ic++)
                {
                    var x = (crossSamples <= 1 ? 0 : (int)((long)ic * (_frameWidth - 1) / (crossSamples - 1)));
                    var a = newRow + x * 4;
                    var b = oldRow + x * 4;
                    total += Math.Abs(_pixels[b] - frame[a]) + Math.Abs(_pixels[b + 1] - frame[a + 1]) + Math.Abs(_pixels[b + 2] - frame[a + 2]);
                    count += 3;
                }
            }
        }
        else
        {
            var oldStride = _width * 4;
            var newStride = _frameWidth * 4;
            for (var ic = 0; ic < crossSamples; ic++)
            {
                var y = (crossSamples <= 1 ? 0 : (int)((long)ic * (_frameHeight - 1) / (crossSamples - 1)));
                var newRow = y * newStride;
                var oldRow = y * oldStride;
                if (oldRow < 0 || oldRow + oldStride > _pixels.Length) return double.MaxValue;
                for (var x = start; x < start + length; x++)
                {
                    var a = newRow + x * 4;
                    var b = oldRow + (offset + shift + x) * 4;
                    total += Math.Abs(_pixels[b] - frame[a]) + Math.Abs(_pixels[b + 1] - frame[a + 1]) + Math.Abs(_pixels[b + 2] - frame[a + 2]);
                    count += 3;
                }
            }
        }
        return count == 0 ? double.MaxValue : (double)total / count;
    }

    /// <summary>Rejects matching flat bands that could slide to many shifts.</summary>
    private bool HasVariety(byte[] frame, int start, int length)
    {
        const int grid = 16;
        if (length < 1) return false;
        var values = new List<double>(grid * grid);
        for (var iy = 0; iy < grid; iy++)
        {
            for (var ix = 0; ix < grid; ix++)
            {
                int index;
                if (_direction == ScrollDirection.Down)
                {
                    var y = start + (length <= 1 ? 0 : (int)((long)iy * (length - 1) / (grid - 1)));
                    var x = (int)((long)ix * (_frameWidth - 1) / (grid - 1));
                    index = (y * _frameWidth + x) * 4;
                }
                else
                {
                    var x = start + (length <= 1 ? 0 : (int)((long)ix * (length - 1) / (grid - 1)));
                    var y = (int)((long)iy * (_frameHeight - 1) / (grid - 1));
                    index = (y * _frameWidth + x) * 4;
                }
                values.Add(frame[index] * 0.114 + frame[index + 1] * 0.587 + frame[index + 2] * 0.299);
            }
        }
        var mean = values.Average();
        var variance = values.Sum(value => (value - mean) * (value - mean)) / values.Count;
        return variance >= 9;
    }
}
