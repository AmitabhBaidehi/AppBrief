using AppBrief.Contracts.Diagrams;

namespace AppBrief.Documents.Model;

public enum DocumentElementConfidence
{
    None,
    Confirmed,
    Inferred,
    Skipped
}

public abstract record DocumentElement;

public sealed record HeadingElement(string Text, int Level) : DocumentElement;

public sealed record ParagraphElement(
    string Text,
    DocumentElementConfidence Confidence = DocumentElementConfidence.None) : DocumentElement;

/// <summary>A D01 paragraph whose Tier A classification must survive wire serialization.</summary>
public sealed record ClassifiedParagraphElement(string Text, string Classification, string? ContractClassification = null) : DocumentElement;

public sealed record TableCell(string Text);

public sealed record TableRow(IReadOnlyList<TableCell> Cells);

public sealed record TableElement(
    IReadOnlyList<string> Headers,
    IReadOnlyList<TableRow> Rows,
    string? Caption = null,
    DocumentElementConfidence Confidence = DocumentElementConfidence.None) : DocumentElement;

public sealed record PageBreakElement : DocumentElement;

public sealed record DiagramImageElement(DiagramImageArtifact Artifact, string? Caption = null, string? MermaidCode = null) : DocumentElement;

public sealed record MermaidDiagramElement(string MermaidCode, string? Caption = null) : DocumentElement;

public sealed record DocumentSection(
    string Title,
    IReadOnlyList<DocumentElement> Elements,
    IReadOnlyList<string>? FactIds = null);

/// <summary>
/// Attaches the Fact Store identifiers a section relies on (FR-FACT-05). The list is the one the generator
/// already used for the section, so sections and mentions can never drift apart.
/// </summary>
public static class SectionFacts
{
    /// <summary>
    /// Returns the document with each section's fact identifiers filled in from the supplied map.
    /// </summary>
    /// <param name="document">Generated document.</param>
    /// <param name="factIdsBySectionTitle">Identifiers per section title.</param>
    /// <returns>The document with fact identifiers attached.</returns>
    public static DocumentModel Attach(
        DocumentModel document,
        IReadOnlyDictionary<string, IReadOnlyList<string>> factIdsBySectionTitle)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(factIdsBySectionTitle);

        var sections = document.Sections
            .Select(section => section with
            {
                FactIds = factIdsBySectionTitle.TryGetValue(section.Title, out var ids)
                    ? ids.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).ToList()
                    : Array.Empty<string>()
            })
            .ToList();

        return document with { Sections = sections };
    }
}

public sealed record DocumentMetadata(
    string Title,
    string ProjectName,
    string DocumentId,
    string Revision,
    DateTimeOffset CreatedAtUtc,
    string Author = "AppBrief Automated Engine",
    string Status = "Draft");

public sealed record DocumentModel(
    DocumentMetadata Metadata,
    IReadOnlyList<DocumentSection> Sections);
