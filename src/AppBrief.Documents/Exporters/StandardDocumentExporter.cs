using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Generators;
using AppBrief.Documents.Naming;
using AppBrief.Documents.Writers;

namespace AppBrief.Documents.Exporters;

/// <summary>
/// Core document exporter implementation delivering DOCX and Markdown formats (FR-EXP-01, FR-EXP-03, FR-EXP-05, FR-EXP-07, FR-EXP-08).
/// </summary>
public sealed class StandardDocumentExporter : IDocumentExporter
{
    private readonly IFactStore _factStore;
    private readonly ICoverageLedger? _coverageLedger;
    private readonly TimeProvider _timeProvider;

    public ExportFormat Format { get; }

    public StandardDocumentExporter(
        ExportFormat format,
        IFactStore factStore,
        ICoverageLedger? coverageLedger = null,
        TimeProvider? timeProvider = null)
    {
        Format = format;
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async ValueTask ExportAsync(int documentCatalogId, ExportOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (documentCatalogId != 2)
        {
            throw new NotSupportedException($"Document catalog item {documentCatalogId} is not supported in milestone M5 part 1 (only Document 2: Database Documentation).");
        }

        var generator = new DatabaseDocumentationGenerator(_factStore, _coverageLedger, _timeProvider);
        var doc = await generator.BuildDocumentAsync("AppBrief Enterprise", "EnterpriseDb", "1.0", cancellationToken).ConfigureAwait(false);

        var destination = options.OutputPath;
        if (Directory.Exists(destination) || !Path.HasExtension(destination))
        {
            Directory.CreateDirectory(destination);
            var ext = Format == ExportFormat.Docx ? "docx" : "md";
            var fileName = DocumentFileNaming.GenerateFileName(
                doc.Metadata.ProjectName,
                doc.Metadata.Title,
                doc.Metadata.CreatedAtUtc,
                doc.Metadata.Revision,
                ext);
            destination = Path.Combine(destination, fileName);
        }
        else
        {
            var dir = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        await using var fileStream = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);

        if (Format == ExportFormat.Docx)
        {
            DocxDocumentWriter.Write(doc, fileStream);
        }
        else if (Format == ExportFormat.Markdown)
        {
            await MarkdownDocumentWriter.WriteAsync(doc, fileStream, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            throw new NotSupportedException($"Export format {Format} is not supported.");
        }
    }
}
