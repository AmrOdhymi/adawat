using System.Diagnostics;
using System.IO;
using System.Windows;
using Adawat.Core;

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
}
