using System.IO;
using Windows.Networking.Sockets;
using Windows.Storage.Streams;

namespace Adawat.App;

/// <summary>
/// Synchronous stream over a connected WinRT RFCOMM <see cref="StreamSocket"/>. OBEX is a
/// strict request/response protocol, so the client code stays simple and blocking while this
/// adapter enforces per-operation timeouts and translates WinRT completion into normal reads.
/// </summary>
internal sealed class RfcommStream : Stream
{
    private const int DefaultTimeoutMs = 60_000;

    private readonly StreamSocket _socket;
    private readonly DataReader _reader;
    private readonly DataWriter _writer;
    private readonly CancellationToken _cancellationToken;
    private int _readTimeoutMs = DefaultTimeoutMs;
    private int _writeTimeoutMs = DefaultTimeoutMs;
    private bool _disposed;

    public RfcommStream(StreamSocket socket, int readTimeoutMs = DefaultTimeoutMs, int writeTimeoutMs = DefaultTimeoutMs,
                        CancellationToken cancellationToken = default)
    {
        _socket = socket ?? throw new ArgumentNullException(nameof(socket));
        _readTimeoutMs = readTimeoutMs <= 0 ? Timeout.Infinite : readTimeoutMs;
        _writeTimeoutMs = writeTimeoutMs <= 0 ? Timeout.Infinite : writeTimeoutMs;
        _cancellationToken = cancellationToken;
        _reader = new DataReader(socket.InputStream) { InputStreamOptions = InputStreamOptions.Partial };
        _writer = new DataWriter(socket.OutputStream);
    }

    public override bool CanRead => !_disposed;

    public override bool CanSeek => false;

    public override bool CanWrite => !_disposed;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override int ReadTimeout
    {
        get => _readTimeoutMs;
        set => _readTimeoutMs = value <= 0 ? Timeout.Infinite : value;
    }

    public override int WriteTimeout
    {
        get => _writeTimeoutMs;
        set => _writeTimeoutMs = value <= 0 ? Timeout.Infinite : value;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        if (offset < 0 || count < 0 || offset > buffer.Length - count)
            throw new ArgumentOutOfRangeException(nameof(offset));
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (count == 0) return 0;
        _cancellationToken.ThrowIfCancellationRequested();

        uint loaded = WaitFor(_reader.LoadAsync((uint)count).AsTask(), _readTimeoutMs);
        if (loaded == 0) return 0;

        int received = (int)loaded;
        if (received > count) throw new IOException("The Bluetooth stream returned more bytes than requested.");
        var chunk = new byte[received];
        _reader.ReadBytes(chunk);
        System.Buffer.BlockCopy(chunk, 0, buffer, offset, received);
        return received;
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        if (offset < 0 || count < 0 || offset > buffer.Length - count)
            throw new ArgumentOutOfRangeException(nameof(offset));
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (count == 0) return;
        _cancellationToken.ThrowIfCancellationRequested();

        if (offset == 0 && count == buffer.Length)
        {
            _writer.WriteBytes(buffer);
        }
        else
        {
            var slice = new byte[count];
            System.Buffer.BlockCopy(buffer, offset, slice, 0, count);
            _writer.WriteBytes(slice);
        }
        _cancellationToken.ThrowIfCancellationRequested();
        WaitFor(_writer.StoreAsync().AsTask(), _writeTimeoutMs);
    }

    // DataWriter.StoreAsync writes immediately to the socket; there is no user-space buffer to flush.
    public override void Flush() { }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (_disposed) return;
        _disposed = true;
        if (disposing)
        {
            try { _writer.DetachStream(); } catch { }
            try { _reader.DetachStream(); } catch { }
            try { _writer.Dispose(); } catch { }
            try { _reader.Dispose(); } catch { }
            try { _socket.Dispose(); } catch { }
        }
        base.Dispose(disposing);
    }

    private T WaitFor<T>(Task<T> task, int timeoutMs)
    {
        try
        {
            var wait = timeoutMs == Timeout.Infinite
                ? task.WaitAsync(_cancellationToken)
                : task.WaitAsync(TimeSpan.FromMilliseconds(timeoutMs), _cancellationToken);
            return wait.GetAwaiter().GetResult();
        }
        catch (TimeoutException)
        {
            ObserveFault(task);
            throw new TimeoutException("The device stopped responding. Make sure it is still on and nearby.");
        }
        catch (OperationCanceledException)
        {
            ObserveFault(task);
            throw;
        }
    }

    private void WaitFor(Task task, int timeoutMs)
    {
        try
        {
            var wait = timeoutMs == Timeout.Infinite
                ? task.WaitAsync(_cancellationToken)
                : task.WaitAsync(TimeSpan.FromMilliseconds(timeoutMs), _cancellationToken);
            wait.GetAwaiter().GetResult();
        }
        catch (TimeoutException)
        {
            ObserveFault(task);
            throw new TimeoutException("The device stopped responding. Make sure it is still on and nearby.");
        }
        catch (OperationCanceledException)
        {
            ObserveFault(task);
            throw;
        }
    }

    // If WaitAsync times out, WinRT's pending operation can still fault after the socket is
    // closed. Observe it so it does not surface as an unobserved task exception.
    private static void ObserveFault(Task task)
    {
        _ = task.ContinueWith(
            static completed => _ = completed.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }
}
