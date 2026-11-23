using System.Text.Json;
using AppBrief.Contracts.Analysis;
using AppBrief.Contracts.Facts;

namespace AppBrief.Extractors.Database.SubjectAreas;

/// <summary>
/// Persists subject area cluster results into the Fact Store with provenance (FR-DB-06, FR-FAC-08, FR-FAC-09).
/// </summary>
public static class SubjectAreaFactWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    /// <summary>
    /// Writes subject area facts and relationships into the Fact Store.
    /// Every table belongs to exactly one subject area.
    /// Inter-area relationships are recorded for the overview diagram.
    /// </summary>
    public static async ValueTask PersistSubjectAreasAsync(
        IFactStore store,
        string databaseName,
        SubjectAreaClusterResult clusterResult,
        string runVersion = "1.0",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);
        ArgumentNullException.ThrowIfNull(clusterResult);

        // 1. First save all SubjectArea entities so foreign key constraints pass for inter-area relationships
        var areaFacts = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();
        var areaEntityMap = new Dictionary<string, EntityId>(StringComparer.Ordinal);

        foreach (var area in clusterResult.SubjectAreas)
        {
            var naturalKey = $"{databaseName}:{area.AreaId}";
            var areaEntityId = EntityIdGenerator.Compute(EntityType.Diagram, naturalKey);
            areaEntityMap[area.AreaId] = areaEntityId;

            var displayData = JsonSerializer.Serialize(new
            {
                area.AreaId,
                area.Name,
                area.Description,
                TableCount = area.TableNames.Count,
                area.TableNames,
                area.ExternalConnections
            }, JsonOptions);

            var areaFact = new Fact(
                Id: areaEntityId,
                Type: EntityType.Diagram,
                NaturalKey: naturalKey,
                Name: area.Name,
                Kind: FactKind.Extracted,
                Confidence: Confidence.Confirmed,
                Location: new SourceLocation(DatabaseObject: $"{databaseName}.SubjectArea.{area.Name}"),
                ExtractionMethod: "clustering",
                RunVersion: runVersion,
                SourceHash: string.Empty,
                DisplayDataJson: displayData);

            areaFacts.Add((areaFact, null));
        }

        if (areaFacts.Count > 0)
        {
            await store.SaveBatchAsync(areaFacts, cancellationToken).ConfigureAwait(false);
        }

        // 2. Now attach BelongsToSubjectArea and ConnectsSubjectArea relationships
        var relationshipBatch = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();

        foreach (var (areaFact, _) in areaFacts)
        {
            var area = clusterResult.SubjectAreas.First(a => areaEntityMap[a.AreaId] == areaFact.Id);
            var areaRelationships = new List<Relationship>();

            // Connect tables to subject area (BelongsToSubjectArea)
            foreach (var tblName in area.TableNames)
            {
                var tableNaturalKey = $"{databaseName}:{tblName}";
                var tableEntityId = EntityIdGenerator.Compute("Table", tableNaturalKey);

                areaRelationships.Add(new Relationship(
                    SourceId: tableEntityId,
                    TargetId: areaFact.Id,
                    RelationshipType: "BelongsToSubjectArea",
                    MetadataJson: JsonSerializer.Serialize(new { AreaName = area.Name, TableName = tblName }, JsonOptions),
                    Kind: FactKind.Extracted,
                    Confidence: Confidence.Confirmed,
                    ExtractionMethod: "clustering",
                    RunVersion: runVersion,
                    Location: new SourceLocation(DatabaseObject: $"{databaseName}.{tblName}")));
            }

            // Connect to external subject areas (ConnectsSubjectArea)
            var outgoingDeps = clusterResult.InterAreaDependencies
                .Where(d => d.SourceAreaId == area.AreaId)
                .OrderBy(d => d.TargetAreaId, StringComparer.Ordinal)
                .ToList();

            foreach (var dep in outgoingDeps)
            {
                if (areaEntityMap.TryGetValue(dep.TargetAreaId, out var targetEntityId))
                {
                    areaRelationships.Add(new Relationship(
                        SourceId: areaFact.Id,
                        TargetId: targetEntityId,
                        RelationshipType: "ConnectsSubjectArea",
                        MetadataJson: JsonSerializer.Serialize(new
                        {
                            dep.ConnectionCount,
                            dep.ForeignKeys
                        }, JsonOptions),
                        Kind: FactKind.Extracted,
                        Confidence: Confidence.Confirmed,
                        ExtractionMethod: "clustering",
                        RunVersion: runVersion,
                        Location: new SourceLocation(DatabaseObject: $"{databaseName}.SubjectArea.{area.Name}")));
                }
            }

            relationshipBatch.Add((areaFact, areaRelationships));
        }

        if (relationshipBatch.Count > 0)
        {
            await store.SaveBatchAsync(relationshipBatch, cancellationToken).ConfigureAwait(false);
        }
    }
}
