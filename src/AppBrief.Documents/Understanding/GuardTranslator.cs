using System.Text.RegularExpressions;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;
using AppBrief.Documents.Writers;

namespace AppBrief.Documents.Understanding;

public sealed record TranslatedRule(
    string RuleName,
    string ConditionInWords,
    string Outcome,
    string Location);

/// <summary>
/// Translates raw C# guard/decision expressions into plain business-language conditions.
/// Never emits raw "GuardCondition:" prefixes.
/// </summary>
public static partial class GuardTranslator
{
    private static readonly Regex NullCheckRegex = new(@"^\s*([A-Za-z_][A-Za-z0-9_.]*)\s*(?:==|is)\s*null\s*$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex NotNullCheckRegex = new(@"^\s*([A-Za-z_][A-Za-z0-9_.]*)\s*(?:!=|is\s+not)\s*null\s*$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex BlankStringRegex = new(@"^\s*string\.IsNullOr(?:WhiteSpace|Empty)\s*\(\s*([A-Za-z_][A-Za-z0-9_.]*)\s*\)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex NotCanMethodRegex = new(@"!\s*(?:[A-Za-z_][A-Za-z0-9_.]*\.)?Can([A-Za-z0-9_]+)\s*\(", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex ClosedAdminRegex = new(@"status\s*==\s*""Closed"".*?!.*?(?:Can|IsAdmin|Manager)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex PositiveCheckRegex = new(@"^\s*([A-Za-z_][A-Za-z0-9_.]*)\s*<=\s*0\s*$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static string TranslateCondition(string? rawCondition)
    {
        if (string.IsNullOrWhiteSpace(rawCondition))
        {
            return "Condition not specified (code)";
        }

        var text = rawCondition.Trim();
        if (text.StartsWith("GuardCondition:", StringComparison.OrdinalIgnoreCase))
        {
            text = text["GuardCondition:".Length..].Trim();
        }
        var arrowIdx = text.IndexOf("->", StringComparison.Ordinal);
        if (arrowIdx > 0)
        {
            text = text[..arrowIdx].Trim();
        }

        if (ClosedAdminRegex.IsMatch(text))
        {
            return "Closing needs manager/admin rights";
        }

        var nullMatch = NullCheckRegex.Match(text);
        if (nullMatch.Success)
        {
            return $"{HumanizeIdentifier(nullMatch.Groups[1].Value)} must exist";
        }

        var notNullMatch = NotNullCheckRegex.Match(text);
        if (notNullMatch.Success)
        {
            return $"{HumanizeIdentifier(notNullMatch.Groups[1].Value)} is present";
        }

        var blankMatch = BlankStringRegex.Match(text);
        if (blankMatch.Success)
        {
            return $"{HumanizeIdentifier(blankMatch.Groups[1].Value)} is required";
        }

        var canMatch = NotCanMethodRegex.Match(text);
        if (canMatch.Success)
        {
            return $"Actor must be allowed to {SplitPascalCase(canMatch.Groups[1].Value)}";
        }

        var posMatch = PositiveCheckRegex.Match(text);
        if (posMatch.Success)
        {
            return $"{HumanizeIdentifier(posMatch.Groups[1].Value)} must be positive";
        }

        if (text.Contains("!IsAdminOrManager", StringComparison.OrdinalIgnoreCase))
        {
            return "Actor must be Admin or Manager";
        }

        var shortened = text.Length > 72 ? text[..69].TrimEnd() + "..." : text;
        return $"{shortened} (code)";
    }

    public static TranslatedRule TranslateFact(Fact ruleFact, int index)
    {
        ArgumentNullException.ThrowIfNull(ruleFact);
        var raw = ruleFact.Name ?? string.Empty;
        var arrowIdx = raw.IndexOf("->", StringComparison.Ordinal);
        var condRaw = arrowIdx > 0 ? raw[..arrowIdx].Trim() : raw.Trim();
        var outcome = arrowIdx > 0 ? raw[(arrowIdx + 2)..].Trim() : "Enforce rule";

        return new TranslatedRule(
            $"BR-{index:D2}",
            TranslateCondition(condRaw),
            outcome,
            DocumentPageBudgets.FormatRelativeLocation(ruleFact));
    }

    public static TableElement BuildBusinessRulesTable(IReadOnlyList<TranslatedRule> rules, string caption = "Business rules", int maxRows = 25)
    {
        var headers = new[] { "Rule", "Condition in words", "Outcome", "Location" };
        var rows = rules.Take(maxRows).Select(r => new TableRow(new[]
        {
            new TableCell(r.RuleName),
            new TableCell(DocumentPageBudgets.TruncateCell(r.ConditionInWords)),
            new TableCell(DocumentPageBudgets.TruncateCell(r.Outcome)),
            new TableCell(DocumentPageBudgets.TruncateCell(r.Location))
        })).ToArray();

        return new TableElement(headers, rows, caption, DocumentElementConfidence.Confirmed);
    }

    private static string HumanizeIdentifier(string ident)
    {
        var lastDot = ident.LastIndexOf('.');
        var name = lastDot >= 0 ? ident[(lastDot + 1)..] : ident;
        name = name.TrimStart('_');
        if (name.Length == 0) return "Value";
        return char.ToUpperInvariant(name[0]) + name[1..];
    }

    private static string SplitPascalCase(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "perform action";
        var chars = new List<char>(s.Length + 6);
        for (var i = 0; i < s.Length; i++)
        {
            if (i > 0 && char.IsUpper(s[i]) && char.IsLower(s[i - 1]))
            {
                chars.Add(' ');
            }
            chars.Add(char.ToLowerInvariant(s[i]));
        }
        return new string(chars.ToArray());
    }
}
