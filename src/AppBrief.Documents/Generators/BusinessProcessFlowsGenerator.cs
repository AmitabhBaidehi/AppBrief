using System.Globalization;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;
using AppBrief.Documents.Traceability;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 9: Business Process Flows (As-Implemented, SRS section 8, FR-COD-11, FR-COD-12).
/// </summary>
public sealed class BusinessProcessFlowsGenerator
{
    public const string DocumentTitle = "Business Process Flows";
    public const string DocumentId = "DOC-09";

    private static readonly string[] FlowHeaders = { "Entry Point / Process", "Called Step", "Source File", "Line", "Confidence" };
    private static readonly string[] DriftHeaders = { "Step / Item", "Drift Status", "Detail" };

    private readonly IFactStore _factStore;
    private readonly TimeProvider _timeProvider;

    public BusinessProcessFlowsGenerator(IFactStore factStore, TimeProvider? timeProvider = null)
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
        var members = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Member, cancellationToken).ConfigureAwait(false);
        var memberById = members.ToDictionary(m => m.Id, m => m);
        var rels = await GeneratorHelpers.LoadRelationshipsAsync(_factStore, members, cancellationToken).ConfigureAwait(false);

        var callRows = new List<TableRow>();
        foreach (var rel in rels.Where(r => string.Equals(r.RelationshipType, "Calls", StringComparison.Ordinal)))
        {
            var caller = memberById.TryGetValue(rel.SourceId, out var c) ? c.Name : rel.SourceId.Value;
            var callee = memberById.TryGetValue(rel.TargetId, out var t) ? t.Name : rel.TargetId.Value;
            callRows.Add(GeneratorHelpers.Row(
                caller,
                callee,
                rel.Location?.FilePath ?? "-",
                rel.Location?.LineNumber?.ToString(CultureInfo.InvariantCulture) ?? "-",
                rel.Confidence.ToString()));
        }

        if (callRows.Count == 0)
        {
            foreach (var f in features)
            {
                callRows.Add(GeneratorHelpers.Row(
                    f.Name,
                    "(Entry point — no downstream member calls resolved)",
                    f.Location.FilePath ?? "-",
                    f.Location.LineNumber?.ToString(CultureInfo.InvariantCulture) ?? "-",
                    f.Confidence.ToString()));
            }
        }

        if (callRows.Count == 0)
        {
            callRows.Add(GeneratorHelpers.Row("None", "No entry points or call-graph steps extracted.", "-", "-", nameof(Confidence.NeedsReview)));
        }

        var suppliedDocs = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Document, cancellationToken).ConfigureAwait(false);
        var designedSteps = suppliedDocs
            .Where(d => d.NaturalKey.StartsWith("supplied:", StringComparison.Ordinal))
            .Select(d => d.Name)
            .ToList();
        var implementedSteps = features.Select(f => f.Name).Concat(callRows.Select(r => r.Cells[1].Text)).ToList();
        var driftReport = DriftAnalyzer.Compare(designedSteps, implementedSteps);
        var driftRows = driftReport.Items
            .Select(d => GeneratorHelpers.Row(d.StepName, d.Kind.ToString(), d.Detail))
            .ToList();
        if (driftRows.Count == 0)
        {
            driftRows.Add(GeneratorHelpers.Row("No drift items", "Matched", "Supply flow diagrams or requirements to evaluate as-designed drift."));
        }

        var sections = new List<DocumentSection>
        {
            new("1. As-Implemented Process Flows", new DocumentElement[]
            {
                new ParagraphElement(
                    $"Documents {callRows.Count.ToString(CultureInfo.InvariantCulture)} as-implemented execution steps derived from entry points and method call-graph relationships in {projectName}.",
                    DocumentElementConfidence.Inferred),
                new TableElement(FlowHeaders, callRows, "As-Implemented Call Steps", DocumentElementConfidence.Inferred)
            }, features.Concat(members).Select(f => f.Id.Value).ToList()),
            new("2. As-Designed vs As-Implemented Drift Comparison", new DocumentElement[]
            {
                new ParagraphElement(
                    $"Drift summary: {driftReport.MatchedCount} matched, {driftReport.InDesignOnlyCount} design-only, {driftReport.InCodeOnlyCount} code-only.",
                    DocumentElementConfidence.Inferred),
                new TableElement(DriftHeaders, driftRows, "Drift Comparison", DocumentElementConfidence.Inferred)
            }, suppliedDocs.Concat(features).Select(f => f.Id.Value).ToList()),
            GeneratorHelpers.BuildMethodAndLimitationsSection(
                3,
                "As-implemented flows are constructed deterministically from Roslyn entry points and syntax/semantic call-graph edges.",
                "As-designed flow comparison accuracy depends on the quality and detail of supplied flow diagrams.")
        };

        var metadata = new DocumentMetadata(DocumentTitle, projectName, DocumentId, revision, _timeProvider.GetUtcNow());
        return new DocumentModel(metadata, sections);
    }
}
