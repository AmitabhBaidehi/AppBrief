using System.Globalization;
using System.Text.RegularExpressions;
using AppBrief.Contracts.Facts;
using AppBrief.Core.Security;

namespace AppBrief.Documents.Validation;

/// <summary>A deterministic inferred finding with file:line evidence.</summary>
/// <param name="RuleId">Deterministic rule identifier.</param>
/// <param name="Text">Finding text (uses "to verify" wording, never "vulnerable", and never exposes secret values).</param>
/// <param name="FactIds">Supporting Fact IDs from the Fact Store.</param>
/// <param name="Locations">Supporting file:line locations.</param>
public sealed record DeterministicFinding(
    string RuleId,
    string Text,
    IReadOnlyList<string> FactIds,
    IReadOnlyList<string> Locations);

/// <summary>
/// Deterministic rules for "Risks and decisions to confirm" and "Error handling and security patterns".
/// All findings are tagged INFERRED, include file:line evidence, and use "to verify" wording.
/// </summary>
public static class DeterministicRiskSecurityRules
{
    private static readonly Regex SecretKeyPattern = new(
        @"(password|secret|token|connectionString)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex UploadOrFileWritePattern = new(
        @"(FileUpload|SaveAs|HttpPostedFile|File\.WriteAllBytes|File\.WriteAllText|File\.WriteAllLines)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex DiagPagePattern = new(
        @"(?:^|[/\\._-])(diag|diagnostic|test|debug|healthcheck)(?:[/\\._-]|$)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex SecurityErrorTypePattern = new(
        @"(Csrf|Authorization|Permission|Logger)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex SoapEvidencePattern = new(
        @"(SOAP|WebMethod)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Evaluates deterministic risk, security, and error-handling rules for the given section.</summary>
    public static IReadOnlyList<DeterministicFinding> Evaluate(string sectionId, IReadOnlyList<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(sectionId);
        ArgumentNullException.ThrowIfNull(facts);

        var isRisks = sectionId.Equals("risks-decisions", StringComparison.OrdinalIgnoreCase);
        var isErrorSecurity = sectionId.Equals("error-security", StringComparison.OrdinalIgnoreCase);
        if (!isRisks && !isErrorSecurity)
        {
            return Array.Empty<DeterministicFinding>();
        }

        var findings = new List<DeterministicFinding>();
        var ordered = facts
            .OrderBy(f => f.Location.FilePath ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(f => f.Location.LineNumber ?? 0)
            .ThenBy(f => f.Name, StringComparer.Ordinal)
            .ToArray();

        if (isRisks)
        {
            AddSecretConfigFinding(ordered, findings);
            AddPresentationSqlFinding(ordered, findings);
            AddWebUploadFinding(ordered, findings);
            AddDiagnosticPageFinding(ordered, findings);
            AddAsmxEndpointFinding(ordered, findings);
        }

        if (isErrorSecurity)
        {
            AddSecurityErrorTypesFinding(ordered, findings);
            AddSecretConfigFinding(ordered, findings);
            AddWebUploadFinding(ordered, findings);
            AddAsmxEndpointFinding(ordered, findings);
        }

        return findings;
    }

    private static void AddSecretConfigFinding(Fact[] facts, List<DeterministicFinding> findings)
    {
        var matches = facts
            .Where(f => f.Type == EntityType.ConfigurationSetting
                && IsConfigFile(f.Location.FilePath)
                && IsAppOrConnectionSection(f)
                && SecretKeyPattern.IsMatch(ExtractConfigKeyName(f)))
            .ToArray();

        if (matches.Length == 0) return;

        var keyNames = matches
            .Select(ExtractConfigKeyName)
            .Where(k => !string.IsNullOrWhiteSpace(k))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var locations = FormatLocations(matches);
        var factIds = matches.Select(m => m.Id.Value).Distinct(StringComparer.Ordinal).ToArray();

        findings.Add(new DeterministicFinding(
            "secret-bearing-config",
            SecretMasker.Mask($"Secret-bearing settings present (keys: {string.Join(", ", keyNames)}); to verify protection (encrypted section / external store) ({string.Join(", ", locations)})."),
            factIds,
            locations));
    }

    private static void AddPresentationSqlFinding(Fact[] facts, List<DeterministicFinding> findings)
    {
        var matches = facts
            .Where(IsPresentationSqlFact)
            .ToArray();

        if (matches.Length == 0) return;

        var locations = FormatLocations(matches);
        var factIds = matches.Select(m => m.Id.Value).Distinct(StringComparer.Ordinal).ToArray();

        findings.Add(new DeterministicFinding(
            "presentation-sql-layering",
            SecretMasker.Mask($"Data access from presentation layer (layering) to verify ({string.Join(", ", locations)})."),
            factIds,
            locations));
    }

    private static void AddWebUploadFinding(Fact[] facts, List<DeterministicFinding> findings)
    {
        var matches = facts
            .Where(f => f.Type is EntityType.Integration or EntityType.Member or EntityType.Rule or EntityType.Page
                && !(f.Location.FilePath?.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase) ?? false)
                && IsWebProjectFact(f)
                && (UploadOrFileWritePattern.IsMatch(f.Name)
                    || UploadOrFileWritePattern.IsMatch(f.NaturalKey)
                    || (f.DisplayDataJson is not null && UploadOrFileWritePattern.IsMatch(f.DisplayDataJson))))
            .ToArray();

        if (matches.Length == 0) return;

        var locations = FormatLocations(matches);
        var factIds = matches.Select(m => m.Id.Value).Distinct(StringComparer.Ordinal).ToArray();

        findings.Add(new DeterministicFinding(
            "web-file-upload-write",
            SecretMasker.Mask($"File upload or file write in Web project; to verify upload validation and storage location ({string.Join(", ", locations)})."),
            factIds,
            locations));
    }

    private static void AddDiagnosticPageFinding(Fact[] facts, List<DeterministicFinding> findings)
    {
        var matches = facts
            .Where(f => f.Type is EntityType.Page or EntityType.Route or EntityType.Feature or EntityType.Document
                && (DiagPagePattern.IsMatch(f.Name) || (!string.IsNullOrWhiteSpace(f.Location.FilePath) && DiagPagePattern.IsMatch(f.Location.FilePath)))
                && (f.Type == EntityType.Page || HasWebPageExtension(f.Location.FilePath) || HasWebPageExtension(f.Name)))
            .ToArray();

        if (matches.Length == 0) return;

        var names = matches.Select(m => m.Name).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase);
        var locations = FormatLocations(matches);
        var factIds = matches.Select(m => m.Id.Value).Distinct(StringComparer.Ordinal).ToArray();

        findings.Add(new DeterministicFinding(
            "diagnostic-test-pages",
            SecretMasker.Mask($"Diagnostic/test page(s) detected ({string.Join(", ", names)}); confirm excluded from production and to verify access controls ({string.Join(", ", locations)})."),
            factIds,
            locations));
    }

    private static void AddAsmxEndpointFinding(Fact[] facts, List<DeterministicFinding> findings)
    {
        var matches = facts
            .Where(IsAsmxEndpointFact)
            .ToArray();

        if (matches.Length == 0) return;

        var hasSoapEvidence = matches.Any(f =>
            SoapEvidencePattern.IsMatch(f.Name)
            || SoapEvidencePattern.IsMatch(f.NaturalKey)
            || (f.DisplayDataJson is not null && SoapEvidencePattern.IsMatch(f.DisplayDataJson)));
        var serviceLabel = hasSoapEvidence
            ? "ASMX web service (SOAP/WebMethod binding)"
            : "ASMX web service";
        var names = matches.Select(m => m.Name).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase);
        var locations = FormatLocations(matches);
        var factIds = matches.Select(m => m.Id.Value).Distinct(StringComparer.Ordinal).ToArray();

        findings.Add(new DeterministicFinding(
            "asmx-service-auth",
            SecretMasker.Mask($"{serviceLabel} endpoint(s) ({string.Join(", ", names)}); to verify authentication/authorization ({string.Join(", ", locations)})."),
            factIds,
            locations));
    }

    private static void AddSecurityErrorTypesFinding(Fact[] facts, List<DeterministicFinding> findings)
    {
        var matches = facts
            .Where(f => f.Type == EntityType.Type
                && !IsExcludedDtoOrEnumType(f)
                && SecurityErrorTypePattern.IsMatch(f.Name))
            .ToArray();

        foreach (var match in matches)
        {
            var location = FormatLocation(match);
            findings.Add(new DeterministicFinding(
                "security-error-type",
                SecretMasker.Mask($"Security/Error-handling pattern type {match.Name} ({location}); to verify enforcement and coverage."),
                new[] { match.Id.Value },
                new[] { location }));
        }
    }

    /// <summary>Returns true if a Type fact is a DTO or enum that should be excluded from security/error-handling patterns.</summary>
    public static bool IsExcludedDtoOrEnumType(Fact fact)
    {
        var name = fact.Name ?? string.Empty;
        if (name.EndsWith("Dto", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith("Enum", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(fact.DisplayDataJson)
            && (fact.DisplayDataJson.Contains("\"Kind\":\"Enum\"", StringComparison.OrdinalIgnoreCase)
                || fact.DisplayDataJson.Contains("\"TypeKind\":\"Enum\"", StringComparison.OrdinalIgnoreCase)
                || fact.DisplayDataJson.Contains("\"IsDto\":true", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return false;
    }

    /// <summary>Infers a concise security/error-handling role label for a pattern type.</summary>
    public static string InferSecurityErrorRole(string typeName)
    {
        if (typeName.Contains("Csrf", StringComparison.OrdinalIgnoreCase)) return "CSRF Protection";
        if (typeName.Contains("Authorization", StringComparison.OrdinalIgnoreCase)) return "Authorization";
        if (typeName.Contains("Permission", StringComparison.OrdinalIgnoreCase)) return "Permissions";
        if (typeName.Contains("Logger", StringComparison.OrdinalIgnoreCase)) return "Logging / Error Handling";
        return "Security / Error Handling";
    }

    private static bool IsAsmxEndpointFact(Fact fact)
    {
        if (fact.Type != EntityType.ServiceOperation)
        {
            return false;
        }

        var hasAsmxMarker = (!string.IsNullOrWhiteSpace(fact.Location.FilePath) && fact.Location.FilePath.Contains(".asmx", StringComparison.OrdinalIgnoreCase))
            || fact.Name.Contains(".asmx", StringComparison.OrdinalIgnoreCase)
            || fact.NaturalKey.Contains(".asmx", StringComparison.OrdinalIgnoreCase)
            || (fact.DisplayDataJson?.Contains(".asmx", StringComparison.OrdinalIgnoreCase) ?? false)
            || (fact.DisplayDataJson?.Contains("WebService", StringComparison.OrdinalIgnoreCase) ?? false)
            || fact.ExtractionMethod.Contains("WebService", StringComparison.OrdinalIgnoreCase)
            || SoapEvidencePattern.IsMatch(fact.Name)
            || SoapEvidencePattern.IsMatch(fact.NaturalKey)
            || (fact.DisplayDataJson is not null && SoapEvidencePattern.IsMatch(fact.DisplayDataJson));
        return hasAsmxMarker;
    }

    private static bool IsConfigFile(string? filePath) =>
        !string.IsNullOrWhiteSpace(filePath)
        && (filePath.EndsWith(".config", StringComparison.OrdinalIgnoreCase)
            || filePath.Contains("web.config", StringComparison.OrdinalIgnoreCase));

    private static bool IsAppOrConnectionSection(Fact fact) =>
        fact.NaturalKey.Contains("appSettings", StringComparison.OrdinalIgnoreCase)
        || fact.NaturalKey.Contains("connectionStrings", StringComparison.OrdinalIgnoreCase)
        || (fact.DisplayDataJson?.Contains("appSettings", StringComparison.OrdinalIgnoreCase) ?? false)
        || (fact.DisplayDataJson?.Contains("connectionStrings", StringComparison.OrdinalIgnoreCase) ?? false);

    private static string ExtractConfigKeyName(Fact fact)
    {
        if (!string.IsNullOrWhiteSpace(fact.Name) && !fact.Name.Contains(':', StringComparison.Ordinal))
        {
            return fact.Name;
        }

        var parts = fact.NaturalKey.Split(':', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[^1] : fact.Name;
    }

    private static bool IsPresentationSqlFact(Fact fact)
    {
        if (fact.Type != EntityType.Integration)
        {
            return false;
        }

        var path = fact.Location.FilePath ?? string.Empty;
        var inAspxCodeBehind = path.EndsWith(".aspx.cs", StringComparison.OrdinalIgnoreCase);
        var inWebProject = IsWebProjectFact(fact);
        if (!inAspxCodeBehind && !inWebProject)
        {
            return false;
        }

        var isDataFact = fact.NaturalKey.Contains(":data:", StringComparison.OrdinalIgnoreCase)
            || fact.Name.Contains("Sql", StringComparison.OrdinalIgnoreCase)
            || fact.Name.Contains("SELECT ", StringComparison.OrdinalIgnoreCase)
            || fact.Name.Contains("INSERT ", StringComparison.OrdinalIgnoreCase)
            || fact.Name.Contains("UPDATE ", StringComparison.OrdinalIgnoreCase)
            || fact.Name.Contains("DELETE ", StringComparison.OrdinalIgnoreCase)
            || (fact.DisplayDataJson is not null
                && (fact.DisplayDataJson.Contains("SqlConnection", StringComparison.OrdinalIgnoreCase)
                    || fact.DisplayDataJson.Contains("SqlCommand", StringComparison.OrdinalIgnoreCase)
                    || fact.DisplayDataJson.Contains("SELECT ", StringComparison.OrdinalIgnoreCase)
                    || fact.DisplayDataJson.Contains("Execute", StringComparison.OrdinalIgnoreCase)));
        return isDataFact;
    }

    private static bool IsWebProjectFact(Fact fact)
    {
        var path = fact.Location.FilePath ?? string.Empty;
        return path.EndsWith(".aspx.cs", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".ashx", StringComparison.OrdinalIgnoreCase)
            || path.Contains(".Web", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("Web/", StringComparison.OrdinalIgnoreCase)
            || path.Contains("/Web/", StringComparison.OrdinalIgnoreCase)
            || fact.NaturalKey.Contains(".Web:", StringComparison.OrdinalIgnoreCase)
            || fact.NaturalKey.StartsWith("Web:", StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasWebPageExtension(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && (value.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase)
            || value.EndsWith(".ashx", StringComparison.OrdinalIgnoreCase)
            || value.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase));

    private static string[] FormatLocations(IEnumerable<Fact> facts) =>
        facts.Select(FormatLocation).Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToArray();

    private static string FormatLocation(Fact fact)
    {
        if (!string.IsNullOrWhiteSpace(fact.Location.FilePath))
        {
            var line = fact.Location.LineNumber is int ln and > 0 ? ln : 1;
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1}", fact.Location.FilePath, line);
        }

        return fact.Location.DatabaseObject ?? fact.Location.DocumentLocation ?? "unknown:1";
    }
}
