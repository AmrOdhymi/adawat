using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Adawat.Core;

/// <summary>One network interface as Windows reports it, with the name shown to the user.</summary>
public sealed record NetworkAdapterInfo(string Id, string Name, string Description, bool IsConnected, long LinkSpeed);

/// <summary>Downloaded and uploaded bytes for a period.</summary>
public readonly record struct NetworkUsage(long Down, long Up)
{
    public long Total => Down + Up;

    public static NetworkUsage operator +(NetworkUsage a, NetworkUsage b) => new(a.Down + b.Down, a.Up + b.Up);
}

/// <summary>One calendar day of traffic, used by the chart.</summary>
public readonly record struct DailyUsage(DateTime Day, long Down, long Up);

/// <summary>
/// Reads the 64-bit interface counters from the Windows IP Helper API and keeps a per-day,
/// per-adapter history in %APPDATA%\Adawat\network.json. Totals are accumulated while Adawat
/// runs; Windows does not expose a ready-made daily history, so anything before the first
/// sample cannot be recovered.
/// </summary>
public static class NetworkMonitor
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan FastInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan SaveEvery = TimeSpan.FromSeconds(20);
    private static readonly string FilePath = Path.Combine(Settings.Folder, "network.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private static readonly object Gate = new();
    private static readonly object FileGate = new();
    private static readonly Dictionary<string, Counter> Last = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, List<Counter>> Recent = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, (double Down, double Up)> Rates = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static int _sampling;

    // The last adapter read, shared by every caller. Enumerating interfaces and asking each one
    // for its IP properties is slow enough to be felt on the UI thread, so the sampler refreshes
    // this list on its own thread and the window only ever reads the cached copy.
    private static volatile IReadOnlyList<Row>? _rowsCache;

    private static Store? _store;
    private static Timer? _timer;
    private static DateTime _lastSave = DateTime.MinValue;
    private static bool _dirty;
    private static volatile bool _fast;

    /// <summary>Raised on the sampling thread after every read; windows marshal it to the UI thread.</summary>
    public static event Action? Sampled;

    public static bool IsRunning => _timer != null;

    /// <summary>The first day Adawat started recording, shown so users do not expect older data.</summary>
    public static DateTime TrackingSince
    {
        get
        {
            lock (Gate)
            {
                EnsureLoadedLocked();
                return _store!.TrackingSince;
            }
        }
    }

    /// <summary>Every interface Windows knows about, connected ones first. Loopback is hidden.</summary>
    public static IReadOnlyList<NetworkAdapterInfo> Adapters()
    {
        try
        {
            return RowsCache()
                .Where(r => !r.Hidden || r.Id.Equals(Settings.Current.NetworkAdapterId, StringComparison.OrdinalIgnoreCase))
                .Select(r => new NetworkAdapterInfo(r.Id, string.IsNullOrWhiteSpace(r.Alias) ? r.Description : r.Alias, r.Description, r.Connected, r.LinkSpeed))
                .OrderByDescending(a => a.IsConnected)
                .ThenBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
        catch (Exception e)
        {
            Trace.WriteLine($"Network adapters unavailable: {e.Message}");
            return [];
        }
    }

    /// <summary>Choices for the settings picker; an empty id means "follow the active connection".</summary>
    public static IReadOnlyList<(string Id, string Title)> AdapterChoices()
    {
        var choices = new List<(string Id, string Title)> { ("", "Automatic (active connection)") };
        foreach (var adapter in Adapters())
        {
            choices.Add((adapter.Id, adapter.IsConnected ? adapter.Name : $"{adapter.Name} (disconnected)"));
        }
        return choices;
    }

    /// <summary>
    /// The adapter chosen in Settings, or the connected adapter with a default gateway when the
    /// choice is automatic. A pinned adapter is returned even while disconnected so its history stays visible.
    /// </summary>
    public static NetworkAdapterInfo? Selected()
    {
        var adapters = Adapters();
        if (adapters.Count == 0) return null;
        var wanted = Settings.Current.NetworkAdapterId;
        if (!string.IsNullOrWhiteSpace(wanted))
        {
            var match = adapters.FirstOrDefault(a => a.Id.Equals(wanted, StringComparison.OrdinalIgnoreCase));
            if (match != null) return match;
        }

        var gateways = RowsCache()
            .Where(r => r.Gateway)
            .Select(r => r.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return adapters.Where(a => a.IsConnected).OrderByDescending(a => gateways.Contains(a.Id)).FirstOrDefault()
               ?? adapters.FirstOrDefault();
    }

    /// <summary>Starts the background sampler. Safe to call more than once.</summary>
    public static void Start()
    {
        if (_timer != null) return;
        lock (Gate) EnsureLoadedLocked();
        Sample();
        var interval = _fast ? FastInterval : Interval;
        _timer = new Timer(_ => Sample(), null, interval, interval);
    }

    /// <summary>
    /// The taskbar readout looks much better with a short interval: the totals are the same, only
    /// the rate window is shorter. Two samples a second match what NetBalancer shows. The rest of
    /// the app stays at three seconds.
    /// </summary>
    public static void SetFastSampling(bool fast)
    {
        if (_fast == fast) return;
        _fast = fast;
        var timer = _timer;
        if (timer is null) return;
        var interval = fast ? FastInterval : Interval;
        try { timer.Change(interval, interval); } catch (ObjectDisposedException) { }
    }

    /// <summary>Stops the sampler and flushes pending totals.</summary>
    public static void Stop()
    {
        var timer = _timer;
        _timer = null;
        timer?.Dispose();
        Save();
        NetworkProcessMonitor.Reset();
    }

    /// <summary>Totals for one adapter over an inclusive range of local days.</summary>
    public static NetworkUsage UsageFor(string adapterId, DateTime from, DateTime to)
    {
        if (from > to) (from, to) = (to, from);
        lock (Gate)
        {
            EnsureLoadedLocked();
            if (!_store!.Adapters.TryGetValue(adapterId, out var adapter)) return default;
            var total = default(NetworkUsage);
            for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
            {
                if (adapter.Days.TryGetValue(Key(day), out var entry)) total += new NetworkUsage(entry.Down, entry.Up);
            }
            return total;
        }
    }

    /// <summary>Every day in the range, including days with no recorded traffic.</summary>
    public static IReadOnlyList<DailyUsage> DailySeries(string adapterId, DateTime from, DateTime to)
    {
        if (from > to) (from, to) = (to, from);
        var series = new List<DailyUsage>();
        lock (Gate)
        {
            EnsureLoadedLocked();
            _store!.Adapters.TryGetValue(adapterId, out var adapter);
            for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
            {
                if (adapter != null && adapter.Days.TryGetValue(Key(day), out var entry)) series.Add(new DailyUsage(day, entry.Down, entry.Up));
                else series.Add(new DailyUsage(day, 0, 0));
            }
        }
        return series;
    }

    /// <summary>Average bytes per second over the last sampling interval.</summary>
    public static (double Down, double Up) LiveRate(string adapterId)
    {
        lock (Gate) return Rates.TryGetValue(adapterId, out var rate) ? rate : default;
    }

    private static void Sample()
    {
        if (Interlocked.Exchange(ref _sampling, 1) == 1) return;
        try
        {
            var rows = ReadRows();
            _rowsCache = rows;
            var now = Clock.Elapsed.TotalSeconds;
            var dayKey = Key(DateTime.Now);
            var due = false;
            lock (Gate)
            {
                EnsureLoadedLocked();
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var row in rows)
                {
                    seen.Add(row.Id);

                    // A disconnected or hidden adapter has no counters to read. Keeping its last
                    // rate on screen would show traffic for a link that is gone; dropping the
                    // baseline also stops the next connection from claiming the whole gap.
                    if (row.Hidden || !row.Connected)
                    {
                        Rates[row.Id] = (0, 0);
                        Last.Remove(row.Id);
                        Recent.Remove(row.Id);
                        continue;
                    }

                    var current = new Counter(row.InOctets, row.OutOctets, now);
                    if (!Last.TryGetValue(row.Id, out var previous))
                    {
                        // The first read is only a baseline: the bytes since boot are not ours to claim.
                        Last[row.Id] = current;
                        Recent[row.Id] = [current];
                        continue;
                    }

                    var seconds = now - previous.At;
                    if (seconds <= 0)
                    {
                        Last[row.Id] = current;
                        continue;
                    }

                    var down = row.InOctets >= previous.In ? row.InOctets - previous.In : row.InOctets;
                    var up = row.OutOctets >= previous.Out ? row.OutOctets - previous.Out : row.OutOctets;
                    Last[row.Id] = current;

                    // Keep a short history so the displayed rate spans about a second. Wireless
                    // drivers often update their counters once a second; with a 500 ms timer that
                    // produced an alternating 0 then double reading. Totals still use the plain
                    // consecutive delta so nothing is counted twice.
                    if (!Recent.TryGetValue(row.Id, out var history))
                    {
                        history = [];
                        Recent[row.Id] = history;
                    }
                    history.Add(current);
                    while (history.Count > 2 && now - history[0].At > 2.5) history.RemoveAt(0);

                    var anchor = previous;
                    foreach (var sample in history)
                    {
                        if (now - sample.At < 0.9) break;
                        anchor = sample;
                    }
                    var window = now - anchor.At;
                    var rateDown = down;
                    var rateUp = up;
                    var rateSeconds = seconds;
                    if (window >= 0.9 && row.InOctets >= anchor.In && row.OutOctets >= anchor.Out)
                    {
                        rateDown = row.InOctets - anchor.In;
                        rateUp = row.OutOctets - anchor.Out;
                        rateSeconds = window;
                    }

                    if (down == 0 && up == 0)
                    {
                        Rates[row.Id] = (rateDown / rateSeconds, rateUp / rateSeconds);
                        continue;
                    }

                    var adapter = AdapterLocked(row.Id, row.Alias, row.Description);
                    var day = adapter.Days.TryGetValue(dayKey, out var entry) ? entry : adapter.Days[dayKey] = new StoredDay();
                    day.Down += (long)down;
                    day.Up += (long)up;
                    Rates[row.Id] = (rateDown / rateSeconds, rateUp / rateSeconds);
                    _dirty = true;
                }

                foreach (var id in Rates.Keys.Where(id => !seen.Contains(id)).ToList()) Rates.Remove(id);
                foreach (var id in Last.Keys.Where(id => !seen.Contains(id)).ToList())
                {
                    Last.Remove(id);
                    Recent.Remove(id);
                }

                if (_dirty && DateTime.Now - _lastSave >= SaveEvery) due = true;
            }
            // Writing the file is deliberately outside Gate: while it runs, the window must still
            // be able to read its totals without waiting for the disk.
            if (due) Save();
            NetworkProcessMonitor.Sample();
            Sampled?.Invoke();
        }
        catch (Exception e)
        {
            Trace.WriteLine($"Network sample failed: {e.Message}");
        }
        finally
        {
            Interlocked.Exchange(ref _sampling, 0);
        }
    }

    private static StoredAdapter AdapterLocked(string id, string name, string description)
    {
        if (_store!.Adapters.TryGetValue(id, out var adapter))
        {
            if (!string.IsNullOrWhiteSpace(name)) adapter.Name = name;
            if (!string.IsNullOrWhiteSpace(description)) adapter.Description = description;
            return adapter;
        }

        adapter = new StoredAdapter { Name = name, Description = description };
        _store.Adapters[id] = adapter;
        return adapter;
    }

    private static void EnsureLoadedLocked()
    {
        if (_store != null) return;
        try
        {
            if (File.Exists(FilePath))
            {
                _store = JsonSerializer.Deserialize<Store>(File.ReadAllText(FilePath), Json);
            }
        }
        catch (Exception e)
        {
            Trace.WriteLine($"Network history unreadable: {e.Message}");
        }

        _store ??= new Store { TrackingSince = DateTime.Now };
        _store.Adapters ??= new Dictionary<string, StoredAdapter>(StringComparer.OrdinalIgnoreCase);
        if (_store.TrackingSince == default) _store.TrackingSince = DateTime.Now;
        PruneLocked(_store);
    }

    /// <summary>
    /// Writes a private copy of the history. The copy is taken under the short-lived data lock and
    /// the file write then happens under <see cref="FileGate"/> only, so a reader on the UI thread
    /// never waits for the disk.
    /// </summary>
    private static void Save()
    {
        lock (FileGate)
        {
            Store snapshot;
            lock (Gate)
            {
                EnsureLoadedLocked();
                if (!_dirty) return;
                PruneLocked(_store!);
                snapshot = Clone(_store!);
                _lastSave = DateTime.Now;
                _dirty = false;
            }

            try
            {
                Directory.CreateDirectory(Settings.Folder);
                var json = JsonSerializer.Serialize(snapshot, Json);
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                File.Move(tmp, FilePath, overwrite: true);
            }
            catch (Exception e)
            {
                lock (Gate) _dirty = true;
                Trace.WriteLine($"Network history not saved: {e.Message}");
            }
        }
    }

    private static Store Clone(Store source)
    {
        var copy = new Store { Version = source.Version, TrackingSince = source.TrackingSince };
        foreach (var (id, adapter) in source.Adapters)
        {
            var days = new Dictionary<string, StoredDay>(adapter.Days.Count, StringComparer.Ordinal);
            foreach (var (day, entry) in adapter.Days) days[day] = new StoredDay { Down = entry.Down, Up = entry.Up };
            copy.Adapters[id] = new StoredAdapter { Name = adapter.Name, Description = adapter.Description, Days = days };
        }
        return copy;
    }

    private static void PruneLocked(Store store)
    {
        var cutoff = Key(DateTime.Today.AddDays(-730));
        foreach (var (id, adapter) in store.Adapters.ToList())
        {
            foreach (var key in adapter.Days.Keys.Where(k => string.CompareOrdinal(k, cutoff) < 0).ToList()) adapter.Days.Remove(key);
            if (adapter.Days.Count == 0 && string.IsNullOrWhiteSpace(adapter.Name)) store.Adapters.Remove(id);
        }
    }

    private static string Key(DateTime day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static IReadOnlyList<Row> RowsCache()
    {
        var cached = _rowsCache;
        if (cached != null) return cached;
        var rows = ReadRows();
        _rowsCache = rows;
        return rows;
    }

    private static List<Row> ReadRows()
    {
        var rows = new List<Row>();
        NetworkInterface[] interfaces;
        try { interfaces = NetworkInterface.GetAllNetworkInterfaces(); }
        catch (NetworkInformationException) { return rows; }

        foreach (var nic in interfaces)
        {
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

            // One properties read per interface: it answers the hidden, gateway and index questions
            // that used to cost three separate calls.
            IPInterfaceProperties? properties = null;
            try { properties = nic.GetIPProperties(); }
            catch (NetworkInformationException) { }

            var hidden = true;
            var gateway = false;
            try
            {
                if (properties != null)
                {
                    hidden = properties.UnicastAddresses.Count == 0;
                    gateway = properties.GatewayAddresses.Any(g =>
                        g.Address != null && !g.Address.Equals(IPAddress.Any) && !g.Address.Equals(IPAddress.IPv6Any));
                }
            }
            catch (NetworkInformationException) { }

            var inOctets = 0UL;
            var outOctets = 0UL;
            // Filter miniports (WFP, Npcap, QoS, Hyper-V switch filters) appear in the list but
            // have no unicast address. They are not connections a user can pick or measure.
            if (!hidden)
            {
                var index = InterfaceIndex(properties);
                if (index > 0)
                {
                    var row = new MibIfRow2
                    {
                        InterfaceIndex = index, Alias = "", Description = "",
                        PhysicalAddress = new byte[32], PermanentPhysicalAddress = new byte[32],
                    };
                    if (GetIfEntry2(ref row) == 0)
                    {
                        inOctets = row.InOctets;
                        outOctets = row.OutOctets;
                    }
                }
            }

            rows.Add(new Row(
                nic.Id,
                nic.Name,
                nic.Description,
                nic.OperationalStatus == OperationalStatus.Up,
                Speed(nic),
                inOctets,
                outOctets,
                hidden,
                gateway));
        }
        return rows;
    }

    private static uint InterfaceIndex(IPInterfaceProperties? properties)
    {
        if (properties == null) return 0;
        try
        {
            var ipv4 = properties.GetIPv4Properties();
            if (ipv4 != null) return (uint)ipv4.Index;
        }
        catch (NetworkInformationException) { }

        try
        {
            var ipv6 = properties.GetIPv6Properties();
            if (ipv6 != null) return (uint)ipv6.Index;
        }
        catch (NetworkInformationException) { }
        return 0;
    }

    private static long Speed(NetworkInterface nic)
    {
        try { return nic.Speed; }
        catch (Exception e) when (e is NetworkInformationException or NotSupportedException) { return 0; }
    }

    private readonly record struct Row(string Id, string Alias, string Description, bool Connected, long LinkSpeed, ulong InOctets, ulong OutOctets, bool Hidden, bool Gateway);

    private readonly record struct Counter(ulong In, ulong Out, double At);

    private sealed class Store
    {
        public int Version { get; set; } = 1;
        public DateTime TrackingSince { get; set; }
        public Dictionary<string, StoredAdapter> Adapters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed class StoredAdapter
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public Dictionary<string, StoredDay> Days { get; set; } = new(StringComparer.Ordinal);
    }

    private sealed class StoredDay
    {
        public long Down { get; set; }
        public long Up { get; set; }
    }

    // The Windows IP Helper row. Only the first fields are read; the tail is kept so the buffer
    // is never smaller than the structure Windows writes.
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MibIfRow2
    {
        public ulong InterfaceLuid;
        public uint InterfaceIndex;
        public Guid InterfaceGuid;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 257)] public string Alias;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 257)] public string Description;
        public uint PhysicalAddressLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] PhysicalAddress;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] PermanentPhysicalAddress;
        public uint Mtu;
        public uint Type;
        public uint TunnelType;
        public uint MediaType;
        public uint PhysicalMediumType;
        public uint AccessType;
        public uint DirectionType;
        public byte InterfaceAndOperStatusFlags;
        public uint OperStatus;
        public uint AdminStatus;
        public uint MediaConnectState;
        public Guid NetworkGuid;
        public uint ConnectionType;
        public ulong TransmitLinkSpeed;
        public ulong ReceiveLinkSpeed;
        // Field order and count must match MIB_IF_ROW2 in netioapi.h exactly. OutOctets sits
        // after the In* counters and In*Octets fields; placing it directly after InOctets made
        // the upload readout consume InUcastPkts (packets) and the taskbar show packets/s as bytes/s.
        public ulong InOctets;
        public ulong InUcastPkts;
        public ulong InNUcastPkts;
        public ulong InDiscards;
        public ulong InErrors;
        public ulong InUnknownProtos;
        public ulong InUcastOctets;
        public ulong InMulticastOctets;
        public ulong InBroadcastOctets;
        public ulong OutOctets;
        public ulong OutUcastPkts;
        public ulong OutNUcastPkts;
        public ulong OutDiscards;
        public ulong OutErrors;
        public ulong OutUcastOctets;
        public ulong OutMulticastOctets;
        public ulong OutBroadcastOctets;
        public ulong OutQLen;
    }

    [DllImport("iphlpapi.dll")]
    private static extern uint GetIfEntry2(ref MibIfRow2 row);
}
