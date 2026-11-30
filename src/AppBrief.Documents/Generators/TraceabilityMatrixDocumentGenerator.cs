using System.Globalization;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;
using AppBrief.Documents.Traceability;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 14: Traceability Matrix and Drift Report (Inferred P2 baseline, SRS section 8, FR-RTM-01..03).
/// </summary>
public sealed class TraceabilityMatrixDocumentGenerator
{
    public const string DocumentTitle = "Traceability Matrix and Drift Report";
    public const string DocumentId = "DOC-14";

    private static readonly string[] MatrixHeaders = { "Entity Type", "Item", "Source Location", "Status", "Confidence" };
    private static readonly string[] DriftHeaders = { "Item", "Drift Kind", "Detail" };

    private readonly IFactStore _factStore;
    private readonly TimeProvider _timeProvider;

    public TraceabilityMatrixDocumentGenerator(IFactStore factStore, TimeProvider? timeProvider = null)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<DocumentModel> BuildDocumentAsync(
        string projectName,
        string revision = "1.0",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);

        var features = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Feature, cancellationToken).ConfigureAwait(false);
        var rules = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Rule, cancellationToken).ConfigureAwait(false);
        var tables = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Table, cancellationToken).ConfigureAwait(false);
        var reqs = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Requirement, cancellationToken).ConfigureAwait(false);

        var rows = new List<TableRow>();
        foreach (var fact in reqs.Concat(features).Concat(rules).Concat(tables))
        {
            var loc = fact.Location.FilePath is not null
                ? $"{fact.Location.FilePath}:{fact.Location.LineNumber?.ToString(CultureInfo.InvariantCulture) ?? "-"}"
                : fact.Location.DatabaseObject ?? "-";
            var status = fact.Type == EntityType.Requirement ? "Mapped (Inferred)" : "Implemented (Code/DB)";
            rows.Add(GeneratorHelpers.Row(fact.Type.ToString(), fact.Name, loc, status, fact.Confidence.ToString()));
        }

        if (rows.Count == 0)
        {
            rows.Add(GeneratorHelpers.Row("None", "No traceable features, rules, or tables found.", "-", "Not found", nameof(Confidence.NeedsReview)));
        }

        var drift = DriftAnalyzer.Compare(
            reqs.Select(r => r.Name).ToList(),
            features.Select(f => f.Name).ToList());
        var driftRows = drift.Items
            .Select(d => GeneratorHelpers.Row(d.StepName, d.Kind.ToString(), d.Detail))
            .ToList();
        if (driftRows.Count == 0)
        {
            driftRows.Add(GeneratorHelpers.Row("None", "Matched", "No requirement vs feature drift detected."));
        }

        var sections = new List<DocumentSection>
        {
            new("1. Traceability Register (Inferred Baseline)", new DocumentElement[]
            {
                new ParagraphElement(
                    $"Tracks {rows.Count.ToString(CultureInfo.InvariantCulture)} inferred requirements, features, rules, and database tables for {projectName}.",
                    DocumentElementConfidence.Inferred),
                new TableElement(MatrixHeaders, rows, "Traceability Matrix", DocumentElementConfidence.Inferred)
            }, reqs.Concat(features).Concat(rules).Concat(tables).Select(f => f.Id.Value).ToList()),
            new("2. Requirement vs Feature Drift Report", new DocumentElement[]
            {
                new ParagraphElement(
                    $"Matched: {drift.MatchedCount}, Design/Requirement-only: {drift.InDesignOnlyCount}, Code/Feature-only: {drift.InCodeOnlyCount}.",
                    DocumentElementConfidence.Inferred),
                new TableElement(DriftHeaders, driftRows, "Requirement Drift", DocumentElementConfidence.Inferred)
            }, reqs.Concat(features).Select(f => f.Id.Value).ToList()),
            GeneratorHelpers.BuildMethodAndLimitationsSection(
                3,
                "Traceability links are built deterministically from Fact Store entities without supplied requirement/test documents.",
                "Full conflict detection and drift comparison against supplied SRS/test/diagram files are completed in Phase 3.")
        };

        var metadata = new DocumentMetadata(DocumentTitle, projectName, DocumentId, revision, _timeProvider.GetUtcNow());
        return new DocumentModel(metadata, sections);
    }
}
