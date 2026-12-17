using System.Runtime.InteropServices;

namespace Adawat.Core;

/// <summary>One reading of the system counters, refreshed once a second.</summary>
public readonly record struct SystemSample(
    double CpuPercent,
    double GpuPercent,
    double RamPercent,
    long RamUsed,
    long RamTotal,
    double? CpuTemperature,
    double? GpuTemperature,
    double? Fps)
{
    public static SystemSample Empty => new(0, 0, 0, 0, 0, null, null, null);
}

/// <summary>
/// Reads CPU load, GPU utilization and memory pressure without a driver: GetSystemTimes and
/// GlobalMemoryStatusEx are part of Windows, and the GPU figure comes from the same PDH counters
/// Task Manager uses. Temperature and FPS are deliberately nullable: Windows exposes neither to a
/// normal process, so the widgets show a dash until an elevated sensor source is available.
/// </summary>
public static class SystemMonitor
{
    private static readonly object Gate = new();
    private static Timer? _timer;
    private static SystemSample _sample = SystemSample.Empty;

    private static ulong _idle;
    private static ulong _kernel;
    private static ulong _user;
    private static bool _cpuBaseline;
    private static double _cpu = -1;

    private static IntPtr _gpuQuery;
    private static IntPtr _gpuCounter;
    private static bool _gpuTried;

    public static SystemSample Current => _sample;

    public static bool IsRunning => _timer != null;

    /// <summary>True once the GPU PDH counter was added; false when the driver has no counters.</summary>
    public static bool GpuAvailable { get; private set; }

    /// <summary>
    /// Optional frame-rate source. Windows exposes no plain FPS API; a PresentMon/ETW integration
    /// can assign this and the FPS widget starts showing real numbers without any other change.
    /// </summary>
    public static Func<double?>? FpsProvider { get; set; }

    /// <summary>
    /// Optional CPU/GPU temperature source. The elevated sensor helper publishes readings here;
    /// when it is absent both values stay null and the capsules fall back to load percentages.
    /// </summary>
    public static Func<(double? Cpu, double? Gpu)>? TemperatureProvider { get; set; }

    public static void Start()
    {
        if (_timer != null) return;
        Sample();
        _timer = new Timer(_ => Sample(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    public static void Stop()
    {
        var timer = _timer;
        _timer = null;
        timer?.Dispose();
        lock (Gate)
        {
            if (_gpuQuery != IntPtr.Zero)
            {
                PdhCloseQuery(_gpuQuery);
                _gpuQuery = IntPtr.Zero;
                _gpuCounter = IntPtr.Zero;
                _gpuTried = false;
            }
        }
    }

    private static void Sample()
    {
        try
        {
            var cpu = ReadCpu();
            var (used, total) = ReadMemory();
            var gpu = ReadGpu();
            var (cpuTemperature, gpuTemperature) = ReadTemperatures();
            _sample = new SystemSample(
                cpu,
                gpu,
                total <= 0 ? 0 : used * 100.0 / total,
                used,
                total,
                cpuTemperature,
                gpuTemperature,
                FpsProvider?.Invoke());
        }
        catch (Exception e)
        {
            System.Diagnostics.Trace.WriteLine($"System sample failed: {e.Message}");
        }
    }

    /// <summary>CPU load from the idle/total deltas, the same method Task Manager's graph starts from.</summary>
    private static double ReadCpu()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user)) return Math.Max(0, _cpu);

        var idleTicks = ToTicks(idle);
        var kernelTicks = ToTicks(kernel);
        var userTicks = ToTicks(user);
        if (!_cpuBaseline)
        {
            _idle = idleTicks;
            _kernel = kernelTicks;
            _user = userTicks;
            _cpuBaseline = true;
            return 0;
        }

        var idleDelta = idleTicks - _idle;
        var kernelDelta = kernelTicks - _kernel;
        var userDelta = userTicks - _user;
        _idle = idleTicks;
        _kernel = kernelTicks;
        _user = userTicks;

        // Kernel time includes idle time, so the busy total is kernel + user - idle.
        var total = kernelDelta + userDelta;
        if (total == 0) return Math.Max(0, _cpu);
        var busy = total - idleDelta;
        _cpu = Math.Clamp(busy * 100.0 / total, 0, 100);
        return _cpu;
    }

    /// <summary>The helper's last published readings; an absent helper leaves both null.</summary>
    private static (double? Cpu, double? Gpu) ReadTemperatures()
    {
        var provider = TemperatureProvider;
        if (provider is null) return (null, null);
        try
        {
            var (cpu, gpu) = provider();
            return (Valid(cpu), Valid(gpu));
        }
        catch
        {
            return (null, null);
        }

        static double? Valid(double? value) => value is > 0 and < 150 ? value : null;
    }

    private static (long Used, long Total) ReadMemory()
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref status)) return (0, 0);
        var total = status.TotalPhysical > long.MaxValue ? long.MaxValue : (long)status.TotalPhysical;
        var available = status.AvailablePhysical > (ulong)total ? total : (long)status.AvailablePhysical;
        return (Math.Max(0, total - available), total);
    }

    /// <summary>Busiest GPU engine, matching the single percentage Task Manager shows.</summary>
    private static double ReadGpu()
    {
        lock (Gate)
        {
            if (!_gpuTried)
            {
                _gpuTried = true;
                if (PdhOpenQuery(null, IntPtr.Zero, out _gpuQuery) != 0) return 0;
                if (PdhAddEnglishCounter(_gpuQuery, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out _gpuCounter) != 0)
                {
                    PdhCloseQuery(_gpuQuery);
                    _gpuQuery = IntPtr.Zero;
                    return 0;
                }
                GpuAvailable = true;
                PdhCollectQueryData(_gpuQuery);
                return 0;
            }
            if (_gpuQuery == IntPtr.Zero) return 0;
            if (PdhCollectQueryData(_gpuQuery) != 0) return 0;

            var size = 0u;
            var count = 0u;
            var status = PdhGetFormattedCounterArray(_gpuCounter, PdhFmtDouble, ref size, out count, IntPtr.Zero);
            if (status != PdhMoreData || size == 0) return 0;

            var buffer = Marshal.AllocHGlobal((int)size);
            try
            {
                status = PdhGetFormattedCounterArray(_gpuCounter, PdhFmtDouble, ref size, out count, buffer);
                if (status != 0) return 0;
                var itemSize = Marshal.SizeOf<PdhFmtCounterValueItem>();
                var best = 0.0;
                for (var i = 0; i < count; i++)
                {
                    var item = Marshal.PtrToStructure<PdhFmtCounterValueItem>(buffer + i * itemSize);
                    // 0 = PDH_CSTATUS_VALID_DATA, 1 = PDH_CSTATUS_NEW_DATA; anything else is an error.
                    if (item.Value.Status > 1) continue;
                    best = Math.Max(best, item.Value.DoubleValue);
                }
                return Math.Clamp(best, 0, 100);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
    }

    private static ulong ToTicks(System.Runtime.InteropServices.ComTypes.FILETIME time) =>
        ((ulong)(uint)time.dwHighDateTime << 32) | (uint)time.dwLowDateTime;

    private const uint PdhFmtDouble = 0x00000200;
    private const uint PdhMoreData = 0x800007D2;

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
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

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out System.Runtime.InteropServices.ComTypes.FILETIME idleTime,
        out System.Runtime.InteropServices.ComTypes.FILETIME kernelTime,
        out System.Runtime.InteropServices.ComTypes.FILETIME userTime);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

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
}
