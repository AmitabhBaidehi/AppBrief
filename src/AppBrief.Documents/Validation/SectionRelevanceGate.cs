using System.Text.RegularExpressions;
using AppBrief.Contracts.Ai;

namespace AppBrief.Documents.Validation;

/// <summary>A statement rejected by the section-topic relevance gate.</summary>
/// <param name="StatementId">Identifier of the rejected statement.</param>
/// <param name="Rule">Rule that rejected it: <c>irrelevant-target-framework</c>, <c>duplicate-target-framework</c>, or <c>off-topic</c>.</param>
/// <param name="Excerpt">Short reason or excerpt.</param>
public sealed record RelevanceIssue(string StatementId, string Rule, string Excerpt);

/// <summary>
/// Deterministic relevance gate ensuring AI statements match the section topic and that
/// target-framework/csproj statements appear at most once in Architecture/Technology sections.
/// </summary>
public static class SectionRelevanceGate
{
    private static readonly Regex TargetFrameworkPattern = new(
        @"(targets\s+\.?net|targetframework|\.csproj\b|\b\.net\s*framework\s*\d|\bnet\d+\.\d+\b|\bnetstandard\b)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly string[] RisksDecisionsKeywords =
    {
        "risk", "decision", "confirm", "verify", "assum", "debt", "coupl", "depend",
        "layer", "boundary", "secret", "password", "token", "connection", "config",
        "auth", "security", "upload", "diag", "error", "exception", "log", "legacy",
        "framework", "external", "integrat", "database", "sql", "missing", "unknown",
        "gap", "limitation", "recommend", "review", "concern", "impact", "exposure",
        "protect", "encrypt", "asmx", "service"
    };

    private static readonly string[] ErrorSecurityKeywords =
    {
        "error", "exception", "try", "catch", "finally", "throw", "log", "logger",
        "audit", "trace", "security", "auth", "permission", "role", "csrf",
        "antiforgery", "xss", "sql", "injection", "validat", "sanitiz", "secret",
        "password", "token", "encrypt", "connection", "upload", "diag", "session",
        "cookie", "header", "access", "verify", "policy", "protect", "https", "tls",
        "web.config", "asmx"
    };

    /// <summary>Returns one issue per off-topic or misplaced target-framework statement.</summary>
    public static IReadOnlyList<RelevanceIssue> Check(string sectionId, IEnumerable<AISectionStatement> statements)
    {
        ArgumentNullException.ThrowIfNull(sectionId);
        ArgumentNullException.ThrowIfNull(statements);

        var issues = new List<RelevanceIssue>();
        var allowsTargetFramework = sectionId.Equals("architecture", StringComparison.OrdinalIgnoreCase)
            || sectionId.Equals("project-overview", StringComparison.OrdinalIgnoreCase);
        var seenTargetFramework = false;

        foreach (var statement in statements)
        {
            var text = statement.Text ?? string.Empty;
            if (TargetFrameworkPattern.IsMatch(text))
            {
                if (!allowsTargetFramework)
                {
                    issues.Add(new RelevanceIssue(statement.StatementId, "irrelevant-target-framework", sectionId));
                    continue;
                }

                if (seenTargetFramework)
                {
                    issues.Add(new RelevanceIssue(statement.StatementId, "duplicate-target-framework", sectionId));
                    continue;
                }

                seenTargetFramework = true;
            }

            if (sectionId.Equals("risks-decisions", StringComparison.OrdinalIgnoreCase)
                && !ContainsAnyKeyword(text, RisksDecisionsKeywords))
            {
                issues.Add(new RelevanceIssue(statement.StatementId, "off-topic", "risks-decisions"));
            }
            else if (sectionId.Equals("error-security", StringComparison.OrdinalIgnoreCase)
                && !ContainsAnyKeyword(text, ErrorSecurityKeywords))
            {
                issues.Add(new RelevanceIssue(statement.StatementId, "off-topic", "error-security"));
            }
        }

        return issues;
    }

    private static bool ContainsAnyKeyword(string text, string[] keywords) =>
        keywords.Any(keyword => text.Contains(keyword, StringComparison.OrdinalIgnoreCase));
}
