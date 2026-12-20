using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Adawat.Core;
using LibreHardwareMonitor.Hardware;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace Adawat.App;

/// <summary>
/// The elevated half of the sensor feature. It owns PawnIO/LibreHardwareMonitor for CPU and GPU
/// temperature, runs PresentMon for the foreground frame rate, and publishes JSON lines on a pipe.
/// It has no window and no UI dependency; the normal Adawat process never runs elevated.
/// </summary>
internal static class SensorHelperRuntime
{
    private const string PawnIoService = @"SYSTEM\CurrentControlSet\Services\PawnIO";
    private const string SessionName = "AdawatFps";

    private static readonly object FrameGate = new();
    private static readonly object PresentMonGate = new();
    private static readonly Dictionary<int, FrameTrack> Frames = [];
    private static readonly object WriteGate = new();

    private readonly record struct FrameTime(double Time, long Wall);

    private sealed class FrameTrack
    {
        public string App { get; set; } = "";
        public Queue<FrameTime> Queue { get; } = new();
    }

    private static volatile Computer? _computer;
    private static Process? _presentMon;
    private static IntPtr _job;
    private static volatile bool _pawnio;
    private static volatile bool _fpsOn;
    private static volatile bool _connected;
    private static volatile bool _shutdown;
    private static volatile bool _disableRequested;
    private static volatile bool _initializing;
    private static Thread? _initThread;
    private static NamedPipeServerStream? _server;
    private static Process? _pawnioInstaller;
    private static int _exitRequested;
    private static int _parentPid;
    private static long _startedAt;
    private static int _appIndex = -1;
    private static int _pidIndex = -1;
    private static int _timeIndex = -1;
    private static bool _csvHeader;
    private static long _lastFpsDiagnostic;
    private static long _lastPresentMonStart;
    private static bool _elevated;
    private static Timer? _idleTimer;

    public static int Run(string[] args)
    {
        _parentPid = ParentPid(args);
        _startedAt = Environment.TickCount64;
        _elevated = IsElevated();
        Log.Write($"sensor: helper starting (elevated={_elevated})");
        Mutex? mutex = null;
        try
        {
            mutex = new Mutex(true, @"Local\Adawat.SensorHelper", out var first);
            if (!first)
            {
                Log.Write("sensor: helper already running");
                return 0;
            }

            if (!Settings.Current.TaskbarSensorsEnabled)
            {
                Log.Write("sensor: disabled in settings, removing logon task");
                SensorHelper.DeleteTask();
                return 0;
            }

            // Open the pipe immediately so the UI connects while the driver and libraries load.
            EnsureJob();
            _initializing = true;
            _initThread = new Thread(Initialize)
            {
                IsBackground = true,
                Name = "Adawat sensor init",
            };
            _initThread.Start();
            var mainWatch = new Thread(WatchMainApp)
            {
                IsBackground = true,
                Name = "Adawat sensor main watchdog",
            };
            mainWatch.Start();
            _idleTimer = new Timer(_ =>
            {
                if (_shutdown || _connected) return;
                if (_fpsOn)
                {
                    Log.Write("sensor: no UI for a minute, stopping PresentMon");
                    lock (PresentMonGate) _fpsOn = false;
                    StopPresentMon();
                }
                // A helper started before the UI (logon task) must not outlive a missing UI forever.
                if (!_initializing && Environment.TickCount64 - _startedAt > 120_000)
                {
                    Log.Write("sensor: no UI for two minutes, stopping helper");
                    StopAndEnsureExit();
                }
            }, null, 60_000, 60_000);

            PipeLoop();
            return 0;
        }
        catch (Exception e)
        {
            Log.Write($"sensor: fatal {e}");
            return 1;
        }
        finally
        {
            _shutdown = true;
            _idleTimer?.Dispose();
            try { _initThread?.Join(3000); } catch { }
            // Do not leave a PawnIO installer or a child PresentMon behind when the UI closes.
            var installer = _pawnioInstaller;
            _pawnioInstaller = null;
            if (installer is not null)
            {
                try { if (!installer.HasExited) installer.Kill(true); } catch { }
                try { installer.Dispose(); } catch { }
            }
            // A disable that arrives while the init thread is still creating the logon task must
            // win: remove the task again once initialization has settled.
            if (_disableRequested) SensorHelper.DeleteTask();
            StopPresentMon();
            try { _computer?.Close(); } catch { }
            if (_job != IntPtr.Zero)
            {
                // Closing a kill-on-close job guarantees no PresentMon or installer child survives.
                Native.CloseHandle(_job);
                _job = IntPtr.Zero;
            }
            if (mutex is not null)
            {
                try { mutex.ReleaseMutex(); } catch { }
                mutex.Dispose();
            }
            Log.Write("sensor: helper stopped");
        }
    }

    private static void Initialize()
    {
        try
        {
            if (_disableRequested || _shutdown) return;
            SensorHelper.CreateTask();
            if (_disableRequested || _shutdown)
            {
                SensorHelper.DeleteTask();
                return;
            }
            EnsurePawnIo();
            if (_disableRequested || _shutdown) return;
            OpenComputer();
        }
        catch (Exception e)
        {
            Log.Write($"sensor: initialization failed: {e.Message}");
        }
        finally
        {
            _initializing = false;
        }
    }

    private static int ParentPid(string[] args)
    {
        for (var i = 1; i + 1 < args.Length; i++)
        {
            if (args[i].Equals("--parent", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(args[i + 1], out var pid)) return pid;
        }
        return 0;
    }

    /// <summary>
    /// The helper's only reason to exist is the Adawat UI. Wait on the app's single-instance mutex
    /// so the helper also disappears if Adawat crashes or is killed instead of exiting cleanly.
    /// A UAC-launched helper also gets its exact parent PID, which covers the race where Adawat
    /// closes before the elevated process has started and the mutex is already gone.
    /// </summary>
    private static void WatchMainApp()
    {
        if (_parentPid > 0)
        {
            try
            {
                using var parent = Process.GetProcessById(_parentPid);
                parent.WaitForExit();
                Log.Write("sensor: parent app exited");
                StopAndEnsureExit();
            }
            catch (ArgumentException)
            {
                Log.Write("sensor: parent app was already gone");
                StopAndEnsureExit();
            }
            catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                Log.Write($"sensor: parent watch failed: {e.Message}");
                StopAndEnsureExit();
            }
            return;
        }

        while (!_shutdown)
        {
            Mutex? mutex;
            try
            {
                mutex = Mutex.OpenExisting(SensorHelper.InstanceMutexName);
            }
            catch (Exception e) when (e is WaitHandleCannotBeOpenedException or UnauthorizedAccessException)
            {
                // The task can start the helper at logon before the UI process exists.
                Thread.Sleep(1000);
                continue;
            }

            try
            {
                while (!_shutdown)
                {
                    try
                    {
                        if (!mutex.WaitOne(1000)) continue;
                        // The UI released or abandoned its mutex; we now own it.
                        try { mutex.ReleaseMutex(); } catch { }
                        Log.Write("sensor: main app exited");
                        StopAndEnsureExit();
                        return;
                    }
                    catch (AbandonedMutexException)
                    {
                        // The UI process ended while owning the mutex.
                        try { mutex.ReleaseMutex(); } catch { }
                        Log.Write("sensor: main app exited");
                        StopAndEnsureExit();
                        return;
                    }
                }
            }
            finally
            {
                mutex.Dispose();
            }
        }
    }

    private static void RequestStop(bool deleteTask)
    {
        if (deleteTask) _disableRequested = true;
        _shutdown = true;
        try { _server?.Dispose(); } catch { }
    }

    /// <summary>
    /// Stops the helper and, if library cleanup stalls, forces the process out anyway. The job
    /// object then takes PresentMon with it, so nothing of Adawat survives the UI.
    /// </summary>
    private static void StopAndEnsureExit()
    {
        RequestStop(deleteTask: false);
        if (Interlocked.Exchange(ref _exitRequested, 1) != 0) return;
        var guard = new Thread(() =>
        {
            Thread.Sleep(8000);
            Log.Write("sensor: cleanup timed out, forcing helper exit");
            Environment.Exit(0);
        })
        {
            IsBackground = true,
            Name = "Adawat sensor exit guard",
        };
        guard.Start();
    }

    /// <summary>
    /// Children of the elevated helper (PresentMon, the PawnIO installer) must never outlive it,
    /// even when Windows or Task Scheduler ends the helper without running its cleanup code. A
    /// kill-on-close job object ties their lifetime to the helper process handle.
    /// </summary>
    private static void EnsureJob()
    {
        if (_job != IntPtr.Zero) return;
        var job = Native.CreateJobObjectW(IntPtr.Zero, null);
        if (job == IntPtr.Zero)
        {
            Log.Write($"sensor: job object failed ({Marshal.GetLastWin32Error()})");
            return;
        }

        var info = new Native.JobObjectExtendedLimitInformation
        {
            BasicLimitInformation = new Native.JobObjectBasicLimitInformation
            {
                LimitFlags = Native.JobObjectLimitKillOnJobClose,
            },
        };
        var size = Marshal.SizeOf<Native.JobObjectExtendedLimitInformation>();
        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(info, buffer, false);
            if (!Native.SetInformationJobObject(job, Native.JobObjectExtendedLimitInformationClass, buffer, (uint)size))
            {
                Log.Write($"sensor: job limit failed ({Marshal.GetLastWin32Error()})");
                Native.CloseHandle(job);
                return;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
        _job = job;
    }

    private static void Track(Process? process)
    {
        if (_job == IntPtr.Zero || process is null) return;
        try
        {
            if (!Native.AssignProcessToJobObject(_job, process.Handle))
                Log.Write($"sensor: job assign failed ({Marshal.GetLastWin32Error()})");
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception)
        {
            Log.Write($"sensor: job assign failed: {e.Message}");
        }
    }

    private static bool IsElevated()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    private static void EnsurePawnIo()
    {
        using (var key = Registry.LocalMachine.OpenSubKey(PawnIoService))
        {
            _pawnio = key is not null;
        }

        if (!_pawnio)
        {
            var setup = Path.Combine(AppContext.BaseDirectory, "PawnIO_setup.exe");
            if (!File.Exists(setup))
            {
                Log.Write("sensor: PawnIO is missing and its installer is not shipped");
            }
            else
            {
                Log.Write("sensor: installing PawnIO silently");
                try
                {
                    var info = new ProcessStartInfo
                    {
                        FileName = setup,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    };
                    info.ArgumentList.Add("-install");
                    info.ArgumentList.Add("-silent");
                    var process = Process.Start(info);
                    _pawnioInstaller = process;
                    Track(process);
                    if (process is not null)
                    {
                        if (!process.WaitForExit(120_000))
                        {
                            try { process.Kill(true); } catch { }
                            Log.Write("sensor: PawnIO installer timed out");
                        }
                        else
                        {
                            Log.Write($"sensor: PawnIO installer exit {process.ExitCode}");
                        }
                        process.Dispose();
                    }
                    _pawnioInstaller = null;
                }
                catch (Exception e)
                {
                    Log.Write($"sensor: PawnIO install failed: {e.Message}");
                }

                using var key = Registry.LocalMachine.OpenSubKey(PawnIoService);
                _pawnio = key is not null;
            }
        }

        if (_pawnio) RunQuiet("sc.exe", ["start", "PawnIO"]);
    }

    private static void OpenComputer()
    {
        try
        {
            var computer = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true,
            };
            computer.Open();
            _computer = computer;
            Log.Write("sensor: LibreHardwareMonitor opened");
        }
        catch (Exception e)
        {
            Log.Write($"sensor: LibreHardwareMonitor failed: {e.Message}");
            _computer = null;
        }
    }

    private static void PipeLoop()
    {
        while (!_shutdown)
        {
            using var server = CreateServer();
            _server = server;
            if (_shutdown)
            {
                // The UI asked to quit between CreateServer and this assignment; its Dispose hit a
                // null field, so release this instance here and let Run's cleanup finish.
                if (ReferenceEquals(_server, server)) _server = null;
                return;
            }
            try
            {
                try
                {
                    server.WaitForConnection();
                }
                catch
                {
                    if (_shutdown) return;
                    continue;
                }

                _connected = true;
                Log.Write("sensor: UI connected");
                var reader = new Thread(() => ReadCommands(server))
                {
                    IsBackground = true,
                    Name = "Adawat sensor commands",
                };
                reader.Start();

                try
                {
                    using var writer = new StreamWriter(server, new UTF8Encoding(false), 1024, leaveOpen: true)
                    {
                        AutoFlush = true,
                    };
                    while (!_shutdown && server.IsConnected)
                    {
                        lock (WriteGate) writer.WriteLine(BuildPayload());
                        PauseUnlessShutdown(1000);
                    }
                }
                catch (IOException) { }
                catch (ObjectDisposedException) { }
                finally
                {
                    _connected = false;
                    Log.Write("sensor: UI disconnected");
                }
            }
            finally
            {
                if (ReferenceEquals(_server, server)) _server = null;
            }
        }
    }

    private static void PauseUnlessShutdown(int milliseconds)
    {
        var until = Environment.TickCount64 + milliseconds;
        while (!_shutdown && Environment.TickCount64 < until) Thread.Sleep(50);
    }

    private static void ReadCommands(NamedPipeServerStream server)
    {
        try
        {
            using var reader = new StreamReader(server, new UTF8Encoding(false), false, 1024, leaveOpen: true);
            while (!_shutdown)
            {
                var line = reader.ReadLine();
                if (line is null) return;
                if (line.StartsWith("fps:", StringComparison.OrdinalIgnoreCase))
                {
                    SetFps(line.EndsWith("on", StringComparison.OrdinalIgnoreCase));
                }
                else if (line.Equals("quit", StringComparison.OrdinalIgnoreCase))
                {
                    // Adawat is closing. Stop the helper and end the running task instance, but keep
                    // the task definition so the next logon can still start sensors silently.
                    Log.Write("sensor: app exit requested");
                    StopAndEnsureExit();
                    return;
                }
                else if (line.Equals("shutdown", StringComparison.OrdinalIgnoreCase))
                {
                    Log.Write("sensor: shutdown requested");
                    _disableRequested = true;
                    SensorHelper.DeleteTask();
                    StopAndEnsureExit();
                    return;
                }
            }
        }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
    }

    /// <summary>
    /// Creates the pipe instance directly so the security descriptor can carry a medium-integrity
    /// mandatory label. Without that label Windows refuses writes from the unelevated Adawat process
    /// to a pipe owned by an elevated one, regardless of the DACL. FILE_FLAG_OVERLAPPED is required
    /// as well: on a synchronous pipe handle a pending read keeps the periodic writes blocked.
    /// </summary>
    private static NamedPipeServerStream CreateServer()
    {
        var user = WindowsIdentity.GetCurrent().User?.Value;
        var sddl =
            "D:(A;;GA;;;SY)(A;;GA;;;BA)" +
            (user is null ? "" : $"(A;;GA;;;{user})") +
            "S:(ML;;NW;;;ME)";

        if (!Native.ConvertStringSecurityDescriptorToSecurityDescriptorW(sddl, 1, out var descriptor, out _))
            throw new Win32Exception(Marshal.GetLastWin32Error());

        var attributes = new Native.SecurityAttributes
        {
            Length = Marshal.SizeOf<Native.SecurityAttributes>(),
            SecurityDescriptor = descriptor,
        };

        IntPtr handle;
        try
        {
            handle = Native.CreateNamedPipeW(
                @"\\.\pipe\" + SensorBridge.PipeName,
                Native.PipeAccessDuplex | Native.FileFlagOverlapped,
                Native.PipeTypeByte | Native.PipeReadModeByte | Native.PipeWait | Native.PipeRejectRemoteClients,
                1,
                4096,
                4096,
                0,
                ref attributes);
        }
        finally
        {
            Native.LocalFree(descriptor);
        }

        if (handle == new IntPtr(-1)) throw new Win32Exception(Marshal.GetLastWin32Error());
        return new NamedPipeServerStream(PipeDirection.InOut, true, false, new SafePipeHandle(handle, true));
    }

    private static class Native
    {
        internal const uint PipeAccessDuplex = 0x00000003;
        internal const uint FileFlagOverlapped = 0x40000000;
        internal const uint PipeTypeByte = 0x00000000;
        internal const uint PipeReadModeByte = 0x00000000;
        internal const uint PipeWait = 0x00000000;
        internal const uint PipeRejectRemoteClients = 0x00000008;

        internal const uint JobObjectLimitKillOnJobClose = 0x00002000;
        internal const int JobObjectExtendedLimitInformationClass = 9;

        [StructLayout(LayoutKind.Sequential)]
        internal struct SecurityAttributes
        {
            internal int Length;
            internal IntPtr SecurityDescriptor;
            internal int InheritHandle;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct JobObjectBasicLimitInformation
        {
            internal long PerProcessUserTimeLimit;
            internal long PerJobUserTimeLimit;
            internal uint LimitFlags;
            internal UIntPtr MinimumWorkingSetSize;
            internal UIntPtr MaximumWorkingSetSize;
            internal uint ActiveProcessLimit;
            internal UIntPtr Affinity;
            internal uint PriorityClass;
            internal uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct IoCounters
        {
            internal ulong ReadOperationCount;
            internal ulong WriteOperationCount;
            internal ulong OtherOperationCount;
            internal ulong ReadTransferCount;
            internal ulong WriteTransferCount;
            internal ulong OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct JobObjectExtendedLimitInformation
        {
            internal JobObjectBasicLimitInformation BasicLimitInformation;
            internal IoCounters IoInfo;
            internal UIntPtr ProcessMemoryLimit;
            internal UIntPtr JobMemoryLimit;
            internal UIntPtr PeakProcessMemoryUsed;
            internal UIntPtr PeakJobMemoryUsed;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern IntPtr CreateJobObjectW(IntPtr attributes, string? name);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetInformationJobObject(IntPtr job, int infoClass, IntPtr info, uint length);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool CloseHandle(IntPtr handle);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(
            string stringSecurityDescriptor,
            uint stringSecurityDescriptorRevision,
            out IntPtr securityDescriptor,
            out uint securityDescriptorSize);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern IntPtr CreateNamedPipeW(
            string name,
            uint openMode,
            uint pipeMode,
            uint maxInstances,
            uint outBufferSize,
            uint inBufferSize,
            uint defaultTimeout,
            ref SecurityAttributes securityAttributes);

        [DllImport("kernel32.dll")]
        internal static extern IntPtr LocalFree(IntPtr memory);
    }

    private static string BuildPayload()
    {
        var now = Environment.TickCount64;
        var (cpu, gpu) = ReadSensors();

        if (_fpsOn)
        {
            lock (PresentMonGate)
            {
                if ((_presentMon is null || _presentMon.HasExited) && now - _lastPresentMonStart > 10_000)
                    StartPresentMonLocked();
            }
        }
        var fps = _fpsOn ? CurrentFps(now) : null;
        bool fpsSource;
        lock (PresentMonGate) fpsSource = _presentMon is { HasExited: false };

        var status = "";
        if (_initializing) status = "starting sensors";
        else if (!_elevated) status = "helper is not elevated";
        else if (_computer is null) status = "sensor library unavailable";
        else if (!_pawnio) status = "PawnIO driver missing";

        var payload = new Dictionary<string, object?>
        {
            ["cpuTemp"] = cpu,
            ["gpuTemp"] = gpu,
            ["fps"] = fps,
            ["pawnio"] = _pawnio,
            ["fpsSource"] = fpsSource,
            ["status"] = status,
            ["at"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        };
        return JsonSerializer.Serialize(payload);
    }

    private static (double? Cpu, double? Gpu) ReadSensors()
    {
        var computer = _computer;
        if (computer is null) return (null, null);

        double? cpu = null;
        double? gpu = null;
        var gpuScore = 0;

        void Scan(IHardware hardware)
        {
            try { hardware.Update(); } catch { }
            try
            {
                if (hardware.HardwareType == HardwareType.Cpu)
                {
                    var temperatures = hardware.Sensors
                        .Where(s => s.SensorType == SensorType.Temperature)
                        .ToList();
                    cpu = Pick(temperatures, "CPU Package")
                        ?? Pick(temperatures, "Core Max")
                        ?? Pick(temperatures, "Core Average")
                        ?? Best(temperatures)
                        ?? cpu;
                }
                else if (hardware.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel)
                {
                    var score = hardware.HardwareType == HardwareType.GpuIntel ? 1 : 2;
                    var temperatures = hardware.Sensors
                        .Where(s => s.SensorType == SensorType.Temperature)
                        .ToList();
                    var value = Pick(temperatures, "GPU Core")
                        ?? Pick(temperatures, "GPU Temperature")
                        ?? Best(temperatures);
                    if (value is { } temperature && score >= gpuScore)
                    {
                        gpu = temperature;
                        gpuScore = score;
                    }
                }
                foreach (var sub in hardware.SubHardware) Scan(sub);
            }
            catch (Exception e)
            {
                Log.Write($"sensor: hardware scan failed: {e.Message}");
            }
        }

        foreach (var hardware in computer.Hardware) Scan(hardware);
        return (cpu, gpu);

        static double? Pick(IEnumerable<ISensor> sensors, string name)
        {
            foreach (var sensor in sensors)
            {
                if (sensor.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && Valid(sensor.Value))
                    return sensor.Value;
            }
            return null;
        }

        static double? Best(IEnumerable<ISensor> sensors) =>
            sensors.Where(s => Valid(s.Value)).Select(s => (double?)s.Value).Max();

        static bool Valid(float? value) => value is > 0 and < 150;
    }

    private static void SetFps(bool enabled)
    {
        lock (PresentMonGate)
        {
            _fpsOn = enabled;
            if (enabled) StartPresentMonLocked();
            else StopPresentMonLocked();
        }
    }

    private static void StartPresentMon()
    {
        lock (PresentMonGate) StartPresentMonLocked();
    }

    private static void StopPresentMon()
    {
        lock (PresentMonGate) StopPresentMonLocked();
    }

    private static void StartPresentMonLocked()
    {
        if (_presentMon is { HasExited: false }) return;
        StopPresentMonLocked();
        _lastPresentMonStart = Environment.TickCount64;

        var exe = Path.Combine(AppContext.BaseDirectory, "PresentMon.exe");
        if (!File.Exists(exe))
        {
            Log.Write("sensor: PresentMon.exe is missing");
            return;
        }

        Process? process = null;
        try
        {
            var info = new ProcessStartInfo
            {
                FileName = exe,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            info.ArgumentList.Add("--session_name");
            info.ArgumentList.Add(SessionName);
            info.ArgumentList.Add("--stop_existing_session");
            info.ArgumentList.Add("--output_stdout");
            info.ArgumentList.Add("--no_console_stats");

            process = new Process { StartInfo = info };
            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data is not null) OnPresentMonLine(e.Data);
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data)) Log.Write($"sensor: PresentMon {e.Data.Trim()}");
            };
            process.Start();
            _presentMon = process;
            Track(process);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            _lastPresentMonStart = Environment.TickCount64;
            _csvHeader = false;
            _appIndex = -1;
            _pidIndex = -1;
            _timeIndex = -1;
            _lastFpsDiagnostic = 0;
            lock (FrameGate) Frames.Clear();
            Log.Write("sensor: PresentMon started");
        }
        catch (Exception e)
        {
            if (ReferenceEquals(_presentMon, process)) _presentMon = null;
            if (process is not null)
            {
                try { if (!process.HasExited) process.Kill(true); } catch { }
                try { process.WaitForExit(1000); } catch { }
                try { process.Dispose(); } catch { }
            }
            Log.Write($"sensor: PresentMon failed: {e.Message}");
        }
    }

    /// <summary>Tears the PresentMon process down; the fps switch itself is owned by the caller. Caller holds PresentMonGate.</summary>
    private static void StopPresentMonLocked()
    {
        var process = _presentMon;
        _presentMon = null;
        if (process is not null)
        {
            try
            {
                if (!process.HasExited) process.Kill(true);
                process.WaitForExit(2000);
            }
            catch { }
            try { process.Dispose(); } catch { }
            // Killing PresentMon leaves its ETW session behind; the next instance would have to
            // stop it again and a crash could keep it alive until reboot.
            StopTraceSession();
            Log.Write("sensor: PresentMon stopped");
        }
        _csvHeader = false;
        _appIndex = -1;
        _pidIndex = -1;
        _timeIndex = -1;
        lock (FrameGate) Frames.Clear();
    }

    private static void StopTraceSession() => RunQuiet("logman.exe", ["stop", SessionName, "-ets"]);

    private static void OnPresentMonLine(string line)
    {
        if (!_csvHeader)
        {
            if (line.StartsWith("Application,", StringComparison.Ordinal) ||
                line.StartsWith("\uFEFFApplication,", StringComparison.Ordinal))
            {
                var header = SplitCsv(line.TrimStart('\uFEFF'));
                _appIndex = header.FindIndex(name => name.Equals("Application", StringComparison.OrdinalIgnoreCase));
                _pidIndex = header.FindIndex(name => name.Equals("ProcessID", StringComparison.OrdinalIgnoreCase));
                _timeIndex = header.FindIndex(name => name.Equals("TimeInMs", StringComparison.OrdinalIgnoreCase));
                _csvHeader = _pidIndex >= 0;
                if (_csvHeader) Log.Write($"sensor: PresentMon header appColumn={_appIndex} pidColumn={_pidIndex} timeColumn={_timeIndex}");
            }
            return;
        }

        var fields = SplitCsv(line);
        if (_pidIndex < 0 || fields.Count <= _pidIndex) return;
        if (!int.TryParse(fields[_pidIndex], NumberStyles.Integer, CultureInfo.InvariantCulture, out var pid)) return;

        var now = Environment.TickCount64;
        double time = now;
        if (_timeIndex >= 0 && fields.Count > _timeIndex &&
            double.TryParse(fields[_timeIndex], NumberStyles.Float, CultureInfo.InvariantCulture, out var presentTime))
        {
            time = presentTime;
        }

        var app = _appIndex >= 0 && fields.Count > _appIndex ? fields[_appIndex] : "";
        lock (FrameGate)
        {
            if (!Frames.TryGetValue(pid, out var track))
            {
                track = new FrameTrack();
                Frames[pid] = track;
            }
            if (app.Length > 0) track.App = app;
            track.Queue.Enqueue(new FrameTime(time, now));
            while (track.Queue.Count > 5000) track.Queue.Dequeue();
        }
    }

    /// <summary>
    /// FPS for the window that is currently displayed. The foreground PID is tried first. Browsers
    /// and other compositor-backed apps present from a helper process with the same image name
    /// (Edge/Chrome use a separate GPU process), and UWP apps present from a child window process,
    /// so the foreground window's child processes are considered as well.
    /// </summary>
    private static double? CurrentFps(long now)
    {
        var candidates = ForegroundCandidates();
        if (candidates.Count == 0) return null;

        PruneFrames(now);
        lock (FrameGate)
        {
            foreach (var candidate in candidates)
            {
                if (candidate.Pid == Environment.ProcessId) continue;
                if (Frames.TryGetValue(candidate.Pid, out var exact) && TryCount(exact, now, out var exactFps))
                    return exactFps;
            }

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var candidate in candidates)
            {
                var name = NormalizeApp(candidate.Name);
                if (name.Length > 0) names.Add(name);
            }
            if (names.Count == 0) return null;

            var matching = new List<FrameTrack>();
            foreach (var track in Frames.Values)
            {
                if (names.Contains(NormalizeApp(track.App))) matching.Add(track);
            }
            if (matching.Count == 0)
            {
                DiagnoseNoFps(now, candidates);
                return null;
            }

            var newest = double.MinValue;
            foreach (var track in matching)
            {
                if (track.Queue.Count > 0) newest = Math.Max(newest, track.Queue.Last().Time);
            }
            if (newest == double.MinValue) return null;

            var count = 0;
            foreach (var track in matching)
            {
                foreach (var frame in track.Queue)
                {
                    if (newest - frame.Time <= 1000) count++;
                }
            }
            return count >= 2 ? count : null;
        }
    }

    private static bool TryCount(FrameTrack track, long now, out double fps)
    {
        fps = 0;
        if (track.Queue.Count == 0) return false;
        var latest = track.Queue.Last();
        if (now - latest.Wall > 1500) return false;
        var count = 0;
        foreach (var frame in track.Queue)
        {
            if (latest.Time - frame.Time <= 1000) count++;
        }
        if (count < 2) return false;
        fps = count;
        return true;
    }

    private static void PruneFrames(long now)
    {
        lock (FrameGate)
        {
            var empty = new List<int>();
            foreach (var (pid, track) in Frames)
            {
                while (track.Queue.Count > 0 && now - track.Queue.Peek().Wall > 2000) track.Queue.Dequeue();
                if (track.Queue.Count == 0) empty.Add(pid);
            }
            foreach (var pid in empty) Frames.Remove(pid);
        }
    }

    /// <summary>
    /// The foreground window's process and its immediate child processes. The latter matter for
    /// UWP: ApplicationFrameHost owns the frame, while the app inside it presents the frames.
    /// </summary>
    private static List<(int Pid, string Name)> ForegroundCandidates()
    {
        var result = new List<(int Pid, string Name)>();
        try
        {
            var window = GetForegroundWindow();
            if (window == IntPtr.Zero) return result;

            Add(window);
            var child = IntPtr.Zero;
            var guard = 0;
            while (guard++ < 64 && (child = Adawat.App.Native.FindWindowEx(window, child, null, null)) != IntPtr.Zero)
            {
                Add(child);
                var grandchild = Adawat.App.Native.FindWindowEx(child, IntPtr.Zero, null, null);
                if (grandchild != IntPtr.Zero) Add(grandchild);
            }
        }
        catch
        {
            // A window can disappear between enumeration calls; the next sample will retry.
        }
        return result;

        void Add(IntPtr handle)
        {
            GetWindowThreadProcessId(handle, out var pid);
            if (pid == 0) return;
            var id = (int)pid;
            foreach (var existing in result)
            {
                if (existing.Pid == id) return;
            }

            var name = "";
            try
            {
                using var process = Process.GetProcessById(id);
                name = process.ProcessName;
            }
            catch
            {
                // Protected or already exited; the PID match can still work.
            }
            result.Add((id, name));
        }
    }

    private static string NormalizeApp(string value)
    {
        var name = Path.GetFileNameWithoutExtension(value.Trim());
        return name.Equals("<unknown>", StringComparison.OrdinalIgnoreCase) ? "" : name;
    }

    /// <summary>One throttled log line so a missing FPS can be diagnosed from adawat.log.</summary>
    private static void DiagnoseNoFps(long now, List<(int Pid, string Name)> candidates)
    {
        if (now - _lastFpsDiagnostic < 10_000) return;
        _lastFpsDiagnostic = now;

        var tracked = new List<string>();
        lock (FrameGate)
        {
            foreach (var (pid, track) in Frames)
            {
                if (track.Queue.Count > 0)
                    tracked.Add($"{track.App}:{pid} ({track.Queue.Count})");
            }
        }
        var foreground = string.Join(", ", candidates.Select(c => $"{c.Name}:{c.Pid}"));
        Log.Write($"sensor: no FPS for foreground [{foreground}]; tracked [{string.Join(", ", tracked.Take(8))}]");
    }

    private static List<string> SplitCsv(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quoted)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c == ',')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        fields.Add(current.ToString());
        return fields;
    }

    private static void RunQuiet(string file, IReadOnlyList<string> arguments)
    {
        try
        {
            var info = new ProcessStartInfo
            {
                FileName = file,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            foreach (var argument in arguments) info.ArgumentList.Add(argument);
            using var process = Process.Start(info);
            process?.WaitForExit(10_000);
        }
        catch (Exception e)
        {
            Log.Write($"sensor: {file} {string.Join(' ', arguments)} failed: {e.Message}");
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
}
