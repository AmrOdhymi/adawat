using System.Text.Json;

namespace Adawat.Core;

/// <summary>One playable file in a queue.</summary>
public sealed class MusicTrack
{
    public string Path { get; set; } = "";

    public string Title => System.IO.Path.GetFileNameWithoutExtension(Path);

    public override string ToString() => Title;
}

/// <summary>A named, ordered queue of tracks. Several queues can exist; one is active.</summary>
public sealed class MusicQueue
{
    public string Name { get; set; } = "Queue";
    public List<string> Tracks { get; set; } = [];
}

/// <summary>Everything the music player remembers between runs.</summary>
public sealed class MusicState
{
    public List<MusicQueue> Queues { get; set; } = [];
    public int Active { get; set; }
    public int Index { get; set; }
    public double Volume { get; set; } = 0.7;
    public bool Shuffle { get; set; }
    public bool Repeat { get; set; }
}

/// <summary>
/// The music queues, persisted in %APPDATA%\Adawat\music.json. File playback itself lives in the
/// app layer; this class only owns the ordered lists, the active queue and the last position.
/// </summary>
public static class MusicLibrary
{
    public static readonly string[] Extensions =
    [
        // Audio
        ".mp3", ".wav", ".wma", ".m4a", ".aac", ".flac", ".ogg", ".opus",
        // Video containers: played for their audio track, with no video surface.
        ".mp4", ".m4v", ".mov", ".wmv", ".avi", ".mkv", ".webm", ".mpg", ".mpeg", ".3gp",
    ];

    private static readonly string FilePath = Path.Combine(Settings.Folder, "music.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static readonly object Gate = new();

    private static MusicState? _state;

    /// <summary>Raised after any change to the queues, the selection, the volume or the flags.</summary>
    public static event Action? Changed;

    public static MusicState State
    {
        get
        {
            lock (Gate)
            {
                EnsureLocked();
                return _state!;
            }
        }
    }

    public static MusicQueue? ActiveQueue
    {
        get
        {
            var state = State;
            return state.Queues.Count == 0 ? null : state.Queues[Math.Clamp(state.Active, 0, state.Queues.Count - 1)];
        }
    }

    public static string? CurrentTrack
    {
        get
        {
            var queue = ActiveQueue;
            if (queue is null || queue.Tracks.Count == 0) return null;
            return queue.Tracks[stateIndex(queue)];
        }
    }

    private static int stateIndex(MusicQueue queue)
    {
        var state = State;
        return Math.Clamp(state.Index, 0, Math.Max(0, queue.Tracks.Count - 1));
    }

    /// <summary>Adds files or folders to a queue (the active one by default), at the end or at an index.</summary>
    public static int AddFiles(IEnumerable<string> paths, int? queueIndex = null, int? insertAt = null)
    {
        var tracks = Expand(paths);
        if (tracks.Count == 0) return 0;
        lock (Gate)
        {
            EnsureLocked();
            var state = _state!;
            if (state.Queues.Count == 0) state.Queues.Add(new MusicQueue { Name = "Queue 1" });
            var index = Math.Clamp(queueIndex ?? state.Active, 0, state.Queues.Count - 1);
            var queue = state.Queues[index];
            var wasEmpty = queue.Tracks.Count == 0;
            var at = insertAt is { } position ? Math.Clamp(position, 0, queue.Tracks.Count) : queue.Tracks.Count;
            queue.Tracks.InsertRange(at, tracks);
            if (index == state.Active)
            {
                // Keep the current track current, except when the queue was empty: then the first
                // added file is the natural selection.
                if (wasEmpty) state.Index = 0;
                else if (state.Index >= at) state.Index += tracks.Count;
            }
            SaveLocked();
        }
        Raise();
        return tracks.Count;
    }

    public static MusicQueue NewQueue(string? name = null)
    {
        MusicQueue queue;
        lock (Gate)
        {
            EnsureLocked();
            var state = _state!;
            queue = new MusicQueue { Name = name ?? $"Queue {state.Queues.Count + 1}" };
            state.Queues.Add(queue);
            state.Active = state.Queues.Count - 1;
            state.Index = 0;
            SaveLocked();
        }
        Raise();
        return queue;
    }

    public static void DeleteQueue(int index)
    {
        lock (Gate)
        {
            EnsureLocked();
            var state = _state!;
            if (state.Queues.Count <= 1 || index < 0 || index >= state.Queues.Count) return;
            state.Queues.RemoveAt(index);
            if (state.Active > index) state.Active--;
            state.Active = Math.Clamp(state.Active, 0, state.Queues.Count - 1);
            state.Index = 0;
            SaveLocked();
        }
        Raise();
    }

    /// <summary>Renames a queue; empty names are ignored so a row never loses its label.</summary>
    public static void RenameQueue(int index, string? name)
    {
        var clean = (name ?? "").Trim();
        if (clean.Length == 0) return;
        if (clean.Length > 80) clean = clean[..80];
        lock (Gate)
        {
            EnsureLocked();
            var state = _state!;
            if (index < 0 || index >= state.Queues.Count) return;
            state.Queues[index].Name = clean;
            SaveLocked();
        }
        Raise();
    }

    public static void SelectQueue(int index)
    {
        lock (Gate)
        {
            EnsureLocked();
            var state = _state!;
            if (index < 0 || index >= state.Queues.Count) return;
            state.Active = index;
            state.Index = 0;
            SaveLocked();
        }
        Raise();
    }

    public static void SelectTrack(int index)
    {
        lock (Gate)
        {
            EnsureLocked();
            var state = _state!;
            var queue = ActiveQueueLocked();
            if (queue is null || index < 0 || index >= queue.Tracks.Count) return;
            state.Index = index;
            SaveLocked();
        }
        Raise();
    }

    public static void RemoveTrack(int index)
    {
        lock (Gate)
        {
            EnsureLocked();
            var state = _state!;
            var queue = ActiveQueueLocked();
            if (queue is null || index < 0 || index >= queue.Tracks.Count) return;
            queue.Tracks.RemoveAt(index);
            if (state.Index > index) state.Index--;
            state.Index = queue.Tracks.Count == 0 ? 0 : Math.Clamp(state.Index, 0, queue.Tracks.Count - 1);
            SaveLocked();
        }
        Raise();
    }

    /// <summary>Moves a track inside the active queue; both indexes are positions in the queue.</summary>
    public static void MoveTrack(int from, int to)
    {
        lock (Gate)
        {
            EnsureLocked();
            var state = _state!;
            var queue = ActiveQueueLocked();
            if (queue is null || from < 0 || from >= queue.Tracks.Count) return;
            to = Math.Clamp(to, 0, queue.Tracks.Count - 1);
            if (to == from) return;
            var track = queue.Tracks[from];
            queue.Tracks.RemoveAt(from);
            queue.Tracks.Insert(to, track);
            if (state.Index == from) state.Index = to;
            else if (from < state.Index && to >= state.Index) state.Index--;
            else if (from > state.Index && to <= state.Index) state.Index++;
            SaveLocked();
        }
        Raise();
    }

    /// <summary>Moves a queue in the sidebar order, keeping the same queue active.</summary>
    public static void MoveQueue(int from, int to)
    {
        lock (Gate)
        {
            EnsureLocked();
            var state = _state!;
            if (from < 0 || from >= state.Queues.Count) return;
            to = Math.Clamp(to, 0, state.Queues.Count - 1);
            if (to == from) return;
            var queue = state.Queues[from];
            state.Queues.RemoveAt(from);
            state.Queues.Insert(to, queue);
            if (state.Active == from) state.Active = to;
            else if (from < state.Active && to >= state.Active) state.Active--;
            else if (from > state.Active && to <= state.Active) state.Active++;
            SaveLocked();
        }
        Raise();
    }

    /// <summary>Next track in the active queue, wrapping at the end.</summary>
    public static string? Next(bool auto = false)
    {
        string? path;
        lock (Gate)
        {
            EnsureLocked();
            var state = _state!;
            var queue = ActiveQueueLocked();
            if (queue is null || queue.Tracks.Count == 0) return null;
            if (state.Shuffle && queue.Tracks.Count > 1)
            {
                var next = state.Index;
                while (next == state.Index) next = Random.Shared.Next(queue.Tracks.Count);
                state.Index = next;
            }
            else if (state.Index + 1 < queue.Tracks.Count)
            {
                state.Index++;
            }
            else if (state.Repeat || !auto)
            {
                state.Index = 0;
            }
            else
            {
                state.Index = queue.Tracks.Count - 1;
                SaveLocked();
                return null;
            }
            SaveLocked();
            path = queue.Tracks[state.Index];
        }
        Raise();
        return path;
    }

    /// <summary>Previous track, wrapping to the end from the first one.</summary>
    public static string? Previous()
    {
        string? path;
        lock (Gate)
        {
            EnsureLocked();
            var state = _state!;
            var queue = ActiveQueueLocked();
            if (queue is null || queue.Tracks.Count == 0) return null;
            state.Index = state.Index <= 0 ? queue.Tracks.Count - 1 : state.Index - 1;
            SaveLocked();
            path = queue.Tracks[state.Index];
        }
        Raise();
        return path;
    }

    public static void SetVolume(double volume)
    {
        lock (Gate)
        {
            EnsureLocked();
            _state!.Volume = Math.Clamp(volume, 0, 1);
            SaveLocked();
        }
        Raise();
    }

    public static void ToggleShuffle()
    {
        lock (Gate) { EnsureLocked(); _state!.Shuffle = !_state.Shuffle; SaveLocked(); }
        Raise();
    }

    public static void ToggleRepeat()
    {
        lock (Gate) { EnsureLocked(); _state!.Repeat = !_state.Repeat; SaveLocked(); }
        Raise();
    }

    private static MusicQueue? ActiveQueueLocked()
    {
        var state = _state!;
        return state.Queues.Count == 0 ? null : state.Queues[Math.Clamp(state.Active, 0, state.Queues.Count - 1)];
    }

    /// <summary>File names and dropped folders, filtered to playable extensions.</summary>
    private static List<string> Expand(IEnumerable<string> paths)
    {
        var result = new List<string>();
        foreach (var path in paths)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    result.AddRange(Directory.EnumerateFiles(path, "*", SearchOption.TopDirectoryOnly)
                        .Where(IsMusic));
                }
                else if (File.Exists(path) && IsMusic(path))
                {
                    result.Add(path);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        return result;
    }

    public static bool IsMusic(string path) =>
        Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    private static void EnsureLocked()
    {
        if (_state != null) return;
        try
        {
            if (File.Exists(FilePath))
                _state = JsonSerializer.Deserialize<MusicState>(File.ReadAllText(FilePath), Json);
        }
        catch (Exception e) when (e is IOException or JsonException or NotSupportedException) { }

        _state ??= new MusicState();
        _state.Queues ??= [];
        if (_state.Queues.Count == 0) _state.Queues.Add(new MusicQueue { Name = "Queue 1" });
        _state.Active = Math.Clamp(_state.Active, 0, _state.Queues.Count - 1);
        _state.Volume = Math.Clamp(_state.Volume, 0, 1);
        foreach (var queue in _state.Queues)
        {
            queue.Tracks ??= [];
            if (string.IsNullOrWhiteSpace(queue.Name)) queue.Name = "Queue";
        }
        var trackCount = ActiveQueueLocked()?.Tracks.Count ?? 0;
        _state.Index = trackCount == 0 ? 0 : Math.Clamp(_state.Index, 0, trackCount - 1);
    }

    private static void SaveLocked()
    {
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(_state, Json));
            File.Move(tmp, FilePath, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private static void Raise() => Changed?.Invoke();
}
