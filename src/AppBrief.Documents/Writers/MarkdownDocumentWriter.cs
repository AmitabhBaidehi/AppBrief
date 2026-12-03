using System.Text;
using AppBrief.Documents.Catalog;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Writers;

/// <summary>
/// CommonMark-compliant Markdown writer producing UTF-8 without BOM with relative assets convention (FR-EXP-01, FR-EXP-05).
/// Content is structurally and semantically identical to the DOCX deliverable.
/// </summary>
public static class MarkdownDocumentWriter
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static async Task WriteAsync(
        DocumentModel document,
        Stream outputStream,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(outputStream);

        using var writer = new StreamWriter(outputStream, Utf8NoBom, bufferSize: 8192, leaveOpen: true);

        // Header / Cover / Front Matter
        await writer.WriteLineAsync($"# {EscapeMarkdown(document.Metadata.Title)}").ConfigureAwait(false);
        await writer.WriteLineAsync().ConfigureAwait(false);

        // Document Control Table
        await writer.WriteLineAsync("| Document Property | Value |").ConfigureAwait(false);
        await writer.WriteLineAsync("| :--- | :--- |").ConfigureAwait(false);
        await writer.WriteLineAsync($"| **Project** | {EscapeTableCell(document.Metadata.ProjectName)} |").ConfigureAwait(false);
        await writer.WriteLineAsync($"| **Document ID** | {EscapeTableCell(RecoveryDeliverableMapping.UserVisibleDocumentId(document.Metadata.DocumentId))} |").ConfigureAwait(false);
        await writer.WriteLineAsync($"| **Revision** | {EscapeTableCell(document.Metadata.Revision)} |").ConfigureAwait(false);
        await writer.WriteLineAsync($"| **Date** | {document.Metadata.CreatedAtUtc:yyyy-MM-dd} |").ConfigureAwait(false);
        await writer.WriteLineAsync($"| **Author** | {EscapeTableCell(document.Metadata.Author)} |").ConfigureAwait(false);
        await writer.WriteLineAsync($"| **Status** | {EscapeTableCell(document.Metadata.Status)} |").ConfigureAwait(false);
        await writer.WriteLineAsync().ConfigureAwait(false);

        // Render Sections
        foreach (var section in document.Sections)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteLineAsync($"## {EscapeMarkdown(section.Title)}").ConfigureAwait(false);
            await writer.WriteLineAsync().ConfigureAwait(false);

            foreach (var element in section.Elements)
            {
                cancellationToken.ThrowIfCancellationRequested();
                switch (element)
                {
                    case HeadingElement h:
                        var prefix = new string('#', Math.Min(6, Math.Max(1, h.Level)));
                        await writer.WriteLineAsync($"{prefix} {EscapeMarkdown(h.Text)}").ConfigureAwait(false);
                        await writer.WriteLineAsync().ConfigureAwait(false);
                        break;

                    case ClassifiedParagraphElement classified:
                        // Classified paragraphs do not derive from ParagraphElement; without this case every
                        // AI-written statement was silently dropped from the Markdown export.
                        await writer.WriteLineAsync($"**[{EscapeMarkdown(classified.Classification)}]** {EscapeMarkdown(classified.Text)}").ConfigureAwait(false);
                        await writer.WriteLineAsync().ConfigureAwait(false);
                        break;

                    case ParagraphElement p:
                        var labelText = FormatConfidence(p.Confidence);
                        if (!string.IsNullOrEmpty(labelText))
                        {
                            await writer.WriteLineAsync($"**[{labelText}]** {EscapeMarkdown(p.Text)}").ConfigureAwait(false);
                        }
                        else
                        {
                            await writer.WriteLineAsync(EscapeMarkdown(p.Text)).ConfigureAwait(false);
                        }
                        await writer.WriteLineAsync().ConfigureAwait(false);
                        break;

                    case TableElement tbl:
                        if (!string.IsNullOrWhiteSpace(tbl.Caption))
                        {
                            var capLabel = FormatConfidence(tbl.Confidence);
                            var fullCaption = string.IsNullOrEmpty(capLabel)
                                ? tbl.Caption
                                : $"[{capLabel}] {tbl.Caption}";
                            await writer.WriteLineAsync($"*Table: {EscapeMarkdown(fullCaption)}*").ConfigureAwait(false);
                            await writer.WriteLineAsync().ConfigureAwait(false);
                        }

                        if (tbl.Headers.Count > 0)
                        {
                            var colCount = Math.Min(tbl.Headers.Count, DocumentPageBudgets.MaxMarkdownTableColumns);
                            await writer.WriteAsync("| ").ConfigureAwait(false);
                            for (int i = 0; i < colCount; i++)
                            {
                                await writer.WriteAsync($"{EscapeTableCell(DocumentPageBudgets.TruncateCell(tbl.Headers[i]))} | ").ConfigureAwait(false);
                            }
                            await writer.WriteLineAsync().ConfigureAwait(false);

                            await writer.WriteAsync("| ").ConfigureAwait(false);
                            for (int i = 0; i < colCount; i++)
                            {
                                await writer.WriteAsync(":--- | ").ConfigureAwait(false);
                            }
                            await writer.WriteLineAsync().ConfigureAwait(false);

                            foreach (var row in tbl.Rows)
                            {
                                var line = BuildBoundedMarkdownRow(row, colCount);
                                await writer.WriteLineAsync(line).ConfigureAwait(false);
                            }
                            await writer.WriteLineAsync().ConfigureAwait(false);
                        }
                        break;

                    case PageBreakElement:
                        await writer.WriteLineAsync("---").ConfigureAwait(false);
                        await writer.WriteLineAsync().ConfigureAwait(false);
                        break;

                    case DiagramImageElement image:
                        if (!string.IsNullOrWhiteSpace(image.Caption))
                        {
                            await writer.WriteLineAsync($"*{EscapeMarkdown(image.Caption)}*").ConfigureAwait(false);
                            await writer.WriteLineAsync().ConfigureAwait(false);
                        }
                        if (!string.IsNullOrWhiteSpace(image.MermaidCode))
                        {
                            await writer.WriteLineAsync("```mermaid").ConfigureAwait(false);
                            await writer.WriteLineAsync(image.MermaidCode.TrimEnd()).ConfigureAwait(false);
                            await writer.WriteLineAsync("```").ConfigureAwait(false);
                        }
                        else
                        {
                            await writer.WriteLineAsync($"> Diagram: {EscapeMarkdown(image.Artifact.AltText)}").ConfigureAwait(false);
                        }
                        await writer.WriteLineAsync().ConfigureAwait(false);
                        break;

                    case MermaidDiagramElement mermaid:
                        if (!string.IsNullOrWhiteSpace(mermaid.Caption))
                        {
                            await writer.WriteLineAsync($"*{EscapeMarkdown(mermaid.Caption)}*").ConfigureAwait(false);
                            await writer.WriteLineAsync().ConfigureAwait(false);
                        }
                        await writer.WriteLineAsync("```mermaid").ConfigureAwait(false);
                        await writer.WriteLineAsync(mermaid.MermaidCode.TrimEnd()).ConfigureAwait(false);
                        await writer.WriteLineAsync("```").ConfigureAwait(false);
                        await writer.WriteLineAsync().ConfigureAwait(false);
                        break;
                }
            }
        }

        await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    public static string EscapeMarkdown(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        return text;
    }

    private static string EscapeHtml(string text) =>
        text.Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);

    private static string BuildBoundedMarkdownRow(TableRow row, int colCount)
    {
        var overhead = 2 + colCount * 3; // "| " + " | " per col
        var maxCellBudget = Math.Max(16, (DocumentPageBudgets.MaxMarkdownTableRowChars - overhead) / Math.Max(1, colCount));
        var perCellCap = Math.Min(DocumentPageBudgets.MaxTableCellChars, maxCellBudget);

        var sb = new StringBuilder("| ");
        for (int i = 0; i < colCount; i++)
        {
            var raw = i < row.Cells.Count ? row.Cells[i].Text : string.Empty;
            var cell = EscapeTableCell(DocumentPageBudgets.TruncateCell(raw, perCellCap));
            sb.Append(cell).Append(" | ");
        }
        var line = sb.ToString().TrimEnd();
        if (line.Length > DocumentPageBudgets.MaxMarkdownTableRowChars)
        {
            line = line[..(DocumentPageBudgets.MaxMarkdownTableRowChars - 2)] + " |";
        }
        return line;
    }

    public static string EscapeTableCell(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        return text
            .Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("|", "\\|", StringComparison.Ordinal);
    }

    private static string FormatConfidence(DocumentElementConfidence conf) => conf switch
    {
        DocumentElementConfidence.Confirmed => "Confirmed",
        DocumentElementConfidence.Inferred => "Inferred",
        DocumentElementConfidence.Skipped => "Skipped",
        _ => string.Empty
    };
}
