using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Security;
using AppBrief.Documents.Ingestion;

namespace AppBrief.Documents.Stages;

/// <summary>
/// Pipeline stage L1 that parses supplied documents into Fact Store Document and Requirement facts (FR-DOC-01..05).
/// </summary>
public sealed class SuppliedDocumentParsingStage : IWorkUnitStage
{
    public const string StageName = "documents.supplied.parse";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger _coverageLedger;
    private readonly string _workspaceRoot;
    private readonly IReadOnlyList<SuppliedDocumentEntry> _entries;
    private readonly string _runVersion;

    public SuppliedDocumentParsingStage(
        IFactStore factStore,
        ICoverageLedger coverageLedger,
        string workspaceRoot,
        IReadOnlyList<SuppliedDocumentEntry> entries,
        string runVersion = "1.0")
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger ?? throw new ArgumentNullException(nameof(coverageLedger));
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);
        _workspaceRoot = workspaceRoot;
        _entries = entries ?? throw new ArgumentNullException(nameof(entries));
        _runVersion = runVersion ?? "1.0";
    }

    public string Name => StageName;
    public PipelineLayer Layer => PipelineLayer.L1FactExtraction;

    public ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
        => ValueTask.FromResult(WorkStatus.Done);

    public ValueTask<IReadOnlyList<string>> GetWorkUnitsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<string> units = _entries
            .Select(e => $"supplied:{e.StoredRelativePath}")
            .OrderBy(u => u, StringComparer.Ordinal)
            .ToList();
        return ValueTask.FromResult(units);
    }

    public async ValueTask<WorkUnitResult> ExecuteUnitAsync(string unitKey, IRunProgressReporter progress, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitKey);
        var relPath = unitKey.StartsWith("supplied:", StringComparison.Ordinal) ? unitKey["supplied:".Length..] : unitKey;
        var entry = _entries.FirstOrDefault(e => string.Equals(e.StoredRelativePath, relPath, StringComparison.Ordinal));
        if (entry is null)
        {
            return new WorkUnitResult(unitKey, WorkStatus.Skipped, "Supplied document entry not found.");
        }

        progress?.ReportProgress(new RunProgressSnapshot(Name, 0, 1, $"Parsing {entry.OriginalFileName}"));
        var fullPath = Path.Combine(_workspaceRoot, entry.StoredRelativePath.Replace('/', Path.DirectorySeparatorChar));
        var parsed = await SuppliedDocumentParser.ParseAsync(fullPath, entry, cancellationToken).ConfigureAwait(false);

        var naturalKey = $"supplied:{entry.StoredRelativePath}";
        var docId = EntityIdGenerator.Compute(EntityType.Document, naturalKey);
        var loc = new SourceLocation(FilePath: entry.StoredRelativePath.Replace('\\', '/'));

        if (!parsed.IsParsed || (string.Equals(parsed.Extension, ".PDF", StringComparison.OrdinalIgnoreCase) && parsed.Summary.Contains("Low confidence", StringComparison.OrdinalIgnoreCase)))
        {
            var isMedia = entry.OriginalFileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                || entry.OriginalFileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                || entry.OriginalFileName.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                || string.Equals(parsed.Extension, ".PDF", StringComparison.OrdinalIgnoreCase);

            if (isMedia)
            {
                var mediaService = new SuppliedMediaIngestionService(new WindowsOcrEngine(), new ProviderVisionDiagramExtractor());
                var gate = await mediaService.IngestAsync(fullPath, cancellationToken).ConfigureAwait(false);
                var reviewPath = Path.Combine(_workspaceRoot, "media-review-queue.jsonl");
                var queueEntry = JsonSerializer.Serialize(new
                {
                    gate.SourceFile,
                    Confidence = gate.ConfidenceLevel.ToString(),
                    Proposals = gate.Proposals
                }) + Environment.NewLine;
                await File.AppendAllTextAsync(reviewPath, queueEntry, cancellationToken).ConfigureAwait(false);
            }

            await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                loc.FilePath!,
                "SuppliedDocument",
                CoverageItemStatus.Unsupported,
                parsed.UnsupportedReason ?? "Format requires user review of OCR/vision proposals before entering requirements.",
                docId), cancellationToken).ConfigureAwait(false);

            var metaFact = new Fact(
                docId,
                EntityType.Document,
                naturalKey,
                entry.OriginalFileName,
                FactKind.Extracted,
                isMedia ? Confidence.NeedsReview : Confidence.Confirmed,
                loc,
                "SuppliedDocumentParser",
                _runVersion,
                string.Empty,
                SecretMasker.Mask(JsonSerializer.Serialize(new { entry.OriginalFileName, entry.Type, parsed.Summary, parsed.UnsupportedReason }, JsonOptions)));
            await _factStore.SaveBatchAsync(new[] { (metaFact, (IEnumerable<Relationship>?)null) }, cancellationToken).ConfigureAwait(false);
            progress?.ReportProgress(new RunProgressSnapshot(Name, 1, 1, $"Recorded review-gated metadata for {entry.OriginalFileName}"));
            return new WorkUnitResult(unitKey, WorkStatus.Warning, parsed.UnsupportedReason ?? "Needs user confirmation.");
        }

        var batch = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();
        var docFact = new Fact(
            docId,
            EntityType.Document,
            naturalKey,
            entry.OriginalFileName,
            FactKind.Extracted,
            Confidence.Confirmed,
            loc,
            "SuppliedDocumentParser",
            _runVersion,
            string.Empty,
            SecretMasker.Mask(JsonSerializer.Serialize(new { entry.OriginalFileName, entry.Type, parsed.Summary, SectionCount = parsed.Sections.Count }, JsonOptions)));
        batch.Add((docFact, null));

        if (entry.Type == SuppliedDocumentType.RequirementDocument)
        {
            for (var i = 0; i < parsed.Sections.Count; i++)
            {
                var reqText = parsed.Sections[i];
                var reqKey = $"{naturalKey}:req:{i + 1}";
                var reqId = EntityIdGenerator.Compute(EntityType.Requirement, reqKey);
                var reqFact = new Fact(
                    reqId,
                    EntityType.Requirement,
                    reqKey,
                    reqText.Length > 80 ? reqText[..80] : reqText,
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    new SourceLocation(FilePath: loc.FilePath, LineNumber: i + 1),
                    "SuppliedDocumentParser",
                    _runVersion,
                    string.Empty,
                    SecretMasker.Mask(JsonSerializer.Serialize(new { Text = reqText }, JsonOptions)));
                var rel = new Relationship(docId, reqId, "Contains", null, FactKind.Extracted, Confidence.Confirmed, "SuppliedDocumentParser", _runVersion, string.Empty, loc);
                batch.Add((reqFact, new[] { rel }));
            }
        }

        await _factStore.SaveBatchAsync(batch, cancellationToken).ConfigureAwait(false);
        await _coverageLedger.RecordEntryAsync(new CoverageEntry(loc.FilePath!, "SuppliedDocument", CoverageItemStatus.Analyzed, null, docId), cancellationToken).ConfigureAwait(false);
        progress?.ReportProgress(new RunProgressSnapshot(Name, 1, 1, $"Parsed {entry.OriginalFileName}"));
        return new WorkUnitResult(unitKey, WorkStatus.Done);
    }
}
