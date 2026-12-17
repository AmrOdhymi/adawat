namespace Adawat.Core.SpellCheck;

/// <summary>
/// Shared spell-check store and engine for the app. The event fires after dictionaries are
/// downloaded, imported or removed so open windows can refresh their language choices.
/// </summary>
public static class SpellCheckRuntime
{
    public static SpellCheckStore Store { get; } = new();
    public static SpellCheckEngine Engine { get; } = new(Store);

    public static event Action? Changed;

    public static void NotifyChanged()
    {
        try { Changed?.Invoke(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"spell-check dictionary event failed: {ex.Message}"); }
    }
}
