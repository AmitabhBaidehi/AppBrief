using System.Security.Cryptography;
using System.Text;
using AppBrief.Contracts.Analysis;

namespace AppBrief.Extractors.Database.SubjectAreas;

/// <summary>
/// Input table definition for subject area clustering.
/// </summary>
public sealed record TableClusterInput(
    string SchemaName,
    string TableName,
    IReadOnlyList<ForeignKeyClusterInput> ForeignKeys)
{
    public string FullName => $"{SchemaName}.{TableName}";
}

/// <summary>
/// Input foreign key definition for subject area clustering.
/// </summary>
public sealed record ForeignKeyClusterInput(
    string ForeignKeyName,
    string TargetSchema,
    string TargetTable)
{
    public string TargetFullName => $"{TargetSchema}.{TargetTable}";
}

/// <summary>
/// Result of deterministic subject area clustering.
/// </summary>
public sealed record SubjectAreaClusterResult(
    IReadOnlyList<SubjectArea> SubjectAreas,
    IReadOnlyList<SubjectAreaDependency> InterAreaDependencies,
    IReadOnlyDictionary<string, string> TableToAreaMap);

/// <summary>
/// Deterministic clustering algorithm partitioning tables into bounded subject areas (FR-DB-06).
/// Combines schema boundaries, naming prefixes, and FK connected components.
/// Invariant across input ordering, cultures, and runs.
/// </summary>
public static class SubjectAreaClusterer
{
    public const int DefaultMaxTablesPerArea = 40;

    /// <summary>
    /// Clusters tables deterministically into subject areas obeying the maximum table target.
    /// </summary>
    public static SubjectAreaClusterResult Cluster(
        IEnumerable<TableClusterInput> tables,
        int maxTablesPerArea = DefaultMaxTablesPerArea)
    {
        ArgumentNullException.ThrowIfNull(tables);
        if (maxTablesPerArea < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxTablesPerArea), "Max tables per area must be at least 1.");
        }

        // 1. Sort tables deterministically by Ordinal comparison
        var sortedTables = tables
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .ToList();

        if (sortedTables.Count == 0)
        {
            return new SubjectAreaClusterResult([], [], new Dictionary<string, string>());
        }

        var tableMap = sortedTables.ToDictionary(t => t.FullName, t => t, StringComparer.OrdinalIgnoreCase);

        // 2. Group by schema (or common prefix if single schema)
        var schemaGroups = sortedTables
            .GroupBy(t => t.SchemaName, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var clusteredAreas = new List<SubjectArea>();

        foreach (var group in schemaGroups)
        {
            var schemaTables = group.ToList();

            // If schema table count <= max target, keep as a single unified subject area
            if (schemaTables.Count <= maxTablesPerArea)
            {
                var areaName = schemaTables[0].SchemaName;
                var areaId = ComputeStableAreaId(areaName);
                var areaTableNames = schemaTables.Select(t => t.FullName).OrderBy(n => n, StringComparer.Ordinal).ToList();

                clusteredAreas.Add(new SubjectArea(
                    AreaId: areaId,
                    Name: areaName,
                    Description: $"Subject area for schema '{areaName}' containing {areaTableNames.Count} tables.",
                    TableNames: areaTableNames,
                    ExternalConnections: []));
                continue;
            }

            // Otherwise, split schema tables using connected components and deterministic bin packing
            var subAreas = PartitionSchemaTables(schemaTables, maxTablesPerArea);
            clusteredAreas.AddRange(subAreas);
        }

        // Final deterministic ordering of subject areas
        clusteredAreas = clusteredAreas
            .OrderBy(a => a.Name, StringComparer.Ordinal)
            .ToList();

        // 3. Build table to area map
        var tableToArea = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var area in clusteredAreas)
        {
            foreach (var tbl in area.TableNames)
            {
                tableToArea[tbl] = area.AreaId;
            }
        }

        // 4. Calculate inter-area relationships
        var dependencyMap = new Dictionary<(string Source, string Target), (int Count, List<string> Fks)>();

        foreach (var tbl in sortedTables)
        {
            if (!tableToArea.TryGetValue(tbl.FullName, out var sourceAreaId)) continue;

            foreach (var fk in tbl.ForeignKeys.OrderBy(f => f.ForeignKeyName, StringComparer.Ordinal))
            {
                if (tableToArea.TryGetValue(fk.TargetFullName, out var targetAreaId) &&
                    !string.Equals(sourceAreaId, targetAreaId, StringComparison.Ordinal))
                {
                    var key = (Source: sourceAreaId, Target: targetAreaId);
                    if (!dependencyMap.TryGetValue(key, out var dep))
                    {
                        dep = (0, new List<string>());
                        dependencyMap[key] = dep;
                    }
                    dep.Fks.Add(fk.ForeignKeyName);
                    dependencyMap[key] = (dep.Count + 1, dep.Fks);
                }
            }
        }

        var interAreaDependencies = dependencyMap
            .OrderBy(kv => kv.Key.Source, StringComparer.Ordinal)
            .ThenBy(kv => kv.Key.Target, StringComparer.Ordinal)
            .Select(kv => new SubjectAreaDependency(
                SourceAreaId: kv.Key.Source,
                TargetAreaId: kv.Key.Target,
                ConnectionCount: kv.Value.Count,
                ForeignKeys: kv.Value.Fks))
            .ToList();

        // Update ExternalConnections on areas
        var finalAreas = new List<SubjectArea>();
        foreach (var area in clusteredAreas)
        {
            var externalAreas = interAreaDependencies
                .Where(d => d.SourceAreaId == area.AreaId)
                .Select(d => d.TargetAreaId)
                .Concat(interAreaDependencies.Where(d => d.TargetAreaId == area.AreaId).Select(d => d.SourceAreaId))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToList();

            finalAreas.Add(area with { ExternalConnections = externalAreas });
        }

        return new SubjectAreaClusterResult(finalAreas, interAreaDependencies, tableToArea);
    }

    private static List<SubjectArea> PartitionSchemaTables(
        List<TableClusterInput> schemaTables,
        int maxTablesPerArea)
    {
        var schemaName = schemaTables[0].SchemaName;
        var tableMap = schemaTables.ToDictionary(t => t.FullName, t => t, StringComparer.OrdinalIgnoreCase);

        // Build adjacency within schema
        var adj = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in schemaTables)
        {
            adj[t.FullName] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        foreach (var t in schemaTables)
        {
            foreach (var fk in t.ForeignKeys)
            {
                // Self-references or intra-schema references
                if (tableMap.ContainsKey(fk.TargetFullName))
                {
                    adj[t.FullName].Add(fk.TargetFullName);
                    adj[fk.TargetFullName].Add(t.FullName);
                }
            }
        }

        // Find connected components
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var components = new List<List<string>>();

        foreach (var t in schemaTables)
        {
            if (visited.Contains(t.FullName)) continue;

            var comp = new List<string>();
            var queue = new PriorityQueue<string, string>();
            queue.Enqueue(t.FullName, t.FullName);
            visited.Add(t.FullName);

            while (queue.Count > 0)
            {
                var curr = queue.Dequeue();
                comp.Add(curr);

                foreach (var neighbor in adj[curr].OrderBy(n => n, StringComparer.Ordinal))
                {
                    if (visited.Add(neighbor))
                    {
                        queue.Enqueue(neighbor, neighbor);
                    }
                }
            }

            comp.Sort(StringComparer.Ordinal);
            components.Add(comp);
        }

        // If any component is strictly larger than maxTablesPerArea, split it deterministically by secondary prefix or chunking
        var boundedComponents = new List<List<string>>();
        foreach (var comp in components)
        {
            if (comp.Count <= maxTablesPerArea)
            {
                boundedComponents.Add(comp);
            }
            else
            {
                // Split oversized component into sub-chunks of at most maxTablesPerArea
                for (int i = 0; i < comp.Count; i += maxTablesPerArea)
                {
                    var chunk = comp.Skip(i).Take(maxTablesPerArea).ToList();
                    boundedComponents.Add(chunk);
                }
            }
        }

        // Deterministic bin packing: First-Fit Decreasing by component size, tie-break by first table name
        var sortedComponents = boundedComponents
            .OrderByDescending(c => c.Count)
            .ThenBy(c => c[0], StringComparer.Ordinal)
            .ToList();

        var bins = new List<List<string>>();

        foreach (var comp in sortedComponents)
        {
            bool placed = false;
            foreach (var bin in bins)
            {
                if (bin.Count + comp.Count <= maxTablesPerArea)
                {
                    bin.AddRange(comp);
                    placed = true;
                    break;
                }
            }

            if (!placed)
            {
                bins.Add(new List<string>(comp));
            }
        }

        // Create subject areas from bins
        var result = new List<SubjectArea>();
        int partIndex = 1;
        foreach (var bin in bins.OrderBy(b => b.OrderBy(n => n, StringComparer.Ordinal).First(), StringComparer.Ordinal))
        {
            bin.Sort(StringComparer.Ordinal);
            var areaName = $"{schemaName} - Part {partIndex}";
            var areaId = ComputeStableAreaId(areaName);

            result.Add(new SubjectArea(
                AreaId: areaId,
                Name: areaName,
                Description: $"Subject area for schema '{schemaName}' (Part {partIndex}) containing {bin.Count} tables.",
                TableNames: bin,
                ExternalConnections: []));

            partIndex++;
        }

        return result;
    }

    private static string ComputeStableAreaId(string areaName)
    {
        var canonical = areaName.Trim().ToUpperInvariant();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"SUBJECT_AREA:{canonical}"));
        return $"SA_{Convert.ToHexStringLower(hash)[..16]}";
    }
}
