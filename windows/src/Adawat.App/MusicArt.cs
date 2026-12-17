using System.IO;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Adawat.App;

/// <summary>
/// Cover art for the music window. Embedded pictures are read directly from the file (ID3 APIC in
/// MP3, PICTURE in FLAC, covr in MP4/M4A) with a folder image (cover.jpg, folder.png, …) as the
/// fallback. That keeps the feature inside the standard libraries the offline build already has.
/// </summary>
public static class MusicArt
{
    private const int MaxArtBytes = 16 * 1024 * 1024;
    private const int MaxCachedArt = 64;

    private static readonly string[] CoverNames = ["cover", "folder", "front", "album", "albumart", "artwork", "thumb"];
    private static readonly string[] CoverExtensions = [".jpg", ".jpeg", ".png", ".bmp", ".gif"];
    private static readonly Dictionary<string, ImageSource> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object Gate = new();

    /// <summary>The cover for a track, or null when the file and its folder carry none.</summary>
    public static ImageSource? For(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;

        string key;
        try
        {
            key = path + "|" + File.GetLastWriteTimeUtc(path).Ticks;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }

        lock (Gate)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
        }

        ImageSource? art = null;
        try
        {
            var embedded = Embedded(path);
            if (embedded is not null) art = Decode(embedded);
            art ??= FolderCover(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            art = null;
        }

        // Missing art is retried on the next track change; a cover added later then appears without
        // a restart, while a decoded image is cached for the life of the file.
        if (art is not null)
        {
            lock (Gate)
            {
                // A 192 px cover is about 150 KB in memory; keep the cache bounded for long queues.
                if (Cache.Count >= MaxCachedArt) Cache.Clear();
                Cache[key] = art;
            }
        }
        return art;
    }

    private static byte[]? Embedded(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".mp3" or ".aac" => Id3(path),
        ".flac" => Flac(path),
        ".m4a" or ".mp4" or ".m4v" or ".mov" => Mp4(path),
        _ => null,
    };

    // ---- ID3v2 (MP3) ----------------------------------------------------------------------

    private static byte[]? Id3(string path)
    {
        using var stream = Open(path);
        var header = new byte[10];
        if (!Read(stream, header, 10) || header[0] != 'I' || header[1] != 'D' || header[2] != '3') return null;

        var version = header[3];
        var flags = header[5];
        var size = SyncSafe(header, 6);
        if (size <= 0 || size > MaxArtBytes) return null;

        var tag = new byte[size];
        if (!Read(stream, tag, size)) return null;
        if ((flags & 0x80) != 0) tag = Deunsync(tag);

        var pos = 0;
        if ((flags & 0x40) != 0)
        {
            // v2.4 counts the size field itself; v2.3 does not.
            pos = version == 4 ? SyncSafe(tag, 0) : 4 + (int)BigEndian(tag, 0);
        }

        while (version >= 3 && pos + 10 <= tag.Length)
        {
            var id = Encoding.ASCII.GetString(tag, pos, 4);
            if (id[0] == '\0') break;
            var frameSize = version == 4 ? SyncSafe(tag, pos + 4) : (int)BigEndian(tag, pos + 4);
            var frameStart = pos + 10;
            if (frameSize <= 0 || frameStart + frameSize > tag.Length) break;
            if (id == "APIC") return Picture(tag, frameStart, frameSize);
            pos = frameStart + frameSize;
        }
        return null;
    }

    private static byte[]? Picture(byte[] data, int start, int length)
    {
        var end = Math.Min(data.Length, start + length);
        var pos = start;
        if (pos >= end) return null;

        var encoding = data[pos++];
        var mimeEnd = IndexOf(data, 0, pos, end);
        if (mimeEnd < 0) return null;
        pos = mimeEnd + 1;
        if (pos >= end) return null;
        pos++; // picture type

        if (encoding is 1 or 2)
        {
            // UTF-16 descriptions end with two zero bytes on an even boundary.
            var found = false;
            while (pos + 1 < end)
            {
                if (data[pos] == 0 && data[pos + 1] == 0) { pos += 2; found = true; break; }
                pos += 2;
            }
            if (!found) return null;
        }
        else
        {
            var descEnd = IndexOf(data, 0, pos, end);
            if (descEnd < 0) return null;
            pos = descEnd + 1;
        }

        if (pos >= end) return null;
        var image = new byte[end - pos];
        Buffer.BlockCopy(data, pos, image, 0, image.Length);
        return image;
    }

    /// <summary>Reverses ID3 unsynchronisation: an inserted 0x00 follows every 0xFF.</summary>
    private static byte[] Deunsync(byte[] data)
    {
        var output = new List<byte>(data.Length);
        for (var i = 0; i < data.Length; i++)
        {
            output.Add(data[i]);
            if (data[i] == 0xFF && i + 1 < data.Length && data[i + 1] == 0x00) i++;
        }
        return [.. output];
    }

    // ---- FLAC -----------------------------------------------------------------------------

    private static byte[]? Flac(string path)
    {
        using var stream = Open(path);
        var head = new byte[4];
        if (!Read(stream, head, 4) || Encoding.ASCII.GetString(head) != "fLaC") return null;

        byte[]? fallback = null;
        while (true)
        {
            if (!Read(stream, head, 4)) break;
            var last = (head[0] & 0x80) != 0;
            var type = head[0] & 0x7F;
            var length = (head[1] << 16) | (head[2] << 8) | head[3];

            if (type == 6 && length > 0 && length <= MaxArtBytes)
            {
                var block = new byte[length];
                if (!Read(stream, block, length)) break;
                var picture = FlacPicture(block);
                if (picture is not null)
                {
                    // Front cover (type 3) wins over an artist photo or a back cover.
                    if (BigEndian(block, 0) == 3) return picture;
                    fallback ??= picture;
                }
            }
            else if (length > 0)
            {
                if (stream.Position + length > stream.Length) break;
                stream.Seek(length, SeekOrigin.Current);
            }

            if (last) break;
        }
        return fallback;
    }

    private static byte[]? FlacPicture(byte[] block)
    {
        var pos = 0;
        if (block.Length < 32) return null;
        pos += 4; // picture type
        var mimeLength = (int)BigEndian(block, pos);
        pos += 4;
        if (mimeLength < 0 || pos + mimeLength > block.Length) return null;
        pos += mimeLength;
        var descriptionLength = (int)BigEndian(block, pos);
        pos += 4;
        if (descriptionLength < 0 || pos + descriptionLength > block.Length) return null;
        pos += descriptionLength;
        pos += 16; // width, height, depth, colours
        if (pos + 4 > block.Length) return null;
        var dataLength = (int)BigEndian(block, pos);
        pos += 4;
        if (dataLength <= 0 || dataLength > MaxArtBytes || pos + dataLength > block.Length) return null;

        var image = new byte[dataLength];
        Buffer.BlockCopy(block, pos, image, 0, dataLength);
        return image;
    }

    // ---- MP4 / M4A (covr) -----------------------------------------------------------------

    private static byte[]? Mp4(string path)
    {
        using var stream = Open(path);
        return Mp4Box(stream, 0, stream.Length, 0);
    }

    private static byte[]? Mp4Box(Stream stream, long start, long end, int depth)
    {
        if (depth > 8 || end - start < 8) return null;

        var head = new byte[16];
        var pos = start;
        while (pos + 8 <= end)
        {
            stream.Position = pos;
            if (!Read(stream, head, 8)) return null;

            long size = BigEndian(head, 0);
            var type = Encoding.ASCII.GetString(head, 4, 4);
            long header = 8;
            if (size == 1)
            {
                if (!Read(stream, head, 8)) return null;
                size = BigEndian64(head, 0);
                header = 16;
            }
            else if (size == 0)
            {
                size = end - pos;
            }

            if (size < header || pos + size > end) return null;

            if (type == "meta")
            {
                // meta is a full box: version and flags come before its children.
                var found = Mp4Box(stream, pos + header + 4, pos + size, depth + 1);
                if (found is not null) return found;
            }
            else if (type is "moov" or "udta" or "ilst" or "trak" or "mdia" or "minf" or "stbl")
            {
                var found = Mp4Box(stream, pos + header, pos + size, depth + 1);
                if (found is not null) return found;
            }
            else if (type == "covr")
            {
                var found = Mp4Cover(stream, pos + header, pos + size);
                if (found is not null) return found;
            }

            pos += size;
        }
        return null;
    }

    private static byte[]? Mp4Cover(Stream stream, long start, long end)
    {
        var head = new byte[8];
        var pos = start;
        while (pos + 8 <= end)
        {
            stream.Position = pos;
            if (!Read(stream, head, 8)) return null;
            long size = BigEndian(head, 0);
            var type = Encoding.ASCII.GetString(head, 4, 4);
            if (size < 8 || pos + size > end) return null;

            if (type == "data")
            {
                // data is a full box: type/flags then locale, then the image bytes.
                var payload = size - 16;
                if (payload <= 0 || payload > MaxArtBytes) return null;
                var image = new byte[payload];
                stream.Position = pos + 16;
                return Read(stream, image, image.Length) ? image : null;
            }
            pos += size;
        }
        return null;
    }

    // ---- folder fallback ------------------------------------------------------------------

    private static ImageSource? FolderCover(string path)
    {
        var folder = Path.GetDirectoryName(path);
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return null;

        string? best = null;
        try
        {
            foreach (var file in Directory.EnumerateFiles(folder))
            {
                if (!CoverExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)) continue;
                var name = Path.GetFileNameWithoutExtension(file);
                if (Rank(name) == int.MaxValue) continue;
                if (best is null || Rank(name) < Rank(Path.GetFileNameWithoutExtension(best))) best = file;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        if (best is null) return null;
        try
        {
            return Decode(File.ReadAllBytes(best));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    private static int Rank(string name)
    {
        var index = Array.FindIndex(CoverNames, candidate => string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase));
        return index < 0 ? int.MaxValue : index;
    }

    // ---- helpers --------------------------------------------------------------------------

    private static ImageSource? Decode(byte[] bytes)
    {
        if (bytes.Length < 16 || bytes.Length > MaxArtBytes) return null;
        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            // The window draws it around 76 dip; 192 px stays sharp on high-DPI screens.
            image.DecodePixelWidth = 192;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is NotSupportedException or ArgumentException or FileFormatException or IOException)
        {
            return null;
        }
    }

    private static FileStream Open(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    private static bool Read(Stream stream, byte[] buffer, int count)
    {
        var read = 0;
        while (read < count)
        {
            var got = stream.Read(buffer, read, count - read);
            if (got <= 0) return false;
            read += got;
        }
        return true;
    }

    private static int IndexOf(byte[] data, byte value, int start, int end)
    {
        for (var i = start; i < end; i++)
        {
            if (data[i] == value) return i;
        }
        return -1;
    }

    private static int SyncSafe(byte[] data, int offset) =>
        ((data[offset] & 0x7F) << 21) |
        ((data[offset + 1] & 0x7F) << 14) |
        ((data[offset + 2] & 0x7F) << 7) |
        (data[offset + 3] & 0x7F);

    private static long BigEndian(byte[] data, int offset) =>
        ((long)data[offset] << 24) |
        ((long)data[offset + 1] << 16) |
        ((long)data[offset + 2] << 8) |
        data[offset + 3];

    private static long BigEndian64(byte[] data, int offset) =>
        (BigEndian(data, offset) << 32) | BigEndian(data, offset + 4);
}
