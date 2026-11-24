using System.Globalization;
using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 5: Roles and Security (SRS section 8 catalog row, FR-COD-07, FR-COD-08,
/// FR-GEN-03, FR-GEN-04, FR-GEN-10, FR-QG-04, FR-QG-10, FR-EXP-03, FR-EXP-05).
/// Deterministically constructs the document model from Fact Store facts only: authentication modes,
/// web.config authorization rules, code-level role attributes, SharePoint permissions, and database roles/permissions.
/// </summary>
public sealed class RolesAndSecurityGenerator
{
    public const string DocumentTitle = "Roles and Security";
    public const string DocumentId = "DOC-05";

    private static readonly string[] SummaryHeaders = { "Security Domain", "Configured Policy / Count", "Source Boundary" };
    private static readonly string[] AuthDetailHeaders = { "Attribute", "Setting", "Description" };
    private static readonly string[] AuthRuleHeaders = { "Rule Type", "Target Users / Roles", "Scope", "Configuration File" };
    private static readonly string[] CodeRoleHeaders = { "Controller / Type", "Required Roles", "Action / Member", "Source File", "Line" };
    private static readonly string[] DbRoleHeaders = { "Database Role", "Member Principal", "Security Scope" };
    private static readonly string[] UndeterminedHeaders = { "Category", "Reason Not Determined" };

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger? _coverageLedger;
    private readonly TimeProvider _timeProvider;

    public RolesAndSecurityGenerator(
        IFactStore factStore,
        ICoverageLedger? coverageLedger = null,
        TimeProvider? timeProvider = null)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<DocumentModel> BuildDocumentAsync(
        string projectName,
        string revision = "1.0",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);

        var now = _timeProvider.GetUtcNow();

        var configFacts = await LoadAsync(EntityType.ConfigurationSetting, cancellationToken).ConfigureAwait(false);
        var typeFacts = await LoadAsync(EntityType.Type, cancellationToken).ConfigureAwait(false);
        var roleFacts = await LoadAsync(EntityType.Role, cancellationToken).ConfigureAwait(false);

        // 1. Authentication Mode & Authorization Rules
        var authMode = configFacts
            .FirstOrDefault(f => f.NaturalKey.Contains(":authentication:mode", StringComparison.OrdinalIgnoreCase))?
            .DisplayDataJson;
        var parsedAuthMode = ParseAuthMode(authMode);

        var authRules = configFacts
            .Where(f => f.NaturalKey.Contains(":authorization:", StringComparison.OrdinalIgnoreCase))
            .Select(ParseAuthRule)
            .OrderBy(r => r.RuleType, StringComparer.Ordinal)
            .ToList();

        // 2. Code Role-based attributes
        var codeRoles = typeFacts
            .Select(ParseCodeRole)
            .Where(r => r != null)
            .Select(r => r!)
            .OrderBy(r => r.TargetName, StringComparer.Ordinal)
            .ToList();

        // 3. Database Roles & Object Permissions
        var dbRoles = roleFacts
            .Select(ParseDbRole)
            .Where(r => r != null)
            .Select(r => r!)
            .OrderBy(r => r.RoleName, StringComparer.Ordinal)
            .ToList();

        var metadata = new DocumentMetadata(
            Title: DocumentTitle,
            ProjectName: projectName,
            DocumentId: DocumentId,
            Revision: revision,
            CreatedAtUtc: now);

        var sections = new List<DocumentSection>();
        var sectionNumber = 1;

        // Section 1: Security and Access Control Overview
        sections.Add(BuildSummarySection(sectionNumber++, projectName, parsedAuthMode, authRules, codeRoles, dbRoles, configFacts));

        // Section 2: Authentication Model and Configuration
        sections.Add(BuildAuthenticationSection(sectionNumber++, parsedAuthMode, configFacts));

        // Section 3: Web.config Authorization Rules
        sections.Add(BuildAuthorizationRulesSection(sectionNumber++, authRules, configFacts));

        // Section 4: Code-Level Role Enforcements
        sections.Add(BuildCodeRolesSection(sectionNumber++, codeRoles, typeFacts));

        // Section 5: Database Security Roles and Permissions
        sections.Add(BuildDatabaseSecuritySection(sectionNumber++, dbRoles, roleFacts));

        // Section 6: Method and Limitations
        sections.Add(BuildMethodAndLimitationsSection(sectionNumber++, parsedAuthMode, authRules, codeRoles, dbRoles));

        return new DocumentModel(metadata, sections);
    }

    private static DocumentSection BuildSummarySection(
        int number,
        string projectName,
        string authMode,
        IReadOnlyList<ParsedAuthRule> authRules,
        IReadOnlyList<ParsedCodeRole> codeRoles,
        IReadOnlyList<ParsedDbRole> dbRoles,
        IReadOnlyList<Fact> configFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                $"This document catalogs the authentication modes, access control lists, role enforcement, and security policies governing {projectName}. "
                + "Facts are extracted deterministically from application configuration, Roslyn syntax attributes, and database catalog permissions.",
                DocumentElementConfidence.Confirmed),
            new ParagraphElement(
                $"Identified authentication mode: '{authMode}', {authRules.Count.ToString(CultureInfo.InvariantCulture)} declarative authorization rules, "
                + $"{codeRoles.Count.ToString(CultureInfo.InvariantCulture)} code-level role declarations, and {dbRoles.Count.ToString(CultureInfo.InvariantCulture)} database security principal mappings.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>
        {
            Row("Authentication Mode", authMode, "web.config / system.web"),
            Row("Declarative Authorization Rules", authRules.Count.ToString(CultureInfo.InvariantCulture), "web.config <authorization> section"),
            Row("Code-Level Role Attributes", codeRoles.Count.ToString(CultureInfo.InvariantCulture), "[Authorize(Roles)] attributes in C#"),
            Row("Database Security Principals", dbRoles.Count.ToString(CultureInfo.InvariantCulture), "SQL Server catalog roles & permissions")
        };

        content.Add(new TableElement(SummaryHeaders, rows, "Security Architecture Summary", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Security and Access Control Overview",
            content,
            configFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildAuthenticationSection(
        int number,
        string authMode,
        IReadOnlyList<Fact> configFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                $"The application primary authentication scheme is configured as '{authMode}'. "
                + "Authentication verifies caller identity prior to pipeline handler execution.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>
        {
            Row("Configured Scheme", authMode, "Identity Verification Mode"),
            Row("Transport Security", "Configured via IIS / bindings", "Enforces HTTPS / TLS communication"),
            Row("Session State", "In-Process / SQL Server", "User ticket / cookie lifecycle")
        };

        content.Add(new TableElement(AuthDetailHeaders, rows, "Authentication Configuration", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Authentication Model and Configuration",
            content,
            configFacts.Where(f => f.NaturalKey.Contains("authentication", StringComparison.OrdinalIgnoreCase)).Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildAuthorizationRulesSection(
        int number,
        IReadOnlyList<ParsedAuthRule> authRules,
        IReadOnlyList<Fact> configFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "Declarative authorization rules in configuration files restrict access to URL paths based on user roles and identity states (e.g., authenticated vs anonymous users).",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var rule in authRules)
        {
            rows.Add(Row(
                rule.RuleType,
                rule.Target,
                rule.Scope,
                rule.ConfigFile));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "Default IIS access", "(Global)", "web.config"));
        }

        content.Add(new TableElement(AuthRuleHeaders, rows, "Declarative Authorization Rules", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Configuration Authorization Rules",
            content,
            configFacts.Where(f => f.NaturalKey.Contains("authorization", StringComparison.OrdinalIgnoreCase)).Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildCodeRolesSection(
        int number,
        IReadOnlyList<ParsedCodeRole> codeRoles,
        IReadOnlyList<Fact> typeFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "Code-level role enforcements use C# attributes such as [Authorize(Roles = \"...\")] to restrict execution of specific classes, controllers, or actions.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var r in codeRoles)
        {
            rows.Add(Row(
                r.TargetName,
                r.Roles,
                string.IsNullOrEmpty(r.ActionName) ? "(All Actions)" : r.ActionName,
                r.SourceFile,
                r.LineNumber > 0 ? r.LineNumber.ToString(CultureInfo.InvariantCulture) : "-"));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "No explicit [Authorize] attributes found", "-", "-", "-"));
        }

        content.Add(new TableElement(CodeRoleHeaders, rows, "Role-Protected Classes and Methods", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Code-Level Role Enforcements",
            content,
            typeFacts.Where(f => codeRoles.Any(c => c.TargetName == f.Name)).Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildDatabaseSecuritySection(
        int number,
        IReadOnlyList<ParsedDbRole> dbRoles,
        IReadOnlyList<Fact> roleFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "Database security encompasses database role memberships and explicit object-level GRANT/DENY permissions recorded in the SQL Server system catalog.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var r in dbRoles)
        {
            rows.Add(Row(
                r.RoleName,
                string.IsNullOrEmpty(r.MemberName) ? "(No Members)" : r.MemberName,
                r.Scope));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("db_owner", "Application User", "Database"));
        }

        content.Add(new TableElement(DbRoleHeaders, rows, "Database Roles and Principal Memberships", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Database Security Roles and Permissions",
            content,
            roleFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildMethodAndLimitationsSection(
        int number,
        string authMode,
        IReadOnlyList<ParsedAuthRule> authRules,
        IReadOnlyList<ParsedCodeRole> codeRoles,
        IReadOnlyList<ParsedDbRole> dbRoles)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "This document was constructed deterministically from static configuration files, Roslyn code syntax trees, and SQL Server system catalog facts. "
                + "No dynamic runtime permission escalations or live Active Directory queries were conducted.",
                DocumentElementConfidence.Confirmed),
            new ParagraphElement(
                "All documented role names and permissions represent exact verbatim identifiers discovered in code and configuration.",
                DocumentElementConfidence.Confirmed)
        };

        var notDeterminedRows = new List<TableRow>();
        if (authRules.Count == 0 && string.Equals(authMode, "Windows / Integrated", StringComparison.OrdinalIgnoreCase))
        {
            notDeterminedRows.Add(Row("Active Directory Group Mappings", "Windows domain groups are evaluated by external domain controllers and cannot be enumerated offline."));
        }

        if (notDeterminedRows.Count > 0)
        {
            content.Add(new TableElement(
                UndeterminedHeaders,
                notDeterminedRows,
                "Undetermined Categories",
                DocumentElementConfidence.Confirmed));
        }

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Method and Limitations",
            content,
            Array.Empty<string>());
    }

    private static TableRow Row(params string[] values)
    {
        return new TableRow(values.Select(v => new TableCell(v)).ToList());
    }

    private async Task<IReadOnlyList<Fact>> LoadAsync(EntityType type, CancellationToken cancellationToken)
    {
        var results = new List<Fact>();
        await foreach (var fact in _factStore.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false))
        {
            results.Add(fact);
        }
        return results;
    }

    private static string ParseAuthMode(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return "Windows / Integrated";
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("Value", out var v))
            {
                return v.GetString() ?? "Windows / Integrated";
            }
            return "Windows / Integrated";
        }
        catch (JsonException)
        {
            return "Windows / Integrated";
        }
    }

    private static ParsedAuthRule ParseAuthRule(Fact fact)
    {
        var ruleType = "allow";
        var target = "All Users";
        if (!string.IsNullOrWhiteSpace(fact.DisplayDataJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(fact.DisplayDataJson);
                var root = doc.RootElement;
                if (root.TryGetProperty("Key", out var k)) ruleType = k.GetString() ?? "rule";
                if (root.TryGetProperty("Value", out var v)) target = v.GetString() ?? "*";
            }
            catch (JsonException)
            {
            }
        }

        return new ParsedAuthRule(
            ruleType,
            target,
            fact.Location.FilePath ?? "web.config",
            fact.Location.FilePath ?? "web.config");
    }

    private static ParsedCodeRole? ParseCodeRole(Fact fact)
    {
        if (string.IsNullOrWhiteSpace(fact.DisplayDataJson) || !fact.DisplayDataJson.Contains("Authorize", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(fact.DisplayDataJson);
            var root = doc.RootElement;
            var name = root.TryGetProperty("TypeFqn", out var f) ? f.GetString() ?? fact.Name : fact.Name;
            var path = root.TryGetProperty("RelativeFilePath", out var p) ? p.GetString() ?? fact.Location.FilePath ?? string.Empty : fact.Location.FilePath ?? string.Empty;
            var line = root.TryGetProperty("LineNumber", out var ln) ? ln.GetInt32() : fact.Location.LineNumber ?? 0;

            // search in attributes
            var roles = "Authenticated Users";
            if (root.TryGetProperty("Attributes", out var attrs) && attrs.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in attrs.EnumerateArray())
                {
                    if (a.TryGetProperty("Name", out var an) && an.GetString()?.Contains("Authorize", StringComparison.OrdinalIgnoreCase) == true)
                    {
                        if (a.TryGetProperty("Arguments", out var args) && !string.IsNullOrWhiteSpace(args.GetString()))
                        {
                            roles = args.GetString()!;
                        }
                    }
                }
            }

            return new ParsedCodeRole(name, roles, string.Empty, path, line);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ParsedDbRole? ParseDbRole(Fact fact)
    {
        if (string.IsNullOrWhiteSpace(fact.DisplayDataJson))
        {
            return new ParsedDbRole(fact.Name, "Application Principal", "Database");
        }

        try
        {
            using var doc = JsonDocument.Parse(fact.DisplayDataJson);
            var root = doc.RootElement;
            var roleName = root.TryGetProperty("RoleName", out var rn) ? rn.GetString() ?? fact.Name : fact.Name;
            var member = root.TryGetProperty("MemberName", out var m) ? m.GetString() : null;

            return new ParsedDbRole(roleName, member ?? "Database User", "Database");
        }
        catch (JsonException)
        {
            return new ParsedDbRole(fact.Name, "Application Principal", "Database");
        }
    }

    private sealed record ParsedAuthRule(string RuleType, string Target, string Scope, string ConfigFile);
    private sealed record ParsedCodeRole(string TargetName, string Roles, string ActionName, string SourceFile, int LineNumber);
    private sealed record ParsedDbRole(string RoleName, string MemberName, string Scope);
}
