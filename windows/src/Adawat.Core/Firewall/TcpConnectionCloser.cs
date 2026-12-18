using System.Runtime.InteropServices;

namespace Adawat.Core.Firewall;

/// <summary>
/// Resets existing IPv4 TCP connections owned by a set of processes after a block rule is added.
/// Windows Firewall applies new rules to new flows; an already-open browser connection can keep
/// working until it is reset, which makes blocking look broken. This is best-effort and needs the
/// elevated helper. IPv6 connections are left to the firewall rule.
/// </summary>
internal static class TcpConnectionCloser
{
    private const int AfInet = 2;
    private const int TcpTableOwnerPidAll = 5;
    private const uint ErrorInsufficientBuffer = 122;
    private const int Tcp4RowSize = 24;
    private const uint MibTcpStateDeleteTcb = 12;

    [StructLayout(LayoutKind.Sequential)]
    private struct MibTcpRow
    {
        public uint State;
        public uint LocalAddress;
        public uint LocalPort;
        public uint RemoteAddress;
        public uint RemotePort;
    }

    public static int CloseForPids(IReadOnlySet<int> processIds) => CloseMatching(processIds);

    /// <summary>Resets every live IPv4 TCP connection; used by the global block-all action.</summary>
    public static int CloseAll() => CloseMatching(processIds: null);

    private static int CloseMatching(IReadOnlySet<int>? processIds)
    {
        if (processIds is { Count: 0 }) return 0;
        if (QueryTable(out var buffer, out var size) != 0) return 0;
        try
        {
            var count = Marshal.ReadInt32(buffer);
            var available = Math.Max(0, (size - 4) / Tcp4RowSize);
            count = Math.Min(count, available);
            var closed = 0;
            for (var i = 0; i < count; i++)
            {
                var row = IntPtr.Add(buffer, 4 + i * Tcp4RowSize);
                if (processIds != null)
                {
                    var pid = Marshal.ReadInt32(row, 20);
                    if (!processIds.Contains(pid)) continue;
                }

                var state = unchecked((uint)Marshal.ReadInt32(row, 0));
                // Listeners, closed entries and lingering teardown rows have no live peer to reset.
                if (state is 1 or 2 or 11 or 12) continue;
                var remotePort = unchecked((uint)Marshal.ReadInt32(row, 16));
                if (remotePort == 0) continue;

                var tcpRow = new MibTcpRow
                {
                    State = MibTcpStateDeleteTcb,
                    LocalAddress = unchecked((uint)Marshal.ReadInt32(row, 4)),
                    LocalPort = unchecked((uint)Marshal.ReadInt32(row, 8)),
                    RemoteAddress = unchecked((uint)Marshal.ReadInt32(row, 12)),
                    RemotePort = remotePort,
                };
                if (SetTcpEntry(ref tcpRow) == 0) closed++;
            }
            return closed;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static uint QueryTable(out IntPtr buffer, out int size)
    {
        buffer = IntPtr.Zero;
        size = 0;
        var result = GetExtendedTcpTable(IntPtr.Zero, ref size, false, AfInet, TcpTableOwnerPidAll, 0);
        if (result != ErrorInsufficientBuffer && result != 0) return result;

        for (var attempt = 0; attempt < 8; attempt++)
        {
            if (size <= 0) size = 4096;
            var memory = Marshal.AllocHGlobal(size);
            var requested = size;
            result = GetExtendedTcpTable(memory, ref requested, false, AfInet, TcpTableOwnerPidAll, 0);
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

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcpTable(IntPtr tcpTable, ref int size, [MarshalAs(UnmanagedType.Bool)] bool order, int ipVersion, int tableClass, uint reserved);

    [DllImport("iphlpapi.dll")]
    private static extern uint SetTcpEntry(ref MibTcpRow row);
}
