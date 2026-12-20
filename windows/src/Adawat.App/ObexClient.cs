using System.IO;
using System.Text;

namespace Adawat.App;

/// <summary>The Bluetooth device answered a request with an OBEX error code.</summary>
internal sealed class ObexException : Exception
{
    public byte ResponseCode { get; }

    public ObexException(byte responseCode)
        : base($"The device rejected the transfer ({Describe(responseCode)}, 0x{responseCode:X2}).")
    {
        ResponseCode = responseCode;
    }

    private static string Describe(byte code) => code switch
    {
        0xC0 => "bad request",
        0xC1 => "not implemented",
        0xC3 => "forbidden",
        0xC4 => "not found",
        0xC5 => "conflict",
        0xC6 => "precondition failed",
        0xD0 => "internal server error",
        0xD1 => "not implemented",
        0xD2 => "service unavailable",
        0xD3 => "version mismatch",
        0xD4 => "transfer aborted",
        0xD5 => "not acceptable",
        0xD6 => "database error",
        0xD7 => "no resources",
        0xD8 => "invalid file name",
        0xD9 => "file format rejected",
        _ => "unknown error",
    };
}

/// <summary>The device sent a malformed OBEX packet.</summary>
internal sealed class ObexProtocolException : Exception
{
    public ObexProtocolException(string message) : base(message) { }
}

/// <summary>
/// Minimal OBEX Object Push client. It speaks the OBEX wire protocol over any stream;
/// on Windows Bluetooth the stream is an RFCOMM socket connected to the Object Push
/// service (00001105-0000-1000-8000-00805F9B34FB).
/// </summary>
internal sealed class ObexClient : IDisposable
{
    private const byte OpConnect = 0x80;
    private const byte OpDisconnect = 0x81;
    private const byte OpPut = 0x02;
    private const byte OpPutFinal = 0x82;

    private const byte ResponseContinue = 0x90;

    private const int ClientMaxPacket = 0xFFFF;
    private const int PreferredChunkSize = 32 * 1024;

    private readonly Stream _stream;
    private int _maxPacketSize = ClientMaxPacket;
    private byte[] _connectionHeader = [];
    private bool _connected;
    private bool _disposed;

    public ObexClient(Stream stream)
    {
        _stream = stream ?? throw new ArgumentNullException(nameof(stream));
    }

    public bool IsConnected => _connected;

    /// <summary>Opens an OBEX session. OPP connections carry no Target header.</summary>
    public void Connect(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        if (_connected) return;
        cancellationToken.ThrowIfCancellationRequested();

        // CONNECT: version 1.0, no flags, maximum packet length 65535.
        byte[] request =
        [
            OpConnect, 0x00, 0x07,
            0x10, 0x00,
            0xFF, 0xFF,
        ];
        SendPacket(request, cancellationToken);

        var response = ReadResponse(cancellationToken);
        if (!IsSuccess(response[0]))
            throw new ObexException(response[0]);

        if (response.Length < 7)
            throw new ObexProtocolException("The device sent an incomplete OBEX Connect response.");

        int deviceMax = (response[5] << 8) | response[6];
        // The OBEX minimum is 255 bytes; treat smaller values as the minimum instead of trusting them.
        _maxPacketSize = deviceMax >= 255 ? Math.Min(deviceMax, ClientMaxPacket) : 255;
        SetConnectionHeader(ExtractConnectionId(response, 7));
        _connected = true;
    }

    /// <summary>
    /// Sends one file as an OBEX object. The stream is read in bounded chunks and never
    /// loaded into memory as a whole. <paramref name="onBytesSent"/> fires after each chunk
    /// is accepted by the device.
    /// </summary>
    public void PutFile(string fileName, Stream content, long length, Action<int>? onBytesSent = null,
                        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        if (!_connected) throw new InvalidOperationException("The OBEX session is not connected.");
        if (content is null) throw new ArgumentNullException(nameof(content));
        if (length < 0) throw new ArgumentOutOfRangeException(nameof(length));
        if (length > uint.MaxValue) throw new ArgumentOutOfRangeException(nameof(length), "OBEX cannot describe files larger than 4 GB.");
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(fileName)) fileName = "file";
        fileName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(fileName)) fileName = "file";

        // First request also carries name, MIME type and total size.
        var firstHeaders = new List<byte>(_connectionHeader);
        AppendUnicodeHeader(firstHeaders, 0x01, fileName);          // Name
        AppendByteHeader(firstHeaders, 0x42, GuessContentType(fileName)); // Type
        AppendInt32Header(firstHeaders, 0xC3, (uint)length);        // Length
        byte[] firstHeaderBytes = [.. firstHeaders];
        byte[] followUpHeaders = _connectionHeader;

        if (length == 0)
        {
            if (3 + firstHeaderBytes.Length > _maxPacketSize)
                throw new InvalidOperationException("The file name is too long for the device's OBEX packet size.");

            if (3 + firstHeaderBytes.Length + 3 > _maxPacketSize)
            {
                // Send the headers first and finish with an empty End-of-Body request.
                SendHeaderOnlyPut(firstHeaderBytes, cancellationToken);
                SendFinalEmptyObject(followUpHeaders, cancellationToken);
                return;
            }

            SendFinalEmptyObject(firstHeaderBytes, cancellationToken);
            return;
        }

        // Normally name/type/length travel with the first body chunk. On devices with a very small
        // maximum packet size, send the headers in their own PUT first so no packet exceeds the limit.
        bool includeFirstHeaders = true;
        if (3 + firstHeaderBytes.Length + 3 >= _maxPacketSize)
        {
            if (3 + firstHeaderBytes.Length > _maxPacketSize)
                throw new InvalidOperationException("The file name is too long for the device's OBEX packet size.");
            SendHeaderOnlyPut(firstHeaderBytes, cancellationToken);
            includeFirstHeaders = false;
        }

        int bufferSize = Math.Min(PreferredChunkSize, (int)Math.Min(length, int.MaxValue));
        var buffer = new byte[Math.Max(1, bufferSize)];
        long remaining = length;
        bool first = includeFirstHeaders;

        while (remaining > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var metadata = first ? firstHeaderBytes : followUpHeaders;
            // Leave room for the 3-byte packet header, the metadata headers and the 3-byte body header.
            int overhead = 3 + metadata.Length + 3;
            int bodyCapacity = Math.Min(PreferredChunkSize, _maxPacketSize - overhead);
            if (bodyCapacity < 1)
                throw new InvalidOperationException("The file name is too long for the device's OBEX packet size.");
            int toRead = (int)Math.Min(remaining, bodyCapacity);

            int read = ReadAtMost(content, buffer, toRead);
            if (read < toRead)
                throw new EndOfStreamException("The file ended before the expected number of bytes could be read.");

            remaining -= read;
            bool final = remaining == 0;
            byte opcode = final ? OpPutFinal : OpPut;
            byte bodyHeader = final ? (byte)0x49 : (byte)0x48; // EndOfBody / Body

            var packet = BuildPutPacket(opcode, metadata, bodyHeader, buffer, 0, read);
            SendPacket(packet, cancellationToken);
            var response = ReadResponse(cancellationToken);
            if (IsSuccess(response[0]))
            {
                if (!final)
                    throw new ObexProtocolException("The device reported success before the whole file was sent.");
            }
            else if (final || response[0] != ResponseContinue)
            {
                throw new ObexException(response[0]);
            }

            onBytesSent?.Invoke(read);
            first = false;
        }
    }

    /// <summary>Ends the OBEX session cleanly. Never throws; safe to call after a failed session.</summary>
    public void Disconnect()
    {
        if (_disposed || !_connected) return;
        _connected = false;
        try
        {
            int length = 3 + _connectionHeader.Length;
            var packet = new byte[length];
            packet[0] = OpDisconnect;
            packet[1] = (byte)(length >> 8);
            packet[2] = (byte)length;
            if (_connectionHeader.Length > 0)
                Buffer.BlockCopy(_connectionHeader, 0, packet, 3, _connectionHeader.Length);
            SendPacket(packet);
            ReadResponse(); // status is irrelevant: the session is ending either way
        }
        catch
        {
            // Closing the transport is enough if the device already went away.
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _connected = false;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(ObexClient));
    }

    private void SendHeaderOnlyPut(byte[] headers, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        int total = 3 + headers.Length;
        var packet = new byte[total];
        packet[0] = OpPut;
        packet[1] = (byte)(total >> 8);
        packet[2] = (byte)total;
        Buffer.BlockCopy(headers, 0, packet, 3, headers.Length);
        SendPacket(packet, cancellationToken);
        var response = ReadResponse(cancellationToken);
        if (response[0] == ResponseContinue) return;
        if (IsSuccess(response[0]))
            throw new ObexProtocolException("The device reported success before the whole file was sent.");
        throw new ObexException(response[0]);
    }

    private void SendFinalEmptyObject(byte[] headers, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Some servers expect an (empty) End-of-Body header even for an empty object.
        var packet = BuildPutPacket(OpPutFinal, headers, 0x49, [], 0, 0);
        SendPacket(packet, cancellationToken);
        var response = ReadResponse(cancellationToken);
        if (!IsSuccess(response[0]))
            throw new ObexException(response[0]);
    }

    private void SendPacket(byte[] packet, CancellationToken cancellationToken = default)
    {
        if (packet.Length < 3 || packet.Length > 0xFFFF)
            throw new ObexProtocolException("OBEX packet length is out of range.");
        cancellationToken.ThrowIfCancellationRequested();
        _stream.Write(packet, 0, packet.Length);
        _stream.Flush();
    }

    private byte[] ReadResponse(CancellationToken cancellationToken = default)
    {
        var head = new byte[3];
        ReadExactly(head, cancellationToken);
        int length = (head[1] << 8) | head[2];
        if (length < 3)
            throw new ObexProtocolException("The device sent an invalid OBEX packet length.");
        var packet = new byte[length];
        packet[0] = head[0];
        packet[1] = head[1];
        packet[2] = head[2];
        if (length > 3)
            ReadExactly(packet.AsSpan(3), cancellationToken);
        if ((packet[0] & 0x80) == 0)
            throw new ObexProtocolException("The device sent a request where a response was expected.");
        return packet;
    }

    private void ReadExactly(Span<byte> buffer, CancellationToken cancellationToken = default)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int read = _stream.Read(buffer[offset..]);
            if (read <= 0)
                throw new EndOfStreamException("The Bluetooth device closed the connection.");
            offset += read;
        }
    }

    private static int ReadAtMost(Stream source, byte[] buffer, int count)
    {
        int offset = 0;
        while (offset < count)
        {
            int read = source.Read(buffer, offset, count - offset);
            if (read <= 0) break;
            offset += read;
        }
        return offset;
    }

    private void SetConnectionHeader(byte[]? connectionId)
    {
        _connectionHeader = connectionId is { Length: 4 }
            ? [0xCB, connectionId[0], connectionId[1], connectionId[2], connectionId[3]]
            : [];
    }

    private static byte[]? ExtractConnectionId(byte[] packet, int start)
    {
        int pos = start;
        while (pos < packet.Length)
        {
            byte hi = packet[pos];
            switch (hi & 0xC0)
            {
                case 0x00:
                case 0x40:
                    if (pos + 3 > packet.Length) return null;
                    int headerLength = (packet[pos + 1] << 8) | packet[pos + 2];
                    if (headerLength < 3) return null;
                    pos += headerLength;
                    break;
                default:
                    int fixedLength = (hi & 0xC0) == 0x80 ? 2 : 5;
                    if (pos + fixedLength > packet.Length) return null;
                    if (hi == 0xCB && fixedLength == 5)
                        return packet[(pos + 1)..(pos + 5)];
                    pos += fixedLength;
                    break;
            }
        }
        return null;
    }

    private static byte[] BuildPutPacket(byte opcode, byte[] headers, byte bodyHeaderId, byte[] body, int bodyOffset, int bodyCount)
    {
        int total = 3 + headers.Length + 3 + bodyCount;
        if (total > 0xFFFF)
            throw new ObexProtocolException("OBEX packet exceeds the maximum packet length.");
        var packet = new byte[total];
        packet[0] = opcode;
        packet[1] = (byte)(total >> 8);
        packet[2] = (byte)total;
        if (headers.Length > 0)
            Buffer.BlockCopy(headers, 0, packet, 3, headers.Length);
        int pos = 3 + headers.Length;
        int bodyHeaderLength = 3 + bodyCount;
        packet[pos] = bodyHeaderId;
        packet[pos + 1] = (byte)(bodyHeaderLength >> 8);
        packet[pos + 2] = (byte)bodyHeaderLength;
        if (bodyCount > 0)
            Buffer.BlockCopy(body, bodyOffset, packet, pos + 3, bodyCount);
        return packet;
    }

    private static void AppendUnicodeHeader(List<byte> target, byte id, string value)
    {
        byte[] text = Encoding.BigEndianUnicode.GetBytes(value);
        int length = 3 + text.Length + 2; // header id + length + UTF-16BE text + NUL
        if (length > 0xFFFF) throw new ArgumentException("OBEX header is too long.", nameof(value));
        target.Add(id);
        target.Add((byte)(length >> 8));
        target.Add((byte)length);
        target.AddRange(text);
        target.Add(0x00);
        target.Add(0x00);
    }

    private static void AppendByteHeader(List<byte> target, byte id, string ascii)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(ascii);
        int length = 3 + bytes.Length + 1; // null-terminated byte sequence
        if (length > 0xFFFF) return;
        target.Add(id);
        target.Add((byte)(length >> 8));
        target.Add((byte)length);
        target.AddRange(bytes);
        target.Add(0x00);
    }

    private static void AppendInt32Header(List<byte> target, byte id, uint value)
    {
        // A 4-byte quantity header has no separate length field: id followed by 4 bytes.
        target.Add(id);
        target.Add((byte)(value >> 24));
        target.Add((byte)(value >> 16));
        target.Add((byte)(value >> 8));
        target.Add((byte)value);
    }

    private static bool IsSuccess(byte responseCode) => (responseCode & 0xF0) == 0xA0;

    private static string GuessContentType(string fileName)
    {
        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".heic" => "image/heic",
            ".pdf" => "application/pdf",
            ".txt" => "text/plain",
            ".csv" => "text/csv",
            ".html" or ".htm" => "text/html",
            ".json" => "application/json",
            ".xml" => "application/xml",
            ".zip" => "application/zip",
            ".mp3" => "audio/mpeg",
            ".m4a" => "audio/mp4",
            ".wav" => "audio/wav",
            ".aac" => "audio/aac",
            ".ogg" or ".oga" => "audio/ogg",
            ".flac" => "audio/flac",
            ".mp4" => "video/mp4",
            ".m4v" => "video/mp4",
            ".mov" => "video/quicktime",
            ".mkv" => "video/x-matroska",
            ".avi" => "video/x-msvideo",
            ".3gp" => "video/3gpp",
            ".webm" => "video/webm",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".ppt" => "application/vnd.ms-powerpoint",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".apk" => "application/vnd.android.package-archive",
            ".vcf" => "text/x-vcard",
            ".ics" => "text/calendar",
            _ => "application/octet-stream",
        };
    }
}
