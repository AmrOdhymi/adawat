using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// Unelevated side of the sensor helper. A background thread holds one named-pipe connection,
/// parses the helper's JSON lines and feeds <see cref="SystemMonitor"/>; the UI never waits on it.
/// </summary>
internal static class SensorBridge
{
    internal const string PipeName = "Adawat.Sensors.v1";

    private static readonly object Gate = new();
    private static readonly object WriteGate = new();
    private static Thread? _thread;
    private static NamedPipeClientStream? _pipe;
    private static volatile bool _running;
    private static volatile bool _connected;
    private static volatile bool _linkAlive;
    private static int _generation;
    private static long _lastLine;
    private static double? _cpu;
    private static double? _gpu;
    private static double? _fps;
    private static string _helperStatus = "";

    public static bool IsStarted => _thread != null;

    /// <summary>Connected and the last line is recent enough to trust.</summary>
    public static bool Connected =>
        _connected && Environment.TickCount64 - Interlocked.Read(ref _lastLine) < 3500;

    /// <summary>True while the pipe itself is open, even if no data line has arrived yet.</summary>
    public static bool LinkAlive => _linkAlive;

    /// <summary>
    /// Waits for the helper to close the pipe after "quit". Used by the exit path so Adawat does
    /// not leave an elevated helper or its PresentMon child running; false means it did not leave.
    /// </summary>
    public static bool WaitForLinkClosed(int milliseconds)
    {
        var until = Environment.TickCount64 + milliseconds;
        while (_linkAlive && Environment.TickCount64 < until) Thread.Sleep(25);
        return !_linkAlive;
    }

    public static void Start()
    {
        lock (Gate)
        {
            if (_thread != null) return;
            _running = true;
            var generation = ++_generation;
            SystemMonitor.TemperatureProvider = () =>
                (Connected ? _cpu : null, Connected ? _gpu : null);
            SystemMonitor.FpsProvider = () => Connected ? _fps : null;
            _thread = new Thread(() => Loop(generation))
            {
                IsBackground = true,
                Name = "Adawat sensor bridge",
            };
            _thread.Start();
        }
    }

    public static void Stop()
    {
        lock (Gate)
        {
            _running = false;
            _generation++;
            _connected = false;
            _linkAlive = false;
            try { _pipe?.Dispose(); } catch { }
            _pipe = null;
            _thread = null;
            SystemMonitor.TemperatureProvider = null;
            SystemMonitor.FpsProvider = null;
        }
    }

    /// <summary>Sends a command line to the helper. Safe to call when it is not connected.</summary>
    public static void Send(string command)
    {
        var pipe = _pipe;
        if (pipe is null) return;
        try
        {
            lock (WriteGate)
            {
                var bytes = Encoding.UTF8.GetBytes(command + "\n");
                pipe.Write(bytes, 0, bytes.Length);
                pipe.Flush();
            }
        }
        catch
        {
            // The reader loop will notice the broken connection and reconnect.
        }
    }

    private static bool FpsWanted =>
        Settings.Current.TaskbarFps || (Settings.Current.SensorOverlayEnabled && Settings.Current.SensorOverlayFps);

    /// <summary>Asks the helper for frames when either the taskbar FPS widget or the overlay needs them.</summary>
    public static void SyncFps() => Send(FpsWanted ? "fps:on" : "fps:off");

    public static string Describe()
    {
        if (!Connected)
        {
            return string.IsNullOrWhiteSpace(_helperStatus)
                ? "Helper: not running"
                : $"Helper: not running · {_helperStatus}";
        }

        var parts = new List<string>();
        if (_cpu is { } cpu) parts.Add($"CPU {cpu:0}°");
        if (_gpu is { } gpu) parts.Add($"GPU {gpu:0}°");
        if (_fps is { } fps) parts.Add($"FPS {fps:0}");
        if (!string.IsNullOrWhiteSpace(_helperStatus)) parts.Add(_helperStatus);
        return parts.Count == 0 ? "Helper: running" : "Helper: running · " + string.Join(" · ", parts);
    }

    private static void Loop(int generation)
    {
        bool Active() => _running && generation == _generation;
        while (Active())
        {
            NamedPipeClientStream? pipe = null;
            try
            {
                pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
                pipe.Connect(150);
                if (!Active()) break;
                _pipe = pipe;
                _connected = true;
                _linkAlive = true;
                Interlocked.Exchange(ref _lastLine, Environment.TickCount64);
                SyncFps();

                using var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 1024, leaveOpen: true);
                while (Active() && pipe.IsConnected)
                {
                    var line = reader.ReadLine();
                    if (line is null) break;
                    Parse(line);
                }
            }
            catch
            {
                // Helper stopped, is starting, or the pipe was torn down. Retry below.
            }
            finally
            {
                // A stopped loop must not clear the connection flag of a newer generation.
                if (generation == _generation)
                {
                    _connected = false;
                    _linkAlive = false;
                }
                if (ReferenceEquals(_pipe, pipe)) _pipe = null;
                try { pipe?.Dispose(); } catch { }
            }

            // Poll quickly so the button feels instant once the elevated helper opens its pipe.
            if (Active()) Thread.Sleep(200);
        }
    }

    private static void Parse(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            _cpu = Number(root, "cpuTemp");
            _gpu = Number(root, "gpuTemp");
            _fps = Number(root, "fps");
            if (root.TryGetProperty("status", out var status) && status.ValueKind == JsonValueKind.String)
            {
                _helperStatus = status.GetString() ?? "";
            }
            Interlocked.Exchange(ref _lastLine, Environment.TickCount64);
        }
        catch
        {
            // A truncated line mid-write is not fatal; the next one arrives in a second.
        }
    }

    private static double? Number(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetDouble(out var number)
            ? number
            : null;
}
