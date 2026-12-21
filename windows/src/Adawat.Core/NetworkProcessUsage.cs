using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Adawat.Core;

/// <summary>Live download and upload rate for one program, summed across its TCP connections.</summary>
public sealed record NetworkProcessRate(string Name, string Path, double Down, double Up)
{
    public double Total => Down + Up;
}

/// <summary>Live rates and readiness captured together, so the popup shows one consistent moment.</summary>
public readonly record struct NetworkProcessSnapshot(bool Ready, IReadOnlyList<NetworkProcessRate> Top, NetworkTrafficMode Mode = NetworkTrafficMode.TcpOnly);

/// <summary>
/// Polls the TCP extended statistics (ESTATS) MIB for every active connection and groups the
/// byte deltas by program. Both the owner table and the per-connection data reads work for
/// standard users, so the taskbar hover panel can rank live traffic without elevation. Rates are
/// averaged over a one-second rolling window without hiding tiny non-zero transfers.
/// </summary>
public static class NetworkProcessMonitor
{
    private const int AfInet = 2;
    private const int AfInet6 = 23;
    private const int TcpTableOwnerPidAll = 5;
    private const int TcpConnectionEstatsData = 1;
    private const int RodSize = 96;
    private const uint ErrorInsufficientBuffer = 122;
    private const int Tcp4RowSize = 24;
    private const int Tcp6RowSize = 56;
    private const double RateWindowSeconds = 1.0;
    private const double ResetGapSeconds = 10;
    // A closed connection or a reused row can briefly return uninitialized counters with a
    // success code. Real per-connection byte totals stay far below these ceilings, so rejecting
    // impossible values keeps stray memory out of the ranking.
    private const ulong MaxCounterBytes = 1UL << 46;          // 64 TiB per connection
    private const double MaxConnectionRate = 25_000_000_000;  // 200 Gbit/s per connection
    private const double ClockEpsilon = 0.02;

    private static readonly object Gate = new();
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static readonly Dictionary<ConnectionKey, ConnectionCounter> Connections = new();
    private static readonly Dictionary<string, ProgramHistory> Histories = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<int, (string Name, string Path)> ProcessCache = new();
    private static readonly NetworkEtwRollingWindow AdvancedWindow = new();
    private static IReadOnlyList<NetworkProcessRate> _ranked = [];
    private static bool _ready;
    private static bool _v4Established;
    private static bool _v6Established;
    private static double _lastAt;
    private static int _sampling;

    // Readers on the UI thread never wait on Gate while a connection-table sample or ETW ingest
    // is running. Each publish swaps an immutable view; rates lists are replaced, never mutated.
    private sealed record PublishedState(
        bool TcpReady,
        IReadOnlyList<NetworkProcessRate> TcpRates,
        bool AdvancedReady,
        IReadOnlyList<NetworkProcessRate> AdvancedRates,
        double AdvancedLastAt);

    private static volatile PublishedState _published = new(false, [], false, [], 0);

    private static void PublishLocked() => _published = new PublishedState(
        _ready,
        _ranked,
        AdvancedWindow.Ready,
        AdvancedWindow.Rates,
        AdvancedWindow.LastAt);

    private static bool AdvancedActive(PublishedState state, double now) =>
        state.AdvancedReady && state.AdvancedLastAt > 0 && now >= state.AdvancedLastAt &&
        now - state.AdvancedLastAt <= NetworkEtwRollingWindow.FreshSeconds;

    /// <summary>True once two consecutive samples produced live rates (or confirmed idle).</summary>
    public static bool IsReady
    {
        get
        {
            var state = _published;
            return AdvancedActive(state, Clock.Elapsed.TotalSeconds) ? state.AdvancedReady : state.TcpReady;
        }
    }

    /// <summary>Which sampler currently supplies the published rates; ETW wins while its samples stay fresh.</summary>
    public static NetworkTrafficMode Mode
    {
        get
        {
            var state = _published;
            return AdvancedActive(state, Clock.Elapsed.TotalSeconds) ? NetworkTrafficMode.AllTraffic : NetworkTrafficMode.TcpOnly;
        }
    }

    /// <summary>Feeds one cumulative per-program snapshot from the elevated ETW helper.</summary>
    public static void IngestAdvanced(IReadOnlyList<NetworkEtwCounter> counters)
    {
        if (counters is null) return;
        try
        {
            lock (Gate)
            {
                var now = Clock.Elapsed.TotalSeconds;
                AdvancedWindow.Ingest(counters, now);
                PublishLocked();
            }
        }
        catch (Exception e)
        {
            Trace.WriteLine($"Advanced traffic ingest failed: {e.Message}");
        }
    }

    /// <summary>Drops ETW rates so the unelevated TCP measurement takes over again immediately.</summary>
    public static void ResetAdvanced()
    {
        lock (Gate)
        {
            AdvancedWindow.Reset();
            PublishLocked();
        }
    }

    /// <summary>The busiest programs by combined download and upload.</summary>
    public static IReadOnlyList<NetworkProcessRate> TopPrograms(int count = 3) => Snapshot(count).Top;

    /// <summary>Every program with live traffic, busiest first; empty until two samples exist.</summary>
    public static IReadOnlyList<NetworkProcessRate> AllPrograms()
    {
        var state = _published;
        var source = AdvancedActive(state, Clock.Elapsed.TotalSeconds) ? state.AdvancedRates : state.TcpRates;
        return source.Count == 0 ? [] : source.ToArray();
    }

    /// <summary>Readiness, top programs and active measurement mode from one consistent publish.</summary>
    public static NetworkProcessSnapshot Snapshot(int count = 3)
    {
        if (count <= 0) return new(false, [], NetworkTrafficMode.TcpOnly);
        var state = _published;
        var advanced = AdvancedActive(state, Clock.Elapsed.TotalSeconds);
        var source = advanced ? state.AdvancedRates : state.TcpRates;
        var top = source.Count <= count ? source : source.Take(count).ToArray();
        return new NetworkProcessSnapshot(advanced ? state.AdvancedReady : state.TcpReady, top, advanced ? NetworkTrafficMode.AllTraffic : NetworkTrafficMode.TcpOnly);
    }

    /// <summary>Drops cached baselines and rates, for example when monitoring stops.</summary>
    public static void Reset()
    {
        lock (Gate)
        {
            Connections.Clear();
            Histories.Clear();
            ProcessCache.Clear();
            AdvancedWindow.Reset();
            _ranked = [];
            _ready = false;
            _v4Established = false;
            _v6Established = false;
            _lastAt = 0;
            PublishLocked();
        }
    }

    /// <summary>Reads the current TCP tables and updates the per-program rates.</summary>
    public static void Sample()
    {
        if (Interlocked.Exchange(ref _sampling, 1) == 1) return;
        try
        {
            lock (Gate)
            {
                SampleLocked();
                PublishLocked();
            }
        }
        catch (Exception e)
        {
            Trace.WriteLine($"Network process sample failed: {e.Message}");
        }
        finally
        {
            Interlocked.Exchange(ref _sampling, 0);
        }
    }

    private static void SampleLocked()
    {
        var now = Clock.Elapsed.TotalSeconds;
        var previousAt = _lastAt;
        // Two immediate calls would turn a tiny interval into a meaningless spike.
        if (previousAt > 0 && now > previousAt && now - previousAt < ClockEpsilon) return;
        var baseline = previousAt <= 0 || now <= previousAt || now - previousAt > ResetGapSeconds;
        var seconds = baseline ? 0 : now - previousAt;

        var seen = new HashSet<ConnectionKey>();
        var pids = new HashSet<int>();
        var raw = baseline ? null : new Dictionary<string, RawProgram>(StringComparer.OrdinalIgnoreCase);
        var rod = Marshal.AllocHGlobal(RodSize);
        bool v4Ok;
        bool v6Ok;
        try
        {
            // A family that has never produced a baseline (for example IPv6 was unavailable at
            // startup) only establishes its connection counters on its first successful read,
            // instead of mistaking every existing connection for new traffic.
            v4Ok = ReadFamily(ipv6: false, rod, now, seconds, baseline || !_v4Established, seen, pids, raw);
            v6Ok = ReadFamily(ipv6: true, rod, now, seconds, baseline || !_v6Established, seen, pids, raw);
        }
        finally
        {
            Marshal.FreeHGlobal(rod);
        }

        // Keep the previous timestamp when both tables failed so the next successful read covers
        // the whole gap; the per-connection elapsed scaling turns its bytes into the same window.
        if (!v4Ok && !v6Ok)
        {
            _ranked = [];
            _ready = false;
            return;
        }
        _lastAt = now;
        if (v4Ok) _v4Established = true;
        if (v6Ok) _v6Established = true;

        // Keep baselines for a failed family read; dropping them would make the next successful
        // read treat every existing connection as new and count its whole lifetime as traffic.
        if (v4Ok || v6Ok)
        {
            foreach (var key in Connections.Keys.Where(k => !seen.Contains(k) && (k.V6 ? v6Ok : v4Ok)).ToList())
                Connections.Remove(key);
        }
        if (v4Ok && v6Ok)
        {
            foreach (var pid in ProcessCache.Keys.Where(p => !pids.Contains(p)).ToList())
                ProcessCache.Remove(pid);
        }

        if (baseline)
        {
            Histories.Clear();
            _ranked = [];
            _ready = false;
            return;
        }

        if (raw is null)
        {
            _ranked = [];
            _ready = false;
            return;
        }

        var next = new Dictionary<string, ProgramHistory>(StringComparer.OrdinalIgnoreCase);
        var ranked = new List<NetworkProcessRate>();
        var keys = new HashSet<string>(Histories.Keys, StringComparer.OrdinalIgnoreCase);
        foreach (var key in raw.Keys) keys.Add(key);

        foreach (var key in keys)
        {
            Histories.TryGetValue(key, out var previous);
            raw.TryGetValue(key, out var item);
            var name = item?.Name ?? previous?.Name ?? "";
            var path = item?.Path ?? previous?.Path ?? "";
            var slices = previous is null ? new List<Slice>() : new List<Slice>(previous.Slices);
            var downBytes = item?.DownBytes ?? 0;
            var upBytes = item?.UpBytes ?? 0;
            if (downBytes > 0 || upBytes > 0 || slices.Count > 0)
                slices.Add(new Slice(seconds, downBytes, upBytes));

            // Keep the newest slices covering about one second, including zero slices so a
            // program that stops sending decays to zero instead of keeping its last burst.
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
            next[key] = new ProgramHistory(name, path, slices);
            ranked.Add(new NetworkProcessRate(name, path, down, up));
        }

        Histories.Clear();
        foreach (var pair in next) Histories[pair.Key] = pair.Value;
        _ranked = ranked
            .OrderByDescending(p => p.Total)
            .ThenByDescending(p => p.Down)
            .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        _ready = true;
    }

    private static bool ReadFamily(
        bool ipv6,
        IntPtr rod,
        double now,
        double seconds,
        bool baseline,
        HashSet<ConnectionKey> seen,
        HashSet<int> pids,
        Dictionary<string, RawProgram>? raw)
    {
        var family = ipv6 ? AfInet6 : AfInet;
        if (QueryTcpTable(family, out var table, out var size) != 0) return false;
        try
        {
            var count = Marshal.ReadInt32(table);
            var rowSize = ipv6 ? Tcp6RowSize : Tcp4RowSize;
            var available = Math.Max(0, (size - 4) / rowSize);
            count = Math.Min(count, available);
            var row6 = new MibTcp6Row { LocalAddr = new byte[16], RemoteAddr = new byte[16] };
            var localBytes = new byte[16];
            var remoteBytes = new byte[16];
            for (var i = 0; i < count; i++)
            {
                var row = IntPtr.Add(table, 4 + i * rowSize);
                if (!ipv6)
                {
                    var state = unchecked((uint)Marshal.ReadInt32(row, 0));
                    var localAddr = unchecked((uint)Marshal.ReadInt32(row, 4));
                    var localPort = unchecked((uint)Marshal.ReadInt32(row, 8));
                    var remoteAddr = unchecked((uint)Marshal.ReadInt32(row, 12));
                    var remotePort = unchecked((uint)Marshal.ReadInt32(row, 16));
                    var pid = Marshal.ReadInt32(row, 20);
                    if (!IsActive(state) || pid <= 0 || (remotePort & 0xFFFF) == 0) continue;
                    if (IsLoopback4(row, 4) || IsLoopback4(row, 12)) continue;
                    if (Marshal.ReadInt32(row, 12) == 0) continue;

                    var key = new ConnectionKey(pid, false, localAddr, 0, remoteAddr, 0, localPort, remotePort, 0, 0);
                    var mib = new MibTcpRow
                    {
                        State = state,
                        LocalAddr = localAddr,
                        LocalPort = localPort,
                        RemoteAddr = remoteAddr,
                        RemotePort = remotePort,
                    };
                    ReadStats(ref mib, key, pid, rod, now, seconds, baseline, seen, pids, raw);
                }
                else
                {
                    var state = unchecked((uint)Marshal.ReadInt32(row, 48));
                    var pid = Marshal.ReadInt32(row, 52);
                    var localPort = unchecked((uint)Marshal.ReadInt32(row, 20));
                    var remotePort = unchecked((uint)Marshal.ReadInt32(row, 44));
                    if (!IsActive(state) || pid <= 0 || (remotePort & 0xFFFF) == 0) continue;
                    if (IsLoopback6(row, 0) || IsLoopback6(row, 24)) continue;
                    if (IsZero6(row, 24)) continue;

                    var localScope = unchecked((uint)Marshal.ReadInt32(row, 16));
                    var remoteScope = unchecked((uint)Marshal.ReadInt32(row, 40));
                    Marshal.Copy(IntPtr.Add(row, 0), localBytes, 0, 16);
                    Marshal.Copy(IntPtr.Add(row, 24), remoteBytes, 0, 16);
                    var local0 = BinaryPrimitives.ReadUInt64LittleEndian(localBytes.AsSpan(0, 8));
                    var local1 = BinaryPrimitives.ReadUInt64LittleEndian(localBytes.AsSpan(8, 8));
                    var remote0 = BinaryPrimitives.ReadUInt64LittleEndian(remoteBytes.AsSpan(0, 8));
                    var remote1 = BinaryPrimitives.ReadUInt64LittleEndian(remoteBytes.AsSpan(8, 8));
                    var key = new ConnectionKey(pid, true, local0, local1, remote0, remote1, localPort, remotePort, localScope, remoteScope);

                    row6.State = state;
                    row6.LocalScopeId = localScope;
                    row6.LocalPort = localPort;
                    row6.RemoteScopeId = remoteScope;
                    row6.RemotePort = remotePort;
                    Buffer.BlockCopy(localBytes, 0, row6.LocalAddr, 0, 16);
                    Buffer.BlockCopy(remoteBytes, 0, row6.RemoteAddr, 0, 16);
                    ReadStats(ref row6, key, pid, rod, now, seconds, baseline, seen, pids, raw);
                }
            }
            return true;
        }
        finally
        {
            Marshal.FreeHGlobal(table);
        }
    }

    private static void ReadStats(
        ref MibTcpRow row,
        ConnectionKey key,
        int pid,
        IntPtr rod,
        double now,
        double seconds,
        bool baseline,
        HashSet<ConnectionKey> seen,
        HashSet<int> pids,
        Dictionary<string, RawProgram>? raw)
    {
        seen.Add(key);
        for (var i = 0; i < RodSize / 8; i++) Marshal.WriteInt64(rod, i * 8, 0);
        var result = GetPerTcpConnectionEStats(ref row, TcpConnectionEstatsData, IntPtr.Zero, 0, 0, IntPtr.Zero, 0, 0, rod, 0, RodSize);
        if (result != 0) return;
        RecordStats(key, pid, rod, now, seconds, baseline, pids, raw);
    }

    private static void ReadStats(
        ref MibTcp6Row row,
        ConnectionKey key,
        int pid,
        IntPtr rod,
        double now,
        double seconds,
        bool baseline,
        HashSet<ConnectionKey> seen,
        HashSet<int> pids,
        Dictionary<string, RawProgram>? raw)
    {
        seen.Add(key);
        for (var i = 0; i < RodSize / 8; i++) Marshal.WriteInt64(rod, i * 8, 0);
        var result = GetPerTcp6ConnectionEStats(ref row, TcpConnectionEstatsData, IntPtr.Zero, 0, 0, IntPtr.Zero, 0, 0, rod, 0, RodSize);
        if (result != 0) return;
        RecordStats(key, pid, rod, now, seconds, baseline, pids, raw);
    }

    private static void RecordStats(
        ConnectionKey key,
        int pid,
        IntPtr rod,
        double now,
        double seconds,
        bool baseline,
        HashSet<int> pids,
        Dictionary<string, RawProgram>? raw)
    {
        var bytesIn = unchecked((ulong)Marshal.ReadInt64(rod, 16));   // DataBytesIn
        var bytesOut = unchecked((ulong)Marshal.ReadInt64(rod, 0));   // DataBytesOut
        if (bytesIn > MaxCounterBytes || bytesOut > MaxCounterBytes) return;
        pids.Add(pid);

        if (baseline || raw is null || seconds <= 0)
        {
            Connections[key] = new ConnectionCounter(bytesIn, bytesOut, now);
            return;
        }

        double down;
        double up;
        if (Connections.TryGetValue(key, out var previous))
        {
            var elapsed = now - previous.At;
            if (elapsed <= 0 || elapsed > ResetGapSeconds || bytesIn < previous.In || bytesOut < previous.Out)
            {
                Connections[key] = new ConnectionCounter(bytesIn, bytesOut, now);
                return;
            }
            down = bytesIn - previous.In;
            up = bytesOut - previous.Out;
            Connections[key] = new ConnectionCounter(bytesIn, bytesOut, now);
            if (down / elapsed > MaxConnectionRate || up / elapsed > MaxConnectionRate)
            {
                // Re-base instead of keeping a stuck previous row that would reject every later read.
                return;
            }
            // A connection whose stats read failed for a tick covers a longer span; scale its
            // bytes to the current sampling interval so the rolling window stays consistent.
            if (elapsed > seconds * 1.5)
            {
                down *= seconds / elapsed;
                up *= seconds / elapsed;
            }
        }
        else
        {
            // The connection was not present in the previous owner table, so it was opened since
            // that sample. Counting its initial payload catches short-lived transfers that would
            // otherwise only receive a baseline and then disappear before the next poll.
            down = bytesIn;
            up = bytesOut;
            Connections[key] = new ConnectionCounter(bytesIn, bytesOut, now);
            if (down / seconds > MaxConnectionRate || up / seconds > MaxConnectionRate) return;
        }

        if (down <= 0 && up <= 0) return;

        var info = ResolveProcess(pid);
        var groupKey = string.IsNullOrWhiteSpace(info.Path) ? $"pid:{pid}" : info.Path;
        if (!raw.TryGetValue(groupKey, out var item))
        {
            item = new RawProgram(info.Name, info.Path);
            raw[groupKey] = item;
        }
        item.DownBytes += down;
        item.UpBytes += up;
    }

    private static (string Name, string Path) ResolveProcess(int pid)
    {
        if (ProcessCache.TryGetValue(pid, out var info)) return info;
        info = NetworkProgramScanner.DescribeProcess(pid);
        ProcessCache[pid] = info;
        return info;
    }

    private static bool IsActive(uint state) => state is >= 3 and <= 10;

    private static bool IsLoopback4(IntPtr row, int offset) => Marshal.ReadByte(row, offset) == 127;

    private static bool IsLoopback6(IntPtr row, int offset)
    {
        var allZero = true;
        for (var i = 0; i < 15; i++)
        {
            if (Marshal.ReadByte(row, offset + i) == 0) continue;
            allZero = false;
            break;
        }
        if (allZero && Marshal.ReadByte(row, offset + 15) == 1) return true;

        for (var i = 0; i < 10; i++)
            if (Marshal.ReadByte(row, offset + i) != 0) return false;
        return Marshal.ReadByte(row, offset + 10) == 0xFF
               && Marshal.ReadByte(row, offset + 11) == 0xFF
               && Marshal.ReadByte(row, offset + 12) == 127;
    }

    private static bool IsZero6(IntPtr row, int offset)
    {
        for (var i = 0; i < 16; i++)
            if (Marshal.ReadByte(row, offset + i) != 0) return false;
        return true;
    }

    private static uint QueryTcpTable(int family, out IntPtr buffer, out int size)
    {
        buffer = IntPtr.Zero;
        size = 0;
        var result = GetExtendedTcpTable(IntPtr.Zero, ref size, false, family, TcpTableOwnerPidAll, 0);
        if (result != ErrorInsufficientBuffer && result != 0) return result;
        for (var attempt = 0; attempt < 8; attempt++)
        {
            if (size <= 0) size = 4096;
            var memory = Marshal.AllocHGlobal(size);
            var requested = size;
            result = GetExtendedTcpTable(memory, ref requested, false, family, TcpTableOwnerPidAll, 0);
            if (result == 0)
            {
                buffer = memory;
                size = requested;
                return 0;
            }
            Marshal.FreeHGlobal(memory);
            size = requested;
            if (result != ErrorInsufficientBuffer) return result;
        }
        return ErrorInsufficientBuffer;
    }

    private readonly record struct ConnectionKey(
        int Pid,
        bool V6,
        ulong Local0,
        ulong Local1,
        ulong Remote0,
        ulong Remote1,
        uint LocalPort,
        uint RemotePort,
        uint LocalScope,
        uint RemoteScope);

    private readonly record struct ConnectionCounter(ulong In, ulong Out, double At);

    private readonly record struct Slice(double Seconds, double DownBytes, double UpBytes);

    private sealed class ProgramHistory(string name, string path, List<Slice> slices)
    {
        public string Name { get; } = name;
        public string Path { get; } = path;
        public List<Slice> Slices { get; } = slices;
    }

    private sealed class RawProgram(string name, string path)
    {
        public string Name { get; } = name;
        public string Path { get; } = path;
        public double DownBytes { get; set; }
        public double UpBytes { get; set; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MibTcpRow
    {
        public uint State;
        public uint LocalAddr;
        public uint LocalPort;
        public uint RemoteAddr;
        public uint RemotePort;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MibTcp6Row
    {
        public uint State;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)] public byte[] LocalAddr;
        public uint LocalScopeId;
        public uint LocalPort;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)] public byte[] RemoteAddr;
        public uint RemoteScopeId;
        public uint RemotePort;
    }

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcpTable(IntPtr tcpTable, ref int size, [MarshalAs(UnmanagedType.Bool)] bool order, int ipVersion, int tableClass, uint reserved);

    [DllImport("iphlpapi.dll")]
    private static extern uint GetPerTcpConnectionEStats(
        ref MibTcpRow row, int estatsType,
        IntPtr rw, uint rwVersion, uint rwSize,
        IntPtr ros, uint rosVersion, uint rosSize,
        IntPtr rod, uint rodVersion, uint rodSize);

    [DllImport("iphlpapi.dll")]
    private static extern uint GetPerTcp6ConnectionEStats(
        ref MibTcp6Row row, int estatsType,
        IntPtr rw, uint rwVersion, uint rwSize,
        IntPtr ros, uint rosVersion, uint rosSize,
        IntPtr rod, uint rodVersion, uint rodSize);
}
