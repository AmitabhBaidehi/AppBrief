namespace AppBrief.Contracts.Documents;

/// <summary>
/// Supported document export formats (FR-EXP-01).
/// </summary>
public enum ExportFormat
{
    /// <summary>
    /// Microsoft Word Open XML document (.docx).
    /// </summary>
    Docx,

    /// <summary>
    /// Portable Document Format (.pdf).
    /// </summary>
    Pdf,

    /// <summary>
    /// CommonMark compliant Markdown (.md) with relative image assets.
    /// </summary>
    Markdown
}

/// <summary>
/// Options and metadata for document export generation.
/// </summary>
/// <param name="OutputPath">Destination directory or file path.</param>
/// <param name="Format">Target format.</param>
/// <param name="IncludeCoverPage">Whether to include the branded cover page.</param>
/// <param name="IncludeTableOfContents">Whether to build table of contents.</param>
/// <param name="ProjectName">Project identity for the export; when omitted it is read from the Fact Store metadata.</param>
/// <param name="DatabaseName">Database identity for database documents; when omitted it is derived from configuration facts.</param>
public sealed record ExportOptions(
    string OutputPath,
    ExportFormat Format,
    bool IncludeCoverPage = true,
    bool IncludeTableOfContents = true,
    string? ProjectName = null,
    string? DatabaseName = null);

/// <summary>
/// Document exporter contract for producing client-ready deliverables without UI dependencies (FR-EXP-01, FR-EXP-07).
/// </summary>
public interface IDocumentExporter
{
    /// <summary>
    /// Supported export format.
    /// </summary>
    ExportFormat Format { get; }

    /// <summary>
    /// Exports a document bundle to the destination specified in options.
    /// </summary>
    /// <param name="documentCatalogId">Identifier of the document catalog item (1..16).</param>
    /// <param name="options">Export configuration options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask ExportAsync(int documentCatalogId, ExportOptions options, CancellationToken cancellationToken = default);
}
