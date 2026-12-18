using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// One widget the floating overlay can show. The Settings checklist and the overlay cells are both
/// generated from <see cref="OverlayWidgets.All"/>, so a new widget added to this list appears in
/// both places automatically and starts selected for existing settings files.
/// </summary>
internal sealed class OverlayWidgetInfo
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public required Func<Settings, bool> IsEnabled { get; init; }
    public required Action<Settings, bool> SetEnabled { get; init; }
}

internal static class OverlayWidgets
{
    public static readonly IReadOnlyList<OverlayWidgetInfo> All =
    [
        new()
        {
            Id = "cpu",
            Label = "CPU",
            IsEnabled = settings => settings.SensorOverlayCpu,
            SetEnabled = (settings, value) => settings.SetOverlayWidgetEnabled("cpu", value),
        },
        new()
        {
            Id = "ram",
            Label = "Memory",
            IsEnabled = settings => settings.SensorOverlayRam,
            SetEnabled = (settings, value) => settings.SetOverlayWidgetEnabled("ram", value),
        },
        new()
        {
            Id = "gpu",
            Label = "GPU",
            IsEnabled = settings => settings.SensorOverlayGpu,
            SetEnabled = (settings, value) => settings.SetOverlayWidgetEnabled("gpu", value),
        },
        new()
        {
            Id = "fps",
            Label = "FPS",
            IsEnabled = settings => settings.SensorOverlayFps,
            SetEnabled = (settings, value) => settings.SetOverlayWidgetEnabled("fps", value),
        },
        new()
        {
            Id = "storage",
            Label = "Storage",
            IsEnabled = settings => settings.SensorOverlayStorage,
            SetEnabled = (settings, value) => settings.SetOverlayWidgetEnabled("storage", value),
        },
        new()
        {
            Id = "network",
            Label = "Network",
            IsEnabled = settings => settings.SensorOverlayNetwork,
            SetEnabled = (settings, value) => settings.SetOverlayWidgetEnabled("network", value),
        },
        new()
        {
            Id = "music",
            Label = "Music",
            IsEnabled = settings => settings.SensorOverlayMusic,
            SetEnabled = (settings, value) => settings.SetOverlayWidgetEnabled("music", value),
        },
    ];

    public static bool AnyEnabled(Settings settings) => All.Any(widget => widget.IsEnabled(settings));

    /// <summary>Enabled widgets in the user's dragged order.</summary>
    public static IReadOnlyList<OverlayWidgetInfo> EnabledInOrder(Settings settings)
    {
        var result = new List<OverlayWidgetInfo>(All.Count);
        foreach (var id in settings.OrderedOverlayWidgets())
        {
            if (All.FirstOrDefault(widget => widget.Id == id) is { } info) result.Add(info);
        }
        return result;
    }
}
