using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Windows.Storage.Streams;
using WinRtOcr = Windows.Media.Ocr;
using WinRtImaging = Windows.Graphics.Imaging;

namespace Adawat.App;

/// <summary>
/// Uses Windows.Media.Ocr (WinRT) to detect text in a screen capture.
/// Corrects the native Windows OCR RTL bug so Arabic sentences read in proper right-to-left word order.
/// Supports selecting specific installed language packs or auto-detection.
/// </summary>
public static class ScreenTextExtractor
{
    public readonly record struct TextRegion(Rect Bounds, string Text);
    public readonly record struct OcrLanguageInfo(string Tag, string DisplayName);

    /// <summary>Returns all installed OCR language packs on this Windows system.</summary>
    public static List<OcrLanguageInfo> GetInstalledLanguages()
    {
        var list = new List<OcrLanguageInfo>();
        try
        {
            foreach (var lang in WinRtOcr.OcrEngine.AvailableRecognizerLanguages)
            {
                var name = !string.IsNullOrWhiteSpace(lang.NativeName) ? lang.NativeName : lang.DisplayName;
                list.Add(new OcrLanguageInfo(lang.LanguageTag, $"{name} ({lang.LanguageTag})"));
            }
        }
        catch (Exception ex)
        {
            Log.Write($"Failed to enumerate OCR languages: {ex.Message}");
        }
        return list;
    }

    /// <summary>Whether Arabic OCR language pack is installed.</summary>
    public static bool IsArabicAvailable =>
        WinRtOcr.OcrEngine.AvailableRecognizerLanguages.Any(
            l => l.LanguageTag.StartsWith("ar", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Runs OCR on <paramref name="bitmap"/>.
    /// If <paramref name="languageTag"/> is specified and not "auto", uses that language pack only.
    /// Otherwise uses a fast auto strategy: user-profile language first, then Arabic fallback only when needed.
    /// </summary>
    public static async Task<List<TextRegion>> ExtractAsync(BitmapSource bitmap, string? languageTag = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var regions = new List<TextRegion>();

        var frozen = bitmap;
        if (!frozen.IsFrozen && frozen.CanFreeze) frozen.Freeze();
        var pngBytes = await Task.Run(() =>
        {
            using var ms = new MemoryStream();
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(frozen));
            encoder.Save(ms);
            return ms.ToArray();
        }).ConfigureAwait(false);

        var ras = new InMemoryRandomAccessStream();
        var writer = new DataWriter(ras.GetOutputStreamAt(0));
        writer.WriteBytes(pngBytes);
        await writer.StoreAsync();
        await writer.FlushAsync();
        ras.Seek(0);

        var decoder = await WinRtImaging.BitmapDecoder.CreateAsync(ras);
        var softwareBitmap = await decoder.GetSoftwareBitmapAsync(
            WinRtImaging.BitmapPixelFormat.Bgra8,
            WinRtImaging.BitmapAlphaMode.Premultiplied);

        var available = WinRtOcr.OcrEngine.AvailableRecognizerLanguages;

        if (available.Count == 0)
        {
            var fallback = WinRtOcr.OcrEngine.TryCreateFromUserProfileLanguages();
            if (fallback != null)
                AddRecognizedLines(regions, await fallback.RecognizeAsync(softwareBitmap));
        }
        else if (!string.IsNullOrEmpty(languageTag) && !languageTag.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            var targetLang = available.FirstOrDefault(l =>
                string.Equals(l.LanguageTag, languageTag, StringComparison.OrdinalIgnoreCase) ||
                l.LanguageTag.StartsWith(languageTag, StringComparison.OrdinalIgnoreCase));

            if (targetLang != null)
            {
                var engine = WinRtOcr.OcrEngine.TryCreateFromLanguage(targetLang);
                if (engine != null)
                    AddRecognizedLines(regions, await engine.RecognizeAsync(softwareBitmap));
            }
        }
        else
        {
            var tried = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var userProfile = WinRtOcr.OcrEngine.TryCreateFromUserProfileLanguages();
            if (userProfile != null)
            {
                if (userProfile.RecognizerLanguage != null) tried.Add(userProfile.RecognizerLanguage.LanguageTag);
                try { AddRecognizedLines(regions, await userProfile.RecognizeAsync(softwareBitmap)); }
                catch (Exception ex) { Log.Write($"OCR user-profile failed: {ex.Message}"); }
            }

            var hasMeaningfulText = regions.Sum(r => r.Text.Count(char.IsLetterOrDigit)) >= 12;
            var arabic = available.FirstOrDefault(l => l.LanguageTag.StartsWith("ar", StringComparison.OrdinalIgnoreCase));
            if (!hasMeaningfulText && arabic != null && !tried.Contains(arabic.LanguageTag))
            {
                var engine = WinRtOcr.OcrEngine.TryCreateFromLanguage(arabic);
                if (engine != null)
                {
                    try { AddRecognizedLines(regions, await engine.RecognizeAsync(softwareBitmap)); }
                    catch (Exception ex) { Log.Write($"OCR Arabic fallback failed: {ex.Message}"); }
                }
            }

            if (regions.Count == 0)
            {
                var next = available.FirstOrDefault(l => !tried.Contains(l.LanguageTag) && (arabic == null || !string.Equals(l.LanguageTag, arabic.LanguageTag, StringComparison.OrdinalIgnoreCase)));
                if (next != null)
                {
                    var engine = WinRtOcr.OcrEngine.TryCreateFromLanguage(next);
                    if (engine != null)
                    {
                        try { AddRecognizedLines(regions, await engine.RecognizeAsync(softwareBitmap)); }
                        catch (Exception ex) { Log.Write($"OCR fallback failed for '{next.LanguageTag}': {ex.Message}"); }
                    }
                }
            }
        }

        softwareBitmap.Dispose();
        ras.Dispose();
        cancellationToken.ThrowIfCancellationRequested();

        const double rowThreshold = 14;
        regions.Sort((a, b) =>
        {
            var dy = a.Bounds.Y - b.Bounds.Y;
            if (Math.Abs(dy) > rowThreshold) return dy < 0 ? -1 : 1;
            bool isAr = ContainsArabic(a.Text) || ContainsArabic(b.Text);
            return isAr ? b.Bounds.X.CompareTo(a.Bounds.X) : a.Bounds.X.CompareTo(b.Bounds.X);
        });

        return regions;
    }

    /// <summary>
    /// Groups OCR lines that look like wrapped lines of the same paragraph into single blocks.
    /// Translating a whole paragraph keeps the model's context and reads much better than sending
    /// each visual line on its own.
    /// </summary>
    public static List<string> GroupIntoParagraphs(IReadOnlyList<TextRegion> regions, bool sourceRtl)
    {
        var blocks = new List<List<TextRegion>>();
        foreach (var region in regions)
        {
            if (string.IsNullOrWhiteSpace(region.Text)) continue;
            if (blocks.Count > 0 && SameParagraph(blocks[^1][^1].Bounds, region.Bounds, sourceRtl))
                blocks[^1].Add(region);
            else
                blocks.Add([region]);
        }
        return blocks
            .Select(block => string.Join(" ", block.Select(region => region.Text.Trim())))
            .Where(text => text.Length > 0)
            .ToList();
    }

    private static bool SameParagraph(Rect previous, Rect next, bool sourceRtl)
    {
        var lineHeight = Math.Max(previous.Height, next.Height);
        if (lineHeight <= 0) return false;
        var verticalGap = next.Top - previous.Bottom;
        if (verticalGap > lineHeight * 0.7 || verticalGap < -lineHeight * 0.8) return false;
        var overlap = Math.Min(previous.Right, next.Right) - Math.Max(previous.Left, next.Left);
        if (overlap < Math.Min(previous.Width, next.Width) * 0.25) return false;
        var edgeDelta = sourceRtl
            ? Math.Abs(previous.Right - next.Right)
            : Math.Abs(previous.Left - next.Left);
        return edgeDelta <= Math.Max(lineHeight * 2.5, 32);
    }

    /// <summary>Runs OCR on a cropped sub-region of a bitmap (for manual drag-to-select).</summary>
    public static async Task<string> ExtractFromRegionAsync(BitmapSource bitmap, Int32Rect crop, string? languageTag = null)
    {
        var cropped = new CroppedBitmap(bitmap, crop);
        cropped.Freeze();
        var regions = await ExtractAsync(cropped, languageTag);
        return string.Join(Environment.NewLine, regions.Select(r => r.Text));
    }

    // ── helpers ──

    private static void AddRecognizedLines(List<TextRegion> regions, WinRtOcr.OcrResult result)
    {
        foreach (var line in result.Lines)
        {
            var box = LineBounds(line);
            if (box.IsEmpty) continue;

            // Only add if not overlapping >50% with an existing region
            if (regions.Any(r => OverlapRatio(r.Bounds, box) > 0.5)) continue;

            var correctedText = GetCorrectedLineText(line);
            if (!string.IsNullOrWhiteSpace(correctedText))
                regions.Add(new TextRegion(box, correctedText));
        }
    }

    /// <summary>
    /// Corrects the native Windows OCR defect where RTL (Arabic) lines are returned
    /// with words concatenated left-to-right (e.g. "المعلومات وتكنولوجيا علوم").
    /// Correctly orders Arabic words from right-to-left while preserving English/number runs.
    /// </summary>
    public static string GetCorrectedLineText(WinRtOcr.OcrLine line)
    {
        if (line.Words.Count == 0) return line.Text ?? string.Empty;
        if (line.Words.Count == 1) return line.Words[0].Text ?? string.Empty;

        bool hasArabic = line.Words.Any(w => ContainsArabic(w.Text));
        if (!hasArabic)
        {
            // Pure LTR (English / Latin): sort words left to right
            var ltr = line.Words.OrderBy(w => w.BoundingRect.X);
            return string.Join(" ", ltr.Select(w => w.Text));
        }

        // Line contains Arabic text:
        // Group words into runs of Arabic vs Latin/Neutral
        var runs = new List<WordRun>();
        WordRun? current = null;

        foreach (var word in line.Words)
        {
            var kind = GetWordKind(word.Text);
            bool isAr = kind == WordKind.Arabic || (kind == WordKind.Neutral && (current?.IsArabic ?? true));

            if (current == null || current.IsArabic != isAr)
            {
                current = new WordRun(isAr);
                runs.Add(current);
            }
            current.Words.Add(word);
        }

        // Within runs:
        // Arabic runs: sort Right-to-Left (highest X to lowest X)
        // Latin runs: sort Left-to-Right (lowest X to highest X)
        foreach (var run in runs)
        {
            if (run.IsArabic)
                run.Words.Sort((a, b) => b.BoundingRect.X.CompareTo(a.BoundingRect.X));
            else
                run.Words.Sort((a, b) => a.BoundingRect.X.CompareTo(b.BoundingRect.X));
        }

        // Overall line reading order for Arabic is Right-to-Left:
        // Runs appearing physically further right on screen come first
        runs.Sort((a, b) => b.CenterX.CompareTo(a.CenterX));

        var tokens = runs.SelectMany(r => r.Words.Select(w => w.Text));
        return string.Join(" ", tokens);
    }

    private enum WordKind { Arabic, Latin, Neutral }

    private static WordKind GetWordKind(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return WordKind.Neutral;
        bool hasAr = false, hasLat = false;
        foreach (var c in text)
        {
            if (IsArabicChar(c)) hasAr = true;
            else if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) hasLat = true;
        }
        if (hasAr) return WordKind.Arabic;
        if (hasLat) return WordKind.Latin;
        return WordKind.Neutral;
    }

    private sealed class WordRun
    {
        public bool IsArabic { get; }
        public List<WinRtOcr.OcrWord> Words { get; } = [];
        public WordRun(bool isArabic) => IsArabic = isArabic;

        public double CenterX => Words.Count == 0 ? 0 : Words.Average(w => w.BoundingRect.X + w.BoundingRect.Width / 2.0);
    }

    public static bool ContainsArabic(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        foreach (var c in text)
        {
            if (IsArabicChar(c)) return true;
        }
        return false;
    }

    public static bool IsArabicChar(char c) =>
        (c >= 0x0600 && c <= 0x06FF) || // Arabic standard
        (c >= 0x0750 && c <= 0x077F) || // Arabic Supplement
        (c >= 0x08A0 && c <= 0x08FF) || // Arabic Extended-A
        (c >= 0xFB50 && c <= 0xFDFF) || // Arabic Presentation Forms-A
        (c >= 0xFE70 && c <= 0xFEFF);   // Arabic Presentation Forms-B

    private static Rect LineBounds(WinRtOcr.OcrLine line)
    {
        if (line.Words.Count == 0) return Rect.Empty;
        double left = double.MaxValue, top = double.MaxValue, right = 0, bottom = 0;
        foreach (var w in line.Words)
        {
            var b = w.BoundingRect;
            if (b.X < left) left = b.X;
            if (b.Y < top) top = b.Y;
            if (b.X + b.Width > right) right = b.X + b.Width;
            if (b.Y + b.Height > bottom) bottom = b.Y + b.Height;
        }
        return new Rect(left, top, right - left, bottom - top);
    }

    private static double OverlapRatio(Rect a, Rect b)
    {
        var intersect = Rect.Intersect(a, b);
        if (intersect.IsEmpty) return 0;
        var intersectArea = intersect.Width * intersect.Height;
        var smallerArea = Math.Min(a.Width * a.Height, b.Width * b.Height);
        return smallerArea > 0 ? intersectArea / smallerArea : 0;
    }
}
