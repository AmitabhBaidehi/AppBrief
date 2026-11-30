using System.Text.RegularExpressions;
using AppBrief.Contracts.Workspace;

namespace AppBrief.Documents.Ingestion;

/// <summary>One numbered requirement/test/use-case item extracted from a supplied document (FR-DOC-09, FR-DOC-10).</summary>
public sealed record ExtractedSuppliedItem(
    string ItemId,
    string Text,
    string SourceFile,
    string Location);

/// <summary>Auto-classification result for a supplied document (FR-INP-07).</summary>
public sealed record SuppliedClassificationResult(
    SuppliedDocumentType Kind,
    double Confidence,
    string Rationale);

/// <summary>
/// Extracts numbered IDs (FR-DOC-09) and classifies supplied documents deterministically (FR-INP-07).
/// </summary>
public static class SuppliedDocumentClassifier
{
    private static readonly Regex NumberedIdRegex = new(
        @"\b(?<id>(?:REQ|FR|NFR|TC|UC|UI|AT)-\d+(?:\.\d+)*)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static IReadOnlyList<ExtractedSuppliedItem> ExtractNumberedItems(
        string sourceFile,
        IReadOnlyList<string> sections,
        string? customIdPattern = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceFile);
        ArgumentNullException.ThrowIfNull(sections);

        var regex = string.IsNullOrWhiteSpace(customIdPattern)
            ? NumberedIdRegex
            : new Regex(customIdPattern, RegexOptions.IgnoreCase);

        var items = new List<ExtractedSuppliedItem>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < sections.Count; i++)
        {
            var line = sections[i];
            var match = regex.Match(line);
            if (!match.Success) continue;

            var id = match.Groups["id"].Success ? match.Groups["id"].Value.ToUpperInvariant() : match.Value.ToUpperInvariant();
            if (seen.Add(id))
            {
                items.Add(new ExtractedSuppliedItem(id, line, sourceFile, $"Section {i + 1}"));
            }
        }

        return items;
    }

    public static SuppliedClassificationResult Classify(
        string extension,
        string fileName,
        IReadOnlyList<string> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        var ext = extension.ToUpperInvariant();
        var upperName = fileName.ToUpperInvariant();

        if (ext is ".VSDX" or ".DRAWIO")
        {
            return new SuppliedClassificationResult(SuppliedDocumentType.FlowDiagram, 0.95, "Diagram file format.");
        }

        int tcCount = 0;
        int reqCount = 0;
        foreach (var s in sections)
        {
            if (s.Contains("TC-", StringComparison.OrdinalIgnoreCase) || s.Contains("Expected Result", StringComparison.OrdinalIgnoreCase))
            {
                tcCount++;
            }
            if (s.Contains("REQ-", StringComparison.OrdinalIgnoreCase) || s.Contains("FR-", StringComparison.OrdinalIgnoreCase) || s.Contains("shall ", StringComparison.OrdinalIgnoreCase))
            {
                reqCount++;
            }
        }

        if (tcCount > reqCount || ext == ".XLSX" && upperName.Contains("TEST", StringComparison.Ordinal))
        {
            return new SuppliedClassificationResult(SuppliedDocumentType.TestCases, 0.85, "Contains test case identifiers or expected results.");
        }

        if (reqCount > 0 || upperName.Contains("SRS", StringComparison.Ordinal) || upperName.Contains("REQ", StringComparison.Ordinal))
        {
            return new SuppliedClassificationResult(SuppliedDocumentType.RequirementDocument, 0.85, "Contains requirement identifiers or specification language.");
        }

        if (upperName.Contains("DESIGN", StringComparison.Ordinal) || upperName.Contains("ARCH", StringComparison.Ordinal) || ext == ".PPTX")
        {
            return new SuppliedClassificationResult(SuppliedDocumentType.DesignNote, 0.70, "Design/architecture naming or presentation format.");
        }

        return new SuppliedClassificationResult(SuppliedDocumentType.Other, 0.50, "No dominant requirement, test, or diagram markers detected.");
    }
}
