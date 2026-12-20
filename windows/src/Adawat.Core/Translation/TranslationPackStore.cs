using System.Security.Cryptography;
using System.Text.Json;

namespace Adawat.Core.Translation;

public enum PackState { NotInstalled, Downloading, Verifying, Installed, Failed }

public sealed record PackStatus(string PackId, PackState State, long BytesDownloaded, long TotalBytes, string? Error)
{
    public double Progress => TotalBytes <= 0 ? 0 : Math.Clamp((double)BytesDownloaded / TotalBytes, 0, 1);
}

/// <summary>
/// Downloads and verifies the offline language packs. Nothing is fetched until the user presses
/// Download; once a pack is installed the translation itself never touches the network.
/// </summary>
public sealed class TranslationPackStore : IDisposable
{
    public static readonly string DefaultRoot =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Adawat", "Translation", "Models");

    private sealed class Runtime
    {
        public readonly object Lock = new();
        public PackState State = PackState.NotInstalled;
        public long Bytes;
        public string? Error;
        public CancellationTokenSource? Cancel;
        public Task? Task;
        public bool HasPartial;
    }

    private readonly IReadOnlyList<TranslationPack> _packs;
    private readonly Dictionary<string, Runtime> _states = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HttpClient Http = CreateHttp();
    private readonly object _eventGate = new();
    private DateTime _lastChange = DateTime.MinValue;

    public string Root { get; }

    /// <summary>Raised when a pack changes state or download progress (may be raised from a worker thread).</summary>
    public event Action<string>? Changed;

    public TranslationPackStore(IReadOnlyList<TranslationPack> packs, string? root = null)
    {
        _packs = packs;
        Root = root ?? DefaultRoot;
        foreach (var pack in packs)
        {
            var runtime = new Runtime();
            runtime.HasPartial = PartialBytes(pack) > 0;
            _states[pack.Id] = runtime;
        }
    }

    private static HttpClient CreateHttp()
    {
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true, AutomaticDecompression = System.Net.DecompressionMethods.All })
        {
            Timeout = Timeout.InfiniteTimeSpan,
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Adawat/1.0 (offline language packs)");
        return client;
    }

    public IReadOnlyList<TranslationPack> Packs => _packs;

    public TranslationPack? Find(string? source, string? target)
    {
        var s = TranslationCatalog.Normalize(source);
        var t = TranslationCatalog.Normalize(target);
        return _packs.FirstOrDefault(pack => pack.Source == s && pack.Target == t);
    }

    private TranslationPack? Pack(string? packId) =>
        packId == null ? null : _packs.FirstOrDefault(pack => string.Equals(pack.Id, packId, StringComparison.OrdinalIgnoreCase));

    public string PackFolder(string packId) => Path.Combine(Root, packId);

    private string StagingFolder(string packId) => Path.Combine(Root, ".downloads", packId);

    public bool IsInstalled(string packId)
    {
        var pack = Pack(packId);
        if (pack == null) return false;
        var folder = PackFolder(pack.Id);
        if (!File.Exists(Path.Combine(folder, "installed.json"))) return false;
        foreach (var file in pack.Files)
        {
            var path = Path.Combine(folder, file.Name);
            var info = new FileInfo(path);
            if (!info.Exists || info.Length != file.Size) return false;
        }
        return true;
    }

    public bool IsInstalled(string source, string target)
    {
        var pack = Find(source, target);
        return pack != null && IsInstalled(pack.Id);
    }

    public long PartialBytes(TranslationPack pack)
    {
        var staging = StagingFolder(pack.Id);
        if (!Directory.Exists(staging)) return 0;
        long total = 0;
        foreach (var file in pack.Files)
        {
            var part = new FileInfo(Path.Combine(staging, file.Name + ".part"));
            if (!part.Exists) continue;
            total += Math.Min(part.Length, file.Size);
        }
        return total;
    }

    public long InstalledBytes() => _packs.Where(p => IsInstalled(p.Id)).Sum(p => p.Bytes);

    public PackStatus Status(string packId)
    {
        var pack = Pack(packId);
        if (pack == null) return new PackStatus(packId, PackState.NotInstalled, 0, 0, "Unknown language pack.");
        if (!_states.TryGetValue(pack.Id, out var runtime)) return new PackStatus(pack.Id, PackState.NotInstalled, 0, pack.Bytes, null);
        lock (runtime.Lock)
        {
            if (runtime.State == PackState.NotInstalled && IsInstalled(pack.Id))
                return new PackStatus(pack.Id, PackState.Installed, pack.Bytes, pack.Bytes, null);
            return new PackStatus(pack.Id, runtime.State, runtime.Bytes, pack.Bytes, runtime.Error);
        }
    }

    private void SetState(TranslationPack pack, PackState state, long bytes, string? error, bool force = false)
    {
        var runtime = _states[pack.Id];
        lock (runtime.Lock)
        {
            runtime.State = state;
            runtime.Bytes = bytes;
            runtime.Error = error;
        }
        if (state is PackState.Failed or PackState.Installed) force = true;
        Notify(pack.Id, force);
    }

    private void Notify(string packId, bool force = false)
    {
        var now = DateTime.UtcNow;
        if (!force)
        {
            lock (_eventGate)
            {
                if ((now - _lastChange).TotalMilliseconds < 120) return;
                _lastChange = now;
            }
        }
        try { Changed?.Invoke(packId); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"translation pack event failed: {ex.Message}"); }
    }

    /// <summary>Starts (or resumes) the user-requested download of one pack.</summary>
    public async Task DownloadAsync(string packId, IProgress<PackStatus>? progress, CancellationToken cancellationToken)
    {
        var pack = Pack(packId) ?? throw new TranslationException($"Unknown language pack '{packId}'.");
        var runtime = _states[pack.Id];
        CancellationTokenSource cts;
        lock (runtime.Lock)
        {
            if (IsInstalled(packId))
            {
                runtime.State = PackState.Installed;
                runtime.Bytes = pack.Bytes;
                return;
            }
            if (runtime.State is PackState.Downloading or PackState.Verifying && runtime.Task is not null)
                throw new TranslationException($"A download is already running for {pack.Title}.");
            cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            runtime.Cancel = cts;
            runtime.State = PackState.Downloading;
            runtime.Error = null;
            runtime.Bytes = PartialBytes(pack);
        }
        Notify(packId, force: true);

        void Report(PackState state, long bytes, string? error)
        {
            lock (runtime.Lock)
            {
                runtime.State = state;
                runtime.Bytes = bytes;
                runtime.Error = error;
            }
            progress?.Report(new PackStatus(packId, state, bytes, pack.Bytes, error));
            if (state == PackState.Downloading) Notify(packId);
        }

        var task = Task.Run(async () =>
        {
            try
            {
                await DownloadCoreAsync(pack, runtime, cts.Token, Report).ConfigureAwait(false);
                lock (runtime.Lock)
                {
                    runtime.State = PackState.Installed;
                    runtime.Bytes = pack.Bytes;
                    runtime.Error = null;
                    runtime.Cancel = null;
                    runtime.Task = null;
                    runtime.HasPartial = false;
                }
                progress?.Report(new PackStatus(packId, PackState.Installed, pack.Bytes, pack.Bytes, null));
                Notify(packId, force: true);
            }
            catch (OperationCanceledException)
            {
                lock (runtime.Lock)
                {
                    runtime.State = PackState.NotInstalled;
                    runtime.Bytes = PartialBytes(pack);
                    runtime.Error = null;
                    runtime.Cancel = null;
                    runtime.Task = null;
                    runtime.HasPartial = runtime.Bytes > 0;
                }
                progress?.Report(new PackStatus(packId, PackState.NotInstalled, PartialBytes(pack), pack.Bytes, null));
                Notify(packId, force: true);
                throw;
            }
            catch (Exception ex)
            {
                lock (runtime.Lock)
                {
                    runtime.State = PackState.Failed;
                    runtime.Error = ex.Message;
                    runtime.Cancel = null;
                    runtime.Task = null;
                    runtime.HasPartial = PartialBytes(pack) > 0;
                }
                progress?.Report(new PackStatus(packId, PackState.Failed, PartialBytes(pack), pack.Bytes, ex.Message));
                Notify(packId, force: true);
                if (ex is TranslationException) throw;
                throw new TranslationException(ex.Message, ex);
            }
        });

        lock (runtime.Lock) runtime.Task = task;
        try
        {
            await task.ConfigureAwait(false);
        }
        finally
        {
            cts.Dispose();
            lock (runtime.Lock)
            {
                if (ReferenceEquals(runtime.Task, task)) runtime.Task = null;
            }
        }
    }

    private async Task DownloadCoreAsync(TranslationPack pack, Runtime runtime, CancellationToken ct, Action<PackState, long, string?> report)
    {
        Directory.CreateDirectory(Root);
        var staging = StagingFolder(pack.Id);
        Directory.CreateDirectory(staging);

        long completed = 0;
        report(PackState.Downloading, Math.Min(PartialBytes(pack), pack.Bytes), null);

        foreach (var file in pack.Files)
        {
            ct.ThrowIfCancellationRequested();
            var partPath = Path.Combine(staging, file.Name + ".part");
            long existing = File.Exists(partPath) ? new FileInfo(partPath).Length : 0;
            if (existing > file.Size)
            {
                File.Delete(partPath);
                existing = 0;
            }
            if (existing < file.Size)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, file.Url);
                if (existing > 0) request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(existing, null);
                using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                if (existing > 0 && response.StatusCode != System.Net.HttpStatusCode.PartialContent)
                {
                    // The server ignored the range: start this file over.
                    existing = 0;
                }
                if (!response.IsSuccessStatusCode)
                    throw new TranslationException($"Download failed for {file.Name}: HTTP {(int)response.StatusCode}.");

                var mode = existing > 0 ? FileMode.Append : FileMode.Create;
                await using (var output = new FileStream(partPath, mode, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                using (var input = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
                {
                    var buffer = new byte[81920];
                    var last = 0L;
                    var fileBytes = existing;
                    report(PackState.Downloading, Math.Min(completed + fileBytes, pack.Bytes), null);
                    while (true)
                    {
                        var read = await input.ReadAsync(buffer, ct).ConfigureAwait(false);
                        if (read <= 0) break;
                        await output.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                        fileBytes += read;
                        if (fileBytes - last >= 262144)
                        {
                            last = fileBytes;
                            report(PackState.Downloading, Math.Min(completed + fileBytes, pack.Bytes), null);
                        }
                    }
                    if (fileBytes != file.Size)
                        throw new TranslationException($"Download ended early for {file.Name}.");
                }
            }
            completed += file.Size;
            report(PackState.Downloading, Math.Min(completed, pack.Bytes), null);
        }

        // Verify every file before moving it into place.
        report(PackState.Verifying, pack.Bytes, null);
        foreach (var file in pack.Files)
        {
            ct.ThrowIfCancellationRequested();
            var partPath = Path.Combine(staging, file.Name + ".part");
            if (!File.Exists(partPath) || new FileInfo(partPath).Length != file.Size)
                throw new TranslationException($"Download incomplete for {file.Name}.");
            var problem = await VerifyFileAsync(partPath, file, ct).ConfigureAwait(false);
            if (problem != null)
            {
                try { File.Delete(partPath); } catch { }
                throw new TranslationException(problem);
            }
        }

        var finalFolder = PackFolder(pack.Id);
        if (Directory.Exists(finalFolder)) Directory.Delete(finalFolder, recursive: true);
        Directory.CreateDirectory(finalFolder);
        foreach (var file in pack.Files)
        {
            var partPath = Path.Combine(staging, file.Name + ".part");
            File.Move(partPath, Path.Combine(finalFolder, file.Name));
        }
        var marker = new
        {
            pack.Id,
            pack.Source,
            pack.Target,
            pack.Title,
            size = pack.Bytes,
            license = pack.License,
            attribution = pack.Attribution,
            installedAt = DateTimeOffset.Now,
            files = pack.Files.Select(f => new { f.Name, f.Url, f.Size, f.Sha256, f.BlobSha1 }),
        };
        await File.WriteAllTextAsync(Path.Combine(finalFolder, "installed.json"),
            JsonSerializer.Serialize(marker, new JsonSerializerOptions { WriteIndented = true }), ct).ConfigureAwait(false);
        try { if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true); } catch { }
    }

    private static async Task<string?> VerifyFileAsync(string path, TranslationPackFile file, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(file.Sha256))
        {
            var actual = await HashFileAsync(path, useGitBlobPrefix: false, isSha1: false, ct).ConfigureAwait(false);
            if (!string.Equals(actual, file.Sha256, StringComparison.OrdinalIgnoreCase))
                return $"Checksum mismatch for {file.Name}. The download was deleted; please try again.";
            return null;
        }
        if (!string.IsNullOrWhiteSpace(file.BlobSha1))
        {
            // Files without an LFS SHA-256 (tokenizer.json) are checked against the git blob id Hugging Face publishes.
            var actual = await HashFileAsync(path, useGitBlobPrefix: true, isSha1: true, ct).ConfigureAwait(false);
            if (!string.Equals(actual, file.BlobSha1, StringComparison.OrdinalIgnoreCase))
                return $"Integrity check failed for {file.Name}. The download was deleted; please try again.";
        }
        return null;
    }

    private static async Task<string> HashFileAsync(string path, bool useGitBlobPrefix, bool isSha1, CancellationToken ct)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        using var hash = isSha1 ? IncrementalHash.CreateHash(HashAlgorithmName.SHA1) : IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        if (useGitBlobPrefix)
        {
            var header = System.Text.Encoding.ASCII.GetBytes($"blob {stream.Length}\0");
            hash.AppendData(header);
        }
        var buffer = new byte[81920];
        while (true)
        {
            var read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false);
            if (read <= 0) break;
            hash.AppendData(buffer, 0, read);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    public void Cancel(string packId)
    {
        if (!_states.TryGetValue(packId, out var runtime)) return;
        CancellationTokenSource? cts;
        lock (runtime.Lock) cts = runtime.Cancel;
        try { cts?.Cancel(); } catch (ObjectDisposedException) { }
    }

    public void CancelAll()
    {
        foreach (var id in _states.Keys) Cancel(id);
    }

    public void Delete(string packId)
    {
        var pack = Pack(packId);
        if (pack == null) return;
        Cancel(pack.Id);
        var runtime = _states[pack.Id];
        lock (runtime.Lock)
        {
            if (runtime.State is PackState.Downloading or PackState.Verifying)
                throw new TranslationException("Stop the download before deleting this pack.");
        }
        try { if (Directory.Exists(PackFolder(pack.Id))) Directory.Delete(PackFolder(pack.Id), recursive: true); } catch (Exception ex) { throw new TranslationException($"Could not delete the pack: {ex.Message}", ex); }
        try { if (Directory.Exists(StagingFolder(pack.Id))) Directory.Delete(StagingFolder(pack.Id), recursive: true); } catch { }
        lock (runtime.Lock)
        {
            runtime.State = PackState.NotInstalled;
            runtime.Bytes = 0;
            runtime.Error = null;
            runtime.HasPartial = false;
        }
        Notify(pack.Id, force: true);
    }

    /// <summary>Removes temporary partial downloads left by earlier cancelled attempts.</summary>
    public void ClearPartial(string packId)
    {
        var staging = StagingFolder(packId);
        try { if (Directory.Exists(staging)) Directory.Delete(staging, recursive: true); } catch { }
        if (_states.TryGetValue(packId, out var runtime))
            lock (runtime.Lock) runtime.HasPartial = false;
        Notify(packId, force: true);
    }

    public void Dispose() => CancelAll();
}
