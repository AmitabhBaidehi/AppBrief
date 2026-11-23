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

public sealed record TableCell(string Text);

public sealed record TableRow(IReadOnlyList<TableCell> Cells);

public sealed record TableElement(
    IReadOnlyList<string> Headers,
    IReadOnlyList<TableRow> Rows,
    string? Caption = null,
    DocumentElementConfidence Confidence = DocumentElementConfidence.None) : DocumentElement;

public sealed record PageBreakElement : DocumentElement;

public sealed record DocumentSection(
    string Title,
    IReadOnlyList<DocumentElement> Elements);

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
