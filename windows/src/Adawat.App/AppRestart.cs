using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Adawat.Core;
using Adawat.Core.Firewall;

namespace Adawat.App;

/// <summary>Starts a fresh Adawat process and shuts this one down; used after restoring a backup.</summary>
public static class AppRestart
{
    public const string Argument = "--restart";

    public static void Restart()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
            {
                var psi = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = AppContext.BaseDirectory };
                if (string.Equals(Path.GetFileNameWithoutExtension(exe), "dotnet", StringComparison.OrdinalIgnoreCase))
                {
                    psi.Arguments = $"\"{typeof(AppRestart).Assembly.Location}\" {Argument}";
                }
                else
                {
                    psi.Arguments = Argument;
                }
                Process.Start(psi);
            }
        }
        catch (Exception ex)
        {
            Log.Write($"restart failed: {ex.Message}");
        }
        Application.Current?.Shutdown();
    }

    /// <summary>Restarts Adawat elevated after UAC approval; used by the tray menu.</summary>
    public static void RestartElevated()
    {
        if (FirewallManager.IsElevated()) return;
        var proceed = MessageBox.Show(
            "Restart Adawat with administrator rights?\n\nWindows blocks dragging files from Explorer into an elevated app. Firewall blocking normally works without elevating the whole app by approving the helper once.",
            "Adawat", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.Yes);
        if (proceed != MessageBoxResult.Yes) return;
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe))
                exe = Path.Combine(AppContext.BaseDirectory, "Adawat.exe");
            var psi = new ProcessStartInfo(exe)
            {
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = AppContext.BaseDirectory,
            };
            if (string.Equals(Path.GetFileNameWithoutExtension(exe), "dotnet", StringComparison.OrdinalIgnoreCase))
                psi.Arguments = $"\"{typeof(AppRestart).Assembly.Location}\" {Argument}";
            else
                psi.Arguments = Argument;
            Process.Start(psi);
        }
        catch (Win32Exception e) when (e.NativeErrorCode == 1223)
        {
            Log.Write("elevation restart: cancelled");
            return;
        }
        catch (Exception ex)
        {
            Log.Write($"elevation restart failed: {ex.Message}");
            return;
        }
        Application.Current?.Shutdown();
    }
}
