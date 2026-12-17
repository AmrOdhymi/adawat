using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;
using System.Security;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// Controls the optional elevated helper. The UI and every normal feature stay unelevated; only
/// the helper itself runs with administrator rights. Buttons never wait for schtasks or UAC on the
/// UI thread, so the Settings page stays responsive while the helper starts.
/// </summary>
internal static class SensorHelper
{
    internal const string TaskName = "Adawat Sensors";
    internal const string InstanceMutexName = "Local\\Adawat.SingleInstance";
    private static int _starting;
    private static int _stopping;
    private static int _exiting;
    private static volatile string _lastError = "";

    public static string LastError => _lastError;
    public static bool Starting => Volatile.Read(ref _starting) != 0;
    public static bool Stopping => Volatile.Read(ref _stopping) != 0;
    public static bool Exiting => Volatile.Read(ref _exiting) != 0;

    public static void StartIfEnabled()
    {
        if (Exiting || !Settings.Current.TaskbarSensorsEnabled) return;
        SensorBridge.Start();
        if (SensorBridge.Connected) return;
        Launch(userInitiated: false);
    }

    /// <summary>Called by the Enable button. Starts the logon task in the background, otherwise UAC.</summary>
    public static void Enable()
    {
        if (Exiting) return;
        var settings = Settings.Current;
        settings.TaskbarSensorsEnabled = true;
        settings.Save();
        _lastError = "";
        SensorBridge.Start();

        if (SensorBridge.Connected) return;
        Launch(userInitiated: true);
    }

    private static void Launch(bool userInitiated)
    {
        if (Exiting) return;
        if (Interlocked.CompareExchange(ref _starting, 1, 0) != 0) return;
        Task.Run(() =>
        {
            try
            {
                // A helper may already be accepting connections from a previous logon or click.
                for (var i = 0; i < 8 && !SensorBridge.Connected; i++) Thread.Sleep(50);
                if (Exiting || SensorBridge.Connected || !Settings.Current.TaskbarSensorsEnabled) return;

                var ranTask = TryRunTask();
                if (ranTask)
                {
                    // The helper opens its pipe first; allow a moment for it to connect before UAC fallback.
                    for (var i = 0; i < 50 && !SensorBridge.Connected && !Exiting && Settings.Current.TaskbarSensorsEnabled; i++)
                        Thread.Sleep(100);
                    if (SensorBridge.Connected) return;
                    Log.Write("sensor: logon task ran but no helper connected");
                }

                if (Exiting || !userInitiated || !Settings.Current.TaskbarSensorsEnabled) return;
                StartElevated();
                // Keep the button in its busy state until the newly elevated helper answers.
                for (var i = 0; i < 40 && !SensorBridge.Connected && Settings.Current.TaskbarSensorsEnabled; i++)
                    Thread.Sleep(100);
            }
            catch (Exception e)
            {
                Log.Write($"sensor: start failed: {e.Message}");
                if (userInitiated) _lastError = e.Message;
            }
            finally
            {
                Interlocked.Exchange(ref _starting, 0);
            }
        });
    }

    private static void StartElevated()
    {
        if (Exiting) return;
        try
        {
            var (file, arguments) = SelfCommand(includeParent: true);
            Process.Start(new ProcessStartInfo
            {
                FileName = file,
                Arguments = arguments,
                Verb = "runas",
                UseShellExecute = true,
                WorkingDirectory = AppContext.BaseDirectory,
            });
        }
        catch (Win32Exception e) when (e.NativeErrorCode == 1223)
        {
            _lastError = "Administrator approval was cancelled.";
            var settings = Settings.Current;
            settings.TaskbarSensorsEnabled = false;
            settings.Save();
            SensorBridge.Stop();
        }
        catch (Exception e)
        {
            _lastError = e.Message;
            var settings = Settings.Current;
            settings.TaskbarSensorsEnabled = false;
            settings.Save();
            SensorBridge.Stop();
        }
    }

    public static void Disable()
    {
        if (Exiting) return;
        var settings = Settings.Current;
        settings.TaskbarSensorsEnabled = false;
        settings.Save();
        _lastError = "";
        SensorBridge.Send("shutdown");

        if (Interlocked.CompareExchange(ref _stopping, 1, 0) != 0) return;
        Task.Run(() =>
        {
            try
            {
                // Give the elevated helper a moment to delete the logon task while it still has rights.
                for (var i = 0; i < 35 && SensorBridge.Connected; i++) Thread.Sleep(100);
                SensorBridge.Stop();
                DeleteTask();
            }
            finally
            {
                Interlocked.Exchange(ref _stopping, 0);
            }
        });
    }

    /// <summary>
    /// Shuts down the elevated helper and ends its running scheduled-task instance when Adawat
    /// exits. The task definition is kept, so the next logon can still start it silently; pressing
    /// Disable in Settings is what deletes the definition.
    /// </summary>
    public static void ShutdownForAppExit()
    {
        if (Interlocked.Exchange(ref _exiting, 1) != 0) return;
        _lastError = "";
        Log.Write("shutdown: asking sensor helper to quit");
        var linked = SensorBridge.LinkAlive;
        // "quit" stops sensors, PresentMon and its ETW session and exits the helper without
        // removing the logon task, so the next logon can still start it silently.
        SensorBridge.Send("quit");
        var closed = SensorBridge.WaitForLinkClosed(3000);
        SensorBridge.Stop();
        if (linked && !closed)
        {
            // The helper ignored the polite request. Ending the task stops the elevated process;
            // its job object takes PresentMon and any installer child with it.
            Log.Write("shutdown: sensor helper did not exit, ending its task");
            EndTask();
        }
    }

    internal static bool TryRunTask() => Run("schtasks.exe", ["/Run", "/TN", TaskName]) == 0;

    internal static void DeleteTask() => Run("schtasks.exe", ["/Delete", "/F", "/TN", TaskName]);

    internal static void EndTask() => Run("schtasks.exe", ["/End", "/TN", TaskName], 3000);

    internal static void CreateTask()
    {
        var (file, arguments) = SelfCommand();
        var identity = WindowsIdentity.GetCurrent();
        var userId = identity.User?.Value ?? identity.Name;
        string xml;
        try
        {
            xml = $"""
<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <RegistrationInfo>
    <Author>{SecurityElement.Escape(identity.Name)}</Author>
    <URI>\{SecurityElement.Escape(TaskName)}</URI>
  </RegistrationInfo>
  <Principals>
    <Principal id="Author">
      <UserId>{SecurityElement.Escape(userId)}</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <IdleSettings>
      <StopOnIdleEnd>false</StopOnIdleEnd>
      <RestartOnIdle>false</RestartOnIdle>
    </IdleSettings>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <Enabled>true</Enabled>
    <Hidden>false</Hidden>
    <RunOnlyIfIdle>false</RunOnlyIfIdle>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Priority>7</Priority>
  </Settings>
  <Triggers>
    <LogonTrigger>
      <Enabled>true</Enabled>
      <Delay>PT15S</Delay>
    </LogonTrigger>
  </Triggers>
  <Actions Context="Author">
    <Exec>
      <Command>{SecurityElement.Escape($"\"{file}\"")}</Command>
      <Arguments>{SecurityElement.Escape(arguments)}</Arguments>
    </Exec>
  </Actions>
</Task>
""";
        }
        catch (Exception e)
        {
            Log.Write($"sensor: logon task xml failed: {e.Message}");
            return;
        }

        var path = Path.Combine(Path.GetTempPath(), $"adawat-sensors-{Guid.NewGuid():N}.xml");
        try
        {
            File.WriteAllText(path, xml, System.Text.Encoding.Unicode);
            var exit = Run("schtasks.exe", ["/Create", "/F", "/TN", TaskName, "/XML", path]);
            Log.Write($"sensor: logon task create exit {exit}");
        }
        catch (Exception e)
        {
            Log.Write($"sensor: logon task create failed: {e.Message}");
        }
        finally
        {
            try { File.Delete(path); } catch { }
        }
    }

    /// <summary>The executable and arguments that re-enter this same build in helper mode.</summary>
    internal static (string File, string Arguments) SelfCommand(bool includeParent = false)
    {
        var parent = includeParent ? $" --parent {Environment.ProcessId}" : "";
        var process = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "Adawat.exe");
        if (string.Equals(Path.GetFileName(process), "dotnet.exe", StringComparison.OrdinalIgnoreCase))
            return (process, $"\"{Path.Combine(AppContext.BaseDirectory, "Adawat.dll")}\" --sensor-helper{parent}");
        return (process, $"--sensor-helper{parent}");
    }

    private static int Run(string file, IReadOnlyList<string> arguments, int timeoutMs = 10000)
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
            if (process is null) return -1;
            if (!process.WaitForExit(timeoutMs))
            {
                try { process.Kill(true); } catch { }
                return -1;
            }
            return process.ExitCode;
        }
        catch (Exception e)
        {
            Log.Write($"sensor: {file} failed: {e.Message}");
            return -1;
        }
    }
}
