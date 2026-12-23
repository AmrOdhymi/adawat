using System.Globalization;
using Adawat.Core.Images;

namespace Adawat.Core.Media;

/// <summary>A covered area of a video, shown from Start to End seconds. Rect is in shares (0…1) of the upright frame, top-left origin.
/// Its style fields are optional; when null the caller's defaults apply so every box can be styled on its own.</summary>
public sealed record VideoRedaction(double X, double Y, double W, double H, double Start, double End)
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public bool? Blur { get; init; }
    public Rgb? Color { get; init; }
    public double? BlurStrength { get; init; }
}

public enum VisualizerShape { Landscape, Portrait, Square }

public static class VisualizerShapes
{
    public static string Title(this VisualizerShape shape) => shape switch
    {
        VisualizerShape.Landscape => "Landscape · 16:9", VisualizerShape.Portrait => "Portrait · 9:16", _ => "Square · 1:1",
    };

    public static (int Width, int Height) Size(this VisualizerShape shape) => shape switch
    {
        VisualizerShape.Landscape => (1920, 1080), VisualizerShape.Portrait => (1080, 1920), _ => (1080, 1080),
    };
}

/// <summary>The video and audio tools behind the option windows: speed, crop, split, frames, redaction, loudness,
/// visualizer, channels and bleeps.</summary>
public static class MediaTools
{
    private static string N(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    private static string[] VideoEncoder(MediaInfo info) => info.IsHighDepth ? FFmpeg.Hevc10 : FFmpeg.H264;

    private static string VideoExtension(string file) => FileKinds.Ext(file) is "mov" or "mp4" or "m4v" or "mkv" ? FileKinds.Ext(file) : "mp4";

    private static string[] FastStart(string ext) => ext is "mp4" or "mov" or "m4v" ? ["-movflags", "+faststart"] : [];

    /// <summary>A faster or slower copy. Audio keeps its pitch through chained atempo filters (each 0.5…2).</summary>
    public static async Task<string> ChangeSpeed(string file, double speed, OperationContext context)
    {
        context.Cancellation.ThrowIfCancellationRequested();
        var info = await MediaProbe.Info(file, context.Cancellation);
        speed = Math.Clamp(speed, 0.25, 4);
        var tempo = new List<string>();
        var remaining = speed;
        while (remaining > 2) { tempo.Add("atempo=2"); remaining /= 2; }
        while (remaining < 0.5) { tempo.Add("atempo=0.5"); remaining /= 0.5; }
        tempo.Add($"atempo={N(remaining)}");
        var stretched = info with { Duration = info.Duration / speed };
        var label = speed == Math.Round(speed) ? $"{(int)speed}x" : speed.ToString("0.##", CultureInfo.InvariantCulture) + "x";
        if (info.HasVideo)
        {
            var ext = VideoExtension(file);
            var output = Output.PathFor(file, ext, label);
            var args = new List<string> { "-map", "0:v:0", "-map", "0:a?", "-map_metadata", "0", "-filter:v", $"setpts=PTS/{N(speed)}" };
            args.AddRange(VideoEncoder(info));
            if (info.HasAudio) args.AddRange(["-filter:a", string.Join(",", tempo), "-c:a", FFmpeg.Aac, "-b:a", "192k"]);
            args.AddRange(FastStart(ext));
            await MediaOps.Encode(file, output, args, stretched, context.ProgressFor(0, 1), context: context);
            return output;
        }
        var audio = Output.PathFor(file, FileKinds.Ext(file), label);
        await MediaOps.Encode(file, audio, ["-vn", "-map", "0:a:0", "-map_metadata", "0", "-filter:a", string.Join(",", tempo), .. MediaOps.AudioCodec(FileKinds.Ext(file), info.AudioBits >= 24)],
                              stretched, context.ProgressFor(0, 1), context: context);
        return audio;
    }

    /// <summary>Crops to a rectangle of the upright frame (shares 0…1), keeping the audio untouched.</summary>
    public static async Task<IReadOnlyList<string>> Crop(IReadOnlyList<string> files, double x, double y, double w, double h, OperationContext context)
    {
        // Expressions on the frame's own size stay right for rotated phone videos; sizes stay even for the encoder.
        var crop = $"crop=w=trunc(iw*{N(w)}/2)*2:h=trunc(ih*{N(h)}/2)*2:x=trunc(iw*{N(x)}):y=trunc(ih*{N(y)})";
        var outputs = new List<string>();
        for (var index = 0; index < files.Count; index++)
        {
            context.Cancellation.ThrowIfCancellationRequested();
            var file = files[index];
            var info = await MediaProbe.Info(file, context.Cancellation);
            var ext = VideoExtension(file);
            var output = Output.PathFor(file, ext, "cropped");
            await MediaOps.Encode(file, output, ["-map", "0:v:0", "-map", "0:a?", "-map_metadata", "0", "-vf", crop, .. VideoEncoder(info), "-c:a", "copy", .. FastStart(ext)],
                                  info, context.ProgressFor(index, files.Count), context: context);
            outputs.Add(output);
        }
        return outputs;
    }

    /// <summary>Cuts the video at <paramref name="points"/>. Kept clips go into one folder, or are joined back into a single video.</summary>
    public static async Task<IReadOnlyList<string>> Split(string file, IReadOnlyList<double> points, ISet<int> removed, bool joinKept, OperationContext context)
    {
        context.Cancellation.ThrowIfCancellationRequested();
        var info = await MediaProbe.Info(file, context.Cancellation);
        var bounds = new List<double> { 0 };
        bounds.AddRange(points.OrderBy(p => p).Where(p => p > 0.05 && p < info.Duration - 0.05));
        bounds.Add(info.Duration);
        var segments = Enumerable.Range(0, bounds.Count - 1).Where(i => !removed.Contains(i)).Select(i => (Start: bounds[i], End: bounds[i + 1])).ToList();
        if (segments.Count == 0) throw new AdawatException("Keep at least one clip.");
        var stem = Path.GetFileNameWithoutExtension(file);
        var ext = FileKinds.Ext(file);
        if (joinKept)
        {
            using var staging = Output.Temp();
            var parts = new List<string>();
            for (var order = 0; order < segments.Count; order++)
            {
                context.Report($"Cutting clip {order + 1} of {segments.Count}");
                var part = staging.File($"part {order}.{ext}");
                await MediaOps.CutSegment(file, segments[order].Start, segments[order].End, part, info, context.ProgressFor(order, segments.Count + 1), context);
                parts.Add(part);
            }
            context.Report($"Joining {parts.Count} clips");
            var output = Output.PathFor(file, VideoExtension(file), "edited");
            if (parts.Count == 1) File.Move(parts[0], output);
            else
            {
                var joined = await MediaOps.Join(parts, context);
                File.Move(joined[0], output);
            }
            return [output];
        }
        var folder = Output.Named($"{stem} clips", file);
        Directory.CreateDirectory(folder);
        try
        {
            for (var order = 0; order < segments.Count; order++)
            {
                context.Cancellation.ThrowIfCancellationRequested();
                context.Report($"Saving clip {order + 1} of {segments.Count}");
                var output = Path.Combine(folder, $"{stem} {order + 1:00}.{ext}");
                await MediaOps.CutSegment(file, segments[order].Start, segments[order].End, output, info, context.ProgressFor(order, segments.Count), context);
            }
        }
        catch (OperationCanceledException)
        {
            MediaOps.TryDeleteFolder(folder);
            throw;
        }
        context.Finish(segments.Count == 1 ? "Saved 1 clip" : $"Saved {segments.Count} clips");
        return [folder];
    }

    /// <summary>Full-resolution PNGs at exact times; several go into a folder.</summary>
    public static async Task<IReadOnlyList<string>> SaveFrames(string file, IReadOnlyList<double> times, OperationContext context)
    {
        if (times.Count == 0) throw new AdawatException("Add a frame to save.");
        context.Cancellation.ThrowIfCancellationRequested();
        var stem = Path.GetFileNameWithoutExtension(file);
        string? folder = times.Count > 1 ? Output.Named($"{stem} frames", file) : null;
        if (folder != null) Directory.CreateDirectory(folder);
        var outputs = new List<string>();
        var sorted = times.OrderBy(t => t).ToList();
        try
        {
            for (var index = 0; index < sorted.Count; index++)
            {
                context.Cancellation.ThrowIfCancellationRequested();
                context.Progress((double)index / sorted.Count);
                var time = sorted[index];
                var output = folder != null ? Path.Combine(folder, $"Frame {index + 1:000} - {time.ToString("0.000", CultureInfo.InvariantCulture)}s.png")
                                            : Output.PathFor(file, "png", time.ToString("0.000", CultureInfo.InvariantCulture) + "s");
                await MediaOps.Frame(file, time, output, context);
                if (folder == null) outputs.Add(output);
            }
        }
        catch (OperationCanceledException)
        {
            if (folder != null) MediaOps.TryDeleteFolder(folder);
            else foreach (var output in outputs) MediaOps.TryDelete(output);
            throw;
        }
        return folder != null ? [folder] : outputs;
    }

    internal static string RedactionGraph(IReadOnlyList<VideoRedaction> redactions, bool blur, Rgb color, double blurStrength, bool timed, string finish)
    {
        static string Enable(VideoRedaction r) => $"between(t\\,{N(r.Start)}\\,{N(r.End)})";
        if (redactions.Count == 0) return $"[0:v]{finish}";
        var g = new System.Text.StringBuilder("[0:v]null[v0];");
        for (var index = 0; index < redactions.Count; index++)
        {
            var r = redactions[index];
            var enable = timed ? $":enable='{Enable(r)}'" : "";
            if (r.Blur ?? blur)
            {
                var strength = Math.Clamp(r.BlurStrength ?? blurStrength, 0, 1);
                var divisor = Math.Max(2, (int)Math.Round(4 + strength * 24));
                var radius = Math.Max(1, (int)Math.Round(1 + strength * 6));
                g.Append($"[v{index}]split[b{index}][c{index}];[c{index}]crop=w=iw*{N(r.W)}:h=ih*{N(r.H)}:x=iw*{N(r.X)}:y=ih*{N(r.Y)},");
                g.Append($"scale=w=max(2\\,trunc(iw/{divisor})):h=max(2\\,trunc(ih/{divisor})),scale=w=iw*{divisor}:h=ih*{divisor}:flags=neighbor,boxblur={radius}[p{index}];");
                g.Append($"[b{index}][p{index}]overlay=x=main_w*{N(r.X)}:y=main_h*{N(r.Y)}{enable}[v{index + 1}];");
            }
            else
            {
                var c = r.Color ?? color;
                var hex = $"0x{(int)(c.R * 255):X2}{(int)(c.G * 255):X2}{(int)(c.B * 255):X2}";
                g.Append($"[v{index}]drawbox=x=iw*{N(r.X)}:y=ih*{N(r.Y)}:w=iw*{N(r.W)}:h=ih*{N(r.H)}:color={hex}@1:t=fill{enable}[v{index + 1}];");
            }
        }
        g.Append($"[v{redactions.Count}]{finish}");
        return g.ToString();
    }

    /// <summary>Covers each area for its time range: a filled box, or a pixelated blur.</summary>
    public static async Task<string> Redact(string file, IReadOnlyList<VideoRedaction> redactions, bool blur, Rgb color, double blurStrength, OperationContext context)
    {
        if (redactions.Count == 0) throw new AdawatException("Draw at least one redaction.");
        context.Cancellation.ThrowIfCancellationRequested();
        var info = await MediaProbe.Info(file, context.Cancellation);
        var format = info.IsHighDepth ? "yuv420p10le" : "yuv420p";
        var graph = RedactionGraph(redactions, blur, color, blurStrength, timed: true, finish: $"format={format}[out]");
        var ext = VideoExtension(file);
        var output = Output.PathFor(file, ext, "redacted");
        // A redacted copy should not reveal where it was filmed either.
        await MediaOps.Encode(file, output, ["-filter_complex", graph, "-map", "[out]", "-map", "0:a?", "-map_metadata", "-1", .. VideoEncoder(info), "-c:a", "copy", .. FastStart(ext)],
                              info, context.ProgressFor(0, 1), context: context);
        return output;
    }

    /// <summary>A preview frame at <paramref name="time"/> with the areas active then already covered,
    /// using the same filters as the saved copy. Null when the frame cannot be read.</summary>
    public static async Task<byte[]?> RedactPreview(string file, double time, IReadOnlyList<VideoRedaction> redactions, bool blur, Rgb color, double blurStrength, int height = 720)
    {
        try
        {
            var active = redactions.Where(r => r.Start <= time + 0.001 && time <= r.End + 0.001).ToList();
            var args = new List<string> { "-ss", FFmpeg.Seconds(time), "-i", file, "-frames:v", "1" };
            if (active.Count == 0)
            {
                args.AddRange(["-vf", $"scale=-2:{height}", "-f", "image2pipe", "-vcodec", "png", "-"]);
            }
            else
            {
                var graph = RedactionGraph(active, blur, color, blurStrength, timed: false, finish: $"scale=-2:{height}[out]");
                args.AddRange(["-filter_complex", graph, "-map", "[out]", "-f", "image2pipe", "-vcodec", "png", "-"]);
            }
            var bytes = await FFmpeg.Capture(args);
            return bytes.Length == 0 ? null : bytes;
        }
        catch (AdawatException)
        {
            return null;
        }
    }

    /// <summary>An MP4 of the audio over an animated waveform, or over a still image.</summary>
    public static async Task<string> Visualize(string file, string? image, VisualizerShape shape, Rgb color, OperationContext context)
    {
        var info = await MediaProbe.Info(file);
        if (!info.HasAudio) throw new AdawatException("This file has no playable audio.");
        var (w, h) = shape.Size();
        var output = Output.PathFor(file, "mp4", "visualizer");
        var hex = $"0x{(int)(color.R * 255):X2}{(int)(color.G * 255):X2}{(int)(color.B * 255):X2}";
        // draw=full paints the chosen colour as is; the default blending adds overlapping samples until the colour overflows.
        List<string> args = image != null
            ? ["-loop", "1", "-framerate", "15", "-i", image, "-i", file, "-filter_complex",
               $"[0:v]scale={w}:{h}:force_original_aspect_ratio=decrease:force_divisible_by=2,format=rgba,pad={w}:{h}:(ow-iw)/2:(oh-ih)/2:black,format=yuv420p[v]", "-map", "[v]", "-map", "1:a:0"]
            : ["-i", file, "-filter_complex", $"[0:a]showwaves=s={(w - w / 8) / 2 * 2}x{h / 3 / 2 * 2}:mode=cline:rate=30:colors={hex}:scale=sqrt:draw=full,format=rgba,pad={w}:{h}:(ow-iw)/2:(oh-ih)/2:black,format=yuv420p[v]",
               "-map", "[v]", "-map", "0:a:0"];
        args.AddRange([.. FFmpeg.H264, "-c:a", FFmpeg.Aac, "-b:a", "192k", "-shortest", "-movflags", "+faststart", output]);
        try { await FFmpeg.Run(args, info.Duration, context.ProgressFor(0, 1), context.Cancellation); }
        catch { MediaOps.TryDelete(output); throw; }
        return output;
    }

    /// <summary>Channel order for the layouts ffprobe names, so quad or 2.1 files are not mistaken for 4.0 or 3.0.</summary>
    private static readonly Dictionary<string, string[]> ChannelLayouts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["2.1"] = ["FL", "FR", "LFE"],
        ["3.0"] = ["FL", "FR", "FC"],
        ["3.0(back)"] = ["FL", "FR", "BC"],
        ["4.0"] = ["FL", "FR", "FC", "BC"],
        ["quad"] = ["FL", "FR", "BL", "BR"],
        ["quad(side)"] = ["FL", "FR", "SL", "SR"],
        ["5.0"] = ["FL", "FR", "FC", "BL", "BR"],
        ["5.0(side)"] = ["FL", "FR", "FC", "SL", "SR"],
        ["5.1"] = ["FL", "FR", "FC", "LFE", "BL", "BR"],
        ["5.1(side)"] = ["FL", "FR", "FC", "LFE", "SL", "SR"],
        ["hexagonal"] = ["FL", "FR", "FC", "BL", "BR", "BC"],
        ["6.1"] = ["FL", "FR", "FC", "LFE", "BC", "SL", "SR"],
        ["6.1(back)"] = ["FL", "FR", "FC", "LFE", "BL", "BR", "BC"],
        ["6.1(front)"] = ["FL", "FR", "LFE", "FLC", "FRC", "SL", "SR"],
        ["7.1"] = ["FL", "FR", "FC", "LFE", "BL", "BR", "SL", "SR"],
        ["7.1(wide)"] = ["FL", "FR", "FC", "LFE", "BL", "BR", "FLC", "FRC"],
        ["7.1(wide-side)"] = ["FL", "FR", "FC", "LFE", "FLC", "FRC", "SL", "SR"],
        ["octagonal"] = ["FL", "FR", "FC", "BL", "BR", "BC", "SL", "SR"],
        ["5.1.2"] = ["FL", "FR", "FC", "LFE", "SL", "SR", "TFL", "TFR"],
        ["5.1.2(back)"] = ["FL", "FR", "FC", "LFE", "BL", "BR", "TFL", "TFR"],
        ["5.1.4"] = ["FL", "FR", "FC", "LFE", "SL", "SR", "TFL", "TFR", "TBL", "TBR"],
        ["7.1.2"] = ["FL", "FR", "FC", "LFE", "BL", "BR", "SL", "SR", "TFL", "TFR"],
        ["7.1.4"] = ["FL", "FR", "FC", "LFE", "BL", "BR", "SL", "SR", "TFL", "TFR", "TBL", "TBR"],
    };

    private static (double Left, double Right) ChannelWeight(string channel) => channel switch
    {
        "FL" or "TFL" or "TBL" or "SSL" or "TSL" => (1, 0),
        "FR" or "TFR" or "TBR" or "SSR" or "TSR" => (0, 1),
        "FC" => (0.707, 0.707),
        "LFE" or "LFE2" => (0.5, 0.5),
        "BL" or "SL" or "FLC" or "WL" or "SDL" => (0.707, 0),
        "BR" or "SR" or "FRC" or "WR" or "SDR" => (0, 0.707),
        "BC" or "TFC" or "TBC" or "BFC" => (0.5, 0.5),
        _ => (0.5, 0.5),
    };

    /// <summary>Short names for each source channel, following the reported layout when it is known.</summary>
    public static string[] ChannelNames(MediaInfo info)
    {
        var channels = Math.Max(1, info.AudioChannels);
        if (channels == 1) return ["M"];
        if (channels > 2 && info.AudioLayout != null && ChannelLayouts.TryGetValue(info.AudioLayout, out var layout) && layout.Length == channels)
            return layout.Select(channel => channel switch { "FL" => "L", "FR" => "R", "FC" => "C", _ => channel }).ToArray();
        string[] standard = ["L", "R", "C", "LFE", "Ls", "Rs", "Lb", "Rb"];
        return Enumerable.Range(0, channels).Select(i => i < standard.Length ? standard[i] : $"C{i + 1}").ToArray();
    }

    /// <summary>The pan filter for a mono or stereo result with per-side volume; <paramref name="solo"/> previews one source channel.
    /// Surround channels are folded down into left and right with standard weights.</summary>
    public static string ChannelFilter(MediaInfo info, bool mono, double left, double right, int? solo = null)
    {
        var channels = Math.Max(1, info.AudioChannels);
        if (solo is { } s) return $"pan=mono|c0=c{Math.Clamp(s, 0, channels - 1)}";
        double[] leftWeights, rightWeights;
        if (channels == 1)
        {
            leftWeights = [1];
            rightWeights = [1];
        }
        else if (channels == 2)
        {
            leftWeights = [1, 0];
            rightWeights = [0, 1];
        }
        else
        {
            leftWeights = new double[channels];
            rightWeights = new double[channels];
            var layout = info.AudioLayout != null && ChannelLayouts.TryGetValue(info.AudioLayout, out var mapped) && mapped.Length == channels ? mapped : null;
            for (var i = 0; i < channels; i++)
            {
                (leftWeights[i], rightWeights[i]) = layout != null ? ChannelWeight(layout[i]) : i switch
                {
                    0 => (1.0, 0.0),
                    1 => (0.0, 1.0),
                    2 => (0.707, 0.707),
                    3 => (0.5, 0.5),
                    4 => (0.707, 0.0),
                    5 => (0.0, 0.707),
                    6 => (0.5, 0.0),
                    7 => (0.0, 0.5),
                    _ => i % 2 == 0 ? (0.5, 0.0) : (0.0, 0.5),
                };
            }
        }
        static string Sum(List<string> terms) => terms.Count == 0 ? "0*c0" : string.Join("+", terms);
        if (mono)
        {
            var terms = new List<string>();
            for (var i = 0; i < channels; i++)
            {
                var weight = (left * leftWeights[i] + right * rightWeights[i]) * 0.5;
                if (weight != 0) terms.Add($"{N(weight)}*c{i}");
            }
            return $"pan=mono|c0={Sum(terms)}";
        }
        var leftTerms = new List<string>();
        var rightTerms = new List<string>();
        for (var i = 0; i < channels; i++)
        {
            if (leftWeights[i] != 0) leftTerms.Add($"{N(left * leftWeights[i])}*c{i}");
            if (rightWeights[i] != 0) rightTerms.Add($"{N(right * rightWeights[i])}*c{i}");
        }
        return $"pan=stereo|c0={Sum(leftTerms)}|c1={Sum(rightTerms)}";
    }

    public static async Task<string> ConvertChannels(string file, bool mono, double left, double right, OperationContext context)
    {
        context.Cancellation.ThrowIfCancellationRequested();
        var info = await MediaProbe.Info(file, context.Cancellation);
        if (!info.HasAudio) throw new AdawatException("Choose Mono or Stereo for a file with an audio track.");
        // Copy every video stream, including an attached cover picture that MediaProbe does not count as a video track.
        var args = new List<string> { "-map", "0:v?", "-map", "0:a:0", "-map_metadata", "0", "-c:v", "copy", "-af", ChannelFilter(info, mono, left, right) };
        args.AddRange(MediaOps.AudioCodec(FileKinds.Ext(file), info.AudioBits >= 24));
        var output = Output.PathFor(file, FileKinds.Ext(file), mono ? "mono" : "stereo");
        await MediaOps.Encode(file, output, args, info, context.ProgressFor(0, 1), context: context);
        return output;
    }

    /// <summary>A layout name the pan filter accepts for the reported channel layout, or a plain channel count.</summary>
    private static string BleepLayout(int channels, string? layout)
    {
        if (layout != null && (layout.Equals("stereo", StringComparison.OrdinalIgnoreCase) && channels == 2
                               || ChannelLayouts.TryGetValue(layout, out var mapped) && mapped.Length == channels))
            return layout;
        return $"{channels}c";
    }

    /// <summary>The bleep filter graph. <paramref name="offset"/> and <paramref name="length"/> preview a slice of the file,
    /// shifting the ranges so the filter's timestamps (which start at zero) still line up. The tone is laid out like
    /// the source, so stereo and surround files keep their channels instead of collapsing to mono.</summary>
    public static string BleepFilter(IReadOnlyList<(double Start, double End)> ranges, double duration, double offset = 0, double? length = null,
                                     int channels = 1, string? layout = null)
    {
        var window = length ?? duration;
        var end = offset + window;
        var active = new List<(double Start, double End)>();
        foreach (var range in ranges)
        {
            var start = Math.Max(range.Start, offset) - offset;
            var stop = Math.Min(range.End, end) - offset;
            if (stop - start > 0.001) active.Add((Math.Clamp(start, 0, window), Math.Clamp(stop, 0, window)));
        }
        if (active.Count == 0) return "[0:a:0]aresample=48000[a]";
        var windows = string.Join("+", active.Select(r => $"between(t\\,{N(r.Start)}\\,{N(r.End)})"));
        var source = "aresample=48000";
        var tone = $"sine=frequency=1000:sample_rate=48000:duration={N(window)},volume=0.3";
        var count = Math.Max(1, channels);
        if (count > 1)
        {
            var name = BleepLayout(count, layout);
            var identity = string.Join("|", Enumerable.Range(0, count).Select(i => $"c{i}=c{i}"));
            var duplicate = string.Join("|", Enumerable.Range(0, count).Select(i => $"c{i}=c0"));
            source += $",pan={name}|{identity}";
            tone += $",pan={name}|{duplicate}";
        }
        return $"[0:a:0]{source},volume=0:enable='{windows}'[muted];"
             + $"{tone},volume=0:enable='not({windows})'[tone];"
             + "[muted][tone]amix=inputs=2:duration=first:normalize=0[a]";
    }

    /// <summary>Replaces each range with a 1 kHz tone; video, if any, is copied untouched.</summary>
    public static async Task<string> Bleep(string file, IReadOnlyList<(double Start, double End)> ranges, OperationContext? context, string? target = null)
    {
        if (ranges.Count == 0) throw new AdawatException("Add at least one bleep range.");
        context?.Cancellation.ThrowIfCancellationRequested();
        var info = await MediaProbe.Info(file, context?.Cancellation ?? default);
        if (!info.HasAudio) throw new AdawatException("This file has no audio track.");
        var ext = target != null ? FileKinds.Ext(target) : FileKinds.Ext(file);
        var output = target ?? Output.PathFor(file, ext, "bleeped");
        var args = new List<string>
        {
            "-filter_complex", BleepFilter(ranges, info.Duration, channels: info.AudioChannels, layout: info.AudioLayout),
            "-map", "0:v?", "-map", "[a]", "-map_metadata", "0", "-c:v", "copy",
        };
        if (ext is "mp4" or "mov" or "m4v") args.AddRange(["-movflags", "+faststart"]);
        args.AddRange(MediaOps.AudioCodec(ext, info.AudioBits >= 24));
        await MediaOps.Encode(file, output, args, info, context?.ProgressFor(0, 1), context: context);
        return output;
    }

    /// <summary>A short temporary rendering for in-window previews (channel output, bleeps).</summary>
    public static async Task<string> PreviewAudio(string file, string filter, bool complex, CancellationToken cancellation = default,
                                                   double? start = null, double? length = null)
    {
        var output = Path.Combine(Path.GetTempPath(), "Adawat", $"preview-{Guid.NewGuid():N}.m4a");
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        string[] args = complex ? ["-filter_complex", filter, "-map", "[a]"] : ["-vn", "-map", "0:a:0", "-af", filter];
        string[] codec = ["-c:a", FFmpeg.Aac, "-b:a", "160k"];
        string[]? input = start is { } s ? ["-ss", FFmpeg.Seconds(s), "-t", FFmpeg.Seconds(length ?? 10)] : null;
        var context = new OperationContext(cancellation: cancellation);
        await MediaOps.Encode(file, output, [.. args, .. codec], new MediaInfo(), null, input, context);
        return output;
    }

    /// <summary>A small picture of the video at <paramref name="time"/>, for timelines and previews.</summary>
    public static async Task<byte[]?> Thumbnail(string file, double time, int height = 120)
    {
        try { return await FFmpeg.Capture(["-ss", FFmpeg.Seconds(time), "-i", file, "-frames:v", "1", "-vf", $"scale=-2:{height}", "-f", "image2pipe", "-vcodec", "png", "-"]); }
        catch (AdawatException) { return null; }
    }
}

/// <summary>Streams filtered BGRA preview frames while a redacted video plays, using the same filters as the saved copy.</summary>
public sealed class RedactPreviewStream : IDisposable
{
    public int Width { get; }
    public int Height { get; }
    public event Action<byte[]>? FrameReady;
    public event Action? Ended;

    private readonly System.Diagnostics.Process _process;
    private readonly CancellationTokenSource _cancel = new();
    private bool _started;
    private volatile bool _disposed;

    private RedactPreviewStream(System.Diagnostics.Process process, int width, int height)
    {
        _process = process;
        Width = width;
        Height = height;
    }

    /// <summary>Starts ffmpeg paused at <paramref name="start"/>; call <see cref="Start"/> after subscribing to frames.</summary>
    public static RedactPreviewStream? Create(string file, double start, IReadOnlyList<VideoRedaction> redactions, bool blur, Rgb color, double blurStrength,
                                             int width, int height, double fps = 15)
    {
        try
        {
            var ffmpeg = ProcessRunner.Require("ffmpeg");
            var shifted = redactions.Where(r => r.End > start + 0.001)
                .Select(r => r with { Start = Math.Max(0, r.Start - start), End = Math.Max(0, r.End - start) }).ToList();
            var finish = $"fps={fps.ToString(CultureInfo.InvariantCulture)},scale={width}:{height}[out]";
            var graph = MediaTools.RedactionGraph(shifted, blur, color, blurStrength, timed: true, finish);
            var args = new List<string>
            {
                "-hide_banner", "-nostdin", "-loglevel", "error",
                "-ss", FFmpeg.Seconds(start), "-re", "-i", file,
                "-filter_complex", graph, "-map", "[out]",
                "-f", "rawvideo", "-pix_fmt", "bgra", "-",
            };
            var info = new System.Diagnostics.ProcessStartInfo(ffmpeg)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            };
            foreach (var arg in args) info.ArgumentList.Add(arg);
            var process = new System.Diagnostics.Process { StartInfo = info };
            if (!process.Start())
            {
                process.Dispose();
                return null;
            }
            _ = process.StandardError.ReadToEndAsync();
            return new RedactPreviewStream(process, width, height);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public void Start()
    {
        if (_started || _disposed) return;
        _started = true;
        Pump();
    }

    private async void Pump()
    {
        var frameBytes = Width * Height * 4;
        var buffer = new byte[frameBytes];
        try
        {
            while (!_disposed)
            {
                var read = 0;
                while (read < frameBytes)
                {
                    var n = await _process.StandardOutput.BaseStream.ReadAsync(buffer.AsMemory(read, frameBytes - read), _cancel.Token).ConfigureAwait(false);
                    if (n == 0) return;
                    read += n;
                }
                var frame = new byte[frameBytes];
                Buffer.BlockCopy(buffer, 0, frame, 0, frameBytes);
                FrameReady?.Invoke(frame);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception) { }
        finally
        {
            if (!_disposed) Ended?.Invoke();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _cancel.Cancel(); } catch (ObjectDisposedException) { }
        try { if (!_process.HasExited) _process.Kill(entireProcessTree: true); } catch { }
        try { _process.Dispose(); } catch { }
        try { _cancel.Dispose(); } catch { }
    }
}
