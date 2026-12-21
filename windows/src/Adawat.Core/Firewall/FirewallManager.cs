using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace Adawat.Core.Firewall;

/// <summary>Which traffic direction Adawat blocks for one program.</summary>
public enum BlockMode
{
    Allowed = 0,
    Outbound = 1,
    Inbound = 2,
    Both = 3,
}

/// <summary>A block/unblock/list request sent to Adawat's elevated firewall helper.</summary>
public sealed class FirewallRequest
{
    public string Action { get; set; } = "list";
    public string Path { get; set; } = "";
    public bool Enabled { get; set; } = true;
}

/// <summary>One rule that Adawat owns in Windows Firewall.</summary>
public sealed class FirewallRuleInfo
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public bool Enabled { get; set; }
    public bool Inbound { get; set; }
    public bool All { get; set; }
}

/// <summary>The helper's answer, including the current set of Adawat-owned firewall rules.</summary>
public sealed class FirewallResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public bool Blocked { get; set; }
    public List<string> BlockedPaths { get; set; } = [];
    public Dictionary<string, BlockMode> BlockModes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<FirewallRuleInfo> Rules { get; set; } = [];
    public bool AllBlocked { get; set; }
    public bool BlockingEnabled { get; set; }
    public bool Elevated { get; set; }
    public bool NeedsElevation { get; set; }
    public bool NetworkAdvanced { get; set; }
    public List<NetworkEtwCounter> NetworkCounters { get; set; } = [];
}

/// <summary>A read-only view of Adawat's firewall rules; readable without elevation.</summary>
public sealed class FirewallState
{
    public bool Readable { get; init; }
    public IReadOnlyList<FirewallRuleInfo> Rules { get; init; } = [];
    public IReadOnlySet<string> BlockedPaths { get; init; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyDictionary<string, BlockMode> BlockModes { get; init; } = new Dictionary<string, BlockMode>(StringComparer.OrdinalIgnoreCase);
    public bool BlockingEnabled { get; init; }
    public bool AllBlocked { get; init; }
    public bool Elevated { get; init; }
}

/// <summary>
/// Manages Adawat-owned block rules in Windows Firewall. Per-program rules can block outbound
/// traffic, inbound traffic, or both for one executable path, and a separate pair of rules can
/// block every connection without exception. Reading works unelevated. Changes run in a short-lived
/// elevated copy of Adawat, or in a persistent elevated helper so the user approves UAC only once.
/// </summary>
public static class FirewallManager
{
    public const string RulePrefix = "Adawat Block - ";
    public const string AllRulePrefix = "Adawat Block All - ";
    public const string HelperArgument = "--firewall-helper";
    public const string HelperServerArgument = "--firewall-helper-server";

    // Must match NET_FW_RULE_DIRECTION in icftypes.h (IN = 1, OUT = 2).
    private const int DirectionIn = 1;
    private const int DirectionOut = 2;
    private const int ActionBlock = 0;
    private const int ProfilesAll = 0x7FFFFFFF;
    private const int ProtocolAny = 256;

    private static readonly string OutboundAllName = AllRulePrefix + "Outbound";
    private static readonly string InboundAllName = AllRulePrefix + "Inbound";

    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>Single-line JSON for the persistent helper's newline-delimited named pipe.</summary>
    public static readonly JsonSerializerOptions LineJson = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>A deterministic, Adawat-owned rule name for one executable path.</summary>
    public static string RuleNameFor(string path) => RuleNameFor(path, inbound: false);

    /// <summary>The matching inbound rule name for one executable path.</summary>
    public static string InboundRuleNameFor(string path) => RuleNameFor(path, inbound: true);

    private static string RuleNameFor(string path, bool inbound)
    {
        var full = NormalizePath(path);
        var file = Path.GetFileName(full);
        var safe = new StringBuilder();
        foreach (var ch in file)
        {
            if (char.IsLetterOrDigit(ch) || ch is '.' or '-' or '_' or ' ' or '(' or ')') safe.Append(ch);
            if (safe.Length >= 40) break;
        }
        var clean = safe.ToString().Trim();
        if (clean.Length == 0) clean = "program";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(full.ToLowerInvariant())))[..12];
        return $"{RulePrefix}{clean} {hash}{(inbound ? " (in)" : "")}";
    }

    /// <summary>Full normalized path or an explanation that it cannot be used.</summary>
    public static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A program path is required.");
        var full = Path.GetFullPath(path.Trim());
        if (!Path.IsPathFullyQualified(full)) throw new ArgumentException("The program path must be absolute.");
        return full;
    }

    /// <summary>True when this process already has administrator rights.</summary>
    public static bool IsElevated()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Reads Adawat's rules; never throws and never needs elevation.</summary>
    public static FirewallState ReadState()
    {
        try
        {
            return ReadStateInternal();
        }
        catch (Exception e)
        {
            Trace.WriteLine($"firewall rules unreadable: {e.Message}");
            return new FirewallState { Readable = false, Elevated = IsElevated() };
        }
    }

    /// <summary>Executes a request in this process; safe to run from the UI when already elevated.</summary>
    public static FirewallResponse Execute(FirewallRequest request)
    {
        try
        {
            return Run(request);
        }
        catch (Exception e)
        {
            var state = ReadState();
            return new FirewallResponse
            {
                Success = false,
                Message = FriendlyError(e),
                Blocked = state.Readable && !string.IsNullOrEmpty(request.Path) && state.BlockedPaths.Contains(NormalizeOrEmpty(request.Path)),
                BlockedPaths = state.BlockedPaths.ToList(),
                BlockModes = state.BlockModes.ToDictionary(p => p.Key, p => p.Value, StringComparer.OrdinalIgnoreCase),
                Rules = state.Rules.ToList(),
                AllBlocked = state.AllBlocked,
                BlockingEnabled = state.BlockingEnabled,
                Elevated = IsElevated(),
                NeedsElevation = !IsElevated() && IsModification(request.Action),
            };
        }
    }

    /// <summary>Reads a helper request file, performs it and returns the response for the app.</summary>
    public static FirewallResponse ExecuteRequestFile(string requestFile)
    {
        try
        {
            var request = JsonSerializer.Deserialize<FirewallRequest>(File.ReadAllText(requestFile), Json)
                          ?? throw new InvalidOperationException("The firewall request is empty.");
            return Run(request);
        }
        catch (Exception e)
        {
            return new FirewallResponse { Success = false, Message = FriendlyError(e) };
        }
    }

    public static void WriteResponseFile(string responseFile, FirewallResponse response) =>
        File.WriteAllText(responseFile, JsonSerializer.Serialize(response, Json), new UTF8Encoding(false));

    /// <summary>Paths of Adawat per-program rules; works without elevation.</summary>
    public static bool TryGetBlockedPaths(out IReadOnlySet<string> blocked)
    {
        var state = ReadState();
        blocked = state.BlockedPaths;
        return state.Readable;
    }

    private static FirewallResponse Run(FirewallRequest request)
    {
        var action = (request.Action ?? "").Trim().ToLowerInvariant();
        return action switch
        {
            "list" => ListResponse("Firewall rules loaded."),
            "block" => Block(request.Path, BlockMode.Both),
            "block-out" => Block(request.Path, BlockMode.Outbound),
            "block-in" => Block(request.Path, BlockMode.Inbound),
            "unblock" => Unblock(request.Path),
            "pause" => SetPerAppEnabled(false),
            "resume" => SetPerAppEnabled(true),
            "set-enabled" => SetPerAppEnabled(request.Enabled),
            "block-all" => BlockAll(),
            "unblock-all" => UnblockAll(),
            _ => new FirewallResponse { Success = false, Message = $"Unknown firewall action '{request.Action}'." },
        };
    }

    private static FirewallResponse ListResponse(string message)
    {
        var response = BuildResponse(message, true);
        response.Success = true;
        return response;
    }

    private static FirewallResponse BuildResponse(string message, bool success, string? blockedPath = null)
    {
        var state = ReadStateInternal();
        return new FirewallResponse
        {
            Success = success,
            Message = message,
            Blocked = blockedPath != null && state.BlockedPaths.Contains(blockedPath),
            BlockedPaths = state.BlockedPaths.ToList(),
            BlockModes = state.BlockModes.ToDictionary(p => p.Key, p => p.Value, StringComparer.OrdinalIgnoreCase),
            Rules = state.Rules.ToList(),
            AllBlocked = state.AllBlocked,
            BlockingEnabled = state.BlockingEnabled,
            Elevated = state.Elevated,
        };
    }

    private static FirewallResponse Block(string rawPath, BlockMode mode)
    {
        var path = NormalizePath(rawPath);
        if (Directory.Exists(path))
            return Failure("Only an executable file can be blocked.");
        if (!File.Exists(path))
            return Failure($"The program file no longer exists: {path}");
        RequireElevation();

        var file = Path.GetFileName(path);
        var wantOut = mode is BlockMode.Outbound or BlockMode.Both;
        var wantIn = mode is BlockMode.Inbound or BlockMode.Both;
        if (!wantOut && !wantIn) return Failure("Choose a direction to block.");

        // The global pause keeps all per-program rules disabled, including one added while paused.
        var perApp = ReadRules().Where(r => !r.All).ToList();
        var paused = perApp.Count > 0 && perApp.All(r => !r.Enabled);
        var enabled = !paused;

        // Set exactly the requested directions: add missing rules, align existing ones,
        // and remove the opposite direction when switching modes.
        if (wantOut) AddRule(RuleNameFor(path), path, DirectionOut, enabled);
        else DeleteRule(RuleNameFor(path));
        if (wantIn) AddRule(InboundRuleNameFor(path), path, DirectionIn, enabled);
        else DeleteRule(InboundRuleNameFor(path));
        if (enabled && wantOut) CloseExistingTcp(path);

        var state = ReadStateInternal();
        var outbound = FindRule(state.Rules, RuleNameFor(path));
        var inbound = FindRule(state.Rules, InboundRuleNameFor(path));
        var modesMatch = state.BlockModes.TryGetValue(path, out var actualMode) && actualMode == mode;
        var verified = modesMatch &&
                       (outbound != null) == wantOut && (inbound != null) == wantIn &&
                       (!wantOut || outbound!.Enabled == enabled) &&
                       (!wantIn || inbound!.Enabled == enabled);
        if (!verified)
            return BuildResponse(
                paused
                    ? $"Windows Firewall did not keep the paused {ModeTitle(mode)} rules for {file}."
                    : $"Windows Firewall did not activate the {ModeTitle(mode)} rules for {file}.",
                false,
                path);
        var message = paused
            ? $"{ModeTitle(mode)} block rule for {file} added while blocking is paused. Resume blocking to enforce it."
            : mode switch
            {
                BlockMode.Outbound => $"Blocked outbound traffic for {file}.",
                BlockMode.Inbound => $"Blocked inbound traffic for {file}.",
                _ => $"Blocked internet access for {file}.",
            };
        return BuildResponse(message, true, path);
    }

    private static string ModeTitle(BlockMode mode) => mode switch
    {
        BlockMode.Outbound => "outbound",
        BlockMode.Inbound => "inbound",
        _ => "outbound and inbound",
    };

    private static FirewallResponse Unblock(string rawPath)
    {
        var path = NormalizePath(rawPath);
        RequireElevation();

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rule in ReadRules().Where(r => !r.All && string.Equals(r.Path, path, StringComparison.OrdinalIgnoreCase)))
            names.Add(rule.Name);
        names.Add(RuleNameFor(path));
        names.Add(InboundRuleNameFor(path));

        var removed = 0;
        foreach (var name in names) removed += DeleteRule(name);

        var state = ReadStateInternal();
        var blocked = state.BlockedPaths.Contains(path);
        return BuildResponse(
            blocked
                ? $"Windows Firewall kept the block rule for {Path.GetFileName(path)}."
                : removed > 0
                    ? $"Unblocked internet access for {Path.GetFileName(path)}."
                    : $"No Adawat block rule was found for {Path.GetFileName(path)}.",
            !blocked,
            path);
    }

    private static FirewallResponse SetPerAppEnabled(bool enabled)
    {
        RequireElevation();
        var rules = ReadRules().Where(r => !r.All).ToList();
        if (rules.Count == 0)
            return BuildResponse("No blocked programs to pause or resume.", true);

        foreach (var rule in rules) SetRuleEnabled(rule.Name, enabled);

        var state = ReadStateInternal();
        var after = state.Rules.Where(r => !r.All).ToList();
        var changed = after.Count > 0 && after.All(r => r.Enabled == enabled);
        var message = changed
            ? enabled
                ? "Blocking resumed for every blocked program."
                : "Blocking paused for every blocked program; the rules are kept."
            : "Windows Firewall did not change the block rules.";
        return BuildResponse(message, changed);
    }

    private static FirewallResponse BlockAll()
    {
        RequireElevation();
        AddRule(OutboundAllName, null, DirectionOut, true);
        AddRule(InboundAllName, null, DirectionIn, true);
        try
        {
            TcpConnectionCloser.CloseAll();
        }
        catch (Exception e)
        {
            Trace.WriteLine($"existing connections could not be reset for the global block: {e.Message}");
        }
        var state = ReadStateInternal();
        return BuildResponse(
            state.AllBlocked ? "All internet connections are blocked." : "The global block rules were added but Windows did not report them as active.",
            state.AllBlocked);
    }

    private static FirewallResponse UnblockAll()
    {
        RequireElevation();
        DeleteRule(OutboundAllName);
        DeleteRule(InboundAllName);
        var state = ReadStateInternal();
        return BuildResponse(
            state.AllBlocked ? "Windows Firewall kept the global block rules." : "All internet connections are allowed again.",
            !state.AllBlocked);
    }

    private static void RequireElevation()
    {
        if (!IsElevated())
            throw new UnauthorizedAccessException("Administrator permission is required to change Windows Firewall rules.");
    }

    private static void AddRule(string name, string? path, int direction, bool enabled = true)
    {
        var existing = ReadRules().FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            if (existing.Enabled != enabled) SetRuleEnabled(name, enabled);
            return;
        }

        try
        {
            RunNetsh(AddRuleArguments(name, path, direction, enabled));
        }
        catch (Exception netshError)
        {
            try
            {
                AddRuleViaCom(name, path, direction, enabled);
            }
            catch (Exception comError)
            {
                throw new InvalidOperationException(
                    $"Windows Firewall rejected the rule: {FriendlyError(netshError)} / {FriendlyError(comError)}");
            }
        }
    }

    private static List<string> AddRuleArguments(string name, string? path, int direction, bool enabled)
    {
        var arguments = new List<string>
        {
            "advfirewall", "firewall", "add", "rule",
            $"name={name}",
            $"dir={(direction == DirectionIn ? "in" : "out")}",
            "action=block",
            $"enable={(enabled ? "yes" : "no")}",
            "profile=any",
            "protocol=any",
        };
        if (!string.IsNullOrWhiteSpace(path)) arguments.Add($"program={path}");
        return arguments;
    }

    private static void AddRuleViaCom(string name, string? path, int direction, bool enabled)
    {
        dynamic policy = CreatePolicy();
        dynamic rule = CreateRule();
        rule.Name = name;
        rule.Description = "Blocks network access. Created by Adawat.";
        if (!string.IsNullOrWhiteSpace(path)) rule.ApplicationName = path;
        rule.Direction = direction;
        rule.Action = ActionBlock;
        rule.Enabled = enabled;
        rule.Profiles = ProfilesAll;
        rule.Protocol = ProtocolAny;
        rule.LocalPorts = "*";
        rule.RemotePorts = "*";
        policy.Rules.Add(rule);
    }

    private static void SetRuleEnabled(string name, bool enabled)
    {
        try
        {
            dynamic policy = CreatePolicy();
            foreach (var item in (IEnumerable)policy.Rules)
            {
                try
                {
                    dynamic rule = item;
                    if (!string.Equals((string?)rule.Name ?? "", name, StringComparison.OrdinalIgnoreCase)) continue;
                    rule.Enabled = enabled;
                    if (Convert.ToBoolean(rule.Enabled) == enabled) return;
                    break;
                }
                catch (Exception) { }
            }
        }
        catch (Exception) { }

        // COM can be unavailable or refuse a partial update; netsh is the fallback.
        try
        {
            RunNetsh(["advfirewall", "firewall", "set", "rule", $"name={name}", "new", $"enable={(enabled ? "yes" : "no")}"]);
        }
        catch (Exception e)
        {
            Trace.WriteLine($"firewall rule '{name}' could not be {(enabled ? "enabled" : "disabled")}: {e.Message}");
        }
    }

    private static int DeleteRule(string name)
    {
        bool exists;
        try { exists = ReadRules().Any(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)); }
        catch (Exception) { exists = true; }
        if (!exists) return 0;
        try
        {
            RunNetsh(["advfirewall", "firewall", "delete", "rule", $"name={name}"]);
        }
        catch (Exception e)
        {
            Trace.WriteLine($"firewall rule '{name}' was not deleted by netsh: {e.Message}");
            try
            {
                dynamic policy = CreatePolicy();
                policy.Rules.Remove(name);
            }
            catch (Exception comError)
            {
                Trace.WriteLine($"firewall rule '{name}' was not deleted by COM: {comError.Message}");
            }
        }

        try
        {
            return ReadRules().Any(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)) ? 0 : 1;
        }
        catch (Exception)
        {
            return 1;
        }
    }

    private static void RunNetsh(IReadOnlyList<string> arguments)
    {
        var info = new ProcessStartInfo("netsh.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);

        using var process = Process.Start(info) ?? throw new InvalidOperationException("netsh could not start.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        var exited = process.WaitForExit(20_000);
        if (!exited)
        {
            try { process.Kill(entireProcessTree: true); } catch (Exception) { }
        }
        Task.WaitAll(stdout, stderr);
        if (!exited) throw new TimeoutException("netsh did not finish in time.");
        if (process.ExitCode == 0) return;

        var message = (stderr.Result + "\n" + stdout.Result).Trim();
        throw new InvalidOperationException(string.IsNullOrWhiteSpace(message) ? $"netsh exited with code {process.ExitCode}." : message);
    }

    private static int CloseExistingTcp(string path)
    {
        try
        {
            var pids = NetworkProgramScanner.Snapshot()
                .Where(p => string.Equals(p.Path, path, StringComparison.OrdinalIgnoreCase))
                .SelectMany(p => p.ProcessIds)
                .ToHashSet();
            return TcpConnectionCloser.CloseForPids(pids);
        }
        catch (Exception e)
        {
            Trace.WriteLine($"existing connections could not be reset for '{path}': {e.Message}");
            return 0;
        }
    }

    private static FirewallState ReadStateInternal()
    {
        var rules = ReadRules();
        var perApp = rules.Where(r => !r.All).ToList();
        var blockedPaths = new HashSet<string>(
            perApp.Where(r => !string.IsNullOrWhiteSpace(r.Path)).Select(r => r.Path),
            StringComparer.OrdinalIgnoreCase);
        var modes = DeriveModes(perApp);
        return new FirewallState
        {
            Readable = true,
            Rules = rules,
            BlockedPaths = blockedPaths,
            BlockModes = modes,
            BlockingEnabled = perApp.Count > 0 && perApp.All(r => r.Enabled),
            AllBlocked = rules.Any(r => r.All && r.Enabled && !r.Inbound) &&
                         rules.Any(r => r.All && r.Enabled && r.Inbound),
            Elevated = IsElevated(),
        };
    }

    /// <summary>Per-path block mode derived from the presence of outbound and inbound rules.</summary>
    public static Dictionary<string, BlockMode> DeriveModes(IEnumerable<FirewallRuleInfo> rules)
    {
        var modes = new Dictionary<string, BlockMode>(StringComparer.OrdinalIgnoreCase);
        foreach (var rule in rules)
        {
            if (rule.All || string.IsNullOrWhiteSpace(rule.Path)) continue;
            modes.TryGetValue(rule.Path, out var mode);
            mode |= rule.Inbound ? BlockMode.Inbound : BlockMode.Outbound;
            modes[rule.Path] = mode;
        }
        return modes;
    }

    private static FirewallRuleInfo? FindRule(IReadOnlyList<FirewallRuleInfo> rules, string name) =>
        rules.FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));

    private static List<FirewallRuleInfo> ReadRules()
    {
        dynamic policy = CreatePolicy();
        var result = new List<FirewallRuleInfo>();
        foreach (var item in (IEnumerable)policy.Rules)
        {
            try
            {
                dynamic rule = item;
                var name = (string?)rule.Name ?? "";
                var all = name.StartsWith(AllRulePrefix, StringComparison.Ordinal);
                if (!all && !name.StartsWith(RulePrefix, StringComparison.Ordinal)) continue;
                if (Convert.ToInt32(rule.Action) != ActionBlock) continue;

                var direction = Convert.ToInt32(rule.Direction);
                if (direction != DirectionOut && direction != DirectionIn) continue;

                var path = all ? "" : (string?)rule.ApplicationName ?? "";
                result.Add(new FirewallRuleInfo
                {
                    Name = name,
                    Path = path,
                    Enabled = Convert.ToBoolean(rule.Enabled),
                    Inbound = direction == DirectionIn,
                    All = all,
                });
            }
            catch (Exception) { }
        }
        return result;
    }

    private static dynamic CreatePolicy() => CreateCom("HNetCfg.FwPolicy2", "Windows Firewall is not available.");

    private static dynamic CreateRule() => CreateCom("HNetCfg.FWRule", "Windows Firewall rule support is not available.");

    private static dynamic CreateCom(string progId, string missingMessage)
    {
        var type = Type.GetTypeFromProgID(progId);
        if (type == null) throw new InvalidOperationException(missingMessage);
        return Activator.CreateInstance(type) ?? throw new InvalidOperationException(missingMessage);
    }

    private static FirewallResponse Failure(string message) => new() { Success = false, Message = message };

    private static bool IsModification(string action) => (action ?? "").Trim().ToLowerInvariant() is
        "block" or "block-out" or "block-in" or "unblock" or "pause" or "resume" or "set-enabled" or "block-all" or "unblock-all";

    private static string FriendlyError(Exception e)
    {
        if (e is UnauthorizedAccessException || (e is COMException com && com.HResult == unchecked((int)0x80070005)))
            return "Administrator permission is required to change Windows Firewall rules.";
        if (e is FileNotFoundException or DirectoryNotFoundException)
            return e.Message;
        if (e is JsonException)
            return "The firewall request could not be read.";
        var inner = (e is TargetInvocationException { InnerException: not null } tie ? tie.InnerException : e) ?? e;
        if (inner is UnauthorizedAccessException || (inner is COMException innerCom && innerCom.HResult == unchecked((int)0x80070005)))
            return "Administrator permission is required to change Windows Firewall rules.";
        return string.IsNullOrWhiteSpace(inner.Message) ? "Windows Firewall operation failed." : inner.Message;
    }

    private static string NormalizeOrEmpty(string path)
    {
        try { return NormalizePath(path); }
        catch (Exception) { return path ?? ""; }
    }
}
