using AppBrief.Core.Security;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Validation;

/// <summary>Result of evaluating a document against quality and pre-export checklist gates (FR-QG-02, FR-QG-11).</summary>
public sealed record DocumentQualityReport(
    string DocumentId,
    double QualityScore,
    double CitationCoveragePercent,
    int ConfirmedCount,
    int InferredCount,
    IReadOnlyList<string> ChecklistFailures)
{
    public bool PassesGate(double minimumScore = 80.0) =>
        ChecklistFailures.Count == 0 && QualityScore >= minimumScore;
}

/// <summary>
/// Evaluates generated <see cref="DocumentModel"/> instances for empty sections, placeholders,
/// unmasked secrets, confidence distribution, and citation coverage (FR-QG-02, FR-QG-07, FR-QG-11).
/// </summary>
public static class DocumentQualityGateEvaluator
{
    public static DocumentQualityReport Evaluate(DocumentModel document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var failures = new List<string>();
        int totalElements = 0;
        int confirmedCount = 0;
        int inferredCount = 0;
        int citedSections = 0;

        if (document.Sections.Count == 0)
        {
            failures.Add("Document contains no sections.");
        }

        foreach (var section in document.Sections)
        {
            if (section.Elements.Count == 0)
            {
                failures.Add($"Section '{section.Title}' is empty.");
            }

            if (section.FactIds is { Count: > 0 })
            {
                citedSections++;
            }

            foreach (var element in section.Elements)
            {
                totalElements++;
                var confidence = element switch
                {
                    ParagraphElement p => p.Confidence,
                    TableElement t => t.Confidence,
                    _ => DocumentElementConfidence.None
                };

                if (confidence == DocumentElementConfidence.Confirmed) confirmedCount++;
                else if (confidence == DocumentElementConfidence.Inferred) inferredCount++;

                foreach (var text in ExtractText(element))
                {
                    if (PromptSafetyFencing.ContainsDisallowedText(text, out var matched))
                    {
                        failures.Add($"Section '{section.Title}' contains disallowed text '{matched}'.");
                    }

                    if (!string.Equals(SecretMasker.Mask(text), text, StringComparison.Ordinal))
                    {
                        failures.Add($"Section '{section.Title}' may contain an unmasked secret.");
                    }
                }
            }
        }

        double citationPct = document.Sections.Count == 0
            ? 0.0
            : Math.Round(100.0 * citedSections / document.Sections.Count, 1);

        double score = 100.0 - Math.Min(100.0, failures.Count * 20.0);
        if (totalElements == 0) score = 0.0;

        return new DocumentQualityReport(
            document.Metadata.DocumentId,
            score,
            citationPct,
            confirmedCount,
            inferredCount,
            failures);
    }

    private static IEnumerable<string> ExtractText(DocumentElement element)
    {
        switch (element)
        {
            case ParagraphElement p:
                yield return p.Text;
                break;
            case TableElement t:
                foreach (var row in t.Rows)
                {
                    foreach (var cell in row.Cells)
                    {
                        yield return cell.Text;
                    }
                }
                break;
        }
    }
}
