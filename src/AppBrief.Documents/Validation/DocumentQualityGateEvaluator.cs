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
    IReadOnlyList<string> ChecklistFailures,
    int UnsupportedClaimCount = 0,
    int MissingInformationCount = 0,
    double CompletenessScore = 100.0)
{
    public bool PassesGate(double minimumScore = 80.0) =>
        ChecklistFailures.Count == 0 && QualityScore >= minimumScore;
}

/// <summary>Cross-document consistency report across HLD, SRS, and LLD deliverables.</summary>
public sealed record CrossDocumentConsistencyReport(
    bool IsConsistent,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Evaluates generated <see cref="DocumentModel"/> instances for empty sections, placeholders,
/// unmasked secrets, confidence distribution, unsupported claims, requirement completeness,
/// missing-information reporting, and citation coverage (FR-QG-02, FR-QG-07, FR-QG-11).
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
        int unsupportedClaimCount = 0;
        int missingInfoCount = 0;
        int populatedSections = 0;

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
            else
            {
                populatedSections++;
            }

            var hasCitations = section.FactIds is { Count: > 0 };
            if (hasCitations)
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
                else if (confidence == DocumentElementConfidence.Skipped) missingInfoCount++;

                if (element is ClassifiedParagraphElement classified)
                {
                    if (string.Equals(classified.Classification, "Unknown", StringComparison.OrdinalIgnoreCase)
                        || classified.Text.Contains("Not found in analysed inputs", StringComparison.OrdinalIgnoreCase))
                    {
                        missingInfoCount++;
                    }
                    else if (!hasCitations && string.Equals(classified.Classification, "EvidenceBased", StringComparison.OrdinalIgnoreCase))
                    {
                        unsupportedClaimCount++;
                    }
                }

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

        if (unsupportedClaimCount > 0)
        {
            failures.Add($"Detected {unsupportedClaimCount} EvidenceBased statement(s) without supporting FactIds in their section.");
        }

        double citationPct = document.Sections.Count == 0
            ? 0.0
            : Math.Round(100.0 * citedSections / document.Sections.Count, 1);

        double completenessScore = document.Sections.Count == 0
            ? 0.0
            : Math.Round(100.0 * populatedSections / document.Sections.Count, 1);

        double score = 100.0 - Math.Min(100.0, failures.Count * 20.0);
        if (totalElements == 0) score = 0.0;

        return new DocumentQualityReport(
            document.Metadata.DocumentId,
            score,
            citationPct,
            confirmedCount,
            inferredCount,
            failures,
            unsupportedClaimCount,
            missingInfoCount,
            completenessScore);
    }

    /// <summary>
    /// Verifies consistency across multiple generated documents (e.g. SRS D03, HLD D04, LLD D05).
    /// </summary>
    public static CrossDocumentConsistencyReport EvaluateCrossDocumentConsistency(IReadOnlyList<DocumentModel> documents)
    {
        ArgumentNullException.ThrowIfNull(documents);
        if (documents.Count <= 1)
        {
            return new CrossDocumentConsistencyReport(true, Array.Empty<string>());
        }

        var warnings = new List<string>();
        var projectNames = documents
            .Select(d => d.Metadata.ProjectName)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (projectNames.Length > 1)
        {
            warnings.Add($"Inconsistent project names across documents: {string.Join(", ", projectNames)}.");
        }

        foreach (var doc in documents)
        {
            var report = Evaluate(doc);
            if (!report.PassesGate(60.0))
            {
                warnings.Add($"Document {doc.Metadata.DocumentId} ({doc.Metadata.Title}) scored {report.QualityScore:F1} with {report.ChecklistFailures.Count} failure(s).");
            }
        }

        return new CrossDocumentConsistencyReport(warnings.Count == 0, warnings);
    }

    private static IEnumerable<string> ExtractText(DocumentElement element)
    {
        switch (element)
        {
            case ParagraphElement p:
                yield return p.Text;
                break;
            case ClassifiedParagraphElement cp:
                yield return cp.Text;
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
