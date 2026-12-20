using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Adawat.Core.Media;

public enum RecordingQuality
{
    Light,
    Balanced,
    High,
    Original,
}

public enum RecordingAudio
{
    None,
    System,
    Microphone,
    SystemAndMicrophone,
}

/// <summary>The encoder settings behind each recording quality choice.</summary>
public sealed record RecordingPreset(int MaxWidth, int MaxHeight, int Fps, int Crf, string Preset)
{
    public static RecordingPreset For(RecordingQuality quality) => quality switch
    {
        RecordingQuality.Light => new(1280, 720, 30, 28, "veryfast"),
        RecordingQuality.High => new(1920, 1080, 60, 20, "veryfast"),
        RecordingQuality.Original => new(0, 0, 30, 18, "veryfast"),
        _ => new(1920, 1080, 30, 24, "veryfast"),
    };
}

/// <summary>Screen area (physical pixels) and encoding choices for one recording.</summary>
public sealed record RecordingOptions
{
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public bool ShowCursor { get; init; } = true;
    public RecordingQuality Quality { get; init; } = RecordingQuality.Balanced;
    public RecordingAudio Audio { get; init; } = RecordingAudio.None;
    /// <summary>WASAPI endpoint id of the microphone, or null/empty for the Windows default.</summary>
    public string? MicrophoneId { get; init; }
    public string OutputFolder { get; init; } = Output.Downloads;
}

public sealed record RecordingResult(string Path, bool HasAudio, string? Warning);

/// <summary>
/// Records a screen region with bundled ffmpeg (gdigrab + H.264) to a temporary Matroska file,
/// captures system loopback and/or microphone audio with WASAPI into WAV files, and on stop
/// remuxes video with AAC audio into an MP4 in the output folder.
/// </summary>
public sealed class ScreenRecorder : IDisposable
{
    private readonly RecordingOptions _options;
    private readonly TempFolder _temp = new();
    private readonly Stopwatch _clock = new();
    private readonly List<WasapiCaptureSession> _sessions = [];
    private readonly List<string> _audioPaths = [];
    private readonly List<string> _warnings = [];
    private readonly StringBuilder _error = new();
    private readonly object _errorLock = new();
    private readonly ManualResetEventSlim _inputReady = new(false);
    private Process? _process;
    private string? _videoPath;
    private bool _started;
    private bool _stopped;
    private bool _disposed;

    public ScreenRecorder(RecordingOptions options)
    {
        if (options.Width <= 0 || options.Height <= 0) throw new AdawatException("The recording area is empty.");
        _options = options;
    }

    public bool IsAlive
    {
        get
        {
            if (!_started || _stopping || _process is not { } process) return false;
            try { return !process.HasExited; } catch (InvalidOperationException) { return false; }
        }
    }
    public TimeSpan Elapsed => _clock.Elapsed;
    public IReadOnlyList<string> Warnings => _warnings;

    public static bool IsAvailable => ProcessRunner.Find("ffmpeg") != null;

    private bool _stopping;

    /// <summary>Launches ffmpeg and the requested audio capture. Call on a worker thread.</summary>
    public void Start()
    {
        if (_started) throw new InvalidOperationException("Recording already started.");
        var ffmpeg = ProcessRunner.Require("ffmpeg");
        _videoPath = _temp.File("video.mkv");
        var preset = RecordingPreset.For(_options.Quality);
        var scale = preset.MaxWidth > 0 && preset.MaxHeight > 0
            ? $"scale=w='min(iw,{preset.MaxWidth})':h='min(ih,{preset.MaxHeight})':force_original_aspect_ratio=decrease:force_divisible_by=2,format=yuv420p"
            : "scale=trunc(iw/2)*2:trunc(ih/2)*2,format=yuv420p";

        var args = new List<string>
        {
            "-hide_banner", "-nostats", "-loglevel", "info", "-y",
            "-f", "gdigrab",
            "-framerate", preset.Fps.ToString(CultureInfo.InvariantCulture),
            "-draw_mouse", _options.ShowCursor ? "1" : "0",
            "-offset_x", _options.X.ToString(CultureInfo.InvariantCulture),
            "-offset_y", _options.Y.ToString(CultureInfo.InvariantCulture),
            "-video_size", $"{_options.Width}x{_options.Height}",
            "-i", "desktop",
            "-vf", scale,
            "-c:v", "libx264",
            "-preset", preset.Preset,
            "-crf", preset.Crf.ToString(CultureInfo.InvariantCulture),
            "-pix_fmt", "yuv420p",
            "-an",
            _videoPath,
        };

        var info = new ProcessStartInfo(ffmpeg)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var arg in args) info.ArgumentList.Add(arg);

        var process = new Process { StartInfo = info };
        process.OutputDataReceived += (_, _) => { };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data == null) return;
            lock (_errorLock)
            {
                _error.AppendLine(e.Data);
                if (_error.Length > 32_000) _error.Remove(0, _error.Length - 16_000);
            }
            if (e.Data.Contains("Input #0, gdigrab", StringComparison.Ordinal)) _inputReady.Set();
            if (e.Data.Contains("Error", StringComparison.OrdinalIgnoreCase)) _inputReady.Set();
        };
        _process = process;
        try
        {
            if (!process.Start()) throw new AdawatException("Could not start ffmpeg.");
        }
        catch (Exception e)
        {
            throw new AdawatException($"Could not start ffmpeg: {e.Message}");
        }
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        var deadline = Environment.TickCount64 + 3000;
        while (!_inputReady.Wait(5))
        {
            if (process.HasExited) break;
            if (Environment.TickCount64 > deadline) break;
        }
        if (process.HasExited)
        {
            process.WaitForExit(500);
            var tail = TailError();
            throw new AdawatException($"Could not start screen recording: {tail}");
        }

        _started = true;
        _clock.Start();

        var wantSystem = _options.Audio is RecordingAudio.System or RecordingAudio.SystemAndMicrophone;
        var wantMic = _options.Audio is RecordingAudio.Microphone or RecordingAudio.SystemAndMicrophone;
        if (wantSystem) TryStartAudio(true, "system.wav", "System audio");
        if (wantMic) TryStartAudio(false, "microphone.wav", "Microphone", _options.MicrophoneId);
    }

    private void TryStartAudio(bool loopback, string fileName, string label, string? deviceId = null)
    {
        var path = _temp.File(fileName);
        var session = new WasapiCaptureSession(path, loopback, _clock, deviceId);
        try
        {
            session.Start();
            _sessions.Add(session);
            _audioPaths.Add(path);
            return;
        }
        catch (Exception e)
        {
            try { session.Dispose(); } catch { }
            try { if (File.Exists(path)) File.Delete(path); } catch { }

            // If a chosen microphone was unplugged between opening the window and pressing Start,
            // fall back to the default recording device instead of silently losing the microphone.
            if (!string.IsNullOrWhiteSpace(deviceId))
            {
                var fallback = new WasapiCaptureSession(path, loopback, _clock);
                try
                {
                    fallback.Start();
                    _sessions.Add(fallback);
                    _audioPaths.Add(path);
                    _warnings.Add($"{label}: the selected device was unavailable ({e.Message}); the default device was used instead.");
                }
                catch (Exception fallbackError)
                {
                    try { fallback.Dispose(); } catch { }
                    try { if (File.Exists(path)) File.Delete(path); } catch { }
                    _warnings.Add($"{label}: {fallbackError.Message}");
                }
                return;
            }
            _warnings.Add($"{label}: {e.Message}");
        }
    }

    public string TailError()
    {
        lock (_errorLock)
        {
            var lines = _error.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return lines.Length == 0 ? "ffmpeg stopped" : string.Join(" ", lines.TakeLast(3));
        }
    }

    /// <summary>Stops recording, finalizes the MP4 and cleans up temporary files. Call once.</summary>
    public async Task<RecordingResult> StopAsync()
    {
        if (!_started) throw new InvalidOperationException("Recording has not started.");
        if (_stopped) throw new InvalidOperationException("Recording already stopped.");
        _stopped = true;
        _stopping = true;

        if (_process is { } process && !process.HasExited)
        {
            try
            {
                await process.StandardInput.WriteAsync('q').ConfigureAwait(false);
                await process.StandardInput.FlushAsync().ConfigureAwait(false);
                process.StandardInput.Close();
            }
            catch (Exception) { }
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            try
            {
                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                try { await process.WaitForExitAsync().ConfigureAwait(false); } catch { }
            }
        }
        try { _process?.WaitForExit(); } catch { }

        _clock.Stop();
        foreach (var session in _sessions)
        {
            try { session.Stop(); } catch { }
            try { session.Dispose(); } catch { }
        }
        _sessions.Clear();

        if (_videoPath == null || !File.Exists(_videoPath) || new FileInfo(_videoPath).Length == 0)
        {
            var reason = TailError();
            throw new AdawatException($"Screen recording failed: {reason}");
        }

        var audio = _audioPaths.Where(p => File.Exists(p) && new FileInfo(p).Length > 128).ToList();
        var merged = _temp.File("merged.mp4");
        var hasAudio = audio.Count > 0;
        if (hasAudio)
        {
            try
            {
                await MergeAsync(_videoPath, audio, merged).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                _warnings.Add($"Audio could not be merged: {e.Message}");
                hasAudio = false;
                try { if (File.Exists(merged)) File.Delete(merged); } catch { }
            }
        }
        if (!hasAudio)
            await MergeAsync(_videoPath, [], merged).ConfigureAwait(false);

        Directory.CreateDirectory(_options.OutputFolder);
        var output = Output.Unique(Path.Combine(_options.OutputFolder, $"Recording {DateTime.Now:yyyy-MM-dd HHmmss}.mp4"));
        File.Move(merged, output, overwrite: false);
        return new RecordingResult(output, hasAudio, _warnings.Count > 0 ? string.Join(" | ", _warnings) : null);
    }

    private static async Task MergeAsync(string video, IReadOnlyList<string> audio, string output)
    {
        var ffmpeg = ProcessRunner.Require("ffmpeg");
        var args = new List<string> { "-hide_banner", "-nostdin", "-loglevel", "error", "-y", "-i", video };
        foreach (var path in audio) { args.Add("-i"); args.Add(path); }
        if (audio.Count == 0)
        {
            args.AddRange(["-map", "0:v:0", "-c", "copy", "-movflags", "+faststart", output]);
        }
        else if (audio.Count == 1)
        {
            args.AddRange([
                "-map", "0:v:0", "-map", "1:a:0", "-c:v", "copy",
                "-c:a", "aac", "-b:a", "192k", "-shortest", "-movflags", "+faststart", output,
            ]);
        }
        else
        {
            args.AddRange([
                "-filter_complex", "[1:a][2:a]amix=inputs=2:duration=longest:dropout_transition=0[a]",
                "-map", "0:v:0", "-map", "[a]", "-c:v", "copy",
                "-c:a", "aac", "-b:a", "192k", "-shortest", "-movflags", "+faststart", output,
            ]);
        }
        var result = await ProcessRunner.Run(ffmpeg, args).ConfigureAwait(false);
        if (result.ExitCode != 0)
        {
            var lines = result.Error.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            throw new AdawatException(lines.Length == 0 ? $"ffmpeg exited with {result.ExitCode}" : lines[^1]);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _stopping = true;
        if (_process is { } process)
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
            try { process.Dispose(); } catch { }
        }
        foreach (var session in _sessions)
        {
            try { session.Stop(); } catch { }
            try { session.Dispose(); } catch { }
        }
        _sessions.Clear();
        _inputReady.Dispose();
        _temp.Dispose();
    }
}
