using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Diagrams;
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
    private readonly IDiagramArtifactService? _diagramArtifacts;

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
        IEntityCoverageLedger? mentionLedger = null,
        IDiagramArtifactService? diagramArtifacts = null)
    {
        if (documentNumber is not (1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 13 or 14 or 15))
        {
            throw new ArgumentOutOfRangeException(nameof(documentNumber), documentNumber, "Unsupported deterministic document number.");
        }

        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger;
        _mentionLedger = mentionLedger;
        _projectName = projectName ?? throw new ArgumentNullException(nameof(projectName));
        _databaseName = databaseName;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _diagramArtifacts = diagramArtifacts;

        DocumentNumber = documentNumber;
        Requirement = DocumentGeneratorRegistry.RequirementFor(documentNumber);
        Title = documentNumber switch
        {
            1 => "Inventory and Technology Stack",
            2 => "Database Documentation",
            3 => CodeStructureGenerator.DocumentTitle,
            4 => InterfacesAndIntegrationsGenerator.DocumentTitle,
            5 => RolesAndSecurityGenerator.DocumentTitle,
            6 => FeatureCatalogGenerator.DocumentTitle,
            7 => BusinessRulesCatalogGenerator.DocumentTitle,
            8 => DataFlowAndCrudGenerator.DocumentTitle,
            9 => BusinessProcessFlowsGenerator.DocumentTitle,
            13 => TestDocumentationGenerator.DocumentTitle,
            14 => TraceabilityMatrixDocumentGenerator.DocumentTitle,
            15 => GapsAndRisksGenerator.DocumentTitle,
            _ => throw new ArgumentOutOfRangeException(nameof(documentNumber), documentNumber, null)
        };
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
        var qualityReport = Validation.DocumentQualityGateEvaluator.Evaluate(document);
        Directory.CreateDirectory(outputDirectory);
        var qualityPath = Path.Combine(outputDirectory, $"DOC-{DocumentNumber:00}-quality.json");
        await File.WriteAllTextAsync(
            qualityPath,
            System.Text.Json.JsonSerializer.Serialize(qualityReport),
            cancellationToken).ConfigureAwait(false);

        if (_mentionLedger is not null)
        {
            await DocumentMentionRecorder.RecordAsync(DocumentNumber, document, _mentionLedger, cancellationToken).ConfigureAwait(false);
        }

        var paths = new List<string>();
        foreach (var extension in new[] { "docx", "pdf", "md" })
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
            else if (extension == "pdf")
            {
                using (var stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    PdfDocumentWriter.Write(document, stream);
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
        switch (DocumentNumber)
        {
            case 1:
                return await new InventoryAndTechnologyStackGenerator(_factStore, _timeProvider)
                    .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            case 2:
                var databaseName = string.IsNullOrWhiteSpace(_databaseName) ? _projectName : _databaseName;
                return await new DatabaseDocumentationGenerator(_factStore, _coverageLedger, _timeProvider, _diagramArtifacts)
                    .BuildDocumentAsync(_projectName, databaseName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            case 3:
                return await new CodeStructureGenerator(_factStore, _coverageLedger, _timeProvider)
                    .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            case 4:
                return await new InterfacesAndIntegrationsGenerator(_factStore, _coverageLedger, _timeProvider)
                    .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            case 5:
                return await new RolesAndSecurityGenerator(_factStore, _coverageLedger, _timeProvider)
                    .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            case 6:
                return await new FeatureCatalogGenerator(_factStore, _timeProvider)
                    .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            case 7:
                return await new BusinessRulesCatalogGenerator(_factStore, _timeProvider)
                    .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            case 8:
                return await new DataFlowAndCrudGenerator(_factStore, _timeProvider)
                    .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            case 9:
                return await new BusinessProcessFlowsGenerator(_factStore, _timeProvider)
                    .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            case 13:
                return await new TestDocumentationGenerator(_factStore, _timeProvider)
                    .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            case 14:
                return await new TraceabilityMatrixDocumentGenerator(_factStore, _timeProvider)
                    .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            case 15:
                if (_coverageLedger is null)
                {
                    throw new InvalidOperationException("Document 15 (Gaps and Risks) requires a coverage ledger.");
                }
                return await new GapsAndRisksGenerator(_factStore, _coverageLedger, _timeProvider)
                    .BuildDocumentAsync(_projectName, Revision, cancellationToken)
                    .ConfigureAwait(false);
            default:
                throw new InvalidOperationException($"Unsupported document number: {DocumentNumber}.");
        }
    }
}
