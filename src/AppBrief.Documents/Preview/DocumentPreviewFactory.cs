using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Generators;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Preview;

/// <summary>
/// One block of the on-screen preview, shaped the way the exporter writes the document (FR-UI-03).
/// </summary>
/// <param name="Kind">Cover, heading, paragraph, table, caption or confidence.</param>
/// <param name="Text">Main text of the block.</param>
/// <param name="Level">Heading level; 0 for other blocks.</param>
/// <param name="Confidence">Confidence label shown with the block, or empty.</param>
/// <param name="Headers">Table headers, when the block is a table.</param>
/// <param name="Rows">Table rows, when the block is a table.</param>
public sealed record PreviewBlock(
    string Kind,
    string Text,
    int Level = 0,
    string Confidence = "",
    IReadOnlyList<string>? Headers = null,
    IReadOnlyList<IReadOnlyList<string>>? Rows = null)
{
    /// <summary>Gets a value indicating whether the block is a table.</summary>
    public bool IsTable => Kind == "table";

    /// <summary>Gets a value indicating whether a confidence chip is shown.</summary>
    public bool HasConfidence => !string.IsNullOrEmpty(Confidence);

    /// <summary>Gets the header line of a table.</summary>
    public string HeaderText => Headers is null ? string.Empty : string.Join("   ·   ", Headers);

    /// <summary>Gets the table rows as display lines, so the preview can band them.</summary>
    public IReadOnlyList<string> RowTexts =>
        (IReadOnlyList<string>?)Rows?.Select(row => string.Join("   ·   ", row)).ToList() ?? Array.Empty<string>();
}

/// <summary>
/// A fact identifier a section of the document relies on (FR-FACT-05).
/// </summary>
/// <param name="Section">Section title.</param>
/// <param name="FactId">Fact Store identifier.</param>
public sealed record SourceFactRow(string Section, string FactId);

/// <summary>
/// Builds the preview model for a document that this build can generate, from the project's own Fact Store, so the
/// viewer shows the same content the exporter writes and still works after the project is reopened.
/// </summary>
public static class DocumentPreviewFactory
{
    /// <summary>
    /// Builds the document model for a registered document.
    /// </summary>
    /// <param name="documentNumber">Catalog number.</param>
    /// <param name="factStore">Project Fact Store.</param>
    /// <param name="coverage">Project coverage ledger.</param>
    /// <param name="projectName">Project identity.</param>
    /// <param name="databaseName">Database identity for document 2.</param>
    /// <param name="timeProvider">Time provider.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The document, or null when this build cannot generate or read it.</returns>
    public static async Task<DocumentModel?> BuildAsync(
        int documentNumber,
        IFactStore factStore,
        ICoverageLedger? coverage,
        string projectName,
        string? databaseName,
        TimeProvider timeProvider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);

        if (documentNumber == 1)
        {
            return await new InventoryAndTechnologyStackGenerator(factStore, timeProvider)
                .BuildDocumentAsync(projectName, "1.0", cancellationToken)
                .ConfigureAwait(false);
        }

        if (documentNumber == 2)
        {
            return await new DatabaseDocumentationGenerator(factStore, coverage, timeProvider)
                .BuildDocumentAsync(projectName, databaseName ?? projectName, "1.0", cancellationToken)
                .ConfigureAwait(false);
        }

        return null;
    }

    /// <summary>
    /// Flattens a document model into preview blocks: cover, headings, paragraphs, banded tables and confidence chips.
    /// </summary>
    /// <param name="document">Document model.</param>
    /// <returns>The blocks in reading order.</returns>
    public static IReadOnlyList<PreviewBlock> ToBlocks(DocumentModel document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var blocks = new List<PreviewBlock>
        {
            new("cover", document.Metadata.Title),
            new("paragraph", $"Project: {document.Metadata.ProjectName}  ·  Revision {document.Metadata.Revision}  ·  "
                + document.Metadata.CreatedAtUtc.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
        };

        foreach (var section in document.Sections)
        {
            blocks.Add(new PreviewBlock("heading", section.Title, 1));

            foreach (var element in section.Elements)
            {
                switch (element)
                {
                    case HeadingElement heading:
                        blocks.Add(new PreviewBlock("heading", heading.Text, heading.Level + 1));
                        break;
                    case ParagraphElement paragraph:
                        blocks.Add(new PreviewBlock("paragraph", paragraph.Text, 0, Label(paragraph.Confidence)));
                        break;
                    case TableElement table:
                        if (!string.IsNullOrWhiteSpace(table.Caption))
                        {
                            blocks.Add(new PreviewBlock("caption", table.Caption!, 0, Label(table.Confidence)));
                        }

                        blocks.Add(new PreviewBlock(
                            "table",
                            table.Caption ?? string.Empty,
                            0,
                            Label(table.Confidence),
                            table.Headers,
                            table.Rows.Select(row => (IReadOnlyList<string>)row.Cells.Select(cell => cell.Text).ToList()).ToList()));
                        break;
                    case PageBreakElement:
                        break;
                }
            }
        }

        return blocks;
    }

    private static string Label(DocumentElementConfidence confidence) => confidence switch
    {
        DocumentElementConfidence.Confirmed => "Confirmed",
        DocumentElementConfidence.Inferred => "Inferred",
        DocumentElementConfidence.Skipped => "Needs review",
        _ => string.Empty
    };
}
