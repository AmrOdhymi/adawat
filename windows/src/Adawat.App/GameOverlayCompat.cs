using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Adawat.Core;
using Microsoft.Win32;

namespace Adawat.App;

/// <summary>
/// Fullscreen support for the overlay, applied to every program instead of a per-game option.
///
/// A normal topmost window cannot appear over an app that owns the display in exclusive fullscreen.
/// Two injection-free steps cover that without hooks:
/// 1. GTA V's own Borderless mode is kept in settings.xml (Windowed=2).
/// 2. When Windows reports any Direct3D program in exclusive fullscreen, the executable receives the
///    documented <c>DXMAXIMIZEDWINDOWEDMODE</c> compatibility layer, so its next launch is a
///    maximized borderless window that the overlay can sit above. The layer is recorded and can be
///    removed from the overlay's right-click menu.
/// </summary>
internal static class GameOverlayCompat
{
    private const string LayersKey = @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";
    private const string WindowedLayer = "DXMAXIMIZEDWINDOWEDMODE";
    private const int QunsD3dFullScreen = 3;
    private const uint ProcessQueryLimitedInformation = 0x1000;

    private static readonly string RecordPath = Path.Combine(Settings.Folder, "overlay-compat.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private static readonly Regex WindowedTag = new(
        "<Windowed\\s+value\\s*=\\s*(['\"])(?<value>[0-2])\\1\\s*/>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static string? _lastHandledExe;

    public static string GtaSettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Rockstar Games",
        "GTA V",
        "settings.xml");

    public static bool GtaInstalled => File.Exists(GtaSettingsPath);

    /// <summary>Called when the overlay is shown and again from its five-second maintenance timer.</summary>
    public static void ApplyIfWanted()
    {
        if (!Settings.Current.SensorOverlayEnabled) return;
        ApplyGtaVBorderless();
        ApplyFullscreenCompatibility();
    }

    /// <summary>
    /// Sets GTA V's Windowed value to 2 (Borderless). Does nothing while the game is running, where
    /// rewriting the file is pointless and could race the game's own save; the next timer tick
    /// applies it after the game closes.
    /// </summary>
    public static (bool Changed, string Message) ApplyGtaVBorderless()
    {
        var path = GtaSettingsPath;
        if (!File.Exists(path))
            return (false, "GTA V settings.xml was not found.");

        try
        {
            var text = ReadText(path, out var encoding);
            var match = WindowedTag.Match(text);
            if (!match.Success)
                return (false, "GTA V settings.xml has no Windowed entry.");

            // Read the cheap answer before scanning every process on the machine.
            if (match.Groups["value"].Value == "2")
                return (false, "GTA V is already set to Borderless.");

            if (IsGtaRunning())
                return (false, "Close GTA V; Adawat will switch it to Borderless automatically.");

            var backup = path + ".adawat-backup";
            if (!File.Exists(backup)) File.Copy(path, backup);

            var replacement = "<Windowed value=\"2\" />";
            var updated = text.Remove(match.Index, match.Length).Insert(match.Index, replacement);
            File.WriteAllText(path, updated, encoding);
            Log.Write("overlay: GTA V switched to borderless (Windowed=2)");
            return (true, "GTA V switched to Borderless. Restart the game if it is already open.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Write($"overlay: GTA V borderless failed: {e.Message}");
            return (false, "Could not update GTA V settings: " + e.Message);
        }
    }

    /// <summary>
    /// Adds the maximized-windowed compatibility layer to the executable that currently owns the
    /// display in exclusive fullscreen. Windows applies the layer at process start, so the game is
    /// never touched while it runs; the next launch already opens as a borderless window.
    /// </summary>
    private static void ApplyFullscreenCompatibility()
    {
        if (SHQueryUserNotificationState(out var state) != 0 || state != QunsD3dFullScreen)
        {
            _lastHandledExe = null;
            return;
        }

        var window = GetForegroundWindow();
        if (window == IntPtr.Zero) return;
        var exe = ExecutablePath(window);
        if (exe is null) return;
        if (string.Equals(Path.GetFileName(exe), "Adawat.exe", StringComparison.OrdinalIgnoreCase)) return;
        if (string.Equals(_lastHandledExe, exe, StringComparison.OrdinalIgnoreCase)) return;
        _lastHandledExe = exe;

        if (AddWindowedLayer(exe))
            Log.Write($"overlay: {Path.GetFileName(exe)} runs in exclusive fullscreen; added {WindowedLayer} so its next launch is a borderless window");
    }

    /// <summary>Removes only the compatibility flags Adawat added; other flags on the same app stay.</summary>
    public static int Undo()
    {
        var paths = LoadRecord();
        var removed = 0;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(LayersKey, writable: true);
            if (key is not null)
            {
                foreach (var exe in paths)
                {
                    if (key.GetValue(exe) is not string value) continue;
                    var tokens = value
                        .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .ToList();
                    var kept = tokens
                        .Where(token => !token.Equals(WindowedLayer, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    if (kept.Count == tokens.Count) continue;
                    if (kept.Count == 0 || kept.All(token => token == "~"))
                        key.DeleteValue(exe, throwOnMissingValue: false);
                    else
                        key.SetValue(exe, string.Join(' ', kept), RegistryValueKind.String);
                    removed++;
                }
            }
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            Log.Write($"overlay: could not undo fullscreen compatibility: {e.Message}");
        }

        try
        {
            if (File.Exists(RecordPath)) File.Delete(RecordPath);
        }
        catch (IOException) { }
        _lastHandledExe = null;
        if (removed > 0) Log.Write($"overlay: removed {removed} fullscreen compatibility flag(s)");
        return removed;
    }

    private static bool AddWindowedLayer(string exe)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(LayersKey, writable: true);
            if (key is null) return false;
            var existing = key.GetValue(exe) as string ?? "";
            var tokens = existing.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (tokens.Any(token => token.Equals(WindowedLayer, StringComparison.OrdinalIgnoreCase))) return false;

            var updated = string.IsNullOrWhiteSpace(existing)
                ? "~ " + WindowedLayer
                : existing.TrimEnd() + " " + WindowedLayer;
            key.SetValue(exe, updated, RegistryValueKind.String);
            Record(exe);
            return true;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            Log.Write($"overlay: could not set {WindowedLayer} for {exe}: {e.Message}");
            return false;
        }
    }

    private static void Record(string exe)
    {
        var paths = LoadRecord();
        if (paths.Any(path => path.Equals(exe, StringComparison.OrdinalIgnoreCase))) return;
        paths.Add(exe);
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            File.WriteAllText(RecordPath, JsonSerializer.Serialize(paths, Json));
        }
        catch (IOException e)
        {
            Log.Write($"overlay: compatibility record not saved: {e.Message}");
        }
    }

    private static List<string> LoadRecord()
    {
        try
        {
            if (!File.Exists(RecordPath)) return [];
            return JsonSerializer.Deserialize<List<string>>(File.ReadAllText(RecordPath)) ?? [];
        }
        catch (Exception e) when (e is IOException or JsonException)
        {
            return [];
        }
    }

    /// <summary>Reads settings.xml and keeps whatever BOM or UTF-16 encoding the game wrote.</summary>
    private static string ReadText(string path, out Encoding encoding)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
            return encoding.GetString(bytes, 3, bytes.Length - 3);
        }
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            encoding = Encoding.Unicode;
            return encoding.GetString(bytes, 2, bytes.Length - 2);
        }
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            encoding = Encoding.BigEndianUnicode;
            return encoding.GetString(bytes, 2, bytes.Length - 2);
        }
        encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        return encoding.GetString(bytes);
    }

    private static string? ExecutablePath(IntPtr window)
    {
        GetWindowThreadProcessId(window, out var processId);
        if (processId == 0) return null;
        var handle = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (handle == IntPtr.Zero) return null;
        try
        {
            var buffer = new StringBuilder(1024);
            var size = (uint)buffer.Capacity;
            if (!QueryFullProcessImageName(handle, 0, buffer, ref size) || size == 0) return null;
            var path = buffer.ToString(0, (int)size);
            return Path.IsPathFullyQualified(path) && File.Exists(path) ? path : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private static bool IsGtaRunning()
    {
        try
        {
            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    if (process.ProcessName.StartsWith("GTA5", StringComparison.OrdinalIgnoreCase)) return true;
                }
                finally
                {
                    process.Dispose();
                }
            }
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            Log.Write($"overlay: GTA V process check failed: {e.Message}");
        }
        return false;
    }

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, bool inherit, uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, [Out] StringBuilder exeName, ref uint size);
}
