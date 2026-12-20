using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Windows;
using Adawat.Core;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Rfcomm;
using Windows.Devices.Radios;
using Windows.Foundation;
using Windows.Networking.Sockets;

namespace Adawat.App;

internal enum BluetoothRadioState
{
    Ready,
    Off,
    Disabled,
    NoAdapter,
    Unavailable,
    Error,
}

internal sealed record BluetoothDeviceInfo(
    string Name,
    ulong Address,
    bool SupportsObjectPush,
    bool Connected,
    bool Remembered,
    bool Authenticated)
{
    public string AddressText => FormatAddress(Address);

    public static string FormatAddress(ulong address)
    {
        Span<char> chars = stackalloc char[17];
        const string hex = "0123456789ABCDEF";
        int pos = 0;
        for (int shift = 40; shift >= 0; shift -= 8)
        {
            if (pos > 0) chars[pos++] = ':';
            byte value = (byte)(address >> shift);
            chars[pos++] = hex[value >> 4];
            chars[pos++] = hex[value & 0x0F];
        }
        return new string(chars);
    }
}

internal sealed record BluetoothDiscoveryResult(
    BluetoothRadioState RadioState,
    IReadOnlyList<BluetoothDeviceInfo> Devices,
    string? Detail = null);

internal sealed record BluetoothTransferProgress(
    int FileIndex,
    int FileCount,
    string FileName,
    long FileBytesSent,
    long FileLength,
    double Fraction);

internal sealed class BluetoothTransferException : Exception
{
    public bool Retryable { get; }

    public BluetoothTransferException(string message, bool retryable = false) : base(message)
    {
        Retryable = retryable;
    }

    public BluetoothTransferException(string message, Exception inner, bool retryable = false) : base(message, inner)
    {
        Retryable = retryable;
    }
}

/// <summary>
/// Sends files directly over Bluetooth Object Push (OBEX over RFCOMM), without fsquirt or
/// shell drop targets. The picker lists paired devices that expose the Object Push service.
/// </summary>
internal static class BluetoothSender
{
    private const int TransferTimeoutMs = 60_000;
    private const int DisconnectTimeoutMs = 5_000;
    private const int ConnectAttempts = 3;
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(30);
    private static int _sending;

    /// <summary>Opens the native Windows Bluetooth file transfer wizard (fsquirt) for sending and receiving.</summary>
    public static void OpenBluetoothTransfer()
    {
        try
        {
            var fsquirt = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "fsquirt.exe");
            if (File.Exists(fsquirt))
            {
                Process.Start(new ProcessStartInfo(fsquirt) { UseShellExecute = true });
            }
            else
            {
                Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            Log.Write($"Bluetooth transfer open error: {ex}");
            try
            {
                Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true });
            }
            catch { }
        }
    }

    /// <summary>
    /// Shows the in-app device picker and sends the files in one OBEX session.
    /// Progress and results are reported through the shared HUD.
    /// </summary>
    public static async Task SendFilesAsync(IReadOnlyList<string> files, Window? owner = null)
    {
        if (files.Count == 0) return;

        var targets = new List<string>();
        foreach (var file in files)
        {
            if (string.IsNullOrWhiteSpace(file)) continue;
            if (Directory.Exists(file))
            {
                Hud.Shared.ShowMessage(L10n.T("Folders can't be sent over Bluetooth. Select files only."), Hud.Style.Failure);
                return;
            }
            if (!File.Exists(file))
            {
                Hud.Shared.ShowMessage($"File not found: {Path.GetFileName(file)}", Hud.Style.Failure);
                return;
            }
            long length;
            try { length = new FileInfo(file).Length; }
            catch (Exception ex)
            {
                Hud.Shared.ShowMessage($"Couldn't read \"{Path.GetFileName(file)}\": {ex.Message}", Hud.Style.Failure);
                return;
            }
            if (length > uint.MaxValue)
            {
                Hud.Shared.ShowMessage(L10n.T("Files larger than 4 GB can't be sent over Bluetooth."), Hud.Style.Failure);
                return;
            }
            targets.Add(Path.GetFullPath(file));
        }
        if (targets.Count == 0) return;

        if (Interlocked.CompareExchange(ref _sending, 1, 0) != 0)
        {
            Hud.Shared.ShowMessage(L10n.T("A Bluetooth transfer is already in progress."), Hud.Style.Failure);
            return;
        }

        IDisposable? hold = null;
        try
        {
            var picker = new BluetoothPickerWindow(targets);
            var dialogOwner = owner is not null && WindowLifecycle.IsOpen(owner)
                ? owner
                : Application.Current?.Windows.OfType<Window>().FirstOrDefault(w =>
                    w != picker && w != Hud.Shared && WindowLifecycle.IsOpen(w) && w.IsActive);
            if (dialogOwner is not null)
            {
                picker.Owner = dialogOwner;
                try { hold = WindowLifecycle.HoldAutoClose(dialogOwner); } catch { hold = null; }
            }

            // Always centre on the monitor holding the pointer, even when Adawat owns the dialog,
            // so the picker opens where the user is working instead of on the owner's monitor.
            picker.CenterOnCursorScreen();

            bool? accepted;
            try { accepted = picker.ShowDialog(); }
            finally { hold?.Dispose(); }

            if (accepted != true || picker.SelectedDevice is not { } device) return;

            using var cancellation = new CancellationTokenSource();
            var token = cancellation.Token;
            Hud.Shared.ShowCancelable($"Connecting to {device.Name}...", cancellation.Cancel);
            Hud.Shared.SetProgress(0);

            var progress = new Progress<BluetoothTransferProgress>(p =>
            {
                if (token.IsCancellationRequested) return;
                Hud.Shared.Update($"Sending {p.FileIndex + 1} of {p.FileCount}: {p.FileName}");
                Hud.Shared.SetProgress(p.Fraction);
            });
            var status = new Progress<string>(message =>
            {
                if (!token.IsCancellationRequested) Hud.Shared.Update(message);
            });

            try
            {
                await Task.Run(() => SendCoreAsync(device, targets, progress, status, token));
                var message = targets.Count == 1
                    ? $"Sent \"{Path.GetFileName(targets[0])}\" to {device.Name}"
                    : $"Sent {targets.Count} files to {device.Name}";
                Hud.Shared.ShowMessage(message, Hud.Style.Success);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                Log.Write($"Bluetooth send to {device.Name} ({device.AddressText}) cancelled");
                Hud.Shared.ShowMessage("Bluetooth transfer cancelled", Hud.Style.Cancelled);
            }
            catch (Exception ex)
            {
                Log.Write($"Bluetooth send to {device.Name} ({device.AddressText}) failed: {ex}");
                var message = ex is BluetoothTransferException ? ex.Message : DescribeError(ex);
                Hud.Shared.ShowMessage(message, Hud.Style.Failure);
            }
            finally
            {
                Hud.Shared.ClearCancel();
            }
        }
        catch (Exception ex)
        {
            Log.Write($"Bluetooth send error: {ex}");
            Hud.Shared.ShowMessage(DescribeError(ex), Hud.Style.Failure);
        }
        finally
        {
            Interlocked.Exchange(ref _sending, 0);
        }
    }

    private static async Task SendCoreAsync(
        BluetoothDeviceInfo device,
        IReadOnlyList<string> files,
        IProgress<BluetoothTransferProgress> progress,
        IProgress<string>? status = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lengths = new long[files.Count];
        long totalBytes = 0;
        try
        {
            for (int i = 0; i < files.Count; i++)
            {
                lengths[i] = new FileInfo(files[i]).Length;
                totalBytes += lengths[i];
            }
        }
        catch (Exception ex)
        {
            throw new BluetoothTransferException(DescribeError(ex), ex);
        }

        var (transport, obex) = await OpenObexSessionAsync(device, status, cancellationToken).ConfigureAwait(false);
        using (transport)
        using (obex)
        {
            long overallSent = 0;
            long lastProgressMs = -1000;
            var clock = Stopwatch.StartNew();

            void Emit(int index, long fileSent, long fileLength, double fraction, bool force)
            {
                if (!force && clock.ElapsedMilliseconds - lastProgressMs < 90) return;
                lastProgressMs = clock.ElapsedMilliseconds;
                progress.Report(new BluetoothTransferProgress(
                    index,
                    files.Count,
                    Path.GetFileName(files[index]),
                    fileSent,
                    fileLength,
                    Math.Clamp(fraction, 0, 1)));
            }

            for (int i = 0; i < files.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var path = files[i];
                var name = Path.GetFileName(path);
                if (string.IsNullOrWhiteSpace(name)) name = "file";
                long expected = lengths[i];
                double startFraction = totalBytes > 0 ? overallSent / (double)totalBytes : i / (double)files.Count;
                Emit(i, 0, expected, startFraction, force: true);

                try
                {
                    using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, FileOptions.SequentialScan);
                    if (file.Length < expected)
                        throw new IOException("The file changed while it was being sent.");
                    long fileSent = 0;
                    obex.PutFile(name, file, expected, sent =>
                    {
                        fileSent += sent;
                        overallSent += sent;
                        double fraction = totalBytes > 0 ? overallSent / (double)totalBytes : i / (double)files.Count;
                        Emit(i, fileSent, expected, fraction, force: false);
                    }, cancellationToken);
                }
                catch (Exception ex) when (ex is not BluetoothTransferException and not OperationCanceledException)
                {
                    var prefix = i > 0 ? $"Sent {i} of {files.Count} files before the error. " : "";
                    throw new BluetoothTransferException($"{prefix}Couldn't send \"{name}\": {DescribeError(ex)}", ex);
                }

                double doneFraction = totalBytes > 0 ? overallSent / (double)totalBytes : (i + 1) / (double)files.Count;
                Emit(i, expected, expected, doneFraction, force: true);
            }

            // Everything is already confirmed by the device; don't let a missing Disconnect reply
            // hold the success toast for the full transfer timeout.
            try
            {
                transport.ReadTimeout = DisconnectTimeoutMs;
                transport.WriteTimeout = DisconnectTimeoutMs;
            }
            catch { }
            obex.Disconnect();
        }
    }

    /// <summary>
    /// Opens the RFCOMM OPP service through WinRT (uncached SDP lookup + StreamSocket) and
    /// performs the OBEX CONNECT handshake. Only this pre-transfer phase is retried, so a
    /// transient connection failure never duplicates files that were already sent.
    /// </summary>
    private static async Task<(RfcommStream Stream, ObexClient Client)> OpenObexSessionAsync(
        BluetoothDeviceInfo device,
        IProgress<string>? status = null,
        CancellationToken cancellationToken = default)
    {
        Exception? lastError = null;
        for (int attempt = 1; attempt <= ConnectAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RfcommStream? stream = null;
            ObexClient? client = null;
            try
            {
                stream = await ConnectRfcommAsync(device.Address, cancellationToken).ConfigureAwait(false);
                client = new ObexClient(stream);
                client.Connect(cancellationToken);
                return (stream, client);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                client?.Dispose();
                stream?.Dispose();
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;
                client?.Dispose();
                stream?.Dispose();
                if (attempt >= ConnectAttempts || !IsRetryableConnectError(ex)) break;
                Log.Write($"Bluetooth connect attempt {attempt} to {device.Name} failed: {ex}");
                status?.Report($"Retrying connection to {device.Name} ({attempt + 1} of {ConnectAttempts})...");
                await Task.Delay(TimeSpan.FromMilliseconds(700 * attempt), cancellationToken).ConfigureAwait(false);
            }
        }
        throw new BluetoothTransferException(DescribeError(lastError!), lastError!);
    }

    private static async Task<RfcommStream> ConnectRfcommAsync(ulong address, CancellationToken cancellationToken = default)
    {
        BluetoothDevice? bluetooth = null;
        RfcommDeviceService? service = null;
        StreamSocket? socket = null;
        using var timeout = new CancellationTokenSource(ConnectTimeout);
        try
        {
            bluetooth = await WaitConnectAsync(
                BluetoothDevice.FromBluetoothAddressAsync(address), timeout, cancellationToken).ConfigureAwait(false);
            if (bluetooth is null)
            {
                throw new BluetoothTransferException(
                    "The Bluetooth device wasn't found. Pair it in Windows Settings, make sure it is turned on and nearby, then try again.");
            }

            var servicesResult = await WaitConnectAsync(
                bluetooth.GetRfcommServicesForIdAsync(RfcommServiceId.ObexObjectPush, BluetoothCacheMode.Uncached),
                timeout, cancellationToken).ConfigureAwait(false);
            if (servicesResult.Error != BluetoothError.Success)
            {
                throw new BluetoothTransferException(
                    DescribeBluetoothError(servicesResult.Error),
                    IsTransientBluetoothError(servicesResult.Error));
            }

            var services = servicesResult.Services;
            if (services is null || services.Count == 0)
            {
                throw new BluetoothTransferException(
                    "This device doesn't offer Bluetooth file transfer (Object Push). Make sure it's paired and can receive files.");
            }
            service = services[0];

            // Honour the protection level advertised by the remote OPP service. Older devices
            // advertise plain sockets; paired Android/Windows devices usually require encryption.
            SocketProtectionLevel protection = SocketProtectionLevel.PlainSocket;
            try
            {
                var advertised = service.ProtectionLevel;
                if (advertised != SocketProtectionLevel.PlainSocket) protection = advertised;
            }
            catch (Exception ex)
            {
                Log.Write($"Bluetooth protection level read error: {ex}");
            }

            socket = new StreamSocket();
            await WaitConnectAsync(
                socket.ConnectAsync(service.ConnectionHostName, service.ConnectionServiceName, protection),
                timeout, cancellationToken).ConfigureAwait(false);

            var stream = new RfcommStream(socket, TransferTimeoutMs, TransferTimeoutMs, cancellationToken);
            socket = null; // ownership moved to the stream
            return stream;
        }
        finally
        {
            socket?.Dispose();
            service?.Dispose();
            bluetooth?.Dispose();
        }
    }

    private static async Task<T> WaitConnectAsync<T>(IAsyncOperation<T> operation, CancellationTokenSource timeout,
                                                     CancellationToken cancellationToken)
    {
        try
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellationToken);
            return await operation.AsTask(linked.Token).WaitAsync(ConnectTimeout, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            throw ConnectTimedOut();
        }
        catch (TimeoutException)
        {
            throw ConnectTimedOut();
        }
    }

    private static async Task WaitConnectAsync(IAsyncAction operation, CancellationTokenSource timeout,
                                               CancellationToken cancellationToken)
    {
        try
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellationToken);
            await operation.AsTask(linked.Token).WaitAsync(ConnectTimeout, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            throw ConnectTimedOut();
        }
        catch (TimeoutException)
        {
            throw ConnectTimedOut();
        }
    }

    private static TimeoutException ConnectTimedOut() => new(
        "The connection timed out. Make sure the device is on, nearby, and ready to receive files.");

    private static bool IsRetryableConnectError(Exception ex)
    {
        var current = Unwrap(ex);
        if (current is TimeoutException or EndOfStreamException or IOException) return true;
        if (current is ObexException obex)
            return obex.ResponseCode is 0xC3 or 0xD2 or 0xD3; // busy / service unavailable
        if (current is OperationCanceledException) return false;
        if (current is BluetoothTransferException transfer) return transfer.Retryable;
        return TryGetWinsockCode(current.HResult) is int code && IsRetryableWinsockCode(code);
    }

    private static bool IsTransientBluetoothError(BluetoothError error) => error is
        BluetoothError.DeviceNotConnected or BluetoothError.ResourceInUse or BluetoothError.OtherError;

    private static bool IsRetryableWinsockCode(int code) => code is
        10051 or 10052 or 10053 or 10054 or 10055 or 10058 or 10060 or 10061 or 10064 or 10065;

    private static string DescribeBluetoothError(BluetoothError error) => error switch
    {
        BluetoothError.RadioNotAvailable => "Bluetooth is turned off or unavailable. Turn it on and try again.",
        BluetoothError.DisabledByUser or BluetoothError.DisabledByPolicy =>
            "Bluetooth is turned off or disabled on this PC. Enable it in Windows Settings and try again.",
        BluetoothError.ConsentRequired => "Access to the Bluetooth device was denied.",
        BluetoothError.DeviceNotConnected =>
            "The device is not reachable. Make sure it is on, nearby, and ready to receive files.",
        BluetoothError.NotSupported => "Bluetooth file transfer is not available on this PC or device.",
        BluetoothError.ResourceInUse => "The Bluetooth adapter is busy. Try again in a moment.",
        BluetoothError.OtherError =>
            "The Bluetooth device didn't respond. Make sure it is on, nearby, and ready to receive files.",
        _ => "Bluetooth file transfer failed. Make sure the device is paired and turned on.",
    };

    private static Exception Unwrap(Exception ex)
    {
        while (ex is AggregateException aggregate && aggregate.InnerException is { } inner)
            ex = inner;
        return ex;
    }

    private static int? TryGetWinsockCode(int hresult)
    {
        if ((hresult & unchecked((int)0xFFFF0000)) == unchecked((int)0x80070000))
        {
            int low = hresult & 0xFFFF;
            if (low >= 10_000 && low < 12_000) return low;
        }
        return null;
    }

    private static string DescribeError(Exception ex)
    {
        var current = Unwrap(ex);

        return current switch
        {
            BluetoothTransferException transfer => transfer.Message,
            ObexException obex => obex.Message,
            ObexProtocolException protocol => $"The device sent an invalid response: {protocol.Message}",
            TimeoutException timeout => timeout.Message,
            EndOfStreamException => "The device closed the connection before the transfer finished.",
            SocketException socket => DescribeSocketError(socket),
            FileNotFoundException => "The file could not be found.",
            IOException io when io.InnerException is SocketException inner => DescribeSocketError(inner),
            IOException io when io.Message.Contains("timed out", StringComparison.OrdinalIgnoreCase) =>
                "The device stopped responding. Make sure it is still on and nearby.",
            IOException io => io.Message,
            UnauthorizedAccessException => "The file could not be read (access denied).",
            ObjectDisposedException => "The Bluetooth connection was closed.",
            _ => TryDescribeHResult(current.HResult)
                ?? (string.IsNullOrWhiteSpace(current.Message) ? "Couldn't send over Bluetooth." : current.Message),
        };
    }

    private static string? TryDescribeHResult(int hresult)
    {
        if (TryGetWinsockCode(hresult) is int winsock && DescribeSocketCode(winsock) is { } message)
            return message;

        if ((hresult & unchecked((int)0xFFFF0000)) == unchecked((int)0x80070000))
        {
            return (hresult & 0xFFFF) switch
            {
                5 => "Access to the Bluetooth device was denied.",
                1167 => "The device is not reachable. Make sure it is on, nearby, and ready to receive files.",
                1168 => "The device or its file transfer service was not found. Make sure it is paired and supports receiving files.",
                _ => null,
            };
        }
        return null;
    }

    private static string DescribeSocketError(SocketException ex)
        => DescribeSocketCode(ex.ErrorCode) ?? $"Bluetooth connection failed: {ex.Message}";

    private static string? DescribeSocketCode(int code) => code switch
    {
        10050 => "Bluetooth is turned off or unavailable. Turn it on and try again.",
        10051 => "The device is out of range or Bluetooth is turned off. Move closer and try again.",
        10064 or 10065 => "The device is not reachable. Make sure it is on, nearby, and ready to receive files.",
        10061 => "The device refused the connection. Bluetooth file receiving may be disabled on it.",
        10060 => "The connection timed out. Make sure the device is on, nearby, and ready to receive files.",
        10052 or 10053 or 10054 or 10058 => "The device closed the connection unexpectedly.",
        10057 => "The Bluetooth connection was closed.",
        10047 or 10049 or 10043 or 10045 or 10046 or 10041 or 10044 => "Bluetooth file transfer is not available on this PC or device.",
        10013 => "Access to the Bluetooth device was denied.",
        10055 => "The Bluetooth adapter is busy. Try again in a moment.",
        11001 => "The device or its file transfer service was not found.",
        _ => null,
    };
}

/// <summary>Reads the Bluetooth radio state and enumerates paired Object Push devices through bthprops.</summary>
internal static class BluetoothDiscovery
{
    private static readonly Guid OppService = new("00001105-0000-1000-8000-00805F9B34FB");

    public static async Task<BluetoothDiscoveryResult> EnumerateAsync()
    {
        var winRtState = await ProbeRadioAsync();
        if (winRtState is BluetoothRadioState.Off or BluetoothRadioState.Disabled or BluetoothRadioState.NoAdapter)
            return new BluetoothDiscoveryResult(winRtState, []);

        try
        {
            return await Task.Run(EnumerateNative);
        }
        catch (Exception ex)
        {
            Log.Write($"Bluetooth discovery error: {ex}");
            return new BluetoothDiscoveryResult(BluetoothRadioState.Error, [], ex.Message);
        }
    }

    private static async Task<BluetoothRadioState> ProbeRadioAsync()
    {
        try
        {
            var radios = await Radio.GetRadiosAsync();
            var bluetooth = radios.FirstOrDefault(r => r.Kind == RadioKind.Bluetooth);
            if (bluetooth is null) return BluetoothRadioState.NoAdapter;
            return bluetooth.State switch
            {
                RadioState.On => BluetoothRadioState.Ready,
                RadioState.Off => BluetoothRadioState.Off,
                RadioState.Disabled => BluetoothRadioState.Disabled,
                _ => BluetoothRadioState.Unavailable,
            };
        }
        catch (Exception ex)
        {
            Log.Write($"Bluetooth radio probe error: {ex}");
            return BluetoothRadioState.Unavailable;
        }
    }

    private static BluetoothDiscoveryResult EnumerateNative()
    {
        var radioParams = new BLUETOOTH_FIND_RADIO_PARAMS
        {
            dwSize = Marshal.SizeOf<BLUETOOTH_FIND_RADIO_PARAMS>(),
        };
        var hFindRadio = Native.BluetoothFindFirstRadio(ref radioParams, out var hRadio);
        if (hFindRadio == IntPtr.Zero)
        {
            int error = Marshal.GetLastWin32Error();
            Log.Write($"Bluetooth radio enumeration failed ({error}).");
            return new BluetoothDiscoveryResult(BluetoothRadioState.Error, [], $"Bluetooth radio unavailable ({error}).");
        }

        try
        {
            var devices = new List<BluetoothDeviceInfo>();
            var seen = new HashSet<ulong>();
            var search = new BLUETOOTH_DEVICE_SEARCH_PARAMS
            {
                dwSize = Marshal.SizeOf<BLUETOOTH_DEVICE_SEARCH_PARAMS>(),
                fReturnAuthenticated = 1,
                fReturnRemembered = 1,
                fReturnConnected = 1,
                fReturnUnknown = 0,
                fIssueInquiry = 0,
                cTimeoutMultiplier = 0,
                hRadio = hRadio,
            };
            var info = new BLUETOOTH_DEVICE_INFO { dwSize = Marshal.SizeOf<BLUETOOTH_DEVICE_INFO>() };
            var hFind = Native.BluetoothFindFirstDevice(ref search, ref info);
            if (hFind == IntPtr.Zero)
            {
                int error = Marshal.GetLastWin32Error();
                if (error == 259) // ERROR_NO_MORE_ITEMS: radio is on, no remembered devices
                    return new BluetoothDiscoveryResult(BluetoothRadioState.Ready, []);
                Log.Write($"Bluetooth device enumeration failed ({error}).");
                return new BluetoothDiscoveryResult(BluetoothRadioState.Error, [], $"Device enumeration failed ({error}).");
            }

            try
            {
                do
                {
                    info.dwSize = Marshal.SizeOf<BLUETOOTH_DEVICE_INFO>();
                    ulong address = info.Address;
                    if (seen.Add(address))
                    {
                        bool supportsOpp = HasInstalledService(hRadio, ref info, OppService);
                        string name = string.IsNullOrWhiteSpace(info.szName)
                            ? BluetoothDeviceInfo.FormatAddress(address)
                            : info.szName.Trim();
                        devices.Add(new BluetoothDeviceInfo(
                            name,
                            address,
                            supportsOpp,
                            info.fConnected != 0,
                            info.fRemembered != 0,
                            info.fAuthenticated != 0));
                    }
                    info.dwSize = Marshal.SizeOf<BLUETOOTH_DEVICE_INFO>();
                }
                while (Native.BluetoothFindNextDevice(hFind, ref info));
            }
            finally
            {
                Native.BluetoothFindDeviceClose(hFind);
            }

            // Prefer devices with the Object Push service. If service discovery reported
            // nothing for any device, still show the paired devices so sending can be tried.
            var oppCapable = devices.Where(d => d.SupportsObjectPush).ToList();
            var visible = oppCapable.Count > 0 ? oppCapable : devices;
            var sorted = visible
                .OrderByDescending(d => d.Connected)
                .ThenByDescending(d => d.SupportsObjectPush)
                .ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            return new BluetoothDiscoveryResult(BluetoothRadioState.Ready, sorted);
        }
        finally
        {
            if (hRadio != IntPtr.Zero) Native.CloseHandle(hRadio);
            Native.BluetoothFindRadioClose(hFindRadio);
        }
    }

    private static bool HasInstalledService(IntPtr hRadio, ref BLUETOOTH_DEVICE_INFO info, Guid service)
    {
        try
        {
            uint count = 32;
            var guids = new Guid[count];
            info.dwSize = Marshal.SizeOf<BLUETOOTH_DEVICE_INFO>();
            uint result = Native.BluetoothEnumerateInstalledServices(hRadio, ref info, ref count, guids);
            if (result == 234 && count > guids.Length && count < 512) // ERROR_MORE_DATA
            {
                guids = new Guid[count];
                info.dwSize = Marshal.SizeOf<BLUETOOTH_DEVICE_INFO>();
                result = Native.BluetoothEnumerateInstalledServices(hRadio, ref info, ref count, guids);
            }
            if (result != 0) return false;
            int available = (int)Math.Min(count, (uint)guids.Length);
            for (int i = 0; i < available; i++)
                if (guids[i] == service) return true;
        }
        catch (Exception ex)
        {
            Log.Write($"Bluetooth service enumeration error: {ex}");
        }
        return false;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BLUETOOTH_FIND_RADIO_PARAMS
    {
        public int dwSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEMTIME
    {
        public ushort wYear, wMonth, wDayOfWeek, wDay, wHour, wMinute, wSecond, wMilliseconds;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct BLUETOOTH_DEVICE_INFO
    {
        public int dwSize;
        public ulong Address;
        public uint ulClassofDevice;
        public int fConnected;
        public int fRemembered;
        public int fAuthenticated;
        public SYSTEMTIME stLastSeen;
        public SYSTEMTIME stLastUsed;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
        public string szName;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BLUETOOTH_DEVICE_SEARCH_PARAMS
    {
        public int dwSize;
        public int fReturnAuthenticated;
        public int fReturnRemembered;
        public int fReturnUnknown;
        public int fReturnConnected;
        public int fIssueInquiry;
        public byte cTimeoutMultiplier;
        public IntPtr hRadio;
    }

    private static class Native
    {
        [DllImport("bthprops.cpl", SetLastError = true)]
        public static extern IntPtr BluetoothFindFirstRadio(ref BLUETOOTH_FIND_RADIO_PARAMS radioParams, out IntPtr radio);

        [DllImport("bthprops.cpl", SetLastError = true)]
        public static extern bool BluetoothFindRadioClose(IntPtr find);

        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr BluetoothFindFirstDevice(ref BLUETOOTH_DEVICE_SEARCH_PARAMS searchParams, ref BLUETOOTH_DEVICE_INFO deviceInfo);

        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool BluetoothFindNextDevice(IntPtr find, ref BLUETOOTH_DEVICE_INFO deviceInfo);

        [DllImport("bthprops.cpl", SetLastError = true)]
        public static extern bool BluetoothFindDeviceClose(IntPtr find);

        [DllImport("bthprops.cpl", SetLastError = true)]
        public static extern uint BluetoothEnumerateInstalledServices(
            IntPtr radio,
            ref BLUETOOTH_DEVICE_INFO deviceInfo,
            ref uint serviceCountInOut,
            [Out] Guid[]? services);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr handle);
    }
}
