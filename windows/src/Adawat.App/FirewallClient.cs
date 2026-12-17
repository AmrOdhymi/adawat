using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using Adawat.Core.Firewall;

namespace Adawat.App;

/// <summary>
/// Sends one firewall change to a short-lived elevated copy of Adawat (<c>--firewall-helper</c>).
/// The UI stays unelevated; Windows shows its normal administrator prompt. Requests and
/// responses travel through private temp files that are deleted when the call finishes.
/// </summary>
internal static class FirewallClient
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(120);

    public static async Task<FirewallResponse> ApplyAsync(FirewallRequest request)
    {
        var folder = Path.Combine(Path.GetTempPath(), $"adawat-fw-{Guid.NewGuid():N}");
        var requestFile = Path.Combine(folder, "request.json");
        var responseFile = Path.Combine(folder, "response.json");
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(requestFile, JsonSerializer.Serialize(request, FirewallManager.Json), new System.Text.UTF8Encoding(false));

            string file, arguments;
            try
            {
                (file, arguments) = HelperCommand(requestFile, responseFile);
            }
            catch (Exception e)
            {
                return Failure($"Could not prepare the firewall helper: {e.Message}");
            }

            Process? process;
            try
            {
                process = Process.Start(new ProcessStartInfo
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
                return Failure("Administrator approval was cancelled.");
            }
            catch (Win32Exception e)
            {
                return Failure($"Could not start the elevated firewall helper: {e.Message}");
            }
            catch (Exception e)
            {
                return Failure($"Could not start the elevated firewall helper: {e.Message}");
            }
            if (process == null) return Failure("The elevated firewall helper did not start.");

            using (process)
            {
                using var timeout = new CancellationTokenSource(Timeout);
                try
                {
                    await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return Failure("The firewall helper did not answer in time. Check Windows Firewall for an Adawat rule.");
                }
                catch (Exception e)
                {
                    return Failure($"Waiting for the firewall helper failed: {e.Message}");
                }

                if (!File.Exists(responseFile))
                {
                    return Failure(process.ExitCode == 0
                        ? "The firewall helper finished without an answer."
                        : $"The firewall helper stopped before answering (code {process.ExitCode}).");
                }

                try
                {
                    return JsonSerializer.Deserialize<FirewallResponse>(File.ReadAllText(responseFile), FirewallManager.Json)
                           ?? Failure("The firewall helper returned an empty answer.");
                }
                catch (Exception e)
                {
                    return Failure($"Could not read the firewall helper's answer: {e.Message}");
                }
            }
        }
        finally
        {
            try { Directory.Delete(folder, recursive: true); } catch { }
        }
    }

    private static (string File, string Arguments) HelperCommand(string requestFile, string responseFile)
    {
        var process = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(process) || !File.Exists(process))
            process = Path.Combine(AppContext.BaseDirectory, "Adawat.exe");

        var helperArgs = $"{FirewallManager.HelperArgument} {Quote(requestFile)} {Quote(responseFile)}";
        if (string.Equals(Path.GetFileName(process), "dotnet.exe", StringComparison.OrdinalIgnoreCase))
        {
            var assembly = Path.Combine(AppContext.BaseDirectory, "Adawat.dll");
            return (process, $"{Quote(assembly)} {helperArgs}");
        }
        return (process, helperArgs);
    }

    private static string Quote(string value) =>
        value.Length > 0 && value.IndexOfAny([' ', '\t', '&', '(', ')', '^']) < 0 && !value.Contains('"')
            ? value
            : "\"" + value.Replace("\"", "\\\"") + "\"";

    private static FirewallResponse Failure(string message) => new() { Success = false, Message = message };
}
