using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Web.WebView2.Core;

namespace Adawat.Core.Documents;

/// <summary>
/// Detects the Microsoft Edge WebView2 Evergreen Runtime and installs it from Microsoft's official
/// bootstrapper only when a PDF needs it. No runtime files are bundled with Adawat.
/// </summary>
public static class WebView2Runtime
{
    private const string BootstrapperUrl = "https://go.microsoft.com/fwlink/p/?LinkId=2124703";
    private const string ManualUrl = "https://developer.microsoft.com/microsoft-edge/webview2/";
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan InstallTimeout = TimeSpan.FromMinutes(10);
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly HttpClient Http = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = true,
        AutomaticDecompression = System.Net.DecompressionMethods.All,
        ConnectTimeout = TimeSpan.FromSeconds(20),
    })
    {
        Timeout = Timeout.InfiniteTimeSpan,
    };

    /// <summary>Status messages while downloading or installing, forwarded to the app's HUD when present.</summary>
    public static Action<string>? Progress { get; set; }

    public static bool IsInstalled
    {
        get
        {
            try { return !string.IsNullOrWhiteSpace(CoreWebView2Environment.GetAvailableBrowserVersionString()); }
            catch { return false; }
        }
    }

    /// <summary>Installs Microsoft's Evergreen Runtime when missing. Concurrent callers wait for one install.</summary>
    public static async Task EnsureInstalledAsync(CancellationToken cancellationToken = default)
    {
        if (IsInstalled) return;
        await Gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (IsInstalled) return;
            Progress?.Invoke("Downloading Microsoft Edge WebView2");
            using var temp = Output.Temp();
            var installer = temp.File("MicrosoftEdgeWebview2Setup.exe");
            using (var download = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                download.CancelAfter(DownloadTimeout);
                try
                {
                    await DownloadAsync(installer, download.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    throw new AdawatException($"Downloading Microsoft Edge WebView2 timed out. Install it from {ManualUrl} and try again.");
                }
                catch (Exception e) when (e is HttpRequestException or IOException)
                {
                    throw new AdawatException($"Could not download Microsoft Edge WebView2: {e.Message} Install it from {ManualUrl} and try again.");
                }
            }
            VerifyMicrosoftSignature(installer);

            Progress?.Invoke("Installing Microsoft Edge WebView2");
            ProcessRunner.Result result;
            using (var install = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                install.CancelAfter(InstallTimeout);
                try
                {
                    result = await ProcessRunner.Run(installer, ["/silent", "/install"], cancellation: install.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    throw new AdawatException($"Installing Microsoft Edge WebView2 timed out. Install it from {ManualUrl} and try again.");
                }
            }
            // The bootstrapper can finish its process just before registration is visible.
            for (var attempt = 0; attempt < 120 && !IsInstalled; attempt++)
                await Task.Delay(250, cancellationToken).ConfigureAwait(false);
            if (!IsInstalled)
                throw new AdawatException($"Microsoft Edge WebView2 could not be installed automatically (installer exit {result.ExitCode}). Install it from {ManualUrl} and try again.");
            Progress?.Invoke("Microsoft Edge WebView2 installed");
        }
        finally
        {
            Gate.Release();
        }
    }

    private static async Task DownloadAsync(string destination, CancellationToken cancellationToken)
    {
        using var response = await Http.GetAsync(BootstrapperUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new AdawatException($"Could not download Microsoft Edge WebView2 (HTTP {(int)response.StatusCode}). Install it from {ManualUrl} and try again.");
        await using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await input.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
    }

    private static void VerifyMicrosoftSignature(string path)
    {
        var signer = SignerSubject(path);
        if (!VerifyAuthenticode(path) || signer == null || !signer.Contains("Microsoft Corporation", StringComparison.OrdinalIgnoreCase))
            throw new AdawatException($"The downloaded WebView2 installer failed its Microsoft signature check. Install it from {ManualUrl} and try again.");
    }

    private static string? SignerSubject(string path)
    {
        try
        {
#pragma warning disable SYSLIB0057 // X509CertificateLoader has no replacement for reading the signer certificate from a signed PE.
            using var certificate = X509Certificate2.CreateFromSignedFile(path);
#pragma warning restore SYSLIB0057
            return certificate.Subject;
        }
        catch
        {
            return null;
        }
    }

    private static bool VerifyAuthenticode(string path)
    {
        var fileInfo = new WinTrustFileInfo
        {
            cbStruct = (uint)Marshal.SizeOf<WinTrustFileInfo>(),
            pcwszFilePath = Marshal.StringToHGlobalUni(path),
        };
        var data = new WinTrustData
        {
            cbStruct = (uint)Marshal.SizeOf<WinTrustData>(),
            dwUIChoice = 2,                // WTD_UI_NONE
            dwUnionChoice = 1,             // WTD_CHOICE_FILE
            dwStateAction = 1,             // WTD_STATEACTION_VERIFY
            dwProvFlags = 0x00000010 | 0x00001000, // WTD_REVOCATION_CHECK_NONE | WTD_CACHE_ONLY_URL_RETRIEVAL
        };
        var filePtr = Marshal.AllocHGlobal(Marshal.SizeOf<WinTrustFileInfo>());
        var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
        try
        {
            Marshal.StructureToPtr(fileInfo, filePtr, false);
            data.pFile = filePtr;
            var result = WinVerifyTrust(IntPtr.Zero, ref action, ref data);
            data.dwStateAction = 2;        // WTD_STATEACTION_CLOSE
            WinVerifyTrust(IntPtr.Zero, ref action, ref data);
            return result == 0;
        }
        finally
        {
            Marshal.FreeHGlobal(filePtr);
            Marshal.FreeHGlobal(fileInfo.pcwszFilePath);
        }
    }

    [DllImport("wintrust.dll", ExactSpelling = true, PreserveSig = true)]
    private static extern int WinVerifyTrust(IntPtr hwnd, ref Guid actionId, ref WinTrustData data);

    [StructLayout(LayoutKind.Sequential)]
    private struct WinTrustFileInfo
    {
        public uint cbStruct;
        public IntPtr pcwszFilePath;
        public IntPtr hFile;
        public IntPtr pgKnownSubject;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WinTrustData
    {
        public uint cbStruct;
        public IntPtr pPolicyCallbackData;
        public IntPtr pSIPClientData;
        public uint dwUIChoice;
        public uint fdwRevocationChecks;
        public uint dwUnionChoice;
        public IntPtr pFile;
        public uint dwStateAction;
        public IntPtr hWVTStateData;
        public IntPtr pwszURLReference;
        public uint dwProvFlags;
        public uint dwUIContext;
        public IntPtr pSignatureSettings;
    }
}
