using System.Globalization;
using AppBrief.Contracts.Ai;

namespace AppBrief.Documents.Validation;

/// <summary>A statement rejected by the narrative style gate.</summary>
/// <param name="StatementId">Identifier of the rejected statement.</param>
/// <param name="Rule">Rule that rejected it: <c>filler-phrase</c> or <c>statement-too-long</c>.</param>
/// <param name="Excerpt">Masked excerpt that triggered the rule.</param>
public sealed record StyleIssue(string StatementId, string Rule, string Excerpt);

/// <summary>
/// Deterministic language gate for AI-written narrative statements. It removes the phrasing that turns
/// an engineering section into filler: stock marketing phrases and sentences that pack several claims
/// into one. Nothing here judges meaning; it only rejects forms that never belong in a design document.
/// </summary>
public static class NarrativeStyleGate
{
    /// <summary>Maximum words allowed in one narrative statement.</summary>
    public const int MaxStatementWords = 35;

    private static readonly string[] FillerPhrases =
    {
        "in today's",
        "in the realm of",
        "it is important to note",
        "it is worth noting",
        "it should be noted",
        "needless to say",
        "comprehensive",
        "robust",
        "seamless",
        "leverage",
        "cutting-edge",
        "state of the art",
        "best-in-class",
        "world-class",
        "this document aims",
        "this document describes",
        "aims to provide",
        "plays a crucial role",
        "plays a vital role",
        "wide range of",
        "wide variety of"
    };

    /// <summary>Returns one issue per rejected statement, in statement order.</summary>
    /// <param name="statements">Statements proposed by the section writer.</param>
    /// <returns>Issues for statements that must not be written into the document.</returns>
    public static IReadOnlyList<StyleIssue> Check(IEnumerable<AISectionStatement> statements)
    {
        ArgumentNullException.ThrowIfNull(statements);
        var issues = new List<StyleIssue>();
        foreach (var statement in statements)
        {
            var text = statement.Text ?? string.Empty;
            var phrase = FillerPhrases.FirstOrDefault(candidate => text.Contains(candidate, StringComparison.OrdinalIgnoreCase));
            if (phrase is not null)
            {
                issues.Add(new StyleIssue(statement.StatementId, "filler-phrase", phrase));
                continue;
            }

            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            if (words > MaxStatementWords)
            {
                issues.Add(new StyleIssue(
                    statement.StatementId,
                    "statement-too-long",
                    string.Format(CultureInfo.InvariantCulture, "{0} words", words)));
            }
        }

        return issues;
    }
}
