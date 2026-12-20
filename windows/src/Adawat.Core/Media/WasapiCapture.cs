using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Adawat.Core.Media;

/// <summary>
/// Captures one Windows audio endpoint with WASAPI shared mode: system loopback from the default
/// playback device, or the default microphone. Packets are written straight to a WAV file in the
/// mixer format, and silence is padded on the capture timeline so the track stays aligned with
/// screen video even when no program is playing sound.
/// </summary>
internal sealed class WasapiCaptureSession : IDisposable
{
    private const int AudclntSharemodeShared = 0;
    private const uint AudclntStreamflagsLoopback = 0x00020000;
    private const uint AudclntBufferflagsSilent = 0x00000002;
    internal const int EDataFlowRender = 0;
    internal const int EDataFlowCapture = 1;
    internal const int ERoleConsole = 0;
    internal const uint DeviceStateActive = 1;
    internal const uint ClsCtxAll = 23;

    private readonly string _path;
    private readonly bool _loopback;
    private readonly string? _deviceId;
    private readonly Stopwatch _clock;
    private readonly ManualResetEventSlim _ready = new(false);
    private readonly CancellationTokenSource _cancel = new();
    private Thread? _thread;
    private Exception? _startError;
    private Exception? _runtimeError;
    private int _startFinished;
    private int _resourcesDisposed;

    public WasapiCaptureSession(string path, bool loopback, Stopwatch clock, string? deviceId = null)
    {
        _path = path;
        _loopback = loopback;
        _deviceId = string.IsNullOrWhiteSpace(deviceId) ? null : deviceId;
        _clock = clock;
    }

    public string Path => _path;
    public string? Error => _runtimeError?.Message;

    /// <summary>Starts the capture thread and waits until the endpoint is initialized and recording.</summary>
    public void Start()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = _loopback ? "Adawat system audio" : "Adawat microphone" };
        _thread.SetApartmentState(ApartmentState.MTA);
        _thread.Start();
        try
        {
            if (!_ready.Wait(TimeSpan.FromSeconds(5)))
            {
                try { _cancel.Cancel(); } catch (ObjectDisposedException) { }
                throw new AdawatException(_loopback ? "Timed out starting system audio capture." : "Timed out starting microphone capture.");
            }
            if (_startError is { } error)
            {
                try { _cancel.Cancel(); } catch (ObjectDisposedException) { }
                var reason = !_loopback && (error is UnauthorizedAccessException || error.HResult == unchecked((int)0x80070005))
                    ? "Windows blocked microphone access. Turn on Settings > Privacy & security > Microphone > Let desktop apps access your microphone, then try again."
                    : error.Message;
                throw new AdawatException(_loopback ? $"Could not capture system audio: {reason}" : $"Could not capture microphone: {reason}");
            }
        }
        finally
        {
            Volatile.Write(ref _startFinished, 1);
        }
    }

    public void Stop()
    {
        try { _cancel.Cancel(); } catch (ObjectDisposedException) { }
        try { _thread?.Join(TimeSpan.FromSeconds(5)); } catch (ThreadStateException) { }
    }

    public void Dispose()
    {
        Stop();
        var thread = _thread;
        if (thread is null || !thread.IsAlive) DisposeResources();
    }

    private void DisposeResources()
    {
        if (Interlocked.Exchange(ref _resourcesDisposed, 1) != 0) return;
        try { _ready.Dispose(); } catch (ObjectDisposedException) { }
        try { _cancel.Dispose(); } catch (ObjectDisposedException) { }
    }

    private void Run()
    {
        var initialized = false;
        IMMDeviceEnumerator? enumerator = null;
        IMMDevice? device = null;
        IAudioClient? audioClient = null;
        IAudioCaptureClient? captureClient = null;
        WavWriter? writer = null;
        try
        {
            var hr = CoInitializeEx(IntPtr.Zero, 0);
            initialized = hr >= 0;

            enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            if (_deviceId != null)
            {
                hr = enumerator.GetDevice(_deviceId, out device);
            }
            else
            {
                hr = enumerator.GetDefaultAudioEndpoint(_loopback ? EDataFlowRender : EDataFlowCapture, ERoleConsole, out device);
            }
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);

            var iid = typeof(IAudioClient).GUID;
            hr = device.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out var clientObject);
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            audioClient = (IAudioClient)clientObject;

            hr = audioClient.GetMixFormat(out var formatPtr);
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            if (formatPtr == IntPtr.Zero) throw new InvalidOperationException("The audio device returned no format.");

            byte[] formatBytes;
            int sampleRate, channels, blockAlign;
            try
            {
                ReadFormat(formatPtr, out formatBytes, out sampleRate, out channels, out blockAlign);
                var flags = _loopback ? AudclntStreamflagsLoopback : 0u;
                hr = audioClient.Initialize(AudclntSharemodeShared, flags, 1_000_000, 0, formatPtr, IntPtr.Zero);
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            }
            finally
            {
                Marshal.FreeCoTaskMem(formatPtr);
            }

            var captureIid = typeof(IAudioCaptureClient).GUID;
            hr = audioClient.GetService(ref captureIid, out var captureObject);
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            captureClient = (IAudioCaptureClient)captureObject;

            writer = new WavWriter(_path, formatBytes, sampleRate, channels, blockAlign);
            hr = audioClient.Start();
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            _ready.Set();

            var lastPacketAt = _clock.Elapsed;
            var scratch = new byte[blockAlign * 4096];
            while (!_cancel.IsCancellationRequested)
            {
                hr = captureClient.GetNextPacketSize(out var packetFrames);
                if (hr < 0) Marshal.ThrowExceptionForHR(hr);
                if (packetFrames > 0)
                {
                    lastPacketAt = _clock.Elapsed;
                    while (packetFrames > 0 && !_cancel.IsCancellationRequested)
                    {
                        hr = captureClient.GetBuffer(out var data, out var frames, out var flags, out _, out _);
                        if (hr < 0) Marshal.ThrowExceptionForHR(hr);
                        try
                        {
                            if (frames > 0)
                            {
                                if ((flags & AudclntBufferflagsSilent) != 0 || data == IntPtr.Zero)
                                    writer.WriteSilenceFrames(frames);
                                else
                                    writer.WriteNative(data, frames, scratch);
                            }
                        }
                        finally
                        {
                            captureClient.ReleaseBuffer(frames);
                        }

                        hr = captureClient.GetNextPacketSize(out packetFrames);
                        if (hr < 0) Marshal.ThrowExceptionForHR(hr);
                    }
                }
                else
                {
                    var now = _clock.Elapsed;
                    // Loopback returns nothing while no program renders audio; fill that gap with
                    // silence so a later sound keeps its real position on the timeline.
                    if (now - lastPacketAt > TimeSpan.FromMilliseconds(45))
                    {
                        writer.PadTo(now);
                        lastPacketAt = now;
                    }
                }
                if (_cancel.Token.WaitHandle.WaitOne(6)) break;
            }

            writer.PadTo(_clock.Elapsed);
            audioClient.Stop();
        }
        catch (Exception e)
        {
            if (!_ready.IsSet)
            {
                _startError = e;
                _ready.Set();
            }
            else
            {
                _runtimeError = e;
            }
            try { if (writer != null) writer.PadTo(_clock.Elapsed); } catch { }
            try { audioClient?.Stop(); } catch { }
        }
        finally
        {
            try { writer?.Dispose(); } catch { }
            Release(captureClient);
            Release(audioClient);
            Release(device);
            Release(enumerator);
            if (initialized)
            {
                try { CoUninitialize(); } catch { }
            }
            if (Volatile.Read(ref _startFinished) != 0) DisposeResources();
        }
    }

    internal static void Release(object? value)
    {
        if (value == null) return;
        try { if (Marshal.IsComObject(value)) Marshal.FinalReleaseComObject(value); } catch { }
    }

    private static void ReadFormat(IntPtr format, out byte[] bytes, out int sampleRate, out int channels, out int blockAlign)
    {
        var tag = (ushort)Marshal.ReadInt16(format, 0);
        channels = (ushort)Marshal.ReadInt16(format, 2);
        sampleRate = Marshal.ReadInt32(format, 4);
        blockAlign = (ushort)Marshal.ReadInt16(format, 12);
        var bits = (ushort)Marshal.ReadInt16(format, 14);
        var extra = (ushort)Marshal.ReadInt16(format, 16);
        var length = 18 + extra;
        if (tag == 0xFFFE && extra < 22) length = 40;
        if (length > 128) throw new InvalidOperationException("Unsupported audio format.");
        bytes = new byte[length];
        Marshal.Copy(format, bytes, 0, length);
        if (channels <= 0 || sampleRate <= 0) throw new InvalidOperationException("Unsupported audio format.");
        if (blockAlign <= 0) blockAlign = Math.Max(1, channels * ((bits + 7) / 8));
    }

    [DllImport("ole32.dll")]
    internal static extern int CoInitializeEx(IntPtr reserved, uint coInit);

    [DllImport("ole32.dll")]
    internal static extern void CoUninitialize();

    [DllImport("ole32.dll")]
    internal static extern int PropVariantClear(ref PROPVARIANT value);

    [StructLayout(LayoutKind.Sequential)]
    internal struct PROPERTYKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    /// <summary>PROPVARIANT with the pointer union at offset 8 on x64 and 4 on x86.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct PROPVARIANT
    {
        public ushort vt;
        public ushort reserved1;
        public ushort reserved2;
        public ushort reserved3;
        public IntPtr pointer1;
        public IntPtr pointer2;
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PROPERTYKEY key);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
        [PreserveSig] int SetValue(ref PROPERTYKEY key, ref PROPVARIANT value);
        [PreserveSig] int Commit();
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int Item(uint index, [MarshalAs(UnmanagedType.Interface)] out IMMDevice device);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), ClassInterface(ClassInterfaceType.None)]
    internal class MMDeviceEnumeratorComObject { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, uint stateMask, [MarshalAs(UnmanagedType.Interface)] out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, [MarshalAs(UnmanagedType.Interface)] out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, [MarshalAs(UnmanagedType.Interface)] out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, uint clsCtx, IntPtr activationParams,
            [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        [PreserveSig] int OpenPropertyStore(uint access, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore properties);
        [PreserveSig] int GetId(out IntPtr id);
        [PreserveSig] int GetState(out uint state);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioClient
    {
        [PreserveSig] int Initialize(int shareMode, uint streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
        [PreserveSig] int GetBufferSize(out uint frames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint frames);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr eventHandle);
        [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong devicePosition, out ulong qpcPosition);
        [PreserveSig] int ReleaseBuffer(uint frames);
        [PreserveSig] int GetNextPacketSize(out uint frames);
    }
}

/// <summary>One active recording endpoint that can be chosen as the microphone. Empty id means the Windows default.</summary>
public sealed record MicrophoneDevice(string Id, string Name);

/// <summary>Lists active WASAPI recording endpoints so the recorder can let the user pick a microphone.</summary>
public static class AudioDevices
{
    private static readonly WasapiCaptureSession.PROPERTYKEY FriendlyNameKey = new()
    {
        fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),
        pid = 14,
    };

    public static IReadOnlyList<MicrophoneDevice> Microphones()
    {
        var found = new List<MicrophoneDevice>();
        var initialized = false;
        WasapiCaptureSession.IMMDeviceEnumerator? enumerator = null;
        WasapiCaptureSession.IMMDeviceCollection? collection = null;
        try
        {
            var hr = WasapiCaptureSession.CoInitializeEx(IntPtr.Zero, 0);
            initialized = hr >= 0;
            enumerator = (WasapiCaptureSession.IMMDeviceEnumerator)new WasapiCaptureSession.MMDeviceEnumeratorComObject();
            hr = enumerator.EnumAudioEndpoints(WasapiCaptureSession.EDataFlowCapture, WasapiCaptureSession.DeviceStateActive, out collection);
            if (hr < 0 || collection == null) return found;
            hr = collection.GetCount(out var count);
            if (hr < 0) return found;
            for (uint index = 0; index < count; index++)
            {
                WasapiCaptureSession.IMMDevice? device = null;
                try
                {
                    if (collection.Item(index, out device) < 0 || device == null) continue;
                    if (device.GetId(out var idPtr) < 0 || idPtr == IntPtr.Zero) continue;
                    string? id;
                    try { id = Marshal.PtrToStringUni(idPtr); }
                    finally { Marshal.FreeCoTaskMem(idPtr); }
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    var name = FriendlyName(device);
                    found.Add(new MicrophoneDevice(id, string.IsNullOrWhiteSpace(name) ? $"Microphone {found.Count + 1}" : name));
                }
                catch (Exception) { }
                finally { WasapiCaptureSession.Release(device); }
            }
        }
        catch (Exception) { }
        finally
        {
            WasapiCaptureSession.Release(collection);
            WasapiCaptureSession.Release(enumerator);
            if (initialized)
            {
                try { WasapiCaptureSession.CoUninitialize(); } catch { }
            }
        }
        return found;
    }

    private static string? FriendlyName(WasapiCaptureSession.IMMDevice device)
    {
        WasapiCaptureSession.IPropertyStore? store = null;
        try
        {
            if (device.OpenPropertyStore(0, out store) < 0 || store == null) return null;
            var key = FriendlyNameKey;
            if (store.GetValue(ref key, out var value) < 0) return null;
            try
            {
                return value.vt switch
                {
                    31 when value.pointer1 != IntPtr.Zero => Marshal.PtrToStringUni(value.pointer1),
                    8 when value.pointer1 != IntPtr.Zero => Marshal.PtrToStringBSTR(value.pointer1),
                    _ => null,
                };
            }
            finally
            {
                try { WasapiCaptureSession.PropVariantClear(ref value); } catch { }
            }
        }
        catch (Exception) { return null; }
        finally { WasapiCaptureSession.Release(store); }
    }
}

/// <summary>Streams PCM into a WAV file and fills the final header on close.</summary>
internal sealed class WavWriter : IDisposable
{
    private static readonly byte[] Zeros = new byte[64 * 1024];
    private readonly FileStream _stream;
    private readonly byte[] _format;
    private readonly int _sampleRate;
    private readonly int _blockAlign;
    private long _dataBytes;
    private long _framesWritten;
    private bool _closed;

    public WavWriter(string path, byte[] format, int sampleRate, int channels, int blockAlign)
    {
        _format = format;
        _sampleRate = sampleRate;
        _blockAlign = Math.Max(1, blockAlign);
        _stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, 64 * 1024);
        // Reserve the header so PCM written right away sits at the correct offset; Dispose fills it in.
        _stream.Write(new byte[28 + format.Length], 0, 28 + format.Length);
    }

    public void WriteNative(IntPtr data, uint frames, byte[] scratch)
    {
        var remaining = (long)frames * _blockAlign;
        long offset = 0;
        while (remaining > 0)
        {
            var chunk = (int)Math.Min(remaining, scratch.Length);
            Marshal.Copy(IntPtr.Add(data, (int)offset), scratch, 0, chunk);
            _stream.Write(scratch, 0, chunk);
            offset += chunk;
            remaining -= chunk;
        }
        _dataBytes += (long)frames * _blockAlign;
        _framesWritten += frames;
    }

    public void WriteSilenceFrames(long frames)
    {
        if (frames <= 0) return;
        var remaining = frames * _blockAlign;
        while (remaining > 0)
        {
            var chunk = (int)Math.Min(remaining, Zeros.Length);
            _stream.Write(Zeros, 0, chunk);
            remaining -= chunk;
        }
        _dataBytes += frames * _blockAlign;
        _framesWritten += frames;
    }

    /// <summary>Writes silence up to the capture clock, so gaps keep their place in the WAV.</summary>
    public void PadTo(TimeSpan elapsed)
    {
        if (elapsed <= TimeSpan.Zero) return;
        var expected = (long)(elapsed.TotalSeconds * _sampleRate);
        var missing = expected - _framesWritten;
        if (missing > 0) WriteSilenceFrames(missing);
    }

    public void Dispose()
    {
        if (_closed) return;
        _closed = true;
        try
        {
            _stream.Flush();
            var fmtLength = _format.Length;
            var total = 28L + fmtLength + _dataBytes;
            var header = new MemoryStream(28 + fmtLength);
            using (var bw = new BinaryWriter(header, Encoding.ASCII, leaveOpen: true))
            {
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write((uint)Math.Min(uint.MaxValue, total - 8));
                bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt "));
                bw.Write((uint)fmtLength);
                bw.Write(_format);
                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write((uint)Math.Min(uint.MaxValue, _dataBytes));
                bw.Flush();
                header.Position = 0;
            }
            _stream.Seek(0, SeekOrigin.Begin);
            header.CopyTo(_stream);
            _stream.Flush();
            _stream.SetLength(total);
        }
        finally
        {
            _stream.Dispose();
        }
    }
}
