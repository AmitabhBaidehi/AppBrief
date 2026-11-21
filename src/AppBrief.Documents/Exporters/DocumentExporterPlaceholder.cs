using AppBrief.Contracts.Documents;

namespace AppBrief.Documents.Exporters;

/// <summary>
/// Placeholder for document export engine to be implemented in Milestone M5.
/// </summary>
public sealed class DocumentExporterPlaceholder : IDocumentExporter
{
    /// <inheritdoc />
    public ExportFormat Format => ExportFormat.Markdown;

    /// <inheritdoc />
    public ValueTask ExportAsync(int documentCatalogId, ExportOptions options, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Document exporter implementation is scheduled for Milestone M5.");
    }
}
