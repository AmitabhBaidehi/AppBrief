using System.Text.RegularExpressions;
using System.Xml.Linq;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Stages;

namespace AppBrief.Documents.Understanding;

public sealed record ConsistencyFinding(
    string RuleId,
    string Severity,
    string Finding,
    string LeftEvidence,
    string RightEvidence,
    string RecommendedAction);

/// <summary>
/// Cross-checks configuration, code, SQL scripts, and README claims to surface inconsistencies with evidence on both sides.
/// </summary>
public static class ConsistencyChecker
{
    private static readonly Regex AppSettingRefRegex = new(
        @"ConfigurationManager\.AppSettings\[\s*""([^""]+)""\s*\]",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex ConnStringRefRegex = new(
        @"ConfigurationManager\.ConnectionStrings\[\s*""([^""]+)""\s*\]",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex StoredProcCallRegex = new(
        @"""(?:\[?[A-Za-z0-9_]+\]?\.)?\[?((?:sp_|usp_)[A-Za-z0-9_]+)\]?""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex SqlProcDefRegex = new(
        @"CREATE\s+(?:OR\s+ALTER\s+)?PROC(?:EDURE)?\s+(?:\[?[A-Za-z0-9_]+\]?\.)?\[?([A-Za-z0-9_]+)\]?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IReadOnlyList<ConsistencyFinding> Evaluate(IReadOnlyList<Fact> facts, string? sourceRoot)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var findings = new List<ConsistencyFinding>();
        if (string.IsNullOrWhiteSpace(sourceRoot) || !Directory.Exists(sourceRoot))
        {
            return findings;
        }

        var fullRoot = Path.GetFullPath(sourceRoot);
        var configs = new List<(string Rel, XDocument Doc)>();
        var csFiles = new List<(string Rel, string Text, string[] Lines)>();
        var sqlFiles = new List<(string Rel, string Text)>();
        var readmes = new List<(string Rel, string Text)>();

        foreach (var file in Directory.EnumerateFiles(fullRoot, "*.*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(fullRoot, file).Replace('\\', '/');
            if (FactReadFilter.IsIgnoredArtifactPath(rel)
                || rel.Contains("/.git/", StringComparison.OrdinalIgnoreCase)
                || rel.StartsWith(".git/", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                var name = Path.GetFileName(file);
                if (name.Equals("Web.config", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("App.config", StringComparison.OrdinalIgnoreCase))
                {
                    configs.Add((rel, XDocument.Load(file, LoadOptions.SetLineInfo)));
                }
                else if (file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                {
                    var text = File.ReadAllText(file);
                    csFiles.Add((rel, text, text.Split('\n')));
                }
                else if (file.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
                {
                    sqlFiles.Add((rel, File.ReadAllText(file)));
                }
                else if (name.StartsWith("README", StringComparison.OrdinalIgnoreCase))
                {
                    readmes.Add((rel, File.ReadAllText(file)));
                }
            }
            catch (Exception ex) when (ex is IOException or System.Xml.XmlException) { }
        }

        // 1. Auth mode vs login implementation
        CheckAuthVsLogin(facts, configs, csFiles, findings);

        // 2. Session mode vs scale assumptions
        CheckSessionVsScale(configs, findings);

        // 3. Procedures called vs defined in scripts/DB
        CheckProceduresCalledVsDefined(facts, csFiles, sqlFiles, findings);

        // 4. README claims about missing objects vs facts
        CheckReadmeClaims(facts, readmes, sqlFiles, findings);

        // 5 & 6. Config keys referenced in code vs present in config
        CheckConfigKeyParity(configs, csFiles, findings);

        return findings;
    }

    private static void CheckAuthVsLogin(
        IReadOnlyList<Fact> facts,
        List<(string Rel, XDocument Doc)> configs,
        List<(string Rel, string Text, string[] Lines)> csFiles,
        List<ConsistencyFinding> findings)
    {
        foreach (var (rel, doc) in configs)
        {
            var auth = doc.Descendants("authentication").FirstOrDefault();
            if (!string.Equals(auth?.Attribute("mode")?.Value, "Windows", StringComparison.OrdinalIgnoreCase)) continue;
            var authLine = auth is System.Xml.IXmlLineInfo li && li.HasLineInfo() ? li.LineNumber : 1;

            var loginPage = facts.FirstOrDefault(f => f.Type == EntityType.Page && f.Name.Contains("Login", StringComparison.OrdinalIgnoreCase));
            var loginCs = csFiles.FirstOrDefault(f => f.Rel.Contains("Login", StringComparison.OrdinalIgnoreCase));
            if (loginPage is null && loginCs.Rel is null) continue;

            var hasFormsCookie = csFiles.Any(f => f.Text.Contains("SetAuthCookie", StringComparison.Ordinal) || f.Text.Contains("FormsAuthentication", StringComparison.Ordinal));
            if (!hasFormsCookie)
            {
                var rightLoc = loginPage is not null ? Writers.DocumentPageBudgets.FormatRelativeLocation(loginPage) : loginCs.Rel;
                findings.Add(new ConsistencyFinding(
                    "CONS-AUTH",
                    "High",
                    $"Auth inconsistency: {rel}:{authLine} sets mode=\"Windows\", while custom login exists at {rightLoc} without SetAuthCookie/FormsAuthentication.",
                    $"{rel}:{authLine} (<authentication mode=\"Windows\">)",
                    $"{rightLoc} (custom Login without FormsAuthentication)",
                    "Align Web.config authentication mode with custom session login or enforce Windows principal consistently."));
                break;
            }
        }
    }

    private static void CheckSessionVsScale(
        List<(string Rel, XDocument Doc)> configs,
        List<ConsistencyFinding> findings)
    {
        foreach (var (rel, doc) in configs)
        {
            var session = doc.Descendants("sessionState").FirstOrDefault();
            var mode = session?.Attribute("mode")?.Value;
            if (session is null || string.Equals(mode, "InProc", StringComparison.OrdinalIgnoreCase))
            {
                var line = session is System.Xml.IXmlLineInfo li && li.HasLineInfo() ? li.LineNumber : 1;
                findings.Add(new ConsistencyFinding(
                    "CONS-SESSION",
                    "Medium",
                    $"Session/scale mismatch: {rel}:{line} uses InProc sessionState ({(session is null ? "implicit default" : "explicit")}), conflicting with multi-instance/recycle resilience.",
                    $"{rel}:{line} (sessionState={(session is null ? "default InProc" : "InProc")})",
                    "HLD/LLD scale & availability assumption (stateless/multi-instance)",
                    "Use SQLServer/Redis out-of-process session state or eliminate InProc session dependencies."));
                break;
            }
        }
    }

    private static void CheckProceduresCalledVsDefined(
        IReadOnlyList<Fact> facts,
        List<(string Rel, string Text, string[] Lines)> csFiles,
        List<(string Rel, string Text)> sqlFiles,
        List<ConsistencyFinding> findings)
    {
        var defined = new HashSet<string>(
            facts.Where(f => f.Type == EntityType.Procedure && f.Confidence == Confidence.Confirmed).Select(f => NormalizeProc(f.Name)),
            StringComparer.OrdinalIgnoreCase);
        foreach (var (_, text) in sqlFiles)
        {
            foreach (Match m in SqlProcDefRegex.Matches(text))
            {
                defined.Add(NormalizeProc(m.Groups[1].Value));
            }
        }

        var missing = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (rel, _, lines) in csFiles)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                foreach (Match m in StoredProcCallRegex.Matches(lines[i]))
                {
                    var p = NormalizeProc(m.Groups[1].Value);
                    if (!defined.Contains(p) && !missing.ContainsKey(p))
                    {
                        missing[p] = $"{rel}:{i + 1}";
                    }
                }
            }
        }

        if (missing.Count > 0)
        {
            var first = missing.First();
            findings.Add(new ConsistencyFinding(
                "CONS-PROCS",
                "High",
                $"Code-vs-SQL mismatch: {missing.Count} procedure(s) called in C# (e.g. {first.Key} at {first.Value}) are absent from {sqlFiles.Count} SQL script(s).",
                $"{first.Value} ({first.Key})",
                $"{sqlFiles.Count} SQL script(s), {defined.Count} defined proc(s)",
                "Export missing stored procedures from the live DB into version-controlled SQL scripts."));
        }
    }

    private static void CheckReadmeClaims(
        IReadOnlyList<Fact> facts,
        List<(string Rel, string Text)> readmes,
        List<(string Rel, string Text)> sqlFiles,
        List<ConsistencyFinding> findings)
    {
        foreach (var (rel, text) in readmes)
        {
            if (text.Contains("missing", StringComparison.OrdinalIgnoreCase)
                && (text.Contains("procedure", StringComparison.OrdinalIgnoreCase) || text.Contains("object", StringComparison.OrdinalIgnoreCase)))
            {
                var dbProcs = facts.Count(f => f.Type == EntityType.Procedure);
                findings.Add(new ConsistencyFinding(
                    "CONS-README",
                    "Medium",
                    $"README vs script gap: {rel}:1 notes missing DB objects/procedures against {sqlFiles.Count} SQL script(s) ({dbProcs} DB proc facts).",
                    $"{rel}:1 (notes missing procedures/objects)",
                    $"{sqlFiles.Count} SQL script(s) / {dbProcs} extracted proc facts",
                    "Reconcile Database README notes with exported SQL DDL scripts and live database."));
                break;
            }
        }
    }

    private static void CheckConfigKeyParity(
        List<(string Rel, XDocument Doc)> configs,
        List<(string Rel, string Text, string[] Lines)> csFiles,
        List<ConsistencyFinding> findings)
    {
        if (configs.Count == 0) return;

        var definedAppKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var definedConnKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (rel, doc) in configs)
        {
            foreach (var add in doc.Descendants("appSettings").Elements("add"))
            {
                var k = add.Attribute("key")?.Value;
                if (!string.IsNullOrWhiteSpace(k) && !definedAppKeys.ContainsKey(k))
                {
                    var line = add is System.Xml.IXmlLineInfo li && li.HasLineInfo() ? li.LineNumber : 1;
                    definedAppKeys[k] = $"{rel}:{line}";
                }
            }
            foreach (var add in doc.Descendants("connectionStrings").Elements("add"))
            {
                var k = add.Attribute("name")?.Value;
                if (!string.IsNullOrWhiteSpace(k) && !definedConnKeys.ContainsKey(k))
                {
                    var line = add is System.Xml.IXmlLineInfo li && li.HasLineInfo() ? li.LineNumber : 1;
                    definedConnKeys[k] = $"{rel}:{line}";
                }
            }
        }

        var refAppKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var refConnKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (rel, _, lines) in csFiles)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                foreach (Match m in AppSettingRefRegex.Matches(lines[i]))
                {
                    refAppKeys.TryAdd(m.Groups[1].Value, $"{rel}:{i + 1}");
                }
                foreach (Match m in ConnStringRefRegex.Matches(lines[i]))
                {
                    refConnKeys.TryAdd(m.Groups[1].Value, $"{rel}:{i + 1}");
                }
            }
        }

        var missingInCfg = refAppKeys.Where(kvp => !definedAppKeys.ContainsKey(kvp.Key))
            .Concat(refConnKeys.Where(kvp => !definedConnKeys.ContainsKey(kvp.Key)))
            .ToList();
        if (missingInCfg.Count > 0)
        {
            var sample = string.Join(", ", missingInCfg.Take(5).Select(k => $"{k.Key} ({k.Value})"));
            findings.Add(new ConsistencyFinding(
                "CONS-CFG-MISSING",
                "Medium",
                $"Config key referenced in code but missing in config: {sample}.",
                missingInCfg[0].Value,
                configs[0].Rel,
                "Add missing keys to Web.config/App.config or confirm runtime injection."));
        }

        var unusedInCode = definedAppKeys.Where(kvp => !refAppKeys.ContainsKey(kvp.Key))
            .Concat(definedConnKeys.Where(kvp => !refConnKeys.ContainsKey(kvp.Key)))
            .Where(kvp => !kvp.Key.StartsWith("vs:", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (unusedInCode.Count > 0)
        {
            var sample = string.Join(", ", unusedInCode.Take(5).Select(k => $"{k.Key} ({k.Value})"));
            findings.Add(new ConsistencyFinding(
                "CONS-CFG-UNUSED",
                "Low",
                $"Config key present in config but unreferenced in C# code: {sample}.",
                unusedInCode[0].Value,
                "C# codebase (0 direct AppSettings/ConnectionStrings references)",
                "Verify whether keys are consumed by framework/client scripts or remove stale entries."));
        }
    }

    private static string NormalizeProc(string name)
    {
        var cleaned = name.Replace("[", "", StringComparison.Ordinal).Replace("]", "", StringComparison.Ordinal).Trim();
        var dot = cleaned.LastIndexOf('.');
        return dot >= 0 ? cleaned[(dot + 1)..] : cleaned;
    }
}
