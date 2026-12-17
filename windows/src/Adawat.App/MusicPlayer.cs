using System.Windows.Media;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// Owns the single <see cref="MediaPlayer"/> and follows the active music queue. MediaPlayer uses
/// the codecs Windows already has, so MP3, WAV, WMA, M4A and (on Windows 10) FLAC play without an
/// extra package. Video files are opened too but never drawn, so they play as audio only.
/// Unsupported files are reported and skipped instead of stopping the queue.
/// </summary>
public static class MusicPlayer
{
    private static readonly MediaPlayer Player = new();
    private static bool _open;
    private static bool _playing;
    private static string? _path;
    private static int _failures;

    /// <summary>Raised when the playing state or the current track changes.</summary>
    public static event Action? Changed;

    static MusicPlayer()
    {
        Player.MediaOpened += (_, _) =>
        {
            if (!_open) return;
            _failures = 0;
            _playing = true;
            Changed?.Invoke();
        };
        Player.MediaEnded += (_, _) =>
        {
            // A late event from a closed file must not start the next track after Stop().
            if (!_open) return;
            _playing = false;
            Advance(auto: true);
        };
        Player.MediaFailed += (_, e) =>
        {
            if (!_open) return;
            Log.Write($"music failed: {e.ErrorException?.Message ?? e.ErrorException?.GetType().Name}");
            _playing = false;
            _open = false;
            if (++_failures > 8) { _failures = 0; Changed?.Invoke(); return; }
            Advance(auto: true);
        };
    }

    public static bool IsPlaying => _playing;
    public static string? CurrentPath => _path;
    public static TimeSpan Position => _open ? Player.Position : TimeSpan.Zero;
    public static TimeSpan Duration => _open && Player.NaturalDuration.HasTimeSpan ? Player.NaturalDuration.TimeSpan : TimeSpan.Zero;

    /// <summary>Starts or pauses. With no current track it starts the active queue at its selection.</summary>
    public static void PlayPause()
    {
        var path = MusicLibrary.CurrentTrack;
        if (path is null) return;

        if (_open && _playing)
        {
            Player.Pause();
            _playing = false;
            Changed?.Invoke();
            return;
        }

        if (_open && string.Equals(path, _path, StringComparison.OrdinalIgnoreCase))
        {
            Player.Play();
            _playing = true;
            Changed?.Invoke();
            return;
        }

        Open(path);
    }

    public static void PlayTrack(int index)
    {
        MusicLibrary.SelectTrack(index);
        var path = MusicLibrary.CurrentTrack;
        if (path is not null) Open(path);
    }

    public static void Next()
    {
        var path = MusicLibrary.Next();
        if (path is not null) Open(path); else Changed?.Invoke();
    }

    public static void Previous()
    {
        var path = MusicLibrary.Previous();
        if (path is not null) Open(path); else Changed?.Invoke();
    }

    public static void Seek(TimeSpan position)
    {
        if (!_open) return;
        var duration = Duration;
        if (duration > TimeSpan.Zero) Player.Position = position > duration ? duration : position < TimeSpan.Zero ? TimeSpan.Zero : position;
    }

    public static void ApplyVolume()
    {
        Player.Volume = Math.Clamp(MusicLibrary.State.Volume, 0, 1);
    }

    /// <summary>
    /// Stops playback and drops the open file. Needed when the playing queue or its current track
    /// disappears: leaving the file open would keep the audio running with no track left to pause.
    /// </summary>
    public static void Stop()
    {
        _open = false;
        _playing = false;
        _path = null;
        _failures = 0;
        try { Player.Close(); } catch { }
        Changed?.Invoke();
    }

    public static void Shutdown()
    {
        _open = false;
        _playing = false;
        try { Player.Close(); } catch { }
    }

    private static void Advance(bool auto)
    {
        var path = MusicLibrary.Next(auto);
        if (path is null)
        {
            _open = false;
            _playing = false;
            Changed?.Invoke();
            return;
        }
        Open(path);
    }

    private static void Open(string path)
    {
        try
        {
            _path = path;
            Player.Open(new Uri(path, UriKind.Absolute));
            Player.Volume = Math.Clamp(MusicLibrary.State.Volume, 0, 1);
            Player.Play();
            _open = true;
            _playing = true;
            Changed?.Invoke();
        }
        catch (Exception e)
        {
            Log.Write($"music open: {e.Message}");
            _open = false;
            _playing = false;
            Changed?.Invoke();
        }
    }
}
