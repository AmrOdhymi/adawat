using System.Buffers.Binary;
using System.Text;
using Adawat.Core.Media;

namespace Adawat.Core;

/// <summary>Reads ISO 9660 disc images (with Joliet and Rock Ridge names) and writes new ISO 9660 + Joliet + Rock Ridge images.</summary>
public static class Iso9660
{
    private const int SectorSize = 2048;

    public static void Create(IReadOnlyList<string> items, string output, OperationContext context)
    {
        try
        {
            CreateCore(items, output, context);
        }
        catch
        {
            try { if (File.Exists(output)) File.Delete(output); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }

    private sealed class CatalogNode
    {
        public string Name = "";
        public string SourcePath = "";
        public bool IsDirectory;
        public long Size;
        public DateTime Time;
        public CatalogNode? Parent;
        public List<CatalogNode> Children = [];
        public string PrimaryName = "";
        public string JolietName = "";
        public int PrimaryExtent;
        public int PrimaryLength;
        public int JolietExtent;
        public int JolietLength;
        public int Extent;
        public int ContinuationExtent;
        public int ContinuationLength;
        public bool HasContinuation;
        public uint Inode;
    }

    private static void CreateCore(IReadOnlyList<string> items, string output, OperationContext context)
    {
        context.Cancellation.ThrowIfCancellationRequested();
        if (items.Count == 0) throw new AdawatException("Nothing to pack.");
        var root = new CatalogNode { Name = "", IsDirectory = true, Time = DateTime.Now };
        foreach (var item in items)
        {
            context.Cancellation.ThrowIfCancellationRequested();
            var path = item.TrimEnd('\\', '/');
            var name = Path.GetFileName(path);
            if (string.IsNullOrEmpty(name)) throw new AdawatException($"Cannot pack {item}.");
            var child = BuildNode(item, name, context);
            child.Parent = root;
            UniqueTreeName(root, child);
            root.Children.Add(child);
        }

        AssignNames(root, context);

        var primaryOrder = OrderDirectories(root, false);
        var jolietOrder = OrderDirectories(root, true);
        foreach (var node in primaryOrder.Nodes)
        {
            node.PrimaryLength = MeasureDirectory(node, false);
            if (node.PrimaryLength > int.MaxValue) throw new AdawatException("The ISO image is too large.");
        }
        foreach (var node in jolietOrder.Nodes)
        {
            node.JolietLength = MeasureDirectory(node, true);
            if (node.JolietLength > int.MaxValue) throw new AdawatException("The ISO image is too large.");
        }

        var next = 19;
        var primaryTableSize = PathTableLength(root, false);
        var primaryTableL = next;
        next += Sectors(primaryTableSize);
        var primaryTableM = next;
        next += Sectors(primaryTableSize);
        var jolietTableSize = PathTableLength(root, true);
        var jolietTableL = next;
        next += Sectors(jolietTableSize);
        var jolietTableM = next;
        next += Sectors(jolietTableSize);

        foreach (var node in primaryOrder.Nodes)
        {
            node.PrimaryExtent = next;
            next += Sectors(node.PrimaryLength);
        }
        foreach (var node in jolietOrder.Nodes)
        {
            node.JolietExtent = next;
            next += Sectors(node.JolietLength);
        }
        foreach (var node in primaryOrder.Nodes)
        {
            foreach (var child in node.Children)
            {
                if (!NeedsContinuation(child)) continue;
                child.HasContinuation = true;
                child.ContinuationLength = NmLength(child.Name);
                child.ContinuationExtent = next;
                next += Sectors(child.ContinuationLength);
            }
        }

        var files = new List<CatalogNode>();
        CollectFiles(root, files);
        foreach (var file in files)
        {
            context.Cancellation.ThrowIfCancellationRequested();
            if (file.Size > uint.MaxValue) throw new AdawatException("Files larger than 4 GB cannot be packed into an ISO image.");
            file.Extent = next;
            var sectors = Sectors(file.Size);
            if ((long)next + sectors > int.MaxValue) throw new AdawatException("The ISO image is too large.");
            next += sectors;
        }
        uint inode = 1;
        foreach (var node in primaryOrder.Nodes) node.Inode = inode++;
        foreach (var file in files) file.Inode = inode++;

        var totalSectors = next;
        var now = DateTime.Now;
        var primaryPath = BuildPathTable(root, false, false, next: primaryOrder);
        var primaryPathM = BuildPathTable(root, false, true, next: primaryOrder);
        var jolietPath = BuildPathTable(root, true, false, next: jolietOrder);
        var jolietPathM = BuildPathTable(root, true, true, next: jolietOrder);

        using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        stream.SetLength((long)totalSectors * SectorSize);

        WriteAt(stream, 16L * SectorSize, BuildVolumeDescriptor(1, totalSectors, primaryTableSize, primaryTableL, primaryTableM,
            root, false, now));
        WriteAt(stream, 17L * SectorSize, BuildVolumeDescriptor(2, totalSectors, jolietTableSize, jolietTableL, jolietTableM,
            root, true, now));
        var terminator = new byte[SectorSize];
        terminator[0] = 255;
        Encoding.ASCII.GetBytes("CD001", terminator.AsSpan(1, 5));
        terminator[6] = 1;
        WriteAt(stream, 18L * SectorSize, terminator);

        WriteAt(stream, (long)primaryTableL * SectorSize, primaryPath);
        WriteAt(stream, (long)primaryTableM * SectorSize, primaryPathM);
        WriteAt(stream, (long)jolietTableL * SectorSize, jolietPath);
        WriteAt(stream, (long)jolietTableM * SectorSize, jolietPathM);

        foreach (var node in primaryOrder.Nodes)
        {
            context.Cancellation.ThrowIfCancellationRequested();
            var directory = BuildDirectory(node, false, node.PrimaryLength);
            WriteAt(stream, (long)node.PrimaryExtent * SectorSize, directory);
        }
        foreach (var node in jolietOrder.Nodes)
        {
            context.Cancellation.ThrowIfCancellationRequested();
            var directory = BuildDirectory(node, true, node.JolietLength);
            WriteAt(stream, (long)node.JolietExtent * SectorSize, directory);
        }
        foreach (var node in primaryOrder.Nodes)
        {
            foreach (var child in node.Children)
            {
                if (!child.HasContinuation) continue;
                var content = NmEntries(child.Name);
                Array.Resize(ref content, Sectors(child.ContinuationLength) * SectorSize);
                WriteAt(stream, (long)child.ContinuationExtent * SectorSize, content);
            }
        }

        long totalBytes = 0;
        foreach (var file in files) totalBytes += file.Size;
        long done = 0;
        var buffer = new byte[81920];
        foreach (var file in files)
        {
            context.Cancellation.ThrowIfCancellationRequested();
            context.Report($"Packing {file.Name}");
            stream.Position = (long)file.Extent * SectorSize;
            if (file.Size == 0)
            {
                context.Progress(totalBytes == 0 ? 1 : (double)done / totalBytes);
                continue;
            }
            using var input = new FileStream(file.SourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            long remaining = file.Size;
            while (remaining > 0)
            {
                context.Cancellation.ThrowIfCancellationRequested();
                var read = input.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
                if (read <= 0) break;
                stream.Write(buffer, 0, read);
                remaining -= read;
                done += read;
                context.Progress(totalBytes == 0 ? 1 : (double)done / totalBytes);
            }
        }
        stream.Flush();
        context.Progress(1);
    }

    private static CatalogNode BuildNode(string path, string name, OperationContext context)
    {
        context.Cancellation.ThrowIfCancellationRequested();
        if (Directory.Exists(path))
        {
            var node = new CatalogNode
            {
                Name = name, SourcePath = path, IsDirectory = true, Time = Directory.GetLastWriteTime(path),
            };
            foreach (var childPath in Directory.EnumerateFileSystemEntries(path))
            {
                context.Cancellation.ThrowIfCancellationRequested();
                var childName = Path.GetFileName(childPath.TrimEnd('\\', '/'));
                if (string.IsNullOrEmpty(childName)) continue;
                var child = BuildNode(childPath, childName, context);
                child.Parent = node;
                node.Children.Add(child);
            }
            return node;
        }
        if (File.Exists(path))
        {
            var info = new FileInfo(path);
            return new CatalogNode { Name = name, SourcePath = path, Size = info.Length, Time = info.LastWriteTime };
        }
        throw new AdawatException($"File not found: {path}");
    }

    private static void UniqueTreeName(CatalogNode parent, CatalogNode child)
    {
        var used = new HashSet<string>(parent.Children.Select(c => c.Name), StringComparer.OrdinalIgnoreCase);
        if (!used.Contains(child.Name)) return;
        var extension = child.IsDirectory ? "" : Path.GetExtension(child.Name);
        var stem = extension.Length > 0 && extension.Length < child.Name.Length ? child.Name[..^extension.Length] : child.Name;
        for (var index = 2; ; index++)
        {
            var candidate = $"{stem} ({index}){extension}";
            if (used.Contains(candidate)) continue;
            child.Name = candidate;
            return;
        }
    }

    private static void AssignNames(CatalogNode root, OperationContext context)
    {
        foreach (var directory in WalkDirectories(root))
        {
            context.Cancellation.ThrowIfCancellationRequested();
            var primaryUsed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var jolietUsed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var child in directory.Children)
            {
                child.PrimaryName = MakePrimaryName(child, primaryUsed);
                child.JolietName = MakeJolietName(child, jolietUsed);
            }
        }
    }

    private static IEnumerable<CatalogNode> WalkDirectories(CatalogNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            if (child.IsDirectory)
                foreach (var nested in WalkDirectories(child))
                    yield return nested;
    }

    private static string MakePrimaryName(CatalogNode node, HashSet<string> used)
    {
        var raw = node.Name.ToUpperInvariant();
        string stem;
        var extension = "";
        if (!node.IsDirectory)
        {
            var dot = raw.LastIndexOf('.');
            if (dot > 0 && dot < raw.Length - 1)
            {
                stem = raw[..dot];
                extension = raw[(dot + 1)..];
            }
            else
            {
                stem = raw;
            }
        }
        else
        {
            stem = raw;
        }
        stem = new string(stem.Select(ToDChar).ToArray());
        extension = new string(extension.Select(ToDChar).ToArray());
        if (stem.Length == 0) stem = node.IsDirectory ? "DIR" : "FILE";
        if (stem.Length > 8) stem = stem[..8];
        if (extension.Length > 3) extension = extension[..3];
        string Make(string baseName)
        {
            if (node.IsDirectory) return baseName;
            return baseName + "." + extension + ";1";
        }
        var candidate = Make(stem);
        if (used.Add(candidate)) return candidate;
        for (var index = 1; ; index++)
        {
            var suffix = index.ToString();
            var room = Math.Max(1, 8 - suffix.Length);
            var shortened = stem.Length > room ? stem[..room] : stem;
            candidate = Make(shortened + suffix);
            if (used.Add(candidate)) return candidate;
        }
    }

    private static char ToDChar(char value) =>
        value is >= 'A' and <= 'Z' or >= '0' and <= '9' or '_' ? value : '_';

    private static string MakeJolietName(CatalogNode node, HashSet<string> used)
    {
        var raw = SanitizeJolietName(node.Name);
        if (raw.Length == 0) raw = node.IsDirectory ? "DIR" : "FILE";
        var max = node.IsDirectory ? 64 : 60;
        string stem;
        var extension = "";
        if (!node.IsDirectory)
        {
            var dot = raw.LastIndexOf('.');
            if (dot > 0 && dot < raw.Length - 1 && raw.Length - dot <= 17)
            {
                stem = raw[..dot];
                extension = raw[dot..];
            }
            else
            {
                stem = raw;
            }
        }
        else
        {
            stem = raw;
        }
        string Fit(string baseName, string suffix) => Truncate(baseName, Math.Max(1, max - extension.Length - suffix.Length)) + suffix + extension;
        var candidate = Fit(stem, "");
        if (candidate.Length > max) candidate = Truncate(candidate, max);
        if (used.Add(candidate)) return candidate + (node.IsDirectory ? "" : ";1");
        for (var index = 2; ; index++)
        {
            candidate = Fit(stem, $"~{index}");
            if (candidate.Length > max) candidate = Truncate(candidate, max);
            if (!used.Add(candidate)) continue;
            return candidate + (node.IsDirectory ? "" : ";1");
        }
    }

    private static string SanitizeJolietName(string name)
    {
        var builder = new StringBuilder(name.Length);
        foreach (var value in name)
        {
            builder.Append(value < 0x20 || value is '<' or '>' or ':' or '"' or '/' or '\\' or '|' or '?' or '*' or ';' ? '_' : value);
        }
        return builder.ToString().TrimEnd(' ', '.');
    }

    private static string Truncate(string value, int max)
    {
        if (value.Length <= max) return value;
        if (max <= 0) return "";
        var length = max;
        if (char.IsHighSurrogate(value[length - 1])) length--;
        return value[..length];
    }

    private sealed record DirectoryOrder(List<CatalogNode> Nodes, Dictionary<CatalogNode, int> Parents);

    private static DirectoryOrder OrderDirectories(CatalogNode root, bool joliet)
    {
        var nodes = new List<CatalogNode> { root };
        var parents = new Dictionary<CatalogNode, int> { [root] = 1 };
        for (var index = 0; index < nodes.Count; index++)
        {
            var node = nodes[index];
            foreach (var child in node.Children.Where(c => c.IsDirectory)
                         .OrderBy(c => joliet ? c.JolietName : c.PrimaryName, StringComparer.Ordinal))
            {
                parents[child] = index + 1;
                nodes.Add(child);
            }
        }
        return new DirectoryOrder(nodes, parents);
    }

    private static int PathTableLength(CatalogNode root, bool joliet)
    {
        var order = OrderDirectories(root, joliet);
        var total = 0;
        foreach (var node in order.Nodes)
        {
            var idLength = ReferenceEquals(node, root) ? 1 : (joliet ? node.JolietName.Length * 2 : node.PrimaryName.Length);
            total += 8 + idLength + (idLength % 2);
        }
        return total;
    }

    private static byte[] BuildPathTable(CatalogNode root, bool joliet, bool bigEndian, DirectoryOrder next)
    {
        using var stream = new MemoryStream();
        foreach (var node in next.Nodes)
        {
            byte[] identifier;
            if (ReferenceEquals(node, root)) identifier = [0];
            else identifier = joliet ? Encoding.BigEndianUnicode.GetBytes(node.JolietName) : Encoding.ASCII.GetBytes(node.PrimaryName);
            stream.WriteByte((byte)identifier.Length);
            stream.WriteByte(0);
            WriteStreamNumber(stream, joliet ? (uint)node.JolietExtent : (uint)node.PrimaryExtent, 4, bigEndian);
            WriteStreamNumber(stream, (uint)next.Parents[node], 2, bigEndian);
            stream.Write(identifier);
            if ((identifier.Length & 1) == 1) stream.WriteByte(0);
        }
        return stream.ToArray();
    }

    private const int SuspFixedLength = 5 + 44 + 12;

    private static int BaseRecordLength(int idLength) => 33 + idLength + (idLength % 2 == 0 ? 1 : 0);

    private static int PrimaryBaseLength(CatalogNode node) => BaseRecordLength(Encoding.ASCII.GetByteCount(node.PrimaryName));

    private static byte[] NmEntries(string name)
    {
        var bytes = Encoding.UTF8.GetBytes(name);
        var chunks = Math.Max(1, (bytes.Length + 249) / 250);
        var result = new byte[bytes.Length + chunks * 5];
        var source = 0;
        var target = 0;
        for (var index = 0; index < chunks; index++)
        {
            var count = Math.Min(250, bytes.Length - source);
            result[target] = (byte)'N';
            result[target + 1] = (byte)'M';
            result[target + 2] = (byte)(5 + count);
            result[target + 3] = 1;
            result[target + 4] = (byte)(index < chunks - 1 ? 1 : 0);
            Buffer.BlockCopy(bytes, source, result, target + 5, count);
            source += count;
            target += 5 + count;
        }
        return result;
    }

    private static int NmLength(string name) => NmEntries(name).Length;

    private static bool NeedsContinuation(CatalogNode node) =>
        PrimaryBaseLength(node) + SuspFixedLength + NmLength(node.Name) > 255;

    private static int SuspLength(CatalogNode child) =>
        SuspFixedLength + (NeedsContinuation(child) ? 28 : NmLength(child.Name));

    private static int MeasureDirectory(CatalogNode directory, bool joliet)
    {
        var position = 0;
        if (joliet)
        {
            Measure(1, 0);
            Measure(1, 0);
            foreach (var child in SortedChildren(directory, joliet))
                Measure(IdentifierLength(child, true), 0);
        }
        else
        {
            Measure(1, SuspFixedLength + (directory.Parent == null ? 7 : 0));
            Measure(1, SuspFixedLength);
            foreach (var child in SortedChildren(directory, false))
                Measure(IdentifierLength(child, false), SuspLength(child));
        }
        return RoundUp(position, SectorSize);

        void Measure(int idLength, int suspLength)
        {
            var length = BaseRecordLength(idLength) + suspLength;
            if (length > 255) throw new AdawatException("A file or folder name is too long for an ISO image.");
            var within = position % SectorSize;
            if (within + length > SectorSize) position += SectorSize - within;
            position += length;
        }
    }

    private static int RoundUp(int value, int alignment) =>
        Math.Max(alignment, (value + alignment - 1) / alignment * alignment);

    private static int Sectors(long bytes) => bytes <= 0 ? 0 : (int)((bytes + SectorSize - 1) / SectorSize);

    private static IEnumerable<CatalogNode> SortedChildren(CatalogNode directory, bool joliet) =>
        directory.Children.OrderBy(c => joliet ? c.JolietName : c.PrimaryName, StringComparer.Ordinal);

    private static int IdentifierLength(CatalogNode node, bool joliet) =>
        joliet ? Encoding.BigEndianUnicode.GetByteCount(node.JolietName) : Encoding.ASCII.GetByteCount(node.PrimaryName);

    private static byte[] Identifier(CatalogNode node, bool joliet) =>
        joliet ? Encoding.BigEndianUnicode.GetBytes(node.JolietName) : Encoding.ASCII.GetBytes(node.PrimaryName);

    private static byte[] BuildDirectory(CatalogNode directory, bool joliet, int length)
    {
        var buffer = new byte[length];
        var position = 0;
        AddRecord(directory, [0], joliet, true, false, null);
        AddRecord(directory.Parent ?? directory, [1], joliet, false, true, directory);
        foreach (var child in SortedChildren(directory, joliet))
            AddRecord(child, Identifier(child, joliet), joliet, false, false, directory);
        return buffer;

        void AddRecord(CatalogNode target, byte[] identifier, bool useJoliet, bool isDot, bool isDotDot, CatalogNode? owner)
        {
            var isDirectory = target.IsDirectory;
            var extent = isDirectory ? (useJoliet ? target.JolietExtent : target.PrimaryExtent) : target.Extent;
            long dataLength = isDirectory ? (useJoliet ? target.JolietLength : target.PrimaryLength) : target.Size;
            byte[]? susp = useJoliet ? null
                : isDot ? BuildSelfSusp(target, target.Parent == null)
                : isDotDot ? BuildSelfSusp(target, false)
                : BuildChildSusp(target);
            var record = BuildDirectoryRecord(identifier, isDirectory, extent, (uint)dataLength,
                isDot && owner != null ? owner.Time : target.Time, susp);
            var within = position % SectorSize;
            if (within + record.Length > SectorSize) position += SectorSize - within;
            Buffer.BlockCopy(record, 0, buffer, position, record.Length);
            position += record.Length;
        }
    }

    private static byte[] BuildSelfSusp(CatalogNode target, bool isRoot)
    {
        var parts = new List<byte[]>(4);
        if (isRoot) parts.Add([(byte)'S', (byte)'P', 7, 1, 0xBE, 0xEF, 0]);
        parts.Add([(byte)'R', (byte)'R', 5, 1, 0x81]);
        parts.Add(BuildPx(target.IsDirectory ? 0x41EDu : 0x81A4u, target.Inode));
        parts.Add(BuildTf(target.Time));
        return Join(parts);
    }

    private static byte[] BuildChildSusp(CatalogNode child)
    {
        var parts = new List<byte[]>(5);
        parts.Add([(byte)'R', (byte)'R', 5, 1, 0x89]);
        parts.Add(BuildPx(child.IsDirectory ? 0x41EDu : 0x81A4u, child.Inode));
        parts.Add(BuildTf(child.Time));
        if (child.HasContinuation)
        {
            var ce = new byte[28];
            ce[0] = (byte)'C';
            ce[1] = (byte)'E';
            ce[2] = 28;
            ce[3] = 1;
            WriteBothEndian32(ce.AsSpan(), 4, (uint)child.ContinuationExtent);
            WriteBothEndian32(ce.AsSpan(), 12, 0);
            WriteBothEndian32(ce.AsSpan(), 20, (uint)child.ContinuationLength);
            parts.Add(ce);
        }
        else
        {
            parts.Add(NmEntries(child.Name));
        }
        return Join(parts);
    }

    private static byte[] BuildPx(uint mode, uint inode)
    {
        var entry = new byte[44];
        entry[0] = (byte)'P';
        entry[1] = (byte)'X';
        entry[2] = 44;
        entry[3] = 1;
        WriteBothEndian32(entry.AsSpan(), 4, mode);
        WriteBothEndian32(entry.AsSpan(), 12, 1);
        WriteBothEndian32(entry.AsSpan(), 20, 0);
        WriteBothEndian32(entry.AsSpan(), 28, 0);
        WriteBothEndian32(entry.AsSpan(), 36, inode);
        return entry;
    }

    private static byte[] BuildTf(DateTime time)
    {
        var entry = new byte[12];
        entry[0] = (byte)'T';
        entry[1] = (byte)'F';
        entry[2] = 12;
        entry[3] = 1;
        entry[4] = 0x02;
        WriteRecordDate(entry.AsSpan(), 5, time);
        return entry;
    }

    private static byte[] Join(List<byte[]> parts)
    {
        var result = new byte[parts.Sum(part => part.Length)];
        var position = 0;
        foreach (var part in parts)
        {
            Buffer.BlockCopy(part, 0, result, position, part.Length);
            position += part.Length;
        }
        return result;
    }

    private static byte[] BuildDirectoryRecord(byte[] identifier, bool isDirectory, int extent, uint dataLength, DateTime time,
                                               byte[]? susp = null)
    {
        var padding = identifier.Length % 2 == 0 ? 1 : 0;
        var suspLength = susp?.Length ?? 0;
        var length = 33 + identifier.Length + padding + suspLength;
        if (length > 255) throw new AdawatException("A file or folder name is too long for an ISO image.");
        var record = new byte[length];
        record[0] = (byte)length;
        record[1] = 0;
        WriteBothEndian32(record.AsSpan(), 2, (uint)extent);
        WriteBothEndian32(record.AsSpan(), 10, dataLength);
        WriteRecordDate(record.AsSpan(), 18, time);
        record[25] = (byte)(isDirectory ? 0x02 : 0x00);
        record[26] = 0;
        record[27] = 0;
        WriteBothEndian16(record.AsSpan(), 28, 1);
        record[32] = (byte)identifier.Length;
        Buffer.BlockCopy(identifier, 0, record, 33, identifier.Length);
        if (susp != null) Buffer.BlockCopy(susp, 0, record, 33 + identifier.Length + padding, susp.Length);
        return record;
    }

    private static void WriteRecordDate(Span<byte> target, int offset, DateTime time)
    {
        var year = Math.Clamp(time.Year - 1900, 0, 255);
        target[offset] = (byte)year;
        target[offset + 1] = (byte)Math.Clamp(time.Month, 1, 12);
        target[offset + 2] = (byte)Math.Clamp(time.Day, 1, 31);
        target[offset + 3] = (byte)time.Hour;
        target[offset + 4] = (byte)time.Minute;
        target[offset + 5] = (byte)time.Second;
        var offsetQuarters = (int)Math.Round(TimeZoneInfo.Local.GetUtcOffset(time).TotalMinutes / 15);
        target[offset + 6] = unchecked((byte)(sbyte)Math.Clamp(offsetQuarters, -48, 52));
    }

    private static byte[] BuildVolumeDescriptor(byte type, int totalSectors, int pathTableSize, int pathTableL, int pathTableM,
                                                CatalogNode root, bool joliet, DateTime now)
    {
        var descriptor = new byte[SectorSize];
        descriptor[0] = type;
        Encoding.ASCII.GetBytes("CD001", descriptor.AsSpan(1, 5));
        descriptor[6] = 1;
        WriteText(descriptor, 8, 32, "ADWAT", joliet);
        WriteText(descriptor, 40, 32, "ADWAT", joliet);
        WriteBothEndian32(descriptor.AsSpan(), 80, (uint)totalSectors);
        if (joliet)
        {
            descriptor[88] = 0x25;
            descriptor[89] = 0x2F;
            descriptor[90] = 0x45;
        }
        WriteBothEndian16(descriptor.AsSpan(), 120, 1);
        WriteBothEndian16(descriptor.AsSpan(), 124, 1);
        WriteBothEndian16(descriptor.AsSpan(), 128, SectorSize);
        WriteBothEndian32(descriptor.AsSpan(), 132, (uint)pathTableSize);
        BinaryPrimitives.WriteUInt32LittleEndian(descriptor.AsSpan(140, 4), (uint)pathTableL);
        BinaryPrimitives.WriteUInt32BigEndian(descriptor.AsSpan(148, 4), (uint)pathTableM);
        var rootRecord = BuildDirectoryRecord([0], true, joliet ? root.JolietExtent : root.PrimaryExtent,
            (uint)(joliet ? root.JolietLength : root.PrimaryLength), now);
        Buffer.BlockCopy(rootRecord, 0, descriptor, 156, rootRecord.Length);
        WriteText(descriptor, 190, 128, "ADWAT", joliet);
        WriteText(descriptor, 318, 128, "ADWAT", joliet);
        WriteText(descriptor, 446, 128, "ADWAT", joliet);
        WriteText(descriptor, 574, 128, "ADWAT", joliet);
        WriteVolumeDate(descriptor, 813, now);
        WriteVolumeDate(descriptor, 830, now);
        WriteVolumeDate(descriptor, 847, now);
        WriteVolumeDate(descriptor, 864, now);
        descriptor[881] = 1;
        return descriptor;
    }

    private static void WriteText(byte[] target, int offset, int length, string text, bool joliet)
    {
        if (!joliet)
        {
            Array.Fill(target, (byte)0x20, offset, length);
            var bytes = Encoding.ASCII.GetBytes(text);
            Buffer.BlockCopy(bytes, 0, target, offset, Math.Min(bytes.Length, length));
            return;
        }
        var units = Math.Min(text.Length, length / 2);
        for (var index = 0; index < units; index++)
            BinaryPrimitives.WriteUInt16BigEndian(target.AsSpan(offset + index * 2, 2), text[index]);
        for (var index = units * 2; index + 1 < length; index += 2)
        {
            target[offset + index] = 0x00;
            target[offset + index + 1] = 0x20;
        }
        if ((length & 1) == 1) target[offset + length - 1] = 0;
    }

    private static void WriteVolumeDate(byte[] target, int offset, DateTime time)
    {
        var text = $"{time.Year:0000}{time.Month:00}{time.Day:00}{time.Hour:00}{time.Minute:00}{time.Second:00}00";
        Encoding.ASCII.GetBytes(text, 0, 16, target, offset);
        target[offset + 16] = 0;
    }

    private static void WriteBothEndian16(Span<byte> target, int offset, ushort value)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(target[offset..], value);
        BinaryPrimitives.WriteUInt16BigEndian(target[(offset + 2)..], value);
    }

    private static void WriteBothEndian32(Span<byte> target, int offset, uint value)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(target[offset..], value);
        BinaryPrimitives.WriteUInt32BigEndian(target[(offset + 4)..], value);
    }

    private static void WriteStreamNumber(Stream stream, uint value, int bytes, bool bigEndian)
    {
        Span<byte> buffer = stackalloc byte[4];
        if (bytes == 4)
        {
            if (bigEndian) BinaryPrimitives.WriteUInt32BigEndian(buffer, value);
            else BinaryPrimitives.WriteUInt32LittleEndian(buffer, value);
        }
        else
        {
            if (bigEndian) BinaryPrimitives.WriteUInt16BigEndian(buffer, (ushort)value);
            else BinaryPrimitives.WriteUInt16LittleEndian(buffer, (ushort)value);
        }
        stream.Write(buffer[..bytes]);
    }

    private static void WriteAt(Stream stream, long offset, byte[] data)
    {
        stream.Position = offset;
        stream.Write(data, 0, data.Length);
    }

    private static void CollectFiles(CatalogNode node, List<CatalogNode> files)
    {
        foreach (var child in node.Children.OrderBy(c => c.JolietName, StringComparer.Ordinal))
        {
            if (child.IsDirectory) CollectFiles(child, files);
            else files.Add(child);
        }
    }

    // MARK: Reading

    private sealed class DirectoryRecord
    {
        public string Name = "";
        public byte[] RawIdentifier = [];
        public uint Extent;
        public uint ExtentLength;
        public byte ExtAttrLength;
        public byte Flags;
        public bool MultiExtent;
        public bool IsDirectory => (Flags & 0x02) != 0;
        public List<(uint Extent, byte ExtAttr, uint Length)> Data = [];
    }

    private sealed class ExtractNode
    {
        public string Name = "";
        public bool IsDirectory;
        public List<(uint Extent, byte ExtAttr, uint Length)> Data = [];
        public List<ExtractNode> Children = [];
    }

    private sealed class VolumeReader
    {
        private readonly Stream _stream;
        private readonly int _blockSize;
        private readonly bool _joliet;
        private readonly bool _rockRidge;

        public VolumeReader(Stream stream, int blockSize, bool joliet, bool rockRidge)
        {
            _stream = stream;
            _blockSize = blockSize;
            _joliet = joliet;
            _rockRidge = rockRidge;
        }

        public bool HasRockRidge(DirectoryRecord root)
        {
            var offset = ((long)root.Extent + root.ExtAttrLength) * _blockSize;
            var buffer = ReadBytes(offset, Math.Min(_blockSize, (int)Math.Min(int.MaxValue, Math.Max(0, _stream.Length - offset))));
            if (buffer.Length < 34) return false;
            var recordLength = buffer[0];
            if (recordLength < 34 || recordLength > buffer.Length) return false;
            var idLength = buffer[32];
            var start = 33 + idLength + (idLength % 2 == 0 ? 1 : 0);
            var end = recordLength;
            for (var position = start; position + 4 <= end; )
            {
                var length = buffer[position + 2];
                if (length < 4 || position + length > end) break;
                if (buffer[position] == 'S' && buffer[position + 1] == 'P' && length >= 7
                    && buffer[position + 4] == 0xBE && buffer[position + 5] == 0xEF)
                    return true;
                position += length;
            }
            return false;
        }

        public DirectoryRecord ParseRecord(byte[] data, int offset, bool parseRockRidge)
        {
            var recordLength = data[offset];
            if (recordLength < 34 || offset + recordLength > data.Length) throw new InvalidDataException();
            var record = new DirectoryRecord
            {
                ExtAttrLength = data[offset + 1],
                Extent = ReadUInt32LE(data, offset + 2),
                ExtentLength = ReadUInt32LE(data, offset + 10),
                Flags = data[offset + 25],
                MultiExtent = (data[offset + 25] & 0x80) != 0,
            };
            var idLength = data[offset + 32];
            if (idLength == 0 || offset + 33 + idLength > offset + recordLength) throw new InvalidDataException();
            var id = data.AsSpan(offset + 33, idLength);
            record.RawIdentifier = id.ToArray();
            if (idLength == 1 && id[0] == 0) record.Name = ".";
            else if (idLength == 1 && id[0] == 1) record.Name = "..";
            else
            {
                var raw = _joliet ? Encoding.BigEndianUnicode.GetString(id).TrimEnd('\0') : Encoding.Latin1.GetString(id);
                record.Name = StripVersion(raw);
                if (parseRockRidge)
                {
                    var start = offset + 33 + idLength + (idLength % 2 == 0 ? 1 : 0);
                    if (start < offset + recordLength)
                    {
                        var name = new List<byte>();
                        var special = false;
                        ParseSusp(data, start, offset + recordLength, name, ref special, 0);
                        if (!special && name.Count > 0) record.Name = Encoding.UTF8.GetString(name.ToArray());
                    }
                }
            }
            return record;
        }

        private void ParseSusp(byte[] area, int start, int end, List<byte> name, ref bool special, int depth)
        {
            for (var position = start; position + 4 <= end; )
            {
                var length = area[position + 2];
                if (length < 4 || position + length > end) break;
                if (area[position] == 'N' && area[position + 1] == 'M' && length >= 5)
                {
                    var flags = area[position + 4];
                    if ((flags & 0x0E) != 0) special = true;
                    else for (var index = position + 5; index < position + length; index++) name.Add(area[index]);
                }
                else if (area[position] == 'C' && area[position + 1] == 'E' && length >= 28 && depth < 4)
                {
                    var block = ReadUInt32LE(area, position + 4);
                    var offset = ReadUInt32LE(area, position + 12);
                    var size = ReadUInt32LE(area, position + 20);
                    if (size > 0 && size <= 1024 * 1024)
                    {
                        var continuation = ReadBytes((long)block * _blockSize + offset, (int)size);
                        if (continuation.Length == (int)size)
                            ParseSusp(continuation, 0, continuation.Length, name, ref special, depth + 1);
                    }
                }
                position += length;
            }
        }

        public List<DirectoryRecord> ReadDirectory(DirectoryRecord directory)
        {
            var offset = ((long)directory.Extent + directory.ExtAttrLength) * _blockSize;
            if (offset < 0 || offset >= _stream.Length) throw new InvalidDataException();
            var available = _stream.Length - offset;
            var length = Math.Min((long)directory.ExtentLength, available);
            if (length <= 0) return [];
            if (length > 64L * 1024 * 1024) throw new InvalidDataException();
            var data = ReadBytes(offset, (int)length);
            if (data.Length != length) throw new InvalidDataException();
            var records = new List<DirectoryRecord>();
            for (var position = 0; position < data.Length; )
            {
                var recordLength = data[position];
                if (recordLength == 0)
                {
                    var next = (position / _blockSize + 1) * _blockSize;
                    if (next <= position) break;
                    position = next;
                    continue;
                }
                if (recordLength < 34 || position + recordLength > data.Length) throw new InvalidDataException();
                var record = ParseRecord(data, position, _rockRidge);
                position += recordLength;
                if (record.Name is "." or "..") continue;
                if (records.Count > 0 && records[^1].MultiExtent
                    && records[^1].RawIdentifier.AsSpan().SequenceEqual(record.RawIdentifier))
                {
                    var previous = records[^1];
                    previous.Data.Add((record.Extent, record.ExtAttrLength, record.ExtentLength));
                    previous.MultiExtent = record.MultiExtent;
                    continue;
                }
                record.Data.Add((record.Extent, record.ExtAttrLength, record.ExtentLength));
                records.Add(record);
            }
            return records;
        }

        public ExtractNode BuildTree(DirectoryRecord directory, int depth, HashSet<uint> ancestors)
        {
            if (depth > 64 || !ancestors.Add(directory.Extent)) throw new InvalidDataException();
            try
            {
                var node = new ExtractNode { IsDirectory = true };
                foreach (var record in ReadDirectory(directory))
                {
                    if (record.IsDirectory)
                    {
                        var child = BuildTree(record, depth + 1, ancestors);
                        child.Name = record.Name;
                        node.Children.Add(child);
                    }
                    else
                    {
                        node.Children.Add(new ExtractNode { Name = record.Name, IsDirectory = false, Data = record.Data });
                    }
                }
                return node;
            }
            finally
            {
                ancestors.Remove(directory.Extent);
            }
        }

        public void CopyRange(uint extent, byte extAttr, uint length, Stream output, Action<int> onBytes, CancellationToken cancellation)
        {
            var offset = ((long)extent + extAttr) * _blockSize;
            if (offset < 0 || offset > _stream.Length) throw new InvalidDataException();
            _stream.Position = offset;
            long remaining = length;
            var buffer = new byte[81920];
            while (remaining > 0)
            {
                cancellation.ThrowIfCancellationRequested();
                var read = _stream.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
                if (read <= 0) throw new InvalidDataException();
                output.Write(buffer, 0, read);
                remaining -= read;
                onBytes(read);
            }
        }

        private byte[] ReadBytes(long offset, int count)
        {
            if (offset < 0 || count <= 0 || offset >= _stream.Length) return [];
            var available = _stream.Length - offset;
            if (count > available) count = (int)available;
            var buffer = new byte[count];
            _stream.Position = offset;
            var total = 0;
            while (total < count)
            {
                var read = _stream.Read(buffer, total, count - total);
                if (read <= 0) break;
                total += read;
            }
            if (total != count) Array.Resize(ref buffer, total);
            return buffer;
        }
    }

    public static void Extract(string path, string folder, OperationContext context)
    {
        try
        {
            context.Cancellation.ThrowIfCancellationRequested();
            Directory.CreateDirectory(folder);
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length < 17L * SectorSize) throw new AdawatException("This ISO file is not a valid ISO 9660 disc image.");
            byte[]? primary = null;
            byte[]? joliet = null;
            for (var sector = 16; sector < 16 + 256; sector++)
            {
                var offset = (long)sector * SectorSize;
                if (offset + SectorSize > stream.Length) break;
                stream.Position = offset;
                var descriptor = new byte[SectorSize];
                if (stream.Read(descriptor, 0, SectorSize) != SectorSize) break;
                if (descriptor[1] != 'C' || descriptor[2] != 'D' || descriptor[3] != '0' || descriptor[4] != '0' || descriptor[5] != '1')
                {
                    if (primary != null || joliet != null) break;
                    throw new AdawatException("This ISO file is not a valid ISO 9660 disc image.");
                }
                if (descriptor[0] == 255) break;
                if (descriptor[0] == 1 && primary == null) primary = descriptor;
                else if (descriptor[0] == 2 && joliet == null
                         && descriptor[88] == 0x25 && descriptor[89] == 0x2F
                         && descriptor[90] is 0x40 or 0x43 or 0x45)
                    joliet = descriptor;
            }
            if (primary == null) throw new AdawatException("This ISO file is not a valid ISO 9660 disc image.");
            var blockSize = (int)BinaryPrimitives.ReadUInt16LittleEndian(primary.AsSpan(128, 2));
            if (blockSize < 512 || blockSize > 65536 || (blockSize & (blockSize - 1)) != 0)
                throw new AdawatException("This ISO file uses an unsupported logical block size.");
            var primaryReader = new VolumeReader(stream, blockSize, false, false);
            var rootRecord = primaryReader.ParseRecord(primary, 156, false);
            var useJoliet = joliet != null && !primaryReader.HasRockRidge(rootRecord);
            var selected = useJoliet ? joliet! : primary;
            var reader = new VolumeReader(stream, blockSize, useJoliet, !useJoliet);
            rootRecord = reader.ParseRecord(selected, 156, !useJoliet);
            if (!rootRecord.IsDirectory) throw new InvalidDataException();
            var tree = reader.BuildTree(rootRecord, 0, []);
            if (tree.Children.Count == 0) throw new AdawatException("The source archive is empty.");
            var progress = new ProgressState { Total = SumBytes(tree) };
            WriteTree(tree, folder, reader, context, progress);
            context.Progress(1);
        }
        catch (OperationCanceledException)
        {
            MediaOps.TryDeleteFolder(folder);
            throw;
        }
        catch (AdawatException)
        {
            MediaOps.TryDeleteFolder(folder);
            throw;
        }
        catch (Exception e) when (e is InvalidDataException or EndOfStreamException or ArgumentException or OverflowException)
        {
            MediaOps.TryDeleteFolder(folder);
            throw new AdawatException("This ISO file is not a valid ISO 9660 disc image.");
        }
        catch
        {
            MediaOps.TryDeleteFolder(folder);
            throw;
        }
    }

    private static long SumBytes(ExtractNode node)
    {
        long total = 0;
        foreach (var child in node.Children)
        {
            if (child.IsDirectory) total += SumBytes(child);
            else
                foreach (var chunk in child.Data)
                    total += chunk.Length;
        }
        return total;
    }

    private sealed class ProgressState
    {
        public long Done;
        public long Total;
    }

    private static void WriteTree(ExtractNode root, string folder, VolumeReader reader, OperationContext context, ProgressState progress)
    {
        WriteChildren(root, folder, "", reader, context, progress);
    }

    private static void WriteChildren(ExtractNode parent, string folder, string relative, VolumeReader reader,
                                      OperationContext context, ProgressState progress)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var child in parent.Children)
        {
            context.Cancellation.ThrowIfCancellationRequested();
            var safe = UniqueChildName(child.Name, child.IsDirectory, used);
            var display = relative.Length == 0 ? safe : relative + "/" + safe;
            var destination = Path.Combine(folder, safe);
            if (child.IsDirectory)
            {
                Directory.CreateDirectory(destination);
                WriteChildren(child, destination, display, reader, context, progress);
                continue;
            }
            context.Report($"Extracting {display}");
            using var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
            foreach (var chunk in child.Data)
            {
                reader.CopyRange(chunk.Extent, chunk.ExtAttr, chunk.Length, output, count =>
                {
                    progress.Done += count;
                    context.Progress(progress.Total <= 0 ? 1 : (double)progress.Done / progress.Total);
                }, context.Cancellation);
            }
        }
    }

    private static string UniqueChildName(string raw, bool isDirectory, HashSet<string> used)
    {
        var safe = SanitizeEntryName(raw);
        if (safe.Length == 0) safe = isDirectory ? "Folder" : "File";
        var candidate = safe;
        if (used.Add(candidate)) return candidate;
        for (var index = 2; ; index++)
        {
            var suffix = $" ({index})";
            var extension = isDirectory ? "" : Path.GetExtension(safe);
            var stem = !isDirectory && extension.Length > 0 && extension.Length < safe.Length ? safe[..^extension.Length] : safe;
            var room = Math.Max(1, 200 - suffix.Length - extension.Length);
            if (stem.Length > room) stem = Truncate(stem, room);
            candidate = stem + suffix + extension;
            if (!used.Add(candidate)) continue;
            return candidate;
        }
    }

    private static string SanitizeEntryName(string name)
    {
        if (name is "." or "..") return "_";
        var builder = new StringBuilder(name.Length);
        foreach (var value in name)
            builder.Append(value < 0x20 || value is '<' or '>' or ':' or '"' or '/' or '\\' or '|' or '?' or '*' ? '_' : value);
        var result = builder.ToString().TrimEnd(' ', '.');
        if (result.Length == 0) return "_";
        var dot = result.IndexOf('.');
        var stem = dot > 0 ? result[..dot] : result;
        if (ReservedNames.Contains(stem)) result = "_" + result;
        return result;
    }

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    private static string StripVersion(string name)
    {
        var semicolon = name.LastIndexOf(';');
        if (semicolon >= 0)
        {
            var version = name.AsSpan(semicolon + 1);
            var digits = version.Length > 0;
            foreach (var value in version)
                if (!char.IsAsciiDigit(value))
                {
                    digits = false;
                    break;
                }
            if (digits) name = name[..semicolon];
        }
        if (name.Length > 1) name = name.TrimEnd('.');
        return name;
    }

    private static uint ReadUInt32LE(byte[] data, int offset) =>
        BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset, 4));
}
