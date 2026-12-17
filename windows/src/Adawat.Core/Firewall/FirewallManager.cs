using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Adawat.Core.Firewall;

/// <summary>A block/unblock/list request sent to Adawat's elevated firewall helper.</summary>
public sealed class FirewallRequest
{
    public string Action { get; set; } = "list";
    public string Path { get; set; } = "";
}

/// <summary>The helper's answer, including the current set of Adawat-owned firewall rules.</summary>
public sealed class FirewallResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public bool Blocked { get; set; }
    public List<string> BlockedPaths { get; set; } = [];
}

/// <summary>
/// Manages Adawat-owned outbound block rules in Windows Firewall through HNetCfg.FwPolicy2.
/// Reading rules works unelevated; adding and removing rules needs administrator approval, which
/// is done by a short-lived elevated copy of Adawat so the main app never runs elevated.
/// </summary>
public static class FirewallManager
{
    public const string RulePrefix = "Adawat Block - ";
    public const string HelperArgument = "--firewall-helper";

    private const int DirectionOut = 1;
    private const int ActionBlock = 0;
    private const int ProfilesAll = 0x7FFFFFFF;
    private const int ProtocolAny = 256;

    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>A deterministic, Adawat-owned rule name for one executable path.</summary>
    public static string RuleNameFor(string path)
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
        return $"{RulePrefix}{clean} {hash}";
    }

    /// <summary>Full normalized path or an explanation that it cannot be used.</summary>
    public static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A program path is required.");
        var full = Path.GetFullPath(path.Trim());
        if (!Path.IsPathFullyQualified(full)) throw new ArgumentException("The program path must be absolute.");
        return full;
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
            var blocked = TryReadBlockedPaths(out var paths);
            return new FirewallResponse
            {
                Success = false,
                Message = FriendlyError(e),
                Blocked = blocked && !string.IsNullOrEmpty(request.Path) && paths.Contains(NormalizeOrEmpty(request.Path)),
                BlockedPaths = blocked ? paths.ToList() : [],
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

    /// <summary>Paths of currently enabled Adawat outbound block rules; works without elevation.</summary>
    public static bool TryGetBlockedPaths(out IReadOnlySet<string> blocked)
    {
        var ok = TryReadBlockedPaths(out var paths);
        blocked = paths;
        return ok;
    }

    private static bool TryReadBlockedPaths(out HashSet<string> blocked)
    {
        try
        {
            blocked = new HashSet<string>(ReadOwnedRules().Select(r => r.Path), StringComparer.OrdinalIgnoreCase);
            return true;
        }
        catch (Exception e)
        {
            Trace.WriteLine($"firewall rules unreadable: {e.Message}");
            blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            return false;
        }
    }

    private static FirewallResponse Run(FirewallRequest request)
    {
        var action = (request.Action ?? "").Trim().ToLowerInvariant();
        return action switch
        {
            "list" => ListResponse("Firewall rules loaded."),
            "block" => Block(request.Path),
            "unblock" => Unblock(request.Path),
            _ => new FirewallResponse { Success = false, Message = $"Unknown firewall action '{request.Action}'." },
        };
    }

    private static FirewallResponse ListResponse(string message)
    {
        var owned = ReadOwnedRules();
        return new FirewallResponse
        {
            Success = true,
            Message = message,
            BlockedPaths = owned.Select(r => r.Path).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
        };
    }

    private static FirewallResponse Block(string rawPath)
    {
        var path = NormalizePath(rawPath);
        if (Directory.Exists(path))
            return Failure("Only an executable file can be blocked.");
        if (!File.Exists(path))
            return Failure($"The program file no longer exists: {path}");

        var existing = ReadOwnedRules();
        if (existing.Any(r => string.Equals(r.Path, path, StringComparison.OrdinalIgnoreCase)))
            return new FirewallResponse
            {
                Success = true,
                Blocked = true,
                Message = $"{Path.GetFileName(path)} is already blocked.",
                BlockedPaths = existing.Select(r => r.Path).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            };

        dynamic policy = CreatePolicy();
        RemoveRulesFor(policy, path, RuleNameFor(path));
        dynamic rule = CreateRule();
        rule.Name = RuleNameFor(path);
        rule.Description = "Blocks outbound internet access. Created by Adawat.";
        rule.ApplicationName = path;
        rule.Direction = DirectionOut;
        rule.Action = ActionBlock;
        rule.Enabled = true;
        rule.Profiles = ProfilesAll;
        rule.Protocol = ProtocolAny;
        rule.InterfaceTypes = "All";
        policy.Rules.Add(rule);

        var owned = ReadOwnedRules();
        var blocked = owned.Any(r => string.Equals(r.Path, path, StringComparison.OrdinalIgnoreCase));
        return new FirewallResponse
        {
            Success = blocked,
            Blocked = blocked,
            Message = blocked ? $"Blocked internet access for {Path.GetFileName(path)}." : "The rule was added but Windows did not report it as active.",
            BlockedPaths = owned.Select(r => r.Path).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
        };
    }

    private static FirewallResponse Unblock(string rawPath)
    {
        var path = NormalizePath(rawPath);
        dynamic policy = CreatePolicy();
        var removed = RemoveRulesFor(policy, path, RuleNameFor(path));
        var owned = ReadOwnedRules();
        var blocked = owned.Any(r => string.Equals(r.Path, path, StringComparison.OrdinalIgnoreCase));
        return new FirewallResponse
        {
            Success = !blocked,
            Blocked = blocked,
            Message = blocked
                ? $"Windows Firewall kept the block rule for {Path.GetFileName(path)}."
                : removed > 0
                    ? $"Unblocked internet access for {Path.GetFileName(path)}."
                    : $"No Adawat block rule was found for {Path.GetFileName(path)}.",
            BlockedPaths = owned.Select(r => r.Path).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
        };
    }

    private static FirewallResponse Failure(string message) => new() { Success = false, Message = message };

    private static int RemoveRulesFor(dynamic policy, string path, string computedName)
    {
        var names = new List<string>();
        var rules = (System.Collections.IEnumerable)policy.Rules;
        foreach (var item in rules)
        {
            try
            {
                dynamic rule = item;
                var name = (string?)rule.Name ?? "";
                if (!name.StartsWith(RulePrefix, StringComparison.Ordinal)) continue;
                var app = (string?)rule.ApplicationName ?? "";
                if (string.Equals(name, computedName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(app, path, StringComparison.OrdinalIgnoreCase))
                    names.Add(name);
            }
            catch (Exception) { }
        }

        var removed = 0;
        foreach (var name in names.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            policy.Rules.Remove(name);
            removed++;
        }
        return removed;
    }

    private static List<(string Name, string Path)> ReadOwnedRules()
    {
        dynamic policy = CreatePolicy();
        var result = new List<(string Name, string Path)>();
        var rules = (System.Collections.IEnumerable)policy.Rules;
        foreach (var item in rules)
        {
            try
            {
                dynamic rule = item;
                var name = (string?)rule.Name ?? "";
                if (!name.StartsWith(RulePrefix, StringComparison.Ordinal)) continue;
                if (Convert.ToInt32(rule.Direction) != DirectionOut) continue;
                if (Convert.ToInt32(rule.Action) != ActionBlock) continue;
                if (!Convert.ToBoolean(rule.Enabled)) continue;
                var app = (string?)rule.ApplicationName ?? "";
                if (!string.IsNullOrWhiteSpace(app)) result.Add((name, app));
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
