using System.Globalization;
using AppBrief.Contracts.Facts;
using AppBrief.Core.Analysis;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 8: Data Flow and CRUD Matrix (SRS section 8, FR-DB-05).
/// </summary>
public sealed class DataFlowAndCrudGenerator
{
    public const string DocumentTitle = "Data Flow";
    public const string DocumentId = "DOC-08";

    private static readonly string[] CrudHeaders = { "Table", "Actor", "Kind", "Create", "Read", "Update", "Delete" };
    private static readonly string[] DataAccessHeaders = { "Data Access / Integration", "Source File", "Line" };

    private readonly IFactStore _factStore;
    private readonly TimeProvider _timeProvider;

    public DataFlowAndCrudGenerator(IFactStore factStore, TimeProvider? timeProvider = null)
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

        var tables = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Table, cancellationToken).ConfigureAwait(false);
        var procs = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Procedure, cancellationToken).ConfigureAwait(false);
        var views = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.View, cancellationToken).ConfigureAwait(false);
        var integrations = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Integration, cancellationToken).ConfigureAwait(false);

        var allFacts = tables.Concat(procs).Concat(views).Concat(integrations).ToList();
        var rels = await GeneratorHelpers.LoadRelationshipsAsync(_factStore, procs.Concat(views), cancellationToken).ConfigureAwait(false);

        var crudRows = CrudMatrixBuilder.Build(allFacts, rels);
        var tableRows = crudRows.Select(r => GeneratorHelpers.Row(
            r.TableName,
            r.ActorName,
            r.ActorKind,
            r.Create ? "Yes" : "-",
            r.Read ? "Yes" : "-",
            r.Update ? "Yes" : "-",
            r.Delete ? "Yes" : "-")).ToList();

        if (tableRows.Count == 0)
        {
            tableRows.Add(GeneratorHelpers.Row("None", "No table CRUD relationships resolved", "-", "-", "-", "-", "-"));
        }

        var daRows = integrations
            .Where(i => i.NaturalKey.Contains(":data:", StringComparison.Ordinal))
            .Select(i => GeneratorHelpers.Row(
                i.Name,
                i.Location.FilePath ?? "-",
                i.Location.LineNumber?.ToString(CultureInfo.InvariantCulture) ?? "-"))
            .ToList();
        if (daRows.Count == 0)
        {
            daRows.Add(GeneratorHelpers.Row("None", "-", "-"));
        }

        var sections = new List<DocumentSection>
        {
            new("1. Table CRUD Matrix", new DocumentElement[]
            {
                new ParagraphElement(
                    $"Deterministic CRUD matrix across {tables.Count.ToString(CultureInfo.InvariantCulture)} tables, {procs.Count.ToString(CultureInfo.InvariantCulture)} stored procedures, and {views.Count.ToString(CultureInfo.InvariantCulture)} views in {projectName}.",
                    DocumentElementConfidence.Confirmed),
                new TableElement(CrudHeaders, tableRows, "CRUD Matrix by Table and Actor", DocumentElementConfidence.Confirmed)
            }, allFacts.Select(f => f.Id.Value).ToList()),
            new("2. Code Data-Access Touchpoints", new DocumentElement[]
            {
                new TableElement(DataAccessHeaders, daRows, "Code Data-Access Sites", DocumentElementConfidence.Confirmed)
            }, integrations.Select(i => i.Id.Value).ToList()),
            GeneratorHelpers.BuildMethodAndLimitationsSection(
                3,
                "CRUD operations are derived deterministically from parsed T-SQL AST relationships and Roslyn data-access calls.",
                "Dynamic SQL constructed at runtime may omit table-level CRUD links and is flagged in Gaps and Risks.")
        };

        var metadata = new DocumentMetadata(DocumentTitle, projectName, DocumentId, revision, _timeProvider.GetUtcNow());
        return new DocumentModel(metadata, sections);
    }
}
