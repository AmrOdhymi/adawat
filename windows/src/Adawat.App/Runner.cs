using System.Windows;
using Adawat.Core;

namespace Adawat.App;

/// <summary>Runs a wheel choice or a tool window's job with the same toast, sound and Float.</summary>
public static class Runner
{
    /// <summary>A drop on the wheel: tools with options open their window, everything else runs right away.</summary>
    public static void Start(AdawatOperation operation, IReadOnlyList<string> files)
    {
        if (operation.Window is { } window && ToolWindows.Open(window, files)) return;
        Run(operation, files);
    }

    public static void Run(string title, IReadOnlyList<string> files, OperationWork work, bool producesFiles = true) =>
        Run(new AdawatOperation("window", title, "", work) { ProducesFiles = producesFiles }, files);

    /// <summary>True once the app is exiting; background work must not open or update windows after that.</summary>
    private static bool ShuttingDown =>
        Application.Current is not { } app || app.Dispatcher.HasShutdownStarted || app.Dispatcher.HasShutdownFinished;

    public static async void Run(AdawatOperation operation, IReadOnlyList<string> files)
    {
        if (ShuttingDown) return;
        var hud = Hud.Shared;
        var ownsFeedback = operation.OwnsFeedback;
        using var cancellation = new CancellationTokenSource();
        if (!ownsFeedback) hud.ShowCancelable($"{operation.Title}…", cancellation.Cancel);
        var dispatcher = Application.Current.Dispatcher;
        var context = new OperationContext(
            text => { if (!ShuttingDown) dispatcher.BeginInvoke(() => hud.Update(text)); },
            fraction => { if (!ShuttingDown) dispatcher.BeginInvoke(() => hud.SetProgress(fraction)); },
            cancellation.Token);
        try
        {
            var outputs = await Task.Run(() => operation.Run(files, context));
            // The app may have started exiting while the work ran; do not touch windows after that.
            if (ShuttingDown || ownsFeedback) return;
            var message = context.Message ?? outputs.Count switch
            {
                0 => $"{operation.Title} done",
                1 => $"Saved {Path.GetFileName(outputs[0])}",
                _ => $"Saved {outputs.Count} files",
            };
            hud.ShowMessage(message, Hud.Style.Success);
            Sounds.Done();
            if (operation.ProducesFiles && outputs.Count > 0 && Settings.Current.ShowResultsInFloat) Floats.ShowResults(outputs);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Log.Write($"{operation.Id} cancelled");
            if (!ShuttingDown && !ownsFeedback) hud.ShowMessage("Cancelled", Hud.Style.Cancelled);
        }
        catch (Exception e)
        {
            Log.Write($"{operation.Id} failed: {e}");
            if (ShuttingDown || ownsFeedback) return;
            hud.ShowMessage(e is AdawatException ? e.Message : L10n.T("Something went wrong: ") + e.Message, Hud.Style.Failure);
            Sounds.Failed();
        }
    }
}

/// <summary>A small log in %APPDATA%\Adawat\adawat.log, for bug reports.</summary>
public static class Log
{
    private static readonly string FilePath = Path.Combine(Settings.Folder, "adawat.log");
    private static readonly object Gate = new();

    public static void Write(string text)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Settings.Folder);
                if (File.Exists(FilePath) && new FileInfo(FilePath).Length > 2_000_000) File.Delete(FilePath);
                File.AppendAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}{Environment.NewLine}");
            }
        }
        catch (IOException) { }
    }
}
