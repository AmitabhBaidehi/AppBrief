namespace AppBrief.Documents.Traceability;

public enum DriftKind
{
    Matched,
    InDesignOnly,
    InCodeOnly
}

public sealed record DriftItem(
    string StepName,
    DriftKind Kind,
    string Detail);

public sealed record DriftReport(
    IReadOnlyList<DriftItem> Items,
    int MatchedCount,
    int InDesignOnlyCount,
    int InCodeOnlyCount);

/// <summary>
/// Compares as-designed flow steps against as-implemented code steps to report drift (FR-RTM-05, FR-RTM-08).
/// </summary>
public static class DriftAnalyzer
{
    public static DriftReport Compare(
        IReadOnlyList<string> designedSteps,
        IReadOnlyList<string> implementedSteps)
    {
        ArgumentNullException.ThrowIfNull(designedSteps);
        ArgumentNullException.ThrowIfNull(implementedSteps);

        var normalizedCode = implementedSteps
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var codeSet = new HashSet<string>(normalizedCode, StringComparer.OrdinalIgnoreCase);
        var matchedCode = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var items = new List<DriftItem>();

        foreach (var step in designedSteps.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var match = normalizedCode.FirstOrDefault(c =>
                c.Equals(step, StringComparison.OrdinalIgnoreCase) ||
                c.Contains(step, StringComparison.OrdinalIgnoreCase) ||
                step.Contains(c, StringComparison.OrdinalIgnoreCase));

            if (match is not null)
            {
                matchedCode.Add(match);
                items.Add(new DriftItem(step, DriftKind.Matched, $"Matched implemented step '{match}'."));
            }
            else
            {
                items.Add(new DriftItem(step, DriftKind.InDesignOnly, "Present in supplied flow diagram but not found in code."));
            }
        }

        foreach (var codeStep in codeSet.Where(c => !matchedCode.Contains(c)).OrderBy(c => c, StringComparer.Ordinal))
        {
            items.Add(new DriftItem(codeStep, DriftKind.InCodeOnly, "Implemented in code but absent from supplied flow diagram."));
        }

        return new DriftReport(
            items,
            items.Count(i => i.Kind == DriftKind.Matched),
            items.Count(i => i.Kind == DriftKind.InDesignOnly),
            items.Count(i => i.Kind == DriftKind.InCodeOnly));
    }
}
