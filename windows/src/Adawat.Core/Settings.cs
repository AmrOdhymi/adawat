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

/// <summary>What the memory capsule shows: percentage, used gigabytes, or free gigabytes.</summary>
public enum TaskbarRamMode { Percent, UsedGb, FreeGb }

/// <summary>The arrangement of the taskbar widgets. The unified telemetry dock is the default and recommended one.</summary>
public enum TaskbarLayout { UnifiedDock, GlyphPills, SmartFocus }

/// <summary>The sensor Smart Focus Slot keeps in front: the fixed sensor when rotation is off, or the first sensor when it is on.</summary>
public enum SmartFocusSensor { Cpu, Ram, Gpu, Fps, Storage }

/// <summary>Whether a kilobyte is 1000 bytes (NetBalancer's convention) or 1024 (KiB).</summary>
public enum ByteBase { Decimal, Binary }

/// <summary>Everything the user can change, saved as JSON in %APPDATA%\Adawat\settings.json.</summary>
public sealed class Settings
{
    /// <summary>Leave empty to use %APPDATA%\Adawat. Set ADAWAT_PROFILE_DIR to isolate snapshots and tests.</summary>
    public static readonly string Folder = ResolveFolder();

    private static string ResolveFolder()
    {
        var profile = Environment.GetEnvironmentVariable("ADAWAT_PROFILE_DIR");
        return string.IsNullOrWhiteSpace(profile)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Adawat")
            : Path.GetFullPath(profile);
    }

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
    public List<string> EnabledQuickTools { get; set; } = ["screenshot", "bluetooth", "make_qr", "read_qr", "keyboard_swap", "launcher", "notepad", "clipboard", "documents", "screen_text", "translate", "screen_translate", "spellcheck"];

    /// <summary>Bumped when a new quick-wheel tool must appear for existing settings files. Zero means
    /// the file predates the field, so the migration adds the tools introduced since.</summary>
    public int QuickToolsVersion { get; set; }
    public string OcrLanguage { get; set; } = "auto";

    /// <summary>The language pair the translation window and screen translation start with.</summary>
    public string TranslationSource { get; set; } = "en";
    public string TranslationTarget { get; set; } = "ar";

    /// <summary>Dictionary ids the spell checker checks text against. Unknown or missing ids are ignored.</summary>
    public List<string> SpellCheckLanguages { get; set; } = ["ar", "en"];

    public bool IsSpellCheckLanguageEnabled(string id) => SpellCheckLanguages != null && SpellCheckLanguages.Contains(id, StringComparer.OrdinalIgnoreCase);

    public void SetSpellCheckLanguage(string id, bool enabled)
    {
        SpellCheckLanguages ??= [];
        var existing = SpellCheckLanguages.Any(language => string.Equals(language, id, StringComparison.OrdinalIgnoreCase));
        if (enabled && !existing) SpellCheckLanguages.Add(id);
        else if (!enabled) SpellCheckLanguages.RemoveAll(language => string.Equals(language, id, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Interface GUID whose traffic is shown. Empty means follow the active connection.</summary>
    public string NetworkAdapterId { get; set; } = "";

    /// <summary>The widgets shown inside the taskbar strip. The dot is always present.</summary>
    public bool TaskbarNetwork { get; set; } = true;
    public bool TaskbarMusic { get; set; } = true;
    public bool TaskbarCpu { get; set; } = true;
    public bool TaskbarGpu { get; set; }
    public bool TaskbarFps { get; set; }
    public bool TaskbarRam { get; set; } = true;

    /// <summary>Read/write rates of one storage drive, or of every drive combined, chosen with <see cref="StorageVolumeId"/>.</summary>
    public bool TaskbarStorage { get; set; } = true;

    /// <summary>Drive letter to monitor, such as <c>C:</c>, <c>PHYS0</c> for one whole physical disk, or <c>ALL</c> for every volume combined. Empty follows the first volume.</summary>
    public string StorageVolumeId { get; set; } = "";

    /// <summary>Percent keeps the original capsule; the GB modes show used or free memory.</summary>
    public TaskbarRamMode TaskbarRamMode { get; set; } = TaskbarRamMode.Percent;

    /// <summary>The taskbar arrangement. UnifiedDock merges CPU/RAM/GPU/FPS into one capsule and is the default.</summary>
    public TaskbarLayout TaskbarLayout { get; set; } = TaskbarLayout.UnifiedDock;

    /// <summary>Whether Smart Focus Slot rotates through the enabled sensors every four seconds.</summary>
    public bool TaskbarFocusRotate { get; set; } = true;

    /// <summary>The primary Smart Focus sensor: shown constantly when rotation is off, and first when it is on.</summary>
    public SmartFocusSensor TaskbarFocusSensor { get; set; } = SmartFocusSensor.Cpu;

    /// <summary>True once the user enabled the elevated sensor helper. It starts at logon.</summary>
    public bool TaskbarSensorsEnabled { get; set; }

    /// <summary>The transparent always-on-top sensor overlay. Off until enabled from Settings.</summary>
    public bool SensorOverlayEnabled { get; set; }
    public bool SensorOverlayCpu { get; set; } = true;
    public bool SensorOverlayRam { get; set; } = true;
    public bool SensorOverlayGpu { get; set; } = true;
    public bool SensorOverlayFps { get; set; } = true;
    public bool SensorOverlayStorage { get; set; } = true;
    public bool SensorOverlayNetwork { get; set; } = true;
    public bool SensorOverlayMusic { get; set; } = true;

    /// <summary>Last dragged overlay position in device-independent pixels; null puts it at the top-right.</summary>
    public double? SensorOverlayLeft { get; set; }
    public double? SensorOverlayTop { get; set; }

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

    /// <summary>Whether Adawat's own floating alerts are allowed; each sensor has its own switch and limit below.</summary>
    public bool AlertsEnabled { get; set; } = true;

    public bool AlertCpuTemp { get; set; } = true;
    public double AlertCpuTempLimit { get; set; } = 85;
    public bool AlertGpuTemp { get; set; } = true;
    public double AlertGpuTempLimit { get; set; } = 85;
    public bool AlertCpuLoad { get; set; }
    public double AlertCpuLoadLimit { get; set; } = 95;
    public bool AlertGpuLoad { get; set; }
    public double AlertGpuLoadLimit { get; set; } = 95;
    public bool AlertRamUsed { get; set; } = true;
    public double AlertRamUsedLimit { get; set; } = 90;
    public bool AlertRamFree { get; set; }
    public double AlertRamFreeLimit { get; set; } = 1.0;
    public bool AlertStorageUsed { get; set; }
    public double AlertStorageUsedLimit { get; set; } = 90;
    public bool AlertStorageFree { get; set; }
    public double AlertStorageFreeLimit { get; set; } = 5.0;
    public bool AlertLowFps { get; set; }
    public double AlertLowFpsLimit { get; set; } = 30;

    /// <summary>Include the downloaded translation models in manual and automatic backups (makes them large).</summary>
    public bool BackupIncludeModels { get; set; } = true;
    /// <summary>Write a dated backup to Documents\Adawat Backups while Adawat runs.</summary>
    public bool BackupAutoEnabled { get; set; }
    /// <summary>Days between automatic backups: 1 (daily), 7 (weekly) or 30 (monthly).</summary>
    public int BackupAutoDays { get; set; } = 7;
    /// <summary>How many automatic backups to keep in the backups folder.</summary>
    public int BackupAutoKeep { get; set; } = 5;
    /// <summary>UTC timestamp (round-trip format) of the last successful automatic backup.</summary>
    public string BackupLastAutoUtc { get; set; } = "";

    public void Save()
    {
        // A restore replaces settings.json on disk; the old in-memory settings must not overwrite it before the restart.
        if (Backup.BackupRuntime.IsRestoring) return;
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

        if (QuickToolsVersion < 2)
        {
            EnabledQuickTools ??= [];
            if (!EnabledQuickTools.Contains("translate")) { EnabledQuickTools.Add("translate"); changed = true; }
            if (!EnabledQuickTools.Contains("screen_translate")) { EnabledQuickTools.Add("screen_translate"); changed = true; }
            QuickToolsVersion = 2;
            changed = true;
        }

        if (QuickToolsVersion < 3)
        {
            EnabledQuickTools ??= [];
            if (!EnabledQuickTools.Contains("spellcheck")) { EnabledQuickTools.Add("spellcheck"); changed = true; }
            QuickToolsVersion = 3;
            changed = true;
        }

        if (SpellCheckLanguages == null)
        {
            SpellCheckLanguages = ["ar", "en"];
            changed = true;
        }
        else
        {
            var cleaned = new List<string>();
            var seenLanguages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var language in SpellCheckLanguages)
            {
                var trimmed = language?.Trim() ?? "";
                if (trimmed.Length == 0 || !seenLanguages.Add(trimmed)) { changed = true; continue; }
                cleaned.Add(trimmed);
            }
            if (cleaned.Count != SpellCheckLanguages.Count) { SpellCheckLanguages = cleaned; changed = true; }
        }

        var translationPair = Translation.TranslationCatalog.NormalizePair(TranslationSource, TranslationTarget);
        if (!string.Equals(TranslationSource, translationPair.Source, StringComparison.Ordinal)) { TranslationSource = translationPair.Source; changed = true; }
        if (!string.Equals(TranslationTarget, translationPair.Target, StringComparison.Ordinal)) { TranslationTarget = translationPair.Target; changed = true; }

        if (ClipboardTextLimit is not (0 or 100 or 500 or 1000)) { ClipboardTextLimit = 0; changed = true; }
        if (ClipboardImageLimit is not (10 or 30 or 50)) { ClipboardImageLimit = 10; changed = true; }
        if (BackupAutoDays is not (1 or 7 or 30)) { BackupAutoDays = 7; changed = true; }
        if (BackupAutoKeep is < 1 or > 50) { BackupAutoKeep = 5; changed = true; }
        BackupLastAutoUtc ??= "";

        if (TaskbarReadoutFontSize is < 8 or > 13 || double.IsNaN(TaskbarReadoutFontSize)) { TaskbarReadoutFontSize = 10.5; changed = true; }
        if (!Enum.IsDefined(TaskbarLayout)) { TaskbarLayout = TaskbarLayout.UnifiedDock; changed = true; }
        if (!Enum.IsDefined(TaskbarRamMode)) { TaskbarRamMode = TaskbarRamMode.Percent; changed = true; }
        if (!Enum.IsDefined(TaskbarFocusSensor)) { TaskbarFocusSensor = SmartFocusSensor.Cpu; changed = true; }
        AlertCpuTempLimit = Limit(AlertCpuTempLimit, 40, 110, 85, ref changed);
        AlertGpuTempLimit = Limit(AlertGpuTempLimit, 40, 110, 85, ref changed);
        AlertCpuLoadLimit = Limit(AlertCpuLoadLimit, 50, 100, 95, ref changed);
        AlertGpuLoadLimit = Limit(AlertGpuLoadLimit, 50, 100, 95, ref changed);
        AlertRamUsedLimit = Limit(AlertRamUsedLimit, 50, 99, 90, ref changed);
        AlertRamFreeLimit = Limit(AlertRamFreeLimit, 0.5, 64, 1.0, ref changed);
        AlertStorageUsedLimit = Limit(AlertStorageUsedLimit, 50, 99, 90, ref changed);
        AlertStorageFreeLimit = Limit(AlertStorageFreeLimit, 0.5, 1024, 5.0, ref changed);
        AlertLowFpsLimit = Limit(AlertLowFpsLimit, 5, 120, 30, ref changed);
        if (SensorOverlayLeft is { } overlayLeft && !double.IsFinite(overlayLeft)) { SensorOverlayLeft = null; changed = true; }
        if (SensorOverlayTop is { } overlayTop && !double.IsFinite(overlayTop)) { SensorOverlayTop = null; changed = true; }
        if (StorageVolumeId is null) { StorageVolumeId = ""; }
        var storageId = StorageVolumeId;
        if (storageId.Equals(StorageMonitor.AllVolumesId, StringComparison.OrdinalIgnoreCase))
        {
            if (!string.Equals(StorageVolumeId, StorageMonitor.AllVolumesId, StringComparison.Ordinal))
            {
                StorageVolumeId = StorageMonitor.AllVolumesId;
                changed = true;
            }
        }
        else if (StorageMonitor.IsPhysicalId(storageId) &&
                 int.TryParse(storageId.AsSpan(StorageMonitor.PhysicalIdPrefix.Length), out var diskNumber) &&
                 diskNumber >= 0)
        {
            var normalized = StorageMonitor.PhysicalIdPrefix + diskNumber.ToString();
            if (!string.Equals(StorageVolumeId, normalized, StringComparison.Ordinal))
            {
                StorageVolumeId = normalized;
                changed = true;
            }
        }
        else if (storageId.Length > 0 && (storageId.Length != 2 || storageId[1] != ':' || !char.IsLetter(storageId[0])))
        {
            StorageVolumeId = "";
            changed = true;
        }

        if (changed) Save();
    }

    private static double Limit(double value, double min, double max, double fallback, ref bool changed)
    {
        if (double.IsFinite(value) && value >= min && value <= max) return value;
        changed = true;
        return fallback;
    }
}
