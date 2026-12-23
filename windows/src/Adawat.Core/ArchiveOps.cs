using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using Adawat.Core.Media;
using SharpCompress.Archives;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace Adawat.Core;

/// <summary>Packing into ZIP, 7Z, TAR, TGZ, GZ and ISO, converting between them, and extracting nearly anything (RAR and 7-Zip included).</summary>
public static class ArchiveOps
{
    public static string Title(string format) => format.ToUpperInvariant();

    public static string? FormatOf(string path) => FileKinds.Ext(path) switch
    {
        "zip" => "zip", "7z" => "7z", "tar" => "tar", "tgz" => "tgz", "gz" => "gz", "iso" => "iso", _ => null,
    };

    public static async Task<IReadOnlyList<string>> Pack(IReadOnlyList<string> files, string format, OperationContext context)
    {
        context.Cancellation.ThrowIfCancellationRequested();
        context.Report($"Packing {files.Count} items");
        var name = files.Count == 1 ? Path.GetFileName(files[0].TrimEnd('\\', '/')) : "Archive";
        var output = format == "gz" ? Output.Unique(Path.Combine(Output.Directory(files[0]), Path.GetFileName(files[0]) + ".gz"))
                                    : Output.Named($"{name}.{(format == "tgz" ? "tar.gz" : format)}", files[0]);
        try
        {
            await Task.Run(async () =>
            {
                switch (format)
                {
                    case "zip":
                        using (var zip = ZipFile.Open(output, ZipArchiveMode.Create))
                            for (var index = 0; index < files.Count; index++)
                            {
                                context.Cancellation.ThrowIfCancellationRequested();
                                context.Report($"Packing {Path.GetFileName(files[index].TrimEnd('\\', '/'))}");
                                context.Progress((double)index / Math.Max(1, files.Count));
                                AddToZip(zip, files[index], Path.GetFileName(files[index].TrimEnd('\\', '/')), context);
                            }
                        break;
                    case "7z":
                        await Write7z(files, output, context).ConfigureAwait(false);
                        break;
                    case "iso":
                        Iso9660.Create(files, output, context);
                        break;
                    case "tar":
                        using (var stream = File.Create(output)) WriteTar(stream, files, context);
                        break;
                    case "tgz":
                        using (var stream = File.Create(output))
                        using (var gzip = new GZipStream(stream, CompressionLevel.Optimal)) WriteTar(gzip, files, context);
                        break;
                    case "gz":
                        using (var input = File.OpenRead(files[0]))
                        using (var stream = File.Create(output))
                        using (var gzip = new GZipStream(stream, CompressionLevel.Optimal))
                        {
                            var buffer = new byte[81920];
                            int read;
                            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                context.Cancellation.ThrowIfCancellationRequested();
                                gzip.Write(buffer, 0, read);
                            }
                        }
                        break;
                }
            }, context.Cancellation);
        }
        catch (OperationCanceledException)
        {
            MediaOps.TryDelete(output);
            throw;
        }
        context.Finish($"Packed {name}");
        return [output];
    }

    private static void AddToZip(ZipArchive zip, string path, string entryName, OperationContext context)
    {
        context.Cancellation.ThrowIfCancellationRequested();
        if (Directory.Exists(path))
        {
            var entries = Directory.EnumerateFileSystemEntries(path).ToList();
            if (entries.Count == 0) zip.CreateEntry(entryName + "/");
            foreach (var child in entries) AddToZip(zip, child, entryName + "/" + Path.GetFileName(child), context);
            return;
        }
        context.Report($"Packing {Path.GetFileName(path)}");
        zip.CreateEntryFromFile(path, entryName, CompressionLevel.Optimal);
    }

    private static async Task Write7z(IReadOnlyList<string> items, string output, OperationContext context)
    {
        context.Cancellation.ThrowIfCancellationRequested();
        var tool = ProcessRunner.Find("7zr")
            ?? throw new AdawatException("7-Zip support (7zr) is missing. Reinstall Adawat or install 7-Zip.");
        using var temp = Output.Temp();
        var listFile = temp.File("files.txt");
        var paths = items.Select(Path.GetFullPath).ToArray();
        await File.WriteAllLinesAsync(listFile, paths, new UTF8Encoding(false), context.Cancellation).ConfigureAwait(false);
        context.Report($"Packing {items.Count} item{(items.Count == 1 ? "" : "s")} with 7-Zip");
        var result = await ProcessRunner.Run(tool,
            ["a", "-t7z", "-y", "-scsUTF-8", "-bsp0", "-bso0", output, "@" + listFile],
            cancellation: context.Cancellation).ConfigureAwait(false);
        if (result.ExitCode != 0)
        {
            MediaOps.TryDelete(output);
            var detail = string.Join(" ", new[] { result.Error, result.Output }.Select(text => text.Trim()).Where(text => text.Length > 0));
            throw new AdawatException(detail.Length > 0 ? $"7-Zip could not create the archive: {detail}" : "7-Zip could not create the archive.");
        }
        context.Progress(1);
    }

    private static void WriteTar(System.IO.Stream stream, IReadOnlyList<string> files, OperationContext context)
    {
        using var tar = new TarWriter(stream, TarEntryFormat.Pax, leaveOpen: true);
        void Add(string path, string name)
        {
            context.Cancellation.ThrowIfCancellationRequested();
            if (Directory.Exists(path))
            {
                tar.WriteEntry(new PaxTarEntry(TarEntryType.Directory, name + "/"));
                foreach (var child in Directory.EnumerateFileSystemEntries(path)) Add(child, name + "/" + Path.GetFileName(child));
                return;
            }
            context.Report($"Packing {Path.GetFileName(path)}");
            tar.WriteEntry(path, name);
        }
        foreach (var item in files) Add(item, Path.GetFileName(item.TrimEnd('\\', '/')));
    }

    /// <summary>Each archive unpacked into a folder named after it, beside it.</summary>
    public static async Task<IReadOnlyList<string>> Extract(IReadOnlyList<string> files, OperationContext context)
    {
        var outputs = new List<string>();
        try
        {
            foreach (var file in files)
            {
                context.Cancellation.ThrowIfCancellationRequested();
                context.Report($"Extracting {Path.GetFileName(file)}");
                var name = Path.GetFileName(file);
                foreach (var suffix in new[] { ".tar.gz", ".tgz", ".tar.bz2", ".tar.xz", ".zip", ".rar", ".7z", ".tar", ".gz", ".bz2", ".xz", ".iso", ".cab" })
                    if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) { name = name[..^suffix.Length]; break; }
                var folder = Output.Named(name, file);
                await Task.Run(() => ExtractTo(file, folder, context), context.Cancellation);
                // An archive holding a single folder gives that folder, not a folder inside a folder.
                var entries = Directory.EnumerateFileSystemEntries(folder).ToList();
                if (entries.Count == 1 && Directory.Exists(entries[0]))
                {
                    var inner = Output.Unique(Path.Combine(Path.GetDirectoryName(folder)!, Path.GetFileName(entries[0])));
                    var temp = folder + ".adawat-tmp";
                    Directory.Move(folder, temp);
                    Directory.Move(Path.Combine(temp, Path.GetFileName(entries[0])), inner);
                    Directory.Delete(temp, true);
                    folder = inner;
                }
                outputs.Add(folder);
            }
            return outputs;
        }
        catch (OperationCanceledException)
        {
            foreach (var output in outputs) MediaOps.TryDeleteFolder(output);
            throw;
        }
    }

    private static void ExtractTo(string file, string folder, OperationContext context)
    {
        Directory.CreateDirectory(folder);
        try
        {
            context.Cancellation.ThrowIfCancellationRequested();
            var ext = FileKinds.Ext(file);
            if (ext == "gz" && !Path.GetFileNameWithoutExtension(file).EndsWith(".tar", StringComparison.OrdinalIgnoreCase))
            {
                using var input = File.OpenRead(file);
                using var gzip = new GZipStream(input, CompressionMode.Decompress);
                using var output = File.Create(Path.Combine(folder, Path.GetFileNameWithoutExtension(file)));
                var buffer = new byte[81920];
                int read;
                while ((read = gzip.Read(buffer, 0, buffer.Length)) > 0)
                {
                    context.Cancellation.ThrowIfCancellationRequested();
                    output.Write(buffer, 0, read);
                }
                return;
            }
            if (ext is "tar" or "tgz")
            {
                try
                {
                    using var input = File.OpenRead(file);
                    using Stream stream = ext == "tgz" ? new GZipStream(input, CompressionMode.Decompress) : input;
                    using var tar = new TarReader(stream);
                    var root = Path.GetFullPath(folder);
                    var rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    while (tar.GetNextEntry() is { } entry)
                    {
                        context.Cancellation.ThrowIfCancellationRequested();
                        var name = entry.Name.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
                        if (name.Length == 0) continue;
                        var destination = Path.GetFullPath(Path.Combine(root, name));
                        if (!destination.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                        if (entry.EntryType == TarEntryType.Directory)
                        {
                            Directory.CreateDirectory(destination);
                            continue;
                        }
                        if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile or TarEntryType.ContiguousFile)) continue;
                        if (entry.DataStream == null) continue;
                        context.Report($"Extracting {entry.Name}");
                        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                        using var output = File.Create(destination);
                        var buffer = new byte[81920];
                        int read;
                        while ((read = entry.DataStream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            context.Cancellation.ThrowIfCancellationRequested();
                            output.Write(buffer, 0, read);
                        }
                    }
                }
                catch (InvalidDataException)
                {
                    Directory.Delete(folder, true);
                    throw new AdawatException("This archive is encrypted or uses a format Adawat cannot open.");
                }
                if (!Directory.EnumerateFileSystemEntries(folder).Any()) throw new AdawatException("The source archive is empty.");
                return;
            }
            if (ext == "iso")
            {
                Iso9660.Extract(file, folder, context);
                return;
            }
            try
            {
                using var archive = ArchiveFactory.Open(file, null);
                if (archive.IsSolid || archive.Type == ArchiveType.SevenZip)
                {
                    using var reader = archive.ExtractAllEntries();
                    while (reader.MoveToNextEntry())
                    {
                        context.Cancellation.ThrowIfCancellationRequested();
                        if (reader.Entry.IsDirectory) continue;
                        context.Report($"Extracting {reader.Entry.Key}");
                        reader.WriteEntryToDirectory(folder, new ExtractionOptions { ExtractFullPath = true, Overwrite = true });
                    }
                }
                else
                {
                    var entries = archive.Entries.Where(e => !e.IsDirectory).ToList();
                    for (var index = 0; index < entries.Count; index++)
                    {
                        context.Cancellation.ThrowIfCancellationRequested();
                        context.Report($"Extracting {Path.GetFileName(file)} ({index + 1} of {entries.Count})");
                        context.Progress((double)index / Math.Max(1, entries.Count));
                        entries[index].WriteToDirectory(folder, new ExtractionOptions { ExtractFullPath = true, Overwrite = true });
                    }
                }
                if (!Directory.EnumerateFileSystemEntries(folder).Any()) throw new AdawatException("The source archive is empty.");
            }
            catch (Exception e) when (e is CryptographicException or InvalidFormatException or SharpCompressException)
            {
                Directory.Delete(folder, true);
                throw new AdawatException("This archive is encrypted or uses a format Adawat cannot open.");
            }
        }
        catch (OperationCanceledException)
        {
            MediaOps.TryDeleteFolder(folder);
            throw;
        }
    }

    /// <summary>Repacks an archive in another format: extract to a scratch folder, pack again.</summary>
    public static async Task<IReadOnlyList<string>> Convert(IReadOnlyList<string> files, string format, OperationContext context)
    {
        var outputs = new List<string>();
        try
        {
            foreach (var file in files)
            {
                context.Cancellation.ThrowIfCancellationRequested();
                context.Report($"Converting {Path.GetFileName(file)}");
                using var temp = Output.Temp();
                var root = Path.Combine(temp.Path, "x");
                await Task.Run(() => ExtractTo(file, root, context), context.Cancellation);
                var items = Directory.EnumerateFileSystemEntries(root).ToList();
                var name = Path.GetFileNameWithoutExtension(file);
                if (name.EndsWith(".tar", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
                var output = Output.PathFor(file, format == "tgz" ? "tar.gz" : format);
                try
                {
                    await Task.Run(async () =>
                    {
                        switch (format)
                        {
                            case "zip":
                                using (var zip = ZipFile.Open(output, ZipArchiveMode.Create))
                                    foreach (var item in items) AddToZip(zip, item, Path.GetFileName(item), context);
                                break;
                            case "7z":
                                await Write7z(items, output, context).ConfigureAwait(false);
                                break;
                            case "iso":
                                Iso9660.Create(items, output, context);
                                break;
                            case "tar":
                                using (var stream = File.Create(output)) WriteTar(stream, items, context);
                                break;
                            default:
                                using (var stream = File.Create(output))
                                using (var gzip = new GZipStream(stream, CompressionLevel.Optimal)) WriteTar(gzip, items, context);
                                break;
                        }
                    }, context.Cancellation);
                }
                catch (OperationCanceledException)
                {
                    MediaOps.TryDelete(output);
                    throw;
                }
                outputs.Add(output);
            }
            return outputs;
        }
        catch (OperationCanceledException)
        {
            foreach (var output in outputs) MediaOps.TryDelete(output);
            throw;
        }
    }
}
