using System.Globalization;
using System.Runtime.InteropServices;

namespace Adawat.Core;

/// <summary>One ready storage volume as Windows reports it. <see cref="Id"/> is the drive letter, such as <c>C:</c>.</summary>
public sealed record StorageVolume(
    string Id,
    string Label,
    long Total,
    long Free,
    bool Removable = false,
    string Device = "",
    int DeviceNumber = -1)
{
    /// <summary>Share of the volume already used, 0–100.</summary>
    public double UsedPercent => Total <= 0 ? 0 : (Total - Free) * 100.0 / Total;

    /// <summary>Drive letters on one physical disk, for a whole-disk entry; empty for a single volume.</summary>
    public IReadOnlyList<string> Parts { get; init; } = [];

    /// <summary>Short label for the sensor capsule, such as <c>NVMe</c>; empty falls back to <see cref="Id"/>.</summary>
    public string Badge { get; init; } = "";
}

/// <summary>Read and write throughput of one volume, in bytes per second.</summary>
public readonly record struct StorageRate(double Read, double Write);

/// <summary>
/// Reads per-volume read/write throughput from the same LogicalDisk PDH counters Task Manager uses.
/// Unlike the storage totals, these are rates, so the first tick is only a baseline. The counters are
/// per drive letter, need no elevation and never touch the disk directly.
/// </summary>
public static class StorageMonitor
{
    /// <summary>Selected value that sums every storage drive instead of one drive letter.</summary>
    public const string AllVolumesId = "ALL";

    /// <summary>Prefix of a whole physical disk selection, followed by its device number (<c>PHYS0</c>).</summary>
    public const string PhysicalIdPrefix = "PHYS";

    /// <summary>True when the settings value selects a whole physical disk rather than a drive letter.</summary>
    public static bool IsPhysicalId(string? id) =>
        id is { Length: > 4 } && id.StartsWith(PhysicalIdPrefix, StringComparison.OrdinalIgnoreCase);

    private const uint PdhFmtDouble = 0x00000200;
    private const uint PdhMoreData = 0x800007D2;
    private const uint IoctlStorageGetDeviceNumber = 0x2D1080;
    private const uint IoctlStorageQueryProperty = 0x2D1400;
    private const uint FileShareReadWrite = 0x3;
    private const uint OpenExisting = 3;
    private const string ReadPath = @"\LogicalDisk(*)\Disk Read Bytes/sec";
    private const string WritePath = @"\LogicalDisk(*)\Disk Write Bytes/sec";

    private static readonly object Gate = new();
    private static readonly IntPtr InvalidHandle = new(-1);
    private static readonly Dictionary<string, StorageRate> Rates = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, (string Model, int Number)> Physical = new(StringComparer.OrdinalIgnoreCase);
    private static IReadOnlyList<StorageVolume> _volumes = [];
    private static long _volumesAt;
    private static IntPtr _query;
    private static IntPtr _readCounter;
    private static IntPtr _writeCounter;
    private static bool _failed;
    private static long _sampledAt;

    /// <summary>True once at least one LogicalDisk counter instance was read.</summary>
    public static bool Available { get; private set; }

    /// <summary>
    /// Every ready internal, external or removable volume (hard disks, USB flash drives, memory cards),
    /// cached briefly so the twice-a-second widgets do not poll the driver. Each volume carries its
    /// physical model so two drives with the same size or label stay distinguishable.
    /// </summary>
    public static IReadOnlyList<StorageVolume> Volumes()
    {
        var now = Environment.TickCount64;
        if (_volumes.Count > 0 && now - _volumesAt < 5000) return _volumes;

        var volumes = new List<StorageVolume>();
        try
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (drive.DriveType is not (DriveType.Fixed or DriveType.Removable) || !drive.IsReady) continue;
                try
                {
                    var id = drive.Name.TrimEnd('\\');
                    var label = drive.VolumeLabel?.Trim() ?? "";
                    var physical = PhysicalInfo(drive.Name);
                    volumes.Add(new StorageVolume(
                        id,
                        label,
                        drive.TotalSize,
                        drive.TotalFreeSpace,
                        drive.DriveType == DriveType.Removable,
                        physical.Model,
                        physical.Number));
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    // A volume can disappear between GetDrives and the size read; skip it.
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.WriteLine($"Storage volume list failed: {e.Message}");
        }

        volumes.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase));
        _volumes = volumes;
        _volumesAt = now;
        return volumes;
    }

    /// <summary>
    /// Whole physical disks that carry more than one ready volume, with their partitions added up.
    /// A single-partition disk is already represented by its drive letter, so it is not repeated here.
    /// </summary>
    public static IReadOnlyList<StorageVolume> PhysicalVolumes()
    {
        var groups = Volumes()
            .Where(volume => volume.DeviceNumber >= 0)
            .GroupBy(volume => volume.DeviceNumber)
            .Where(group => group.Count() > 1)
            .OrderBy(group => group.Key);

        var disks = new List<StorageVolume>();
        foreach (var group in groups)
        {
            var parts = group.OrderBy(volume => volume.Id, StringComparer.OrdinalIgnoreCase).ToList();
            long total = 0, free = 0;
            foreach (var part in parts)
            {
                total += part.Total;
                free += part.Free;
            }
            var model = parts.Select(part => part.Device).FirstOrDefault(text => !string.IsNullOrWhiteSpace(text)) ?? "";
            var label = string.IsNullOrWhiteSpace(model) ? $"Physical drive {group.Key}" : model;
            disks.Add(new StorageVolume(
                $"{PhysicalIdPrefix}{group.Key}",
                label,
                total,
                free,
                parts.All(part => part.Removable),
                model,
                group.Key)
            {
                Parts = parts.Select(part => part.Id).ToArray(),
                Badge = ShortBadge(model),
            });
        }
        return disks;
    }

    /// <summary>A short capsule label for a whole disk, such as <c>NVMe</c>, <c>SSD</c> or <c>DISK</c>.</summary>
    public static string DisplayName(StorageVolume volume) =>
        string.IsNullOrEmpty(volume.Badge) ? volume.Id : volume.Badge;

    /// <summary>The volume or whole physical disk chosen in Settings, all drives combined, or the first volume.</summary>
    public static StorageVolume? Selected()
    {
        var volumes = Volumes();
        if (volumes.Count == 0) return null;
        var wanted = Settings.Current.StorageVolumeId;
        if (string.Equals(wanted, AllVolumesId, StringComparison.OrdinalIgnoreCase))
        {
            long total = 0, free = 0;
            foreach (var volume in volumes)
            {
                total += volume.Total;
                free += volume.Free;
            }
            return new StorageVolume(AllVolumesId, "All drives", total, free);
        }
        if (TryPhysicalNumber(wanted, out var disk))
        {
            foreach (var physical in PhysicalVolumes())
                if (physical.DeviceNumber == disk) return physical;
        }
        foreach (var volume in volumes)
        {
            if (volume.Id.Equals(wanted, StringComparison.OrdinalIgnoreCase)) return volume;
        }
        return volumes[0];
    }

    /// <summary>Current read/write rate for one drive letter, one whole physical disk, or every volume.</summary>
    public static StorageRate Live(string volumeId)
    {
        lock (Gate)
        {
            if (!EnsureQuery()) return default;
            SampleLocked();
            var all = string.Equals(volumeId, AllVolumesId, StringComparison.OrdinalIgnoreCase);
            var physical = TryPhysicalNumber(volumeId, out var disk);
            if (!all && !physical)
                return Rates.TryGetValue(volumeId, out var rate) ? rate : default;

            double read = 0, write = 0;
            foreach (var volume in Volumes())
            {
                if (!all && volume.DeviceNumber != disk) continue;
                if (!Rates.TryGetValue(volume.Id, out var part)) continue;
                read += part.Read;
                write += part.Write;
            }
            return new StorageRate(read, write);
        }
    }

    private static bool TryPhysicalNumber(string id, out int number)
    {
        number = -1;
        if (!IsPhysicalId(id)) return false;
        return int.TryParse(id.AsSpan(PhysicalIdPrefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
    }

    private static string ShortBadge(string model) =>
        model.Contains("NVME", StringComparison.OrdinalIgnoreCase) ? "NVMe"
        : model.Contains("SSD", StringComparison.OrdinalIgnoreCase) ? "SSD"
        : "DISK";

    public static void Stop()
    {
        lock (Gate)
        {
            if (_query != IntPtr.Zero)
            {
                PdhCloseQuery(_query);
                _query = IntPtr.Zero;
                _readCounter = IntPtr.Zero;
                _writeCounter = IntPtr.Zero;
            }
            Rates.Clear();
            Physical.Clear();
            _volumes = [];
            _volumesAt = 0;
            _sampledAt = 0;
            Available = false;
            // A later session may have working counters even if this one did not.
            _failed = false;
        }
    }

    private static bool EnsureQuery()
    {
        if (_query != IntPtr.Zero) return true;
        if (_failed) return false;

        if (PdhOpenQuery(null, IntPtr.Zero, out var query) != 0)
        {
            _failed = true;
            return false;
        }

        if (PdhAddEnglishCounter(query, ReadPath, IntPtr.Zero, out _readCounter) != 0 ||
            PdhAddEnglishCounter(query, WritePath, IntPtr.Zero, out _writeCounter) != 0)
        {
            PdhCloseQuery(query);
            _readCounter = IntPtr.Zero;
            _writeCounter = IntPtr.Zero;
            _failed = true;
            return false;
        }

        _query = query;
        // The first collect is the baseline for both rate counters.
        PdhCollectQueryData(_query);
        _sampledAt = Environment.TickCount64;
        return true;
    }

    private static void SampleLocked()
    {
        var now = Environment.TickCount64;
        if (now - _sampledAt < 400) return;
        _sampledAt = now;

        if (PdhCollectQueryData(_query) != 0) return;
        var read = ReadCounter(_readCounter);
        var write = ReadCounter(_writeCounter);
        if (read.Count == 0 && write.Count == 0) return;

        Rates.Clear();
        foreach (var pair in read)
        {
            write.TryGetValue(pair.Key, out var written);
            Rates[pair.Key] = new StorageRate(pair.Value, written);
        }
        Available = Rates.Count > 0;
    }

    /// <summary>Formatted values keyed by PDH instance name, which for a volume is its drive letter.</summary>
    private static Dictionary<string, double> ReadCounter(IntPtr counter)
    {
        var values = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var size = 0u;
        var count = 0u;
        var status = PdhGetFormattedCounterArray(counter, PdhFmtDouble, ref size, out count, IntPtr.Zero);
        if (status != PdhMoreData || size == 0) return values;

        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            status = PdhGetFormattedCounterArray(counter, PdhFmtDouble, ref size, out count, buffer);
            if (status != 0) return values;
            var itemSize = Marshal.SizeOf<PdhFmtCounterValueItem>();
            for (var i = 0; i < count; i++)
            {
                var item = Marshal.PtrToStructure<PdhFmtCounterValueItem>(buffer + i * itemSize);
                // 0 = PDH_CSTATUS_VALID_DATA, 1 = PDH_CSTATUS_NEW_DATA; errors carry no rate.
                if (item.Value.Status > 1) continue;
                var name = Marshal.PtrToStringUni(item.Name);
                if (string.IsNullOrEmpty(name) || name.Equals("_Total", StringComparison.OrdinalIgnoreCase)) continue;
                values[name] = Math.Max(0, item.Value.DoubleValue);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
        return values;
    }

    /// <summary>
    /// Asks the storage stack for the model behind a drive letter: the volume handle yields its
    /// physical disk number, and the physical drive yields vendor and product strings. Unelevated;
    /// any failure quietly falls back to an empty model.
    /// </summary>
    private static (string Model, int Number) PhysicalInfo(string root)
    {
        if (Physical.TryGetValue(root, out var cached)) return cached;
        var model = "";
        var deviceNumber = -1;
        // Volume handles use the device namespace; "C:\" is a directory path and would fail to open.
        var volume = CreateFileW($@"\\.\{root.TrimEnd('\\')}", 0, FileShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        if (volume != InvalidHandle)
        {
            try
            {
                var size = (uint)Marshal.SizeOf<StorageDeviceNumber>();
                var number = Marshal.AllocHGlobal((int)size);
                try
                {
                    if (DeviceIoControl(volume, IoctlStorageGetDeviceNumber, IntPtr.Zero, 0, number, size, out _, IntPtr.Zero))
                    {
                        var info = Marshal.PtrToStructure<StorageDeviceNumber>(number);
                        deviceNumber = (int)info.DeviceNumber;
                        var drive = CreateFileW($@"\\.\PhysicalDrive{info.DeviceNumber}", 0, FileShareReadWrite,
                            IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
                        if (drive != InvalidHandle)
                        {
                            try { model = QueryModel(drive); }
                            finally { CloseHandle(drive); }
                        }
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(number);
                }
            }
            finally
            {
                CloseHandle(volume);
            }
        }
        Physical[root] = (model, deviceNumber);
        return (model, deviceNumber);
    }

    private static string QueryModel(IntPtr drive)
    {
        const int header = 36;
        const int bufferSize = 1024;
        var query = Marshal.AllocHGlobal(12);
        var buffer = Marshal.AllocHGlobal(bufferSize);
        try
        {
            for (var i = 0; i < 12; i++) Marshal.WriteByte(query, i, 0);
            if (!DeviceIoControl(drive, IoctlStorageQueryProperty, query, 12, buffer, bufferSize, out var returned, IntPtr.Zero) ||
                returned < header)
                return "";
            var length = (int)returned;
            var vendor = ReadAnsi(buffer, length, Marshal.ReadInt32(buffer, 12));
            var product = ReadAnsi(buffer, length, Marshal.ReadInt32(buffer, 16));
            var text = $"{vendor} {product}";
            return string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }
        finally
        {
            Marshal.FreeHGlobal(query);
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static string ReadAnsi(IntPtr buffer, int length, int offset)
    {
        if (offset <= 0 || offset >= length) return "";
        var end = offset;
        while (end < length && Marshal.ReadByte(buffer, end) != 0) end++;
        return Marshal.PtrToStringAnsi(buffer + offset, end - offset)?.Trim() ?? "";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StorageDeviceNumber
    {
        public uint DeviceType;
        public uint DeviceNumber;
        public uint PartitionNumber;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PdhFmtCounterValue
    {
        public uint Status;
        public double DoubleValue;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PdhFmtCounterValueItem
    {
        public IntPtr Name;
        public PdhFmtCounterValue Value;
    }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhOpenQuery(string? dataSource, IntPtr userData, out IntPtr query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhAddEnglishCounter(IntPtr query, string path, IntPtr userData, out IntPtr counter);

    [DllImport("pdh.dll")]
    private static extern uint PdhCollectQueryData(IntPtr query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhGetFormattedCounterArray(IntPtr counter, uint format, ref uint bufferSize,
        out uint itemCount, IntPtr buffer);

    [DllImport("pdh.dll")]
    private static extern uint PdhCloseQuery(IntPtr query);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr security,
        uint creation, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(IntPtr device, uint code, IntPtr inBuffer, uint inSize,
        IntPtr outBuffer, uint outSize, out uint returned, IntPtr overlapped);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
