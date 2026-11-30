using System.Globalization;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 9: Business Process Flows (As-Implemented, SRS section 8, FR-COD-11, FR-COD-12).
/// </summary>
public sealed class BusinessProcessFlowsGenerator
{
    public const string DocumentTitle = "Business Process Flows";
    public const string DocumentId = "DOC-09";

    private static readonly string[] FlowHeaders = { "Entry Point / Process", "Called Step", "Source File", "Line", "Confidence" };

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

        var sections = new List<DocumentSection>
        {
            new("1. As-Implemented Process Flows", new DocumentElement[]
            {
                new ParagraphElement(
                    $"Documents {callRows.Count.ToString(CultureInfo.InvariantCulture)} as-implemented execution steps derived from entry points and method call-graph relationships in {projectName}.",
                    DocumentElementConfidence.Inferred),
                new TableElement(FlowHeaders, callRows, "As-Implemented Call Steps", DocumentElementConfidence.Inferred)
            }, features.Concat(members).Select(f => f.Id.Value).ToList()),
            GeneratorHelpers.BuildMethodAndLimitationsSection(
                2,
                "As-implemented flows are constructed deterministically from Roslyn entry points and syntax/semantic call-graph edges.",
                "As-designed flow comparison and drift reporting require supplied flow diagrams (Phase 3).")
        };

        var metadata = new DocumentMetadata(DocumentTitle, projectName, DocumentId, revision, _timeProvider.GetUtcNow());
        return new DocumentModel(metadata, sections);
    }
}
