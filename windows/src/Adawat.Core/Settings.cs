using System.Text.Json;
using System.Text.Json.Serialization;

namespace Adawat.Core;

public enum OutputLocation { NextToOriginal, Downloads, Desktop }

public enum CompressPreset { Light, Balanced, Strong }

public enum VideoQuality { High, Balanced, Small }

public enum ModifierKey { Shift, Ctrl, Alt, None }

public enum AppTheme { PaperInk, GraphitePro }

/// <summary>Light or dark palette. Named to avoid colliding with <c>System.Windows.ThemeMode</c>.</summary>
public enum AppThemeMode { Light, Dark }

/// <summary>Unit the taskbar readout uses for the two speeds. Auto picks B, KB, MB or GB.</summary>
public enum RateUnit { Auto, Bytes, Kilobytes, Megabytes }

/// <summary>Whether a kilobyte is 1000 bytes (NetBalancer's convention) or 1024 (KiB).</summary>
public enum ByteBase { Decimal, Binary }

/// <summary>Everything the user can change, saved as JSON in %APPDATA%\Adawat\settings.json.</summary>
public sealed class Settings
{
    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Adawat");
    private static readonly string FilePath = Path.Combine(Folder, "settings.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public static Settings Current { get; } = Load();

    public AppTheme Theme { get; set; } = AppTheme.PaperInk;
    public AppThemeMode ThemeMode { get; set; } = AppThemeMode.Light;

    public ModifierKey ConvertKey { get; set; } = ModifierKey.Shift;
    public ModifierKey ToolsKey { get; set; } = ModifierKey.Ctrl;
    public ModifierKey ActionsKey { get; set; } = ModifierKey.Alt;
    public string FloatHotkey { get; set; } = "Ctrl+Shift+F";
    public string QuickWheelHotkey { get; set; } = "Ctrl+Space";
    public List<string> EnabledQuickTools { get; set; } = ["screenshot", "bluetooth", "make_qr", "read_qr", "keyboard_swap", "launcher", "notepad", "clipboard", "documents", "screen_text"];

    /// <summary>Bumped when a new quick-wheel tool must appear for existing settings files. Zero means
    /// the file predates the field, so the migration adds the tools introduced since.</summary>
    public int QuickToolsVersion { get; set; }
    public string OcrLanguage { get; set; } = "auto";

    /// <summary>Interface GUID whose traffic is shown. Empty means follow the active connection.</summary>
    public string NetworkAdapterId { get; set; } = "";

    /// <summary>Shows the two-line upload/download readout inside the Windows taskbar.</summary>
    public bool ShowTaskbarMonitor { get; set; }

    /// <summary>Text size of the taskbar rates, in device-independent points. 8–13 fit the bar.</summary>
    public double TaskbarReadoutFontSize { get; set; } = 10.5;

    /// <summary>Unit shown for the taskbar rates; Auto adapts from B/s to GB/s.</summary>
    public RateUnit TaskbarRateUnit { get; set; } = RateUnit.Auto;

    /// <summary>Keeps the selected unit (KB or KiB) while the readout and tooltip divide.</summary>
    public ByteBase TaskbarByteBase { get; set; } = ByteBase.Decimal;

    /// <summary>The wheel shown by a file drop or the taskbar monitor; remembered between uses.</summary>
    public WheelMode LastWheelMode { get; set; } = WheelMode.Tools;

    public bool IsQuickToolEnabled(string id) => EnabledQuickTools == null || EnabledQuickTools.Contains(id);

    public void SetQuickToolEnabled(string id, bool enabled)
    {
        EnabledQuickTools ??= [];
        if (enabled && !EnabledQuickTools.Contains(id)) EnabledQuickTools.Add(id);
        else if (!enabled) EnabledQuickTools.Remove(id);
    }

    public OutputLocation OutputLocation { get; set; } = OutputLocation.NextToOriginal;
    public bool ShowResultsInFloat { get; set; }
    public bool PlaySounds { get; set; } = true;

    /// <summary>Ask before removing a clipboard entry (or clearing non-pinned history).</summary>
    public bool ConfirmClipboardDelete { get; set; } = true;

    /// <summary>Ask before removing a note.</summary>
    public bool ConfirmNoteDelete { get; set; } = true;
    /// <summary>Maximum non-pinned text clipboard entries to keep. 0 means unlimited.</summary>
    public int ClipboardTextLimit { get; set; } = 0;

    /// <summary>Maximum image clipboard entries to keep. 10, 30, or 50.</summary>
    public int ClipboardImageLimit { get; set; } = 10;

    public double ImageQuality { get; set; } = 0.85;
    public int ResizeMaxPixels { get; set; } = 2048;
    public VideoQuality VideoQuality { get; set; } = VideoQuality.Balanced;
    public CompressPreset CompressPreset { get; set; } = CompressPreset.Balanced;
    public int CompressImageMaxPixels { get; set; }
    public int CompressVideoMaxHeight { get; set; }
    public bool HasSeenWelcome { get; set; }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
        }
        catch (IOException) { }
    }

    private static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Json) ?? new();
                settings.Migrate();
                return settings;
            }
        }
        catch (Exception e) when (e is IOException or JsonException) { }
        return new();
    }

    /// <summary>Adds tools introduced after the settings file was written, without re-enabling ones the user turned off.</summary>
        private void Migrate()
    {
        var changed = false;
        if (QuickToolsVersion < 1)
        {
            EnabledQuickTools ??= [];
            if (!EnabledQuickTools.Contains("documents")) { EnabledQuickTools.Add("documents"); changed = true; }
            QuickToolsVersion = 1;
            changed = true;
        }

        if (ClipboardTextLimit is not (0 or 100 or 500 or 1000)) { ClipboardTextLimit = 0; changed = true; }
        if (ClipboardImageLimit is not (10 or 30 or 50)) { ClipboardImageLimit = 10; changed = true; }

        if (TaskbarReadoutFontSize is < 8 or > 13 || double.IsNaN(TaskbarReadoutFontSize)) { TaskbarReadoutFontSize = 10.5; changed = true; }

        if (changed) Save();
    }
}
