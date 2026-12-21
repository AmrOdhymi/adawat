using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Adawat.Core;

/// <summary>Where live per-program rates come from.</summary>
public enum NetworkTrafficMode
{
    /// <summary>Unelevated TCP extended statistics; UDP is not attributed per program.</summary>
    TcpOnly,
    /// <summary>Advanced mode: elevated Kernel-Network ETW counting both TCP and UDP.</summary>
    AllTraffic,
}

/// <summary>Cumulative bytes Helper has seen for one program since the ETW session started.</summary>
public sealed class NetworkEtwCounter
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    /// <summary>Representative PID when Windows did not expose the executable path; otherwise 0.</summary>
    public int ProcessId { get; set; }
    public long DownBytes { get; set; }
    public long UpBytes { get; set; }
}

/// <summary>
/// Turns cumulative per-program ETW counters into the same one-second rolling download/upload
/// rates the TCP sampler publishes. A counter that goes backwards is treated as a restarted
/// helper and re-based instead of producing a negative or huge spike.
/// </summary>
public sealed class NetworkEtwRollingWindow
{
    private const double RateWindowSeconds = 1.0;
    private const double ResetGapSeconds = 10;
    /// <summary>How long an advanced-mode sample stays valid before falling back to TCP-only.</summary>
    public const double FreshSeconds = 3.0;
    private const double ClockEpsilon = 0.02;
    private const double MaxCounterBytes = 1UL << 46;

    private readonly Dictionary<string, Counter> _counters = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ProgramHistory> _histories = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<NetworkProcessRate> _rates = [];
    private double _lastAt;
    private bool _ready;

    public bool Ready => _ready;

    public IReadOnlyList<NetworkProcessRate> Rates => _rates;

    public double LastAt => _lastAt;

    public bool IsFresh(double now) => _ready && _lastAt > 0 && now >= _lastAt && now - _lastAt <= FreshSeconds;

    public void Reset()
    {
        _counters.Clear();
        _histories.Clear();
        _rates = [];
        _lastAt = 0;
        _ready = false;
    }

    public void Ingest(IReadOnlyList<NetworkEtwCounter> counters, double now)
    {
        if (_lastAt > 0 && (now <= _lastAt || now - _lastAt < ClockEpsilon)) return;
        var baseline = _lastAt <= 0 || now - _lastAt > ResetGapSeconds;
        var seconds = baseline ? 0 : now - _lastAt;

        var current = new Dictionary<string, RawProgram>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in counters)
        {
            if (item is null) continue;
            var key = string.IsNullOrWhiteSpace(item.Path) ? $"pid:{item.ProcessId}" : item.Path;
            if (!current.TryGetValue(key, out var raw))
            {
                raw = new RawProgram(item.Name ?? "", item.Path ?? "");
                current[key] = raw;
            }
            if (raw.Name.Length == 0 && !string.IsNullOrWhiteSpace(item.Name)) raw.Name = item.Name!;
            if (raw.Path.Length == 0 && !string.IsNullOrWhiteSpace(item.Path)) raw.Path = item.Path!;
            if (item.DownBytes > 0) raw.DownBytes += item.DownBytes;
            if (item.UpBytes > 0) raw.UpBytes += item.UpBytes;
        }

        if (baseline)
        {
            _lastAt = now;
            _counters.Clear();
            _histories.Clear();
            _rates = [];
            _ready = false;
            foreach (var pair in current)
            {
                _counters[pair.Key] = new Counter(pair.Value.DownBytes, pair.Value.UpBytes);
            }
            return;
        }

        _lastAt = now;
        var keys = new HashSet<string>(_histories.Keys, StringComparer.OrdinalIgnoreCase);
        foreach (var key in current.Keys) keys.Add(key);

        var nextHistories = new Dictionary<string, ProgramHistory>(StringComparer.OrdinalIgnoreCase);
        var ranked = new List<NetworkProcessRate>();

        foreach (var key in keys)
        {
            var hasCurrent = current.TryGetValue(key, out var item);
            double downBytes = 0;
            double upBytes = 0;

            if (hasCurrent)
            {
                var totalDown = item!.DownBytes;
                var totalUp = item.UpBytes;
                if (_counters.TryGetValue(key, out var previous))
                {
                    if (totalDown >= previous.Down && totalUp >= previous.Up)
                    {
                        downBytes = totalDown - previous.Down;
                        upBytes = totalUp - previous.Up;
                    }
                    // Otherwise the helper restarted its cumulative counters: re-base silently.
                }
                else
                {
                    // The program first appeared after the baseline sample; its counters started at 0.
                    downBytes = totalDown;
                    upBytes = totalUp;
                }
                _counters[key] = new Counter(totalDown, totalUp);
                if (downBytes > MaxCounterBytes || upBytes > MaxCounterBytes)
                {
                    downBytes = 0;
                    upBytes = 0;
                }
            }

            _histories.TryGetValue(key, out var previousHistory);
            var name = hasCurrent ? item!.Name : previousHistory?.Name ?? "";
            var path = hasCurrent ? item!.Path : previousHistory?.Path ?? "";
            var slices = previousHistory is null ? new List<Slice>() : new List<Slice>(previousHistory.Slices);
            if (downBytes > 0 || upBytes > 0 || slices.Count > 0)
                slices.Add(new Slice(seconds, downBytes, upBytes));

            // Keep the newest slices covering about one second, including zero slices so a
            // program that stops sending decays to zero instead of holding its last burst.
            var covered = 0.0;
            var start = 0;
            for (var i = slices.Count - 1; i >= 0; i--)
            {
                covered += slices[i].Seconds;
                if (covered >= RateWindowSeconds)
                {
                    start = i;
                    break;
                }
            }
            if (start > 0) slices.RemoveRange(0, start);

            var span = 0.0;
            var windowDown = 0.0;
            var windowUp = 0.0;
            foreach (var slice in slices)
            {
                span += slice.Seconds;
                windowDown += slice.DownBytes;
                windowUp += slice.UpBytes;
            }
            if (span <= 0) continue;

            var down = windowDown / span;
            var up = windowUp / span;
            if (down <= 0 && up <= 0) continue;
            nextHistories[key] = new ProgramHistory(name, path, slices);
            ranked.Add(new NetworkProcessRate(name, path, down, up));
        }

        _histories.Clear();
        foreach (var pair in nextHistories) _histories[pair.Key] = pair.Value;
        _rates = ranked
            .OrderByDescending(p => p.Total)
            .ThenByDescending(p => p.Down)
            .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        _ready = true;
    }

    private readonly record struct Counter(long Down, long Up);

    private readonly record struct Slice(double Seconds, double DownBytes, double UpBytes);

    private sealed class ProgramHistory(string name, string path, List<Slice> slices)
    {
        public string Name { get; } = name;
        public string Path { get; } = path;
        public List<Slice> Slices { get; } = slices;
    }

    private sealed class RawProgram(string name, string path)
    {
        public string Name { get; set; } = name;
        public string Path { get; set; } = path;
        public long DownBytes { get; set; }
        public long UpBytes { get; set; }
    }
}

/// <summary>
/// Elevated helper-side ETW consumer for <c>Microsoft-Windows-Kernel-Network</c>. It counts the
/// sent and received byte payload of TCP and UDP events (IPv4 and IPv6) per program, skipping
/// loopback traffic. Starting a real-time session requires administrator rights; the firewall
/// helper owns the session so the main Adawat process stays unelevated.
/// </summary>
public sealed class NetworkEtwSession : IDisposable
{
    private const string SessionName = "Adawat-Network-Traffic";
    private const double IdleSeconds = 30;
    private const uint EventTraceRealTimeMode = 0x00000100;
    private const uint ProcessTraceModeEventRecord = 0x10000000;
    private const uint WnodeFlagTracedGuid = 0x00020000;
    private const uint EventControlCodeEnableProvider = 1;
    private const uint EventTraceControlStop = 1;
    private const uint ErrorAccessDenied = 5;
    private const uint ErrorAlreadyExists = 183;
    private static readonly Guid ProviderId = new("7dd42a49-5329-4832-8dfd-43d979153a88");
    private const ulong KernelNetworkKeywords = 0x8000000000000030UL; // IPv4 (0x10) + IPv6 (0x20)
    private static readonly IntPtr InvalidHandleValue = new(-1);

    private readonly object _gate = new();
    private readonly EventRecordCallback _callback;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Dictionary<string, GroupCounter> _groups = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, (string Name, string Path)> _processes = new();
    private readonly Dictionary<int, double> _pidSeen = new();

    private ulong _sessionHandle;
    private ulong _consumerHandle;
    private Thread? _thread;
    private IntPtr _logfileBuffer;
    private IntPtr _loggerNamePtr;
    private uint _consumerResult;
    private bool _consumerExited;
    private bool _running;

    public NetworkEtwSession()
    {
        _callback = OnEvent;
    }

    public bool IsRunning
    {
        get
        {
            lock (_gate) return _running && !_consumerExited;
        }
    }

    /// <summary>Starts the ETW session and its real-time consumer. Returns false with a reason when not elevated or unavailable.</summary>
    public bool Start(out string error)
    {
        error = "";
        lock (_gate)
        {
            if (_running && !_consumerExited) return true;
        }
        Stop();
        TryStopStaleSession();

        var propsPointer = AllocProperties(SessionName);
        if (propsPointer == IntPtr.Zero)
        {
            error = "Could not prepare the ETW trace properties.";
            return false;
        }

        ulong session;
        try
        {
            var result = StartTraceW(out session, SessionName, propsPointer);
            if (result == ErrorAlreadyExists)
            {
                TryStopStaleSession();
                result = StartTraceW(out session, SessionName, propsPointer);
            }
            if (result != 0)
            {
                error = result == ErrorAccessDenied
                    ? "Starting advanced mode requires administrator approval for the elevated ETW session."
                    : $"Could not start the ETW session: {Win32Message(result)}";
                return false;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(propsPointer);
        }

        var provider = ProviderId;
        var enable = EnableTraceEx2(session, ref provider, EventControlCodeEnableProvider, 5, KernelNetworkKeywords, 0, 0, IntPtr.Zero);
        if (enable != 0)
        {
            TryStopStaleSession();
            error = enable == ErrorAccessDenied
                ? "Starting advanced mode requires administrator approval to enable Kernel-Network events."
                : $"Could not enable Kernel-Network events: {Win32Message(enable)}";
            return false;
        }

        var loggerName = Marshal.StringToHGlobalUni(SessionName);
        var logfile = Marshal.AllocHGlobal(Marshal.SizeOf<EventTraceLogfile>());
        if (loggerName == IntPtr.Zero || logfile == IntPtr.Zero)
        {
            if (loggerName != IntPtr.Zero) Marshal.FreeHGlobal(loggerName);
            if (logfile != IntPtr.Zero) Marshal.FreeHGlobal(logfile);
            TryStopStaleSession();
            error = "Could not allocate the ETW consumer state.";
            return false;
        }

        var settings = new EventTraceLogfile
        {
            LoggerName = loggerName,
            ProcessTraceMode = EventTraceRealTimeMode | ProcessTraceModeEventRecord,
            EventRecordCallback = Marshal.GetFunctionPointerForDelegate(_callback),
            LogfileHeader = new TraceLogfileHeader { TimeZone = new byte[172] },
        };
        Marshal.StructureToPtr(settings, logfile, false);

        var consumer = OpenTraceW(logfile);
        if (consumer == 0 || consumer == unchecked((ulong)InvalidHandleValue.ToInt64()))
        {
            var code = (uint)Marshal.GetLastWin32Error();
            Marshal.FreeHGlobal(logfile);
            Marshal.FreeHGlobal(loggerName);
            TryStopStaleSession();
            error = $"Could not open the ETW consumer: {Win32Message(code)}";
            return false;
        }

        lock (_gate)
        {
            _sessionHandle = session;
            _consumerHandle = consumer;
            _consumerResult = uint.MaxValue;
            _consumerExited = false;
            _logfileBuffer = logfile;
            _loggerNamePtr = loggerName;
            _running = true;
            _thread = new Thread(() => ConsumerThread(consumer))
            {
                IsBackground = true,
                Name = "Adawat ETW Network Consumer",
            };
            _thread.Start();
        }

        // ProcessTrace blocks while the session runs. A quick non-zero exit means the consumer
        // could not attach (for example an old session refused real-time delivery).
        Thread.Sleep(100);
        bool failed;
        uint consumerResult;
        lock (_gate)
        {
            failed = !_running || _consumerExited;
            consumerResult = _consumerResult;
        }
        if (failed)
        {
            error = consumerResult == 0 || consumerResult == uint.MaxValue
                ? "The ETW consumer stopped before any traffic could be measured."
                : $"The ETW consumer stopped: {Win32Message(consumerResult)}";
            Stop();
            return false;
        }
        return true;
    }

    /// <summary>Stops the session, joins the consumer thread and drops the cumulative counters.</summary>
    public void Stop()
    {
        Thread? thread;
        ulong consumer;
        bool hadState;
        lock (_gate)
        {
            _running = false;
            thread = _thread;
            consumer = _consumerHandle;
            hadState = _sessionHandle != 0 || consumer != 0 || _logfileBuffer != IntPtr.Zero || thread != null;
            _sessionHandle = 0;
            _consumerHandle = 0;
            _thread = null;
        }

        if (hadState)
        {
            TryStopStaleSession();

            if (thread != null && thread != Thread.CurrentThread)
            {
                if (!thread.Join(3000))
                {
                    try { if (consumer != 0) CloseTrace(consumer); } catch (Exception) { }
                    thread.Join(500);
                }
            }

            if (consumer != 0)
            {
                try { CloseTrace(consumer); } catch (Exception) { }
            }

            IntPtr logfile;
            IntPtr loggerName;
            lock (_gate)
            {
                logfile = _logfileBuffer;
                loggerName = _loggerNamePtr;
                _logfileBuffer = IntPtr.Zero;
                _loggerNamePtr = IntPtr.Zero;
                _consumerResult = uint.MaxValue;
                _consumerExited = false;
            }
            var alive = thread != null && thread.IsAlive;
            if (!alive)
            {
                if (logfile != IntPtr.Zero) Marshal.FreeHGlobal(logfile);
                if (loggerName != IntPtr.Zero) Marshal.FreeHGlobal(loggerName);
            }
        }

        lock (_gate)
        {
            _groups.Clear();
            _processes.Clear();
            _pidSeen.Clear();
        }
    }

    /// <summary>Snapshot of cumulative bytes per program, pruned of programs idle for 30 seconds.</summary>
    public IReadOnlyList<NetworkEtwCounter> Snapshot()
    {
        var now = _clock.Elapsed.TotalSeconds;
        lock (_gate)
        {
            foreach (var key in _groups.Where(p => now - p.Value.LastAt > IdleSeconds).Select(p => p.Key).ToList())
                _groups.Remove(key);
            foreach (var pid in _pidSeen.Where(p => now - p.Value > IdleSeconds).Select(p => p.Key).ToList())
            {
                _pidSeen.Remove(pid);
                _processes.Remove(pid);
            }

            return _groups.Values
                .Where(g => g.Down > 0 || g.Up > 0)
                .Select(g => new NetworkEtwCounter
                {
                    Name = g.Name,
                    Path = g.Path,
                    ProcessId = g.ProcessId,
                    DownBytes = g.Down,
                    UpBytes = g.Up,
                })
                .OrderByDescending(c => c.DownBytes + c.UpBytes)
                .ToList();
        }
    }

    public void Dispose() => Stop();

    private void ConsumerThread(ulong consumer)
    {
        uint result;
        try
        {
            result = ProcessTrace([consumer], 1, IntPtr.Zero, IntPtr.Zero);
        }
        catch (Exception e)
        {
            Trace.WriteLine($"ETW consumer failed: {e.Message}");
            result = 1;
        }
        lock (_gate)
        {
            _consumerResult = result;
            _consumerExited = true;
            _running = false;
        }
    }

    private void OnEvent(IntPtr record)
    {
        try
        {
            if (record == IntPtr.Zero) return;
            // EVENT_RECORD offsets on x64: EventDescriptor.Id at 40, ProcessId at 12,
            // UserDataLength at 86 and UserData pointer at 96.
            var id = (ushort)Marshal.ReadInt16(record, 40);
            bool sent;
            bool v6;
            switch (id)
            {
                case 10: sent = true; v6 = false; break;   // TCPv4 sent
                case 11: sent = false; v6 = false; break;  // TCPv4 received
                case 26: sent = true; v6 = true; break;    // TCPv6 sent
                case 27: sent = false; v6 = true; break;   // TCPv6 received
                case 42: sent = true; v6 = false; break;   // UDPv4 sent
                case 43: sent = false; v6 = false; break;  // UDPv4 received
                case 58: sent = true; v6 = true; break;    // UDPv6 sent
                case 59: sent = false; v6 = true; break;   // UDPv6 received
                default: return;
            }

            var length = (ushort)Marshal.ReadInt16(record, 86);
            var data = Marshal.ReadIntPtr(record, 96);
            if (data == IntPtr.Zero || length < 8) return;

            var pid = unchecked((uint)Marshal.ReadInt32(data, 0));
            var bytes = unchecked((uint)Marshal.ReadInt32(data, 4));
            if (bytes == 0) return;
            if (pid == 0) pid = unchecked((uint)Marshal.ReadInt32(record, 12));
            if (pid == 0 || pid == uint.MaxValue) return;
            if (IsLoopback(v6, data, length)) return;

            var now = _clock.Elapsed.TotalSeconds;
            lock (_gate)
            {
                var pidKey = (int)pid;
                _pidSeen[pidKey] = now;
                if (!_processes.TryGetValue(pidKey, out var info))
                {
                    info = NetworkProgramScanner.DescribeProcess(pidKey);
                    _processes[pidKey] = info;
                }
                var key = string.IsNullOrWhiteSpace(info.Path) ? $"pid:{pid}" : info.Path;
                if (!_groups.TryGetValue(key, out var group))
                {
                    group = new GroupCounter
                    {
                        Name = info.Name,
                        Path = info.Path,
                        ProcessId = string.IsNullOrWhiteSpace(info.Path) ? (int)pid : 0,
                    };
                    _groups[key] = group;
                }
                if (sent) group.Up += bytes;
                else group.Down += bytes;
                group.LastAt = now;
            }
        }
        catch (Exception e)
        {
            Trace.WriteLine($"ETW network event ignored: {e.Message}");
        }
    }

    private static bool IsLoopback(bool v6, IntPtr data, int length)
    {
        if (v6)
        {
            if (length < 40) return false;
            return IsLoopbackV6(data, 8) || IsLoopbackV6(data, 24);
        }
        if (length < 16) return false;
        return Marshal.ReadByte(data, 8) == 127 || Marshal.ReadByte(data, 12) == 127;
    }

    private static bool IsLoopbackV6(IntPtr data, int offset)
    {
        var allZero = true;
        for (var i = 0; i < 15; i++)
        {
            if (Marshal.ReadByte(data, offset + i) == 0) continue;
            allZero = false;
            break;
        }
        if (allZero && Marshal.ReadByte(data, offset + 15) == 1) return true;

        for (var i = 0; i < 10; i++)
            if (Marshal.ReadByte(data, offset + i) != 0) return false;
        return Marshal.ReadByte(data, offset + 10) == 0xFF
            && Marshal.ReadByte(data, offset + 11) == 0xFF
            && Marshal.ReadByte(data, offset + 12) == 127;
    }

    private static IntPtr AllocProperties(string name)
    {
        var headerSize = Marshal.SizeOf<EventTraceProperties>();
        var totalSize = headerSize + (name.Length + 1) * 2;
        var pointer = Marshal.AllocHGlobal(totalSize);
        if (pointer == IntPtr.Zero) return IntPtr.Zero;
        var props = new EventTraceProperties
        {
            Wnode = new WnodeHeader
            {
                BufferSize = (uint)totalSize,
                HistoricalContext = 0,
                TimeStamp = 0,
                Guid = Guid.NewGuid(),
                ClientContext = 1, // QPC timestamps
                Flags = WnodeFlagTracedGuid,
            },
            BufferSize = 64,
            MinimumBuffers = 8,
            MaximumBuffers = 64,
            MaximumFileSize = 0,
            LogFileMode = EventTraceRealTimeMode,
            FlushTimer = 1,
            EnableFlags = 0,
            AgeLimit = 0,
            LogFileNameOffset = 0,
            LoggerNameOffset = (uint)headerSize,
        };
        Marshal.StructureToPtr(props, pointer, false);
        for (var i = 0; i < name.Length; i++)
            Marshal.WriteInt16(pointer, headerSize + i * 2, name[i]);
        Marshal.WriteInt16(pointer, headerSize + name.Length * 2, 0);
        return pointer;
    }

    private static void TryStopStaleSession()
    {
        var pointer = AllocProperties(SessionName);
        if (pointer == IntPtr.Zero) return;
        try
        {
            ControlTraceW(0, SessionName, pointer, EventTraceControlStop);
        }
        catch (Exception)
        {
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }

    private static string Win32Message(uint code) =>
        code == 0 ? "unknown error" : new Win32Exception((int)code).Message;

    private sealed class GroupCounter
    {
        public string Name { get; init; } = "";
        public string Path { get; init; } = "";
        public int ProcessId { get; init; }
        public long Down { get; set; }
        public long Up { get; set; }
        public double LastAt { get; set; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WnodeHeader
    {
        public uint BufferSize;
        public uint ProviderId;
        public ulong HistoricalContext;
        public ulong TimeStamp;
        public Guid Guid;
        public uint ClientContext;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct EventTraceProperties
    {
        public WnodeHeader Wnode;
        public uint BufferSize;
        public uint MinimumBuffers;
        public uint MaximumBuffers;
        public uint MaximumFileSize;
        public uint LogFileMode;
        public uint FlushTimer;
        public uint EnableFlags;
        public int AgeLimit;
        public uint NumberOfBuffers;
        public uint FreeBuffers;
        public uint EventsLost;
        public uint BuffersWritten;
        public uint LogBuffersLost;
        public uint RealTimeBuffersLost;
        public IntPtr LoggerThreadId;
        public uint LogFileNameOffset;
        public uint LoggerNameOffset;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct EventTraceHeader
    {
        public ushort Size;
        public ushort FieldTypeFlags;
        public uint Version;
        public uint ThreadId;
        public uint ProcessId;
        public long TimeStamp;
        public Guid Guid;
        public ulong ProcessorTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct EventTrace
    {
        public EventTraceHeader Header;
        public uint InstanceId;
        public uint ParentInstanceId;
        public Guid ParentGuid;
        public IntPtr MofData;
        public uint MofLength;
        public uint BufferContext;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TraceLogfileHeader
    {
        public uint BufferSize;
        public uint Version;
        public uint ProviderVersion;
        public uint NumberOfProcessors;
        public long EndTime;
        public uint TimerResolution;
        public uint MaximumFileSize;
        public uint LogFileMode;
        public uint BuffersWritten;
        public Guid LogInstanceGuid;
        public IntPtr LoggerName;
        public IntPtr LogFileName;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 172)]
        public byte[] TimeZone;
        public long BootTime;
        public long PerfFreq;
        public long StartTime;
        public uint ReservedFlags;
        public uint BuffersLost;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct EventTraceLogfile
    {
        public IntPtr LogFileName;
        public IntPtr LoggerName;
        public long CurrentTime;
        public uint BuffersRead;
        public uint ProcessTraceMode;
        public EventTrace CurrentEvent;
        public TraceLogfileHeader LogfileHeader;
        public IntPtr BufferCallback;
        public uint BufferSize;
        public uint Filled;
        public uint EventsLost;
        public IntPtr EventRecordCallback;
        public uint IsKernelTrace;
        public IntPtr Context;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void EventRecordCallback(IntPtr record);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint StartTraceW(out ulong traceHandle, string instanceName, IntPtr properties);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern uint EnableTraceEx2(
        ulong traceHandle, ref Guid providerId, uint controlCode, byte level,
        ulong matchAnyKeyword, ulong matchAllKeyword, uint timeout, IntPtr enableParameters);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint ControlTraceW(ulong traceHandle, string? instanceName, IntPtr properties, uint controlCode);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern ulong OpenTraceW(IntPtr logfile);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern uint ProcessTrace([In] ulong[] handleArray, uint handleCount, IntPtr startTime, IntPtr endTime);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern uint CloseTrace(ulong traceHandle);
}
