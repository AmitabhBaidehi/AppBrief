using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Writers;

namespace AppBrief.Documents.Validation;

public sealed record HldRiskItem(
    string Id,
    string Severity,
    string Finding,
    string WhyItMatters,
    string RecommendedAction,
    string EvidenceLocation = "");

/// <summary>
/// Deterministic HLD risk catalogue (R1-R8 plus presentation-SQL and diagnostic pages).
/// Never prints secret values; always uses "to verify" wording.
/// </summary>
public static partial class HldRiskCatalogue
{
    private static readonly Regex SecretKeyRegex = new(@"(password|secret|token|apikey|api_key)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex ConnStrSecretRegex = new(@"(Password|Pwd|User ID|Uid)\s*=", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex TimerRegex = new(@"(System\.Threading\.Timer|System\.Timers\.Timer|new\s+Timer\s*\()", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex TestAttrRegex = new(@"\[(Test|TestMethod|Fact|Theory)\b", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex StoredProcCallRegex = new(@"CommandText\s*=\s*""([A-Za-z0-9_.\[\]]+)""|""((?:sp_|usp_)[A-Za-z0-9_]+)""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex SqlProcDefRegex = new(@"CREATE\s+(?:OR\s+ALTER\s+)?PROC(?:EDURE)?\s+(?:\[?[A-Za-z0-9_]+\]?\.)?\[?([A-Za-z0-9_]+)\]?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex CspUnsafeRegex = new(@"Content-Security-Policy[^\r\n]*?(unsafe-inline|unsafe-eval)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IReadOnlyList<HldRiskItem> Evaluate(IReadOnlyList<Fact> facts, string? sourceRoot)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var risks = new List<HldRiskItem>();
        var files = CollectSourceFiles(sourceRoot);

        EvaluateR1SecretConfig(facts, files, risks);
        EvaluateR2WindowsAuthWithCustomLogin(facts, files, risks);
        EvaluateR3InProcessSchedulers(facts, files, risks);
        EvaluateR4InProcSession(files, risks);
        EvaluateR5MissingStoredProcedures(facts, files, risks);
        EvaluateR6UnsafeCsp(files, risks);
        EvaluateR7AsmxExMessage(files, risks);
        EvaluateR8NoTests(facts, files, risks);
        EvaluatePresentationSql(facts, risks);
        EvaluateDiagnosticPages(facts, risks);

        return risks;
    }

    private static IReadOnlyList<(string FullPath, string RelPath)> CollectSourceFiles(string? sourceRoot)
    {
        if (string.IsNullOrWhiteSpace(sourceRoot) || !Directory.Exists(sourceRoot))
        {
            return Array.Empty<(string, string)>();
        }

        var result = new List<(string, string)>();
        var rootNorm = Path.GetFullPath(sourceRoot);
        foreach (var file in Directory.EnumerateFiles(rootNorm, "*.*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(rootNorm, file).Replace('\\', '/');
            if (Stages.FactReadFilter.IsIgnoredArtifactPath(rel)
                || rel.Contains("/.git/", StringComparison.OrdinalIgnoreCase)
                || rel.StartsWith(".git/", StringComparison.OrdinalIgnoreCase)
                || rel.Contains("/packages/", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            var ext = Path.GetExtension(file);
            if (ext.Equals(".cs", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".config", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".asax", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".asmx", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".sql", StringComparison.OrdinalIgnoreCase)
                || ext.Equals(".csproj", StringComparison.OrdinalIgnoreCase)
                || Path.GetFileName(file).StartsWith("README", StringComparison.OrdinalIgnoreCase))
            {
                result.Add((file, rel));
            }
        }
        return result;
    }

    private static void EvaluateR1SecretConfig(IReadOnlyList<Fact> facts, IReadOnlyList<(string FullPath, string RelPath)> files, List<HldRiskItem> risks)
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var evidence = new List<string>();

        foreach (var (full, rel) in files.Where(f => Path.GetFileName(f.FullPath).Equals("Web.config", StringComparison.OrdinalIgnoreCase)
            || Path.GetFileName(f.FullPath).Equals("App.config", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var doc = XDocument.Load(full, LoadOptions.SetLineInfo);
                foreach (var add in doc.Descendants("add"))
                {
                    var key = add.Attribute("key")?.Value ?? add.Attribute("name")?.Value;
                    var val = add.Attribute("value")?.Value ?? add.Attribute("connectionString")?.Value ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(key)) continue;
                    if (SecretKeyRegex.IsMatch(key) || ConnStrSecretRegex.IsMatch(val))
                    {
                        keys.Add(key);
                        var line = (add as System.Xml.IXmlLineInfo)?.HasLineInfo() == true ? ((System.Xml.IXmlLineInfo)add).LineNumber : 1;
                        if (evidence.Count < 3) evidence.Add($"{rel}:{line}");
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or System.Xml.XmlException) { }
        }

        if (keys.Count == 0)
        {
            foreach (var f in facts.Where(f => f.Type == EntityType.ConfigurationSetting && SecretKeyRegex.IsMatch(f.Name)))
            {
                keys.Add(f.Name);
                if (evidence.Count < 3) evidence.Add(DocumentPageBudgets.FormatRelativeLocation(f));
            }
        }

        if (keys.Count > 0)
        {
            var loc = evidence.Count > 0 ? string.Join(", ", evidence) : "Web.config";
            risks.Add(new HldRiskItem(
                "R1",
                "Critical",
                $"[R1 Critical] Secret-bearing keys in config ({string.Join(", ", keys.OrderBy(k => k).Take(8))}); to verify protection ({loc}).",
                "Plaintext credentials or tokens in configuration files risk exposure via source control or unauthorized file access.",
                "Move secrets to protected config sections, environment variables, or a secret vault, and rotate exposed keys."));
        }
    }

    private static void EvaluateR2WindowsAuthWithCustomLogin(IReadOnlyList<Fact> facts, IReadOnlyList<(string FullPath, string RelPath)> files, List<HldRiskItem> risks)
    {
        string? winAuthLoc = null;
        foreach (var (full, rel) in files.Where(f => Path.GetFileName(f.FullPath).Equals("Web.config", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var doc = XDocument.Load(full, LoadOptions.SetLineInfo);
                var auth = doc.Descendants("authentication").FirstOrDefault();
                var mode = auth?.Attribute("mode")?.Value;
                if (string.Equals(mode, "Windows", StringComparison.OrdinalIgnoreCase))
                {
                    var line = auth is System.Xml.IXmlLineInfo li && li.HasLineInfo() ? li.LineNumber : 1;
                    winAuthLoc = $"{rel}:{line}";
                    break;
                }
            }
            catch (Exception ex) when (ex is IOException or System.Xml.XmlException) { }
        }
        if (winAuthLoc is null) return;

        var hasCustomLogin = facts.Any(f => f.Type == EntityType.Page && f.Name.Contains("Login", StringComparison.OrdinalIgnoreCase))
            || files.Any(f => Path.GetFileName(f.FullPath).Contains("Login", StringComparison.OrdinalIgnoreCase));
        if (!hasCustomLogin) return;

        var hasFormsCookie = false;
        foreach (var (full, _) in files.Where(f => f.FullPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var text = File.ReadAllText(full);
                if (text.Contains("SetAuthCookie", StringComparison.Ordinal) || text.Contains("FormsAuthentication", StringComparison.Ordinal))
                {
                    hasFormsCookie = true;
                    break;
                }
            }
            catch (IOException) { }
        }

        if (!hasFormsCookie)
        {
            risks.Add(new HldRiskItem(
                "R2",
                "High",
                $"[R2 High] Windows authentication in Web.config ({winAuthLoc}) alongside custom Login page without FormsAuthentication/SetAuthCookie; to verify.",
                "Mismatched IIS Windows auth and custom session login can cause bypasses, inconsistent identity context, or broken redirects.",
                "Align Web.config authentication mode with the actual login mechanism or enforce explicit principal/session validation."));
        }
    }

    private static void EvaluateR3InProcessSchedulers(IReadOnlyList<Fact> facts, IReadOnlyList<(string FullPath, string RelPath)> files, List<HldRiskItem> risks)
    {
        var evidence = new List<string>();
        foreach (var (full, rel) in files.Where(f => f.RelPath.Contains("Global.asax", StringComparison.OrdinalIgnoreCase)
            || f.RelPath.Contains("Scheduler", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var lines = File.ReadAllLines(full);
                for (var i = 0; i < lines.Length; i++)
                {
                    if (TimerRegex.IsMatch(lines[i]) || lines[i].Contains("Scheduler", StringComparison.OrdinalIgnoreCase))
                    {
                        if (evidence.Count < 4) evidence.Add($"{rel}:{i + 1}");
                        break;
                    }
                }
            }
            catch (IOException) { }
        }

        if (evidence.Count == 0)
        {
            foreach (var f in facts.Where(f => f.Type == EntityType.Type && f.Name.Contains("Scheduler", StringComparison.OrdinalIgnoreCase)))
            {
                evidence.Add(DocumentPageBudgets.FormatRelativeLocation(f));
            }
        }

        if (evidence.Count > 0)
        {
            risks.Add(new HldRiskItem(
                "R3",
                "High",
                $"[R3 High] In-process timers/schedulers detected ({string.Join(", ", evidence.Take(3))}); to verify lifecycle.",
                "IIS app pool recycles or multi-instance hosting can silently terminate or duplicate in-process background jobs.",
                "Move scheduled jobs to an external worker/Windows Service/Hangfire with idempotent locking."));
        }
    }

    private static void EvaluateR4InProcSession(IReadOnlyList<(string FullPath, string RelPath)> files, List<HldRiskItem> risks)
    {
        foreach (var (full, rel) in files.Where(f => Path.GetFileName(f.FullPath).Equals("Web.config", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var doc = XDocument.Load(full, LoadOptions.SetLineInfo);
                var session = doc.Descendants("sessionState").FirstOrDefault();
                var mode = session?.Attribute("mode")?.Value;
                if (session is null || string.Equals(mode, "InProc", StringComparison.OrdinalIgnoreCase))
                {
                    var line = session is System.Xml.IXmlLineInfo li && li.HasLineInfo() ? li.LineNumber : 1;
                    risks.Add(new HldRiskItem(
                        "R4",
                        "Medium",
                        $"[R4 Medium] Session state is InProc ({(session is null ? "implicit default" : "explicit")} at {rel}:{line}); to verify.",
                        "InProc session state loses all user sessions on app pool recycle and prevents horizontal scaling across servers.",
                        "Configure out-of-process session state (SQLServer/Redis) or reduce reliance on server-side session."));
                    return;
                }
            }
            catch (Exception ex) when (ex is IOException or System.Xml.XmlException) { }
        }
    }

    private static void EvaluateR5MissingStoredProcedures(IReadOnlyList<Fact> facts, IReadOnlyList<(string FullPath, string RelPath)> files, List<HldRiskItem> risks)
    {
        var defined = new HashSet<string>(
            facts.Where(f => f.Type == EntityType.Procedure && f.Confidence == Confidence.Confirmed).Select(f => NormalizeProcName(f.Name)),
            StringComparer.OrdinalIgnoreCase);

        foreach (var (full, _) in files.Where(f => f.FullPath.EndsWith(".sql", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var text = File.ReadAllText(full);
                foreach (Match m in SqlProcDefRegex.Matches(text))
                {
                    defined.Add(NormalizeProcName(m.Groups[1].Value));
                }
            }
            catch (IOException) { }
        }

        var missing = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (full, rel) in files.Where(f => f.FullPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var lines = File.ReadAllLines(full);
                for (var i = 0; i < lines.Length; i++)
                {
                    foreach (Match m in StoredProcCallRegex.Matches(lines[i]))
                    {
                        var rawName = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                        var norm = NormalizeProcName(rawName);
                        if (string.IsNullOrWhiteSpace(norm) || norm.Contains(' ', StringComparison.Ordinal)) continue;
                        if (!norm.StartsWith("sp_", StringComparison.OrdinalIgnoreCase)
                            && !norm.StartsWith("usp_", StringComparison.OrdinalIgnoreCase)) continue;
                        if (!defined.Contains(norm) && !missing.ContainsKey(norm))
                        {
                            missing[norm] = $"{rel}:{i + 1}";
                        }
                    }
                }
            }
            catch (IOException) { }
        }

        string? readmeEvidence = null;
        foreach (var (full, rel) in files.Where(f => Path.GetFileName(f.FullPath).StartsWith("README", StringComparison.OrdinalIgnoreCase)
            && f.RelPath.Contains("Database", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var text = File.ReadAllText(full);
                if (text.Contains("missing", StringComparison.OrdinalIgnoreCase) || text.Contains("procedure", StringComparison.OrdinalIgnoreCase))
                {
                    readmeEvidence = $"{rel}:1";
                    break;
                }
            }
            catch (IOException) { }
        }

        if (missing.Count > 0 || readmeEvidence is not null)
        {
            var sample = string.Join(", ", missing.Keys.Take(10));
            var firstLoc = missing.Values.FirstOrDefault() ?? readmeEvidence ?? "Database scripts";
            var readmeNote = readmeEvidence is not null ? $" (also noted in {readmeEvidence})" : string.Empty;
            risks.Add(new HldRiskItem(
                "R5",
                "High",
                $"[R5 High] {missing.Count} stored procedure(s) called in code not found in SQL scripts: {sample}{readmeNote}; to verify ({firstLoc}).",
                "Missing DDL scripts cause runtime SQL errors and prevent reproducible database deployments.",
                "Export missing stored procedure definitions from the live database into version-controlled SQL migration scripts."));
        }
    }

    private static void EvaluateR6UnsafeCsp(IReadOnlyList<(string FullPath, string RelPath)> files, List<HldRiskItem> risks)
    {
        foreach (var (full, rel) in files.Where(f => Path.GetFileName(f.FullPath).Equals("Web.config", StringComparison.OrdinalIgnoreCase)
            || f.FullPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var lines = File.ReadAllLines(full);
                for (var i = 0; i < lines.Length; i++)
                {
                    if (CspUnsafeRegex.IsMatch(lines[i]))
                    {
                        risks.Add(new HldRiskItem(
                            "R6",
                            "Medium",
                            $"[R6 Medium] Content-Security-Policy allows unsafe-inline/unsafe-eval ({rel}:{i + 1}); to verify.",
                            "Permissive CSP directives weaken XSS defense-in-depth by allowing inline or dynamically evaluated scripts.",
                            "Replace unsafe-inline/unsafe-eval with script nonces or hashes where WebForms postbacks allow."));
                        return;
                    }
                }
            }
            catch (IOException) { }
        }
    }

    private static void EvaluateR7AsmxExMessage(IReadOnlyList<(string FullPath, string RelPath)> files, List<HldRiskItem> risks)
    {
        foreach (var (full, rel) in files.Where(f => f.FullPath.Contains(".asmx", StringComparison.OrdinalIgnoreCase)
            || f.FullPath.EndsWith("Service.cs", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var lines = File.ReadAllLines(full);
                var hasWebMethod = lines.Any(l => l.Contains("[WebMethod", StringComparison.Ordinal));
                if (!hasWebMethod) continue;
                for (var i = 0; i < lines.Length; i++)
                {
                    if (lines[i].Contains("ex.Message", StringComparison.Ordinal))
                    {
                        risks.Add(new HldRiskItem(
                            "R7",
                            "Medium",
                            $"[R7 Medium] WebMethod/ASMX returns ex.Message to client ({rel}:{i + 1}); to verify.",
                            "Returning raw exception messages leaks internal stack, SQL, or path details to callers.",
                            "Log detailed exceptions server-side and return sanitized error codes/messages to clients."));
                        return;
                    }
                }
            }
            catch (IOException) { }
        }
    }

    private static void EvaluateR8NoTests(IReadOnlyList<Fact> facts, IReadOnlyList<(string FullPath, string RelPath)> files, List<HldRiskItem> risks)
    {
        var hasTestProject = facts.Any(f => f.Type == EntityType.Project && f.Name.Contains("Test", StringComparison.OrdinalIgnoreCase))
            || files.Any(f => f.FullPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) && f.RelPath.Contains("Test", StringComparison.OrdinalIgnoreCase));
        if (hasTestProject) return;

        var hasTestAttr = false;
        foreach (var (full, _) in files.Where(f => f.FullPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                if (TestAttrRegex.IsMatch(File.ReadAllText(full)))
                {
                    hasTestAttr = true;
                    break;
                }
            }
            catch (IOException) { }
        }

        if (!hasTestAttr)
        {
            var firstProj = facts.FirstOrDefault(f => f.Type == EntityType.Project);
            var loc = firstProj is not null ? DocumentPageBudgets.FormatRelativeLocation(firstProj) : "Solution";
            risks.Add(new HldRiskItem(
                "R8",
                "Medium",
                $"[R8 Medium] No test project or [Test]/[TestMethod]/[Fact] attributes detected in solution ({loc}); to verify.",
                "Absence of automated tests increases regression risk during refactoring, security fixes, or framework upgrades.",
                "Add a unit/integration test project covering core business rules, authorization, and repository contracts."));
        }
    }

    private static void EvaluatePresentationSql(IReadOnlyList<Fact> facts, List<HldRiskItem> risks)
    {
        var matches = facts.Where(f => f.Type == EntityType.Integration
            && (f.NaturalKey.Contains(":data:", StringComparison.OrdinalIgnoreCase) || f.Name.Contains("Sql", StringComparison.OrdinalIgnoreCase))
            && ((f.Location.FilePath ?? "").EndsWith(".aspx.cs", StringComparison.OrdinalIgnoreCase)
                || (f.Location.FilePath ?? "").Contains("Web", StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        if (matches.Length == 0) return;

        var loc = DocumentPageBudgets.FormatRelativeLocation(matches[0]);
        risks.Add(new HldRiskItem(
            "PRES-SQL",
            "High",
            $"[High] Direct SQL/data access from presentation layer ({matches.Length} site(s), e.g. {loc}); to verify.",
            "Coupling UI code-behind directly to SQL bypasses business/data layers and complicates security/transaction control.",
            "Refactor direct SQL calls in .aspx.cs pages into Business/Data repository methods."));
    }

    private static void EvaluateDiagnosticPages(IReadOnlyList<Fact> facts, List<HldRiskItem> risks)
    {
        var matches = facts.Where(f => f.Type == EntityType.Page
            && (f.Name.StartsWith("diag", StringComparison.OrdinalIgnoreCase)
                || f.Name.Contains("diagnostic", StringComparison.OrdinalIgnoreCase)
                || f.Name.Contains("ErrorLog", StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        if (matches.Length == 0) return;

        var names = string.Join(", ", matches.Select(m => m.Name).Distinct(StringComparer.OrdinalIgnoreCase).Take(4));
        var loc = DocumentPageBudgets.FormatRelativeLocation(matches[0]);
        risks.Add(new HldRiskItem(
            "DIAG-PAGE",
            "Medium",
            $"[Medium] Diagnostic/test page(s) detected ({names} at {loc}); to verify production exclusion.",
            "Unrestricted diagnostic pages can expose environment configuration, logs, or internal state in production.",
            "Confirm diagnostic pages are excluded from production builds or gated behind strict admin authorization."));
    }

    private static string NormalizeProcName(string name)
    {
        var cleaned = name.Replace("[", "", StringComparison.Ordinal).Replace("]", "", StringComparison.Ordinal).Trim();
        var dot = cleaned.LastIndexOf('.');
        return dot >= 0 ? cleaned[(dot + 1)..] : cleaned;
    }
}
