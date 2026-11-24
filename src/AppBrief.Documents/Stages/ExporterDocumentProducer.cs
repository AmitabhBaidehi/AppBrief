using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Catalog;
using AppBrief.Documents.Coverage;
using AppBrief.Documents.Generators;
using AppBrief.Documents.Model;
using AppBrief.Documents.Naming;
using AppBrief.Documents.Writers;

namespace AppBrief.Documents.Stages;

/// <summary>
/// Writes the registered documents 1 and 2 straight to disk in DOCX and Markdown, without a window (FR-EXP-07).
/// Uses the same generators, writers and file naming as the exporter, so the files match an on-demand export.
/// </summary>
public sealed class ExporterDocumentProducer : IDocumentProducer
{
    /// <summary>Revision written for this build of the pack.</summary>
    public const string Revision = "1.0";

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger? _coverageLedger;
    private readonly IEntityCoverageLedger? _mentionLedger;
    private readonly string _projectName;
    private readonly string? _databaseName;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes the producer.
    /// </summary>
    /// <param name="documentNumber">Catalog number: 1 or 2.</param>
    /// <param name="factStore">Fact Store holding the extracted facts.</param>
    /// <param name="coverageLedger">Optional coverage ledger for document 2.</param>
    /// <param name="projectName">Project identity.</param>
    /// <param name="databaseName">Database identity for document 2.</param>
    /// <param name="timeProvider">Time provider used by the generators.</param>
    /// <param name="mentionLedger">Optional ledger that records which section mentions which entity (FR-FACT-05).</param>
    public ExporterDocumentProducer(
        int documentNumber,
        IFactStore factStore,
        ICoverageLedger? coverageLedger,
        string projectName,
        string? databaseName,
        TimeProvider? timeProvider = null,
        IEntityCoverageLedger? mentionLedger = null)
    {
        if (documentNumber is not (1 or 2))
        {
            throw new ArgumentOutOfRangeException(nameof(documentNumber), documentNumber, "Only documents 1 and 2 have generators in this release.");
        }

        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger;
        _mentionLedger = mentionLedger;
        _projectName = projectName ?? throw new ArgumentNullException(nameof(projectName));
        _databaseName = databaseName;
        _timeProvider = timeProvider ?? TimeProvider.System;

        DocumentNumber = documentNumber;
        Requirement = DocumentGeneratorRegistry.RequirementFor(documentNumber);
        Title = documentNumber == 1
            ? "Inventory and Technology Stack"
            : "Database Documentation";
    }

    /// <inheritdoc />
    public int DocumentNumber { get; }

    /// <inheritdoc />
    public string Title { get; }

    /// <inheritdoc />
    public DocumentInputRequirement Requirement { get; }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<string>> ProduceAsync(string outputDirectory, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);

        var document = await BuildDocumentAsync(cancellationToken).ConfigureAwait(false);
        Directory.CreateDirectory(outputDirectory);

        if (_mentionLedger is not null)
        {
            await DocumentMentionRecorder.RecordAsync(DocumentNumber, document, _mentionLedger, cancellationToken).ConfigureAwait(false);
        }

        var paths = new List<string>();
        foreach (var extension in new[] { "docx", "md" })
        {
            var fileName = DocumentFileNaming.GenerateFileName(
                document.Metadata.ProjectName,
                document.Metadata.Title,
                document.Metadata.CreatedAtUtc,
                document.Metadata.Revision,
                extension);
            var path = Path.Combine(outputDirectory, fileName);

            if (extension == "docx")
            {
                using (var stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    DocxDocumentWriter.Write(document, stream);
                }
            }
            else
            {
                await using (var stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    await MarkdownDocumentWriter.WriteAsync(document, stream, cancellationToken).ConfigureAwait(false);
                }
            }

            paths.Add(path);
        }

        return paths;
    }

    private async Task<DocumentModel> BuildDocumentAsync(CancellationToken cancellationToken)
    {
        if (DocumentNumber == 1)
        {
            return await new InventoryAndTechnologyStackGenerator(_factStore, _timeProvider)
                .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                .ConfigureAwait(false);
        }

        var databaseName = string.IsNullOrWhiteSpace(_databaseName) ? _projectName : _databaseName;
        return await new DatabaseDocumentationGenerator(_factStore, _coverageLedger, _timeProvider)
            .BuildDocumentAsync(_projectName, databaseName, Revision, cancellationToken)
            .ConfigureAwait(false);
    }
}
