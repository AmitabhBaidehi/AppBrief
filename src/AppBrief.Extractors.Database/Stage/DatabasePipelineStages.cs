using AppBrief.Contracts.Analysis;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Extractors.Database.Parsing;
using AppBrief.Extractors.Database.SubjectAreas;

namespace AppBrief.Extractors.Database.Stage;

/// <summary>
/// Pipeline stage for parsing T-SQL modules (views, procedures, functions, triggers) using ScriptDom.
/// Runs in Layer 1 (Fact Extraction), depends on catalog extraction.
/// </summary>
public sealed class DatabaseModuleParsingStage : IWorkUnitStage
{
    public const string StageName = "DatabaseModuleParsing";
    public string Name => StageName;
    public PipelineLayer Layer => PipelineLayer.L1FactExtraction;

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger _coverageLedger;
    private readonly TSqlModuleParser _parser;
    private readonly string _databaseName;

    public DatabaseModuleParsingStage(
        IFactStore factStore,
        ICoverageLedger coverageLedger,
        string databaseName,
        int sqlServerVersion = 160)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger ?? throw new ArgumentNullException(nameof(coverageLedger));
        _databaseName = databaseName ?? throw new ArgumentNullException(nameof(databaseName));
        _parser = new TSqlModuleParser(sqlServerVersion);
    }

    public async ValueTask<IReadOnlyList<string>> GetWorkUnitsAsync(CancellationToken cancellationToken = default)
    {
        var units = new List<string>();
        var types = new[] { EntityType.Procedure, EntityType.View };

        foreach (var type in types)
        {
            await foreach (var fact in _factStore.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false))
            {
                units.Add($"parse:{fact.Id.Value}");
            }
        }

        units.Sort(StringComparer.Ordinal);
        return units;
    }

    public async ValueTask<WorkUnitResult> ExecuteUnitAsync(
        string unitKey,
        IRunProgressReporter progress,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitKey);
        var prefix = "parse:";
        if (!unitKey.StartsWith(prefix, StringComparison.Ordinal))
        {
            return new WorkUnitResult(unitKey, WorkStatus.Skipped, "Invalid unit key format");
        }

        var factId = new EntityId(unitKey[prefix.Length..]);
        var fact = await _factStore.GetFactByIdAsync(factId, cancellationToken).ConfigureAwait(false);
        if (fact == null)
        {
            return new WorkUnitResult(unitKey, WorkStatus.Skipped, "Fact not found in store");
        }

        // Check if unreadable / encrypted
        if (fact.Confidence == Confidence.NeedsReview &&
            (fact.DisplayDataJson?.Contains("WITH ENCRYPTION", StringComparison.OrdinalIgnoreCase) == true))
        {
            await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                fact.Name,
                fact.Type.ToString(),
                CoverageItemStatus.Skipped,
                "WITH ENCRYPTION definition hidden by engine"), cancellationToken).ConfigureAwait(false);

            return new WorkUnitResult(unitKey, WorkStatus.Done);
        }

        // Definition extraction from DisplayDataJson
        string? definition = null;
        if (!string.IsNullOrEmpty(fact.DisplayDataJson))
        {
            using var doc = System.Text.Json.JsonDocument.Parse(fact.DisplayDataJson);
            if (doc.RootElement.TryGetProperty("Definition", out var defProp) ||
                doc.RootElement.TryGetProperty("definition", out defProp))
            {
                definition = defProp.GetString();
            }
        }

        if (string.IsNullOrWhiteSpace(definition))
        {
            await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                fact.Name,
                fact.Type.ToString(),
                CoverageItemStatus.Skipped,
                "Definition empty or not available"), cancellationToken).ConfigureAwait(false);

            return new WorkUnitResult(unitKey, WorkStatus.Done);
        }

        var schema = fact.Name.Contains('.', StringComparison.Ordinal)
            ? fact.Name.Split('.')[0]
            : "dbo";

        var parseResult = _parser.ParseModule(definition, schema);

        if (!parseResult.Success)
        {
            await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                fact.Name,
                fact.Type.ToString(),
                CoverageItemStatus.Failed,
                string.Join("; ", parseResult.ParseErrors)), cancellationToken).ConfigureAwait(false);

            return new WorkUnitResult(unitKey, WorkStatus.Warning, "Syntax errors during parsing");
        }

        if (parseResult.DynamicSqlOccurrences.Count > 0)
        {
            await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                fact.Name,
                fact.Type.ToString(),
                CoverageItemStatus.Unsupported,
                "Dynamic SQL detected; static dependency extraction incomplete"), cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                fact.Name,
                fact.Type.ToString(),
                CoverageItemStatus.Analyzed), cancellationToken).ConfigureAwait(false);
        }

        // Record parsed references as relationships
        var relationships = new List<Relationship>();
        var lineageEdges = Parsing.ColumnLineageExtractor.Extract(definition, schema);
        foreach (var edge in lineageEdges)
        {
            var lineageKey = $"{_databaseName}:{edge.TargetObject}";
            var lineageTargetId = EntityIdGenerator.Compute("Table", lineageKey);
            var targetFact = await _factStore.GetFactByIdAsync(lineageTargetId, cancellationToken).ConfigureAwait(false);
            if (targetFact is not null)
            {
                relationships.Add(new Relationship(
                    SourceId: fact.Id,
                    TargetId: lineageTargetId,
                    RelationshipType: "ColumnLineage",
                    MetadataJson: System.Text.Json.JsonSerializer.Serialize(edge),
                    Kind: FactKind.Extracted,
                    Confidence: Confidence.Confirmed,
                    ExtractionMethod: "ColumnLineageExtractor",
                    RunVersion: fact.RunVersion,
                    Location: fact.Location));
            }
        }
        foreach (var r in parseResult.References)
        {
            if (r.ObjectName != null)
            {
                var targetTable = $"{r.SchemaName}.{r.ObjectName}";
                var targetKey = $"{_databaseName}:{targetTable}";
                var targetId = EntityIdGenerator.Compute("Table", targetKey);

                // Check if target entity exists in Fact Store
                var targetFact = await _factStore.GetFactByIdAsync(targetId, cancellationToken).ConfigureAwait(false);
                if (targetFact != null)
                {
                    relationships.Add(new Relationship(
                        SourceId: fact.Id,
                        TargetId: targetId,
                        RelationshipType: "ReferencesObject",
                        MetadataJson: System.Text.Json.JsonSerializer.Serialize(new
                        {
                            r.Operation,
                            r.IsCrossDatabase,
                            r.IsLinkedServer,
                            r.DatabaseName,
                            r.ServerName
                        }),
                        Kind: FactKind.Extracted,
                        Confidence: Confidence.Confirmed,
                        ExtractionMethod: "TSqlModuleParser",
                        RunVersion: fact.RunVersion,
                        Location: fact.Location));
                }
            }
        }

        if (relationships.Count > 0)
        {
            await _factStore.SaveFactAsync(fact, relationships, cancellationToken).ConfigureAwait(false);
        }

        return new WorkUnitResult(unitKey, WorkStatus.Done);
    }

    public async ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
    {
        var units = await GetWorkUnitsAsync(cancellationToken).ConfigureAwait(false);
        foreach (var u in units)
        {
            var res = await ExecuteUnitAsync(u, progress, cancellationToken).ConfigureAwait(false);
            if (res.Status == WorkStatus.Failed) return WorkStatus.Failed;
        }
        return WorkStatus.Done;
    }
}

/// <summary>
/// Pipeline stage for clustering database tables into bounded subject areas.
/// Runs in Layer 2 (Analysis), depends on module parsing and catalog extraction.
/// </summary>
public sealed class DatabaseSubjectAreaStage : IWorkUnitStage
{
    public const string StageName = "DatabaseSubjectAreas";
    public string Name => StageName;
    public PipelineLayer Layer => PipelineLayer.L2Analysis;

    private readonly IFactStore _factStore;
    private readonly string _databaseName;
    private readonly int _maxTablesPerArea;

    public DatabaseSubjectAreaStage(
        IFactStore factStore,
        string databaseName,
        int maxTablesPerArea = SubjectAreaClusterer.DefaultMaxTablesPerArea)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _databaseName = databaseName ?? throw new ArgumentNullException(nameof(databaseName));
        _maxTablesPerArea = maxTablesPerArea;
    }

    public ValueTask<IReadOnlyList<string>> GetWorkUnitsAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> units = [$"subject_areas:{_databaseName}"];
        return ValueTask.FromResult(units);
    }

    public async ValueTask<WorkUnitResult> ExecuteUnitAsync(
        string unitKey,
        IRunProgressReporter progress,
        CancellationToken cancellationToken = default)
    {
        var tableFacts = new List<Fact>();
        await foreach (var f in _factStore.QueryByTypeAsync(EntityType.Table, cancellationToken).ConfigureAwait(false))
        {
            tableFacts.Add(f);
        }

        if (tableFacts.Count == 0)
        {
            return new WorkUnitResult(unitKey, WorkStatus.Done);
        }

        // Build TableClusterInput list
        var clusterInputs = new List<TableClusterInput>();
        foreach (var tf in tableFacts)
        {
            var parts = tf.Name.Split('.');
            var schema = parts.Length == 2 ? parts[0] : "dbo";
            var name = parts.Length == 2 ? parts[1] : tf.Name;

            var fks = new List<ForeignKeyClusterInput>();
            await foreach (var rel in _factStore.QueryOutgoingRelationshipsAsync(tf.Id, "ReferencesTable", cancellationToken).ConfigureAwait(false))
            {
                var targetFact = await _factStore.GetFactByIdAsync(rel.TargetId, cancellationToken).ConfigureAwait(false);
                if (targetFact != null)
                {
                    var targetParts = targetFact.Name.Split('.');
                    var targetSchema = targetParts.Length == 2 ? targetParts[0] : "dbo";
                    var targetName = targetParts.Length == 2 ? targetParts[1] : targetFact.Name;

                    fks.Add(new ForeignKeyClusterInput("FK", targetSchema, targetName));
                }
            }

            clusterInputs.Add(new TableClusterInput(schema, name, fks));
        }

        var clusterResult = SubjectAreaClusterer.Cluster(clusterInputs, _maxTablesPerArea);
        await SubjectAreaFactWriter.PersistSubjectAreasAsync(
            _factStore,
            _databaseName,
            clusterResult,
            runVersion: "1.0",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return new WorkUnitResult(unitKey, WorkStatus.Done);
    }

    public async ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
    {
        var units = await GetWorkUnitsAsync(cancellationToken).ConfigureAwait(false);
        foreach (var u in units)
        {
            var res = await ExecuteUnitAsync(u, progress, cancellationToken).ConfigureAwait(false);
            if (res.Status == WorkStatus.Failed) return WorkStatus.Failed;
        }
        return WorkStatus.Done;
    }
}
