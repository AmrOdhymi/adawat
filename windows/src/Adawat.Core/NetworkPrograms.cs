using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;

namespace Adawat.Core;

/// <summary>One TCP or UDP endpoint owned by a process as reported by the Windows IP Helper API.</summary>
public sealed record NetworkEndpoint(
    string Protocol,
    string LocalAddress,
    int LocalPort,
    string RemoteAddress,
    int RemotePort,
    string State,
    int ProcessId)
{
    public bool IsTcp => string.Equals(Protocol, "TCP", StringComparison.OrdinalIgnoreCase);

    /// <summary>True for a TCP connection with a remote peer (not a listener or a lingering entry).</summary>
    public bool IsActiveTcp => IsTcp && State is "Established" or "SynSent" or "SynReceived" or "FinWait1" or "FinWait2" or "CloseWait" or "Closing" or "LastAck";

    public string LocalDisplay => NetworkProgramScanner.FormatAddress(LocalAddress, LocalPort);

    public string RemoteDisplay => IsTcp && RemotePort > 0
        ? NetworkProgramScanner.FormatAddress(RemoteAddress, RemotePort)
        : LocalDisplay;
}

/// <summary>A program (grouped by executable path) that currently owns network endpoints.</summary>
public sealed record NetworkProgramInfo(
    string Name,
    string Path,
    IReadOnlyList<int> ProcessIds,
    IReadOnlyList<NetworkEndpoint> Connections)
{
    public int TcpCount => Connections.Count(c => c.IsTcp);
    public int UdpCount => Connections.Count(c => !c.IsTcp);
    public int EstablishedCount => Connections.Count(c => c.IsActiveTcp);
    public bool CanBlock => !string.IsNullOrWhiteSpace(Path);

    /// <summary>True when any socket is an active TCP connection rather than only a listener/socket.</summary>
    public bool HasActiveConnection => Connections.Any(c => c.IsActiveTcp);
}

/// <summary>
/// Lists the programs that currently have TCP/UDP endpoints, using GetExtendedTcpTable and
/// GetExtendedUdpTable with process ownership. Loopback-only sockets are hidden. The snapshot
/// needs no administrator rights; blocking is handled separately through Windows Firewall.
/// </summary>
public static class NetworkProgramScanner
{
    private const int AfInet = 2;
    private const int AfInet6 = 23;
    private const int TcpTableOwnerPidAll = 5;
    private const int UdpTableOwnerPid = 1;
    private const uint ErrorInsufficientBuffer = 122;
    private const uint ProcessQueryLimitedInformation = 0x1000;

    private const int Tcp4RowSize = 24;
    private const int Tcp6RowSize = 56;
    private const int Udp4RowSize = 12;
    private const int Udp6RowSize = 28;

    /// <summary>A fresh snapshot of every non-loopback TCP/UDP endpoint, grouped by executable.</summary>
    public static IReadOnlyList<NetworkProgramInfo> Snapshot()
    {
        var endpoints = new List<NetworkEndpoint>();
        ReadTcp(AfInet, endpoints);
        ReadTcp(AfInet6, endpoints);
        ReadUdp(AfInet, endpoints);
        ReadUdp(AfInet6, endpoints);
        if (endpoints.Count == 0) return [];

        var processes = new Dictionary<int, (string Name, string Path)>();
        foreach (var pid in endpoints.Select(e => e.ProcessId).Distinct())
            processes[pid] = DescribeProcess(pid);

        var groups = new Dictionary<string, (string Name, string Path, List<int> Pids, List<NetworkEndpoint> Connections)>(StringComparer.OrdinalIgnoreCase);
        foreach (var endpoint in endpoints)
        {
            var info = processes[endpoint.ProcessId];
            var path = info.Path;
            var key = string.IsNullOrWhiteSpace(path) ? $"pid:{endpoint.ProcessId}" : path;
            if (!groups.TryGetValue(key, out var group))
            {
                group = (info.Name, path, [], []);
                groups[key] = group;
            }
            if (!group.Pids.Contains(endpoint.ProcessId)) group.Pids.Add(endpoint.ProcessId);
            group.Connections.Add(endpoint);
        }

        return groups.Values
            .Select(g => new NetworkProgramInfo(
                g.Name,
                g.Path,
                g.Pids.OrderBy(p => p).ToList(),
                g.Connections
                    .OrderByDescending(c => c.IsActiveTcp)
                    .ThenBy(c => c.Protocol, StringComparer.Ordinal)
                    .ThenBy(c => c.RemoteDisplay, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(c => c.LocalDisplay, StringComparer.OrdinalIgnoreCase)
                    .ToList()))
            .OrderByDescending(p => p.EstablishedCount)
            .ThenByDescending(p => p.Connections.Count)
            .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Adds blocked executables that are not currently connected, so the window always offers an
    /// Unblock action even after the program has closed or Windows restarted.
    /// </summary>
    public static IReadOnlyList<NetworkProgramInfo> MergeBlocked(
        IReadOnlyList<NetworkProgramInfo> programs,
        IEnumerable<string> blockedPaths)
    {
        var result = programs.ToList();
        var known = new HashSet<string>(result.Where(p => p.CanBlock).Select(p => p.Path), StringComparer.OrdinalIgnoreCase);
        foreach (var raw in blockedPaths)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string full;
            try { full = Path.GetFullPath(raw); }
            catch (Exception) { continue; }
            if (!known.Add(full)) continue;
            var name = Path.GetFileName(full);
            result.Add(new NetworkProgramInfo(string.IsNullOrWhiteSpace(name) ? full : name, full, [], []));
        }
        return result;
    }

    /// <summary>Formats an address and port, bracketing IPv6 literals.</summary>
    public static string FormatAddress(string address, int port)
    {
        if (string.IsNullOrWhiteSpace(address)) return $"port {port}";
        var host = address.Contains(':') ? $"[{address}]" : address;
        return $"{host}:{port}";
    }

    private static void ReadTcp(int family, List<NetworkEndpoint> endpoints)
    {
        if (QueryTable(tcp: true, family, out var buffer, out var size) != 0) return;
        try
        {
            var count = Marshal.ReadInt32(buffer);
            var rowSize = family == AfInet ? Tcp4RowSize : Tcp6RowSize;
            var available = Math.Max(0, (size - 4) / rowSize);
            count = Math.Min(count, available);
            for (var i = 0; i < count; i++)
            {
                var row = IntPtr.Add(buffer, 4 + i * rowSize);
                string localAddress, remoteAddress;
                int localPort, remotePort, stateValue, pid;
                if (family == AfInet)
                {
                    stateValue = Marshal.ReadInt32(row, 0);
                    localAddress = IPv4(Marshal.ReadInt32(row, 4));
                    localPort = DecodePort(unchecked((uint)Marshal.ReadInt32(row, 8)));
                    remoteAddress = IPv4(Marshal.ReadInt32(row, 12));
                    remotePort = DecodePort(unchecked((uint)Marshal.ReadInt32(row, 16)));
                    pid = Marshal.ReadInt32(row, 20);
                }
                else
                {
                    localAddress = IPv6(row, 0);
                    localPort = DecodePort(unchecked((uint)Marshal.ReadInt32(row, 20)));
                    remoteAddress = IPv6(row, 24);
                    remotePort = DecodePort(unchecked((uint)Marshal.ReadInt32(row, 44)));
                    stateValue = Marshal.ReadInt32(row, 48);
                    pid = Marshal.ReadInt32(row, 52);
                }

                // Closed/TimeWait/DeleteTcb entries linger after the program has gone and are
                // owned by PID 0, so they would only add noise.
                if (stateValue is 1 or 11 or 12) continue;
                if (IsLoopback(localAddress) || IsLoopback(remoteAddress)) continue;
                endpoints.Add(new NetworkEndpoint("TCP", localAddress, localPort, remoteAddress, remotePort, TcpState(stateValue), pid));
            }
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static void ReadUdp(int family, List<NetworkEndpoint> endpoints)
    {
        if (QueryTable(tcp: false, family, out var buffer, out var size) != 0) return;
        try
        {
            var count = Marshal.ReadInt32(buffer);
            var rowSize = family == AfInet ? Udp4RowSize : Udp6RowSize;
            var available = Math.Max(0, (size - 4) / rowSize);
            count = Math.Min(count, available);
            for (var i = 0; i < count; i++)
            {
                var row = IntPtr.Add(buffer, 4 + i * rowSize);
                string localAddress;
                int localPort, pid;
                if (family == AfInet)
                {
                    localAddress = IPv4(Marshal.ReadInt32(row, 0));
                    localPort = DecodePort(unchecked((uint)Marshal.ReadInt32(row, 4)));
                    pid = Marshal.ReadInt32(row, 8);
                }
                else
                {
                    localAddress = IPv6(row, 0);
                    localPort = DecodePort(unchecked((uint)Marshal.ReadInt32(row, 20)));
                    pid = Marshal.ReadInt32(row, 24);
                }
                if (IsLoopback(localAddress)) continue;
                endpoints.Add(new NetworkEndpoint("UDP", localAddress, localPort, "0.0.0.0", 0, "Open", pid));
            }
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static uint QueryTable(bool tcp, int family, out IntPtr buffer, out int size)
    {
        buffer = IntPtr.Zero;
        size = 0;
        uint Call(IntPtr memory, ref int length) => tcp
            ? GetExtendedTcpTable(memory, ref length, false, family, TcpTableOwnerPidAll, 0)
            : GetExtendedUdpTable(memory, ref length, false, family, UdpTableOwnerPid, 0);

        var result = Call(IntPtr.Zero, ref size);
        if (result != ErrorInsufficientBuffer && result != 0) return result;
        for (var attempt = 0; attempt < 8; attempt++)
        {
            if (size <= 0) size = 4096;
            var memory = Marshal.AllocHGlobal(size);
            var requested = size;
            result = Call(memory, ref requested);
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
        return 122;
    }

    private static string IPv4(int raw) => new IPAddress(BitConverter.GetBytes(raw)).ToString();

    private static string IPv6(IntPtr row, int offset)
    {
        var bytes = new byte[16];
        Marshal.Copy(IntPtr.Add(row, offset), bytes, 0, 16);
        var address = new IPAddress(bytes);
        if (address.IsIPv4MappedToIPv6) return address.MapToIPv4().ToString();
        return address.ToString();
    }

    private static int DecodePort(uint raw) => ((int)(raw & 0xFF) << 8) | (int)((raw >> 8) & 0xFF);

    private static bool IsLoopback(string address) =>
        IPAddress.TryParse(address, out var ip) && IPAddress.IsLoopback(ip);

    private static string TcpState(int state) => state switch
    {
        1 => "Closed",
        2 => "Listen",
        3 => "SynSent",
        4 => "SynReceived",
        5 => "Established",
        6 => "FinWait1",
        7 => "FinWait2",
        8 => "CloseWait",
        9 => "Closing",
        10 => "LastAck",
        11 => "TimeWait",
        12 => "DeleteTcb",
        _ => $"State {state}",
    };

    internal static (string Name, string Path) DescribeProcess(int pid)
    {
        if (pid <= 0) return ("System Idle Process", "");
        var path = "";
        var handle = OpenProcess(ProcessQueryLimitedInformation, false, (uint)pid);
        if (handle != IntPtr.Zero)
        {
            try
            {
                var builder = new StringBuilder(1024);
                var length = builder.Capacity;
                if (QueryFullProcessImageName(handle, 0, builder, ref length) && length > 0)
                    path = builder.ToString(0, length);
            }
            finally { CloseHandle(handle); }
        }

        if (!string.IsNullOrWhiteSpace(path))
        {
            var name = Path.GetFileName(path);
            return (string.IsNullOrWhiteSpace(name) ? $"PID {pid}" : name, path);
        }

        try
        {
            using var process = Process.GetProcessById(pid);
            var name = process.ProcessName;
            if (!string.IsNullOrWhiteSpace(name))
                return (string.Equals(name, "System", StringComparison.OrdinalIgnoreCase) ? name : name + ".exe", "");
        }
        catch (Exception) { }
        return (pid == 4 ? "System" : $"PID {pid}", "");
    }

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcpTable(IntPtr tcpTable, ref int size, [MarshalAs(UnmanagedType.Bool)] bool order, int ipVersion, int tableClass, uint reserved);

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedUdpTable(IntPtr udpTable, ref int size, [MarshalAs(UnmanagedType.Bool)] bool order, int ipVersion, int tableClass, uint reserved);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder name, ref int size);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
