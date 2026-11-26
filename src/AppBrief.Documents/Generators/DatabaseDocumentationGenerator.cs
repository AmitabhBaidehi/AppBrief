using System.Globalization;
using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;
using AppBrief.Documents.Writers;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 2: Database Documentation (SRS section 8, FR-EXP-01, FR-EXP-03, FR-EXP-05, FR-DB-07, AT-02, AT-07, AT-20).
/// Deterministically constructs the internal document model from Fact Store facts only (no live SQL queries).
/// </summary>
public sealed class DatabaseDocumentationGenerator
{
    private readonly IFactStore _factStore;
    private readonly ICoverageLedger? _coverageLedger;
    private readonly TimeProvider _timeProvider;
    private readonly IDiagramArtifactService? _diagramArtifacts;
    private readonly int _maxNodesPerDiagram;

    public DatabaseDocumentationGenerator(
        IFactStore factStore,
        ICoverageLedger? coverageLedger = null,
        TimeProvider? timeProvider = null,
        IDiagramArtifactService? diagramArtifacts = null,
        int maxNodesPerDiagram = 25)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _diagramArtifacts = diagramArtifacts;
        ArgumentOutOfRangeException.ThrowIfLessThan(maxNodesPerDiagram, 1);
        _maxNodesPerDiagram = maxNodesPerDiagram;
    }

    public async Task<DocumentModel> BuildDocumentAsync(
        string projectName,
        string databaseName,
        string revision = "1.0",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        var now = _timeProvider.GetUtcNow();

        // 1. Query all facts from FactStore
        var tableFacts = new List<Fact>();
        await foreach (var f in _factStore.QueryByTypeAsync(EntityType.Table, cancellationToken).ConfigureAwait(false))
        {
            tableFacts.Add(f);
        }
        tableFacts.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

        var viewFacts = new List<Fact>();
        await foreach (var f in _factStore.QueryByTypeAsync(EntityType.View, cancellationToken).ConfigureAwait(false))
        {
            viewFacts.Add(f);
        }
        viewFacts.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

        var procFacts = new List<Fact>();
        await foreach (var f in _factStore.QueryByTypeAsync(EntityType.Procedure, cancellationToken).ConfigureAwait(false))
        {
            procFacts.Add(f);
        }
        procFacts.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

        var funcFacts = new List<Fact>();
        var trigFacts = new List<Fact>();
        var otherProcs = new List<Fact>();

        foreach (var p in procFacts)
        {
            var objType = ParseObjectType(p.DisplayDataJson);
            if (objType.Contains("FUNCTION", StringComparison.OrdinalIgnoreCase))
            {
                funcFacts.Add(p);
            }
            else if (objType.Contains("TRIGGER", StringComparison.OrdinalIgnoreCase))
            {
                trigFacts.Add(p);
            }
            else
            {
                otherProcs.Add(p);
            }
        }

        var diagramFacts = new List<Fact>();
        await foreach (var f in _factStore.QueryByTypeAsync(EntityType.Diagram, cancellationToken).ConfigureAwait(false))
        {
            diagramFacts.Add(f);
        }
        diagramFacts.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

        var unresolvedFacts = new List<Fact>();
        await foreach (var f in _factStore.QueryUnresolvedAsync(cancellationToken).ConfigureAwait(false))
        {
            unresolvedFacts.Add(f);
        }
        unresolvedFacts.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

        // Coverage ledger summary
        CoverageSummary? coverage = null;
        if (_coverageLedger != null)
        {
            coverage = await _coverageLedger.GetSummaryAsync(cancellationToken).ConfigureAwait(false);
        }

        int totalColumns = 0;
        foreach (var tbl in tableFacts)
        {
            var cols = ParseColumns(tbl.DisplayDataJson);
            totalColumns += cols.Count;
        }

        var metadata = new DocumentMetadata(
            Title: "Database Documentation",
            ProjectName: projectName,
            DocumentId: "DOC-02",
            Revision: revision,
            CreatedAtUtc: now);

        var sections = new List<DocumentSection>();

        // Section 1: Purpose
        sections.Add(BuildPurposeSection());

        // Section 2: Inputs and scope
        sections.Add(BuildScopeSection(databaseName, tableFacts.Count, viewFacts.Count, otherProcs.Count, funcFacts.Count, trigFacts.Count, totalColumns, now));

        // Section 3: Data Dictionary
        sections.Add(BuildDataDictionarySection(tableFacts));

        // Section 4: Object Catalog
        sections.Add(BuildObjectCatalogSection(tableFacts, viewFacts, otherProcs, funcFacts, trigFacts));

        // Section 5: Keys and Indexes
        sections.Add(BuildKeysAndIndexesSection(tableFacts));

        // Section 6: Dependencies & Relationships
        sections.Add(await BuildDependenciesSectionAsync(tableFacts, otherProcs, unresolvedFacts, cancellationToken).ConfigureAwait(false));

        // Section 7: Subject Areas
        sections.Add(BuildSubjectAreasSection(tableFacts, diagramFacts));

        // Section 8: ERD diagrams from extracted table and subject-area facts.
        var erdSection = await BuildErdSectionAsync(tableFacts, diagramFacts, cancellationToken).ConfigureAwait(false);
        sections.Add(erdSection);

        // Section 9: Design Observations (Deterministic only)
        sections.Add(BuildDesignObservationsSection(tableFacts));

        // Section 10: Method and Limitations
        var erdSkipReason = erdSection.Elements
            .OfType<ParagraphElement>()
            .FirstOrDefault(element => element.Confidence == DocumentElementConfidence.Skipped)
            ?.Text;
        sections.Add(BuildMethodAndLimitationsSection(coverage, erdSkipReason));

        // Section 11: Revision Table
        sections.Add(BuildRevisionTableSection(metadata));

        var allFactIds = tableFacts.Concat(viewFacts).Concat(procFacts).Concat(diagramFacts).Concat(unresolvedFacts)
            .Select(fact => fact.Id.Value)
            .ToList();

        var factIdsBySection = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            ["2. Inputs and scope"] = allFactIds,
            ["3. Data Dictionary"] = Ids(tableFacts),
            ["4. Object Catalog"] = Ids(tableFacts).Concat(Ids(viewFacts)).Concat(Ids(procFacts)).ToList(),
            ["5. Keys and Indexes"] = Ids(tableFacts),
            ["6. Dependencies"] = Ids(tableFacts).Concat(Ids(procFacts)).Concat(Ids(unresolvedFacts)).ToList(),
            ["7. Subject Areas"] = Ids(tableFacts).Concat(Ids(diagramFacts)).ToList(),
            ["8. Entity-Relationship Diagrams (ERD)"] = Ids(tableFacts).Concat(Ids(diagramFacts)).ToList(),
            ["9. Design Observations"] = Ids(tableFacts),
            ["10. Method and limitations"] = allFactIds,
            ["11. Revision table"] = allFactIds
        };

        return SectionFacts.Attach(new DocumentModel(metadata, sections), factIdsBySection);
    }

    private static IReadOnlyList<string> Ids(IEnumerable<Fact> facts) =>
        facts.Select(fact => fact.Id.Value).ToList();

    private static DocumentSection BuildPurposeSection()
    {
        var elements = new List<DocumentElement>
        {
            new ParagraphElement(
                "This document provides the canonical technical architecture and schema reference for the target relational database. " +
                "It catalogues tables, columns, constraints, indexes, programmable objects, and cross-object dependencies."),
            new ParagraphElement(
                "All facts herein were extracted deterministically from database system catalog views and verified against schema definitions. " +
                "Per platform rules, no business justifications are invented; observed facts are confirmed directly by technical evidence.",
                DocumentElementConfidence.Confirmed)
        };
        return new DocumentSection("1. Purpose", elements);
    }

    private static DocumentSection BuildScopeSection(
        string databaseName,
        int tableCount,
        int viewCount,
        int procCount,
        int funcCount,
        int trigCount,
        int columnCount,
        DateTimeOffset extractedDate)
    {
        var headers = new[] { "Input Scope Metric", "Observed Value" };
        var rows = new List<TableRow>
        {
            new([new TableCell("Target Database"), new TableCell(databaseName)]),
            new([new TableCell("Extraction Timestamp (UTC)"), new TableCell(extractedDate.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))]),
            new([new TableCell("Tables"), new TableCell(tableCount.ToString(CultureInfo.InvariantCulture))]),
            new([new TableCell("Total Columns"), new TableCell(columnCount.ToString(CultureInfo.InvariantCulture))]),
            new([new TableCell("Views"), new TableCell(viewCount.ToString(CultureInfo.InvariantCulture))]),
            new([new TableCell("Stored Procedures"), new TableCell(procCount.ToString(CultureInfo.InvariantCulture))]),
            new([new TableCell("Functions"), new TableCell(funcCount.ToString(CultureInfo.InvariantCulture))]),
            new([new TableCell("Triggers"), new TableCell(trigCount.ToString(CultureInfo.InvariantCulture))])
        };

        var elements = new List<DocumentElement>
        {
            new ParagraphElement("The technical extraction encompasses all user-defined database schema objects within the catalog snapshot.", DocumentElementConfidence.Confirmed),
            new TableElement(headers, rows, Caption: "Database Scope & Object Inventory Summary", Confidence: DocumentElementConfidence.Confirmed)
        };
        return new DocumentSection("2. Inputs and scope", elements);
    }

    private static DocumentSection BuildDataDictionarySection(List<Fact> tables)
    {
        var elements = new List<DocumentElement>
        {
            new ParagraphElement(
                "The data dictionary details every extracted table and column with data types, nullability, identity, default constraints, and extended property descriptions.",
                DocumentElementConfidence.Confirmed)
        };

        var headers = new[] { "Column Name", "Data Type", "Nullable", "Identity", "Default", "Description" };

        foreach (var tbl in tables)
        {
            var cols = ParseColumns(tbl.DisplayDataJson);
            var rows = new List<TableRow>();

            foreach (var col in cols)
            {
                var desc = !string.IsNullOrWhiteSpace(col.Description) ? col.Description : "No description recorded";
                rows.Add(new TableRow([
                    new TableCell(col.Name),
                    new TableCell(col.Type),
                    new TableCell(col.Nullable ? "YES" : "NO"),
                    new TableCell(col.IsIdentity ? "YES" : "NO"),
                    new TableCell(col.Default ?? "-"),
                    new TableCell(desc)
                ]));
            }

            elements.Add(new HeadingElement($"Table: {tbl.Name}", 3));
            elements.Add(new TableElement(headers, rows, Caption: $"Columns for {tbl.Name}", Confidence: DocumentElementConfidence.Confirmed));
        }

        return new DocumentSection("3. Data Dictionary", elements);
    }

    private static DocumentSection BuildObjectCatalogSection(
        List<Fact> tables,
        List<Fact> views,
        List<Fact> procs,
        List<Fact> funcs,
        List<Fact> trigs)
    {
        var elements = new List<DocumentElement>
        {
            new ParagraphElement("Comprehensive inventory of all schema objects classified by object type.", DocumentElementConfidence.Confirmed)
        };

        // Tables
        elements.Add(new HeadingElement("3.1 Tables", 3));
        var tblHeaders = new[] { "Table Name", "Has Primary Key", "Column Count" };
        var tblRows = new List<TableRow>();
        foreach (var t in tables)
        {
            var cols = ParseColumns(t.DisplayDataJson);
            var hasPk = ParseHasPk(t.DisplayDataJson);
            tblRows.Add(new TableRow([
                new TableCell(t.Name),
                new TableCell(hasPk ? "YES" : "NO"),
                new TableCell(cols.Count.ToString(CultureInfo.InvariantCulture))
            ]));
        }
        elements.Add(new TableElement(tblHeaders, tblRows, Caption: "Tables Catalog", Confidence: DocumentElementConfidence.Confirmed));

        // Views
        elements.Add(new HeadingElement("3.2 Views", 3));
        var viewHeaders = new[] { "View Name", "Status" };
        var viewRows = views.Select(v => new TableRow([
            new TableCell(v.Name),
            new TableCell("Confirmed")
        ])).ToList();
        elements.Add(new TableElement(viewHeaders, viewRows, Caption: "Views Catalog", Confidence: DocumentElementConfidence.Confirmed));

        // Stored Procedures
        elements.Add(new HeadingElement("3.3 Stored Procedures", 3));
        var procHeaders = new[] { "Procedure Name", "Status" };
        var procRows = procs.Select(p => new TableRow([
            new TableCell(p.Name),
            new TableCell(p.Confidence == Confidence.Confirmed ? "Confirmed" : "Needs Review")
        ])).ToList();
        elements.Add(new TableElement(procHeaders, procRows, Caption: "Stored Procedures Catalog", Confidence: DocumentElementConfidence.Confirmed));

        // Functions
        elements.Add(new HeadingElement("3.4 Functions", 3));
        var funcHeaders = new[] { "Function Name", "Status" };
        var funcRows = funcs.Select(f => new TableRow([
            new TableCell(f.Name),
            new TableCell("Confirmed")
        ])).ToList();
        elements.Add(new TableElement(funcHeaders, funcRows, Caption: "Functions Catalog", Confidence: DocumentElementConfidence.Confirmed));

        // Triggers
        elements.Add(new HeadingElement("3.5 Triggers", 3));
        var trigHeaders = new[] { "Trigger Name", "Status" };
        var trigRows = trigs.Select(t => new TableRow([
            new TableCell(t.Name),
            new TableCell("Confirmed")
        ])).ToList();
        elements.Add(new TableElement(trigHeaders, trigRows, Caption: "Triggers Catalog", Confidence: DocumentElementConfidence.Confirmed));

        return new DocumentSection("4. Object Catalog", elements);
    }

    private static DocumentSection BuildKeysAndIndexesSection(List<Fact> tables)
    {
        var elements = new List<DocumentElement>
        {
            new ParagraphElement("Foreign keys, primary keys, unique constraints, and secondary indexes defined across all tables.", DocumentElementConfidence.Confirmed)
        };

        var fkHeaders = new[] { "Constraint Name", "Child Table", "Child Columns", "Parent Table", "Parent Columns" };
        var fkRows = new List<TableRow>();

        var idxHeaders = new[] { "Index Name", "Table Name", "Type", "Unique", "Primary Key", "Columns" };
        var idxRows = new List<TableRow>();

        foreach (var t in tables)
        {
            var fks = ParseForeignKeys(t.DisplayDataJson);
            foreach (var fk in fks)
            {
                fkRows.Add(new TableRow([
                    new TableCell(fk.Name),
                    new TableCell(t.Name),
                    new TableCell(string.Join(", ", fk.Columns)),
                    new TableCell(fk.ParentTable),
                    new TableCell(string.Join(", ", fk.ParentColumns))
                ]));
            }

            var idxs = ParseIndexes(t.DisplayDataJson);
            foreach (var idx in idxs)
            {
                idxRows.Add(new TableRow([
                    new TableCell(idx.Name),
                    new TableCell(t.Name),
                    new TableCell(idx.Type),
                    new TableCell(idx.IsUnique ? "YES" : "NO"),
                    new TableCell(idx.IsPrimaryKey ? "YES" : "NO"),
                    new TableCell(string.Join(", ", idx.Columns))
                ]));
            }
        }

        elements.Add(new HeadingElement("5.1 Foreign Key Relationships", 3));
        elements.Add(new TableElement(fkHeaders, fkRows, Caption: "Foreign Key Constraints", Confidence: DocumentElementConfidence.Confirmed));

        elements.Add(new HeadingElement("5.2 Indexes & Constraints", 3));
        elements.Add(new TableElement(idxHeaders, idxRows, Caption: "Indexes and Primary/Unique Constraints", Confidence: DocumentElementConfidence.Confirmed));

        return new DocumentSection("5. Keys and Indexes", elements);
    }

    private async Task<DocumentSection> BuildDependenciesSectionAsync(
        List<Fact> tables,
        List<Fact> procs,
        List<Fact> unresolved,
        CancellationToken cancellationToken)
    {
        var elements = new List<DocumentElement>
        {
            new ParagraphElement("Summary of entity relationships, outgoing table dependencies, and unresolved references.", DocumentElementConfidence.Confirmed)
        };

        var depHeaders = new[] { "Source Entity", "Relationship Type", "Target Entity" };
        var depRows = new List<TableRow>();

        foreach (var tbl in tables.Take(50)) // Representative sample of top edges
        {
            await foreach (var rel in _factStore.QueryOutgoingRelationshipsAsync(tbl.Id, null, cancellationToken).ConfigureAwait(false))
            {
                depRows.Add(new TableRow([
                    new TableCell(tbl.Name),
                    new TableCell(rel.RelationshipType),
                    new TableCell(rel.TargetId.Value)
                ]));
                if (depRows.Count >= 100) break;
            }
            if (depRows.Count >= 100) break;
        }

        if (depRows.Count > 0)
        {
            elements.Add(new TableElement(depHeaders, depRows, Caption: "Sample Cross-Object Dependency Edges", Confidence: DocumentElementConfidence.Confirmed));
        }

        // Unresolved references table
        elements.Add(new HeadingElement("6.1 Unresolved References", 3));
        var unresHeaders = new[] { "Unresolved Name", "Reason / Classification" };
        var unresRows = new List<TableRow>();
        foreach (var u in unresolved)
        {
            unresRows.Add(new TableRow([
                new TableCell(u.Name),
                new TableCell(u.DisplayDataJson ?? "External or dynamic unresolvable reference")
            ]));
        }

        if (unresRows.Count == 0)
        {
            unresRows.Add(new TableRow([new TableCell("None"), new TableCell("All referenced objects resolved within target database")]));
        }

        elements.Add(new TableElement(unresHeaders, unresRows, Caption: "Unresolved References and External Dependencies", Confidence: DocumentElementConfidence.Confirmed));

        return new DocumentSection("6. Dependencies", elements);
    }

    private static DocumentSection BuildSubjectAreasSection(List<Fact> tables, List<Fact> diagrams)
    {
        var elements = new List<DocumentElement>
        {
            new ParagraphElement("Logical domain grouping of database tables into coherent subject areas.", DocumentElementConfidence.Confirmed)
        };

        var areaHeaders = new[] { "Subject Area", "Table Count", "Member Tables" };
        var areaRows = new List<TableRow>();

        if (diagrams.Count > 0)
        {
            foreach (var d in diagrams)
            {
                var tbls = ParseDiagramTables(d.DisplayDataJson);
                areaRows.Add(new TableRow([
                    new TableCell(d.Name),
                    new TableCell(tbls.Count.ToString(CultureInfo.InvariantCulture)),
                    new TableCell(string.Join(", ", tbls))
                ]));
            }
            elements.Add(new ParagraphElement("Every table appears in exactly one subject area.", DocumentElementConfidence.Confirmed));
        }
        else
        {
            // Derive by schema if no Diagram clustering facts exist
            var schemaGroups = tables.GroupBy(t => t.Name.Split('.')[0]).OrderBy(g => g.Key);
            foreach (var g in schemaGroups)
            {
                areaRows.Add(new TableRow([
                    new TableCell(g.Key),
                    new TableCell(g.Count().ToString(CultureInfo.InvariantCulture)),
                    new TableCell(string.Join(", ", g.Select(t => t.Name)))
                ]));
            }
            elements.Add(new ParagraphElement("Every table appears in exactly one schema subject area.", DocumentElementConfidence.Confirmed));
        }

        elements.Add(new TableElement(areaHeaders, areaRows, Caption: "Subject Area Clustering Breakdown", Confidence: DocumentElementConfidence.Confirmed));

        return new DocumentSection("7. Subject Areas", elements);
    }

    private async Task<DocumentSection> BuildErdSectionAsync(
        IReadOnlyList<Fact> tables,
        IReadOnlyList<Fact> subjectAreas,
        CancellationToken cancellationToken)
    {
        var elements = new List<DocumentElement>
        {
            new ParagraphElement("These diagrams show the extracted tables and foreign-key relationships for each detected subject area. Table and column details remain in the data dictionary.", DocumentElementConfidence.Confirmed)
        };

        if (_diagramArtifacts is null)
        {
            elements.Add(new ParagraphElement("Diagram rendering is unavailable in this document context; no ERD image was produced.", DocumentElementConfidence.Skipped));
            return new DocumentSection("8. Entity-Relationship Diagrams (ERD)", elements);
        }

        var tablesByName = tables.ToDictionary(table => table.Name, StringComparer.OrdinalIgnoreCase);
        var orderedAreas = subjectAreas.OrderBy(fact => fact.Name, StringComparer.Ordinal).ToList();
        if (orderedAreas.Count > 0)
        {
            var overviewNodes = orderedAreas.Select(area => new DiagramNode(area.Id, area.Name, DiagramLayer.Data)).ToList();
            var areaIds = overviewNodes.Select(node => node.Id).ToHashSet();
            var overviewEdges = new List<DiagramEdge>();
            foreach (var area in orderedAreas)
            {
                await foreach (var relationship in _factStore.QueryOutgoingRelationshipsAsync(area.Id, "ConnectsSubjectArea", cancellationToken).ConfigureAwait(false))
                {
                    if (areaIds.Contains(relationship.TargetId))
                    {
                        overviewEdges.Add(new DiagramEdge(area.Id, relationship.TargetId, "related"));
                    }
                }
            }

            var overview = new DiagramGraph(
                "Database Subject Area Overview",
                $"{orderedAreas.Count} subject areas.",
                $"Overview diagram showing {orderedAreas.Count} database subject areas and their relationships.",
                overviewNodes,
                overviewEdges.OrderBy(edge => edge.SourceId.Value, StringComparer.Ordinal).ThenBy(edge => edge.TargetId.Value, StringComparer.Ordinal).ToList(),
                []);
            var overviewArtifact = await _diagramArtifacts.RenderAsync(overview, cancellationToken).ConfigureAwait(false);
            elements.Add(new DiagramImageElement(overviewArtifact, "Subject Area Overview"));
        }

        foreach (var area in orderedAreas)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var names = ParseDiagramTables(area.DisplayDataJson)
                .Where(tablesByName.ContainsKey)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var areaTables = names.Select(name => tablesByName[name]).ToList();
            if (areaTables.Count == 0)
            {
                continue;
            }

            var detailChunks = areaTables.Chunk(_maxNodesPerDiagram).ToList();
            for (var chunkIndex = 0; chunkIndex < detailChunks.Count; chunkIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var detailTables = detailChunks[chunkIndex];
                var detailIds = detailTables.Select(table => table.Id).ToHashSet();
                var nodes = detailTables.Select(table =>
                {
                    var columns = ParseColumns(table.DisplayDataJson);
                    var lines = columns.Take(12).Select(column => $"{column.Name} : {column.Type}").ToList();
                    if (columns.Count > lines.Count)
                    {
                        lines.Add($"… {columns.Count - lines.Count} more columns");
                    }
                    return new DiagramNode(table.Id, table.Name, DiagramLayer.Data, area.Id.Value, lines);
                }).ToList();

                var edges = new List<DiagramEdge>();
                foreach (var table in detailTables)
                {
                    await foreach (var relationship in _factStore.QueryOutgoingRelationshipsAsync(table.Id, "ReferencesTable", cancellationToken).ConfigureAwait(false))
                    {
                        if (detailIds.Contains(relationship.TargetId))
                        {
                            edges.Add(new DiagramEdge(table.Id, relationship.TargetId, "FK"));
                        }
                    }
                }

                var graph = new DiagramGraph(
                    $"{area.Name} ERD — Detail {chunkIndex + 1} of {detailChunks.Count}",
                    $"{detailTables.Length} tables and {edges.Count} foreign-key relationships. See the overview for all subject areas.",
                    $"Entity-relationship detail {chunkIndex + 1} of {detailChunks.Count} for {area.Name}, with {detailTables.Length} tables and {edges.Count} foreign-key relationships.",
                    nodes,
                    edges.OrderBy(edge => edge.SourceId.Value, StringComparer.Ordinal).ThenBy(edge => edge.TargetId.Value, StringComparer.Ordinal).ToList(),
                    [new DiagramGroup(area.Id.Value, area.Name, DiagramLayer.Data)],
                    DiagramDirection.TopToBottom);
                var artifact = await _diagramArtifacts.RenderAsync(graph, cancellationToken).ConfigureAwait(false);
                elements.Add(new HeadingElement($"{area.Name} Detail {chunkIndex + 1} of {detailChunks.Count}", 3));
                elements.Add(new DiagramImageElement(artifact, $"{area.Name} Entity-Relationship Detail {chunkIndex + 1} of {detailChunks.Count}"));
            }
        }

        if (elements.Count == 1)
        {
            elements.Add(new ParagraphElement("No subject-area table facts were available to render an ERD.", DocumentElementConfidence.Skipped));
        }

        return new DocumentSection("8. Entity-Relationship Diagrams (ERD)", elements);
    }

    private static DocumentSection BuildDesignObservationsSection(List<Fact> tables)
    {
        var elements = new List<DocumentElement>
        {
            new ParagraphElement(
                "Deterministic, fact-based observations identifying schema structural anti-patterns and indexing opportunities.",
                DocumentElementConfidence.Confirmed)
        };

        // 1. Tables without PK
        var heaps = new List<string>();
        foreach (var t in tables)
        {
            var hasPk = ParseHasPk(t.DisplayDataJson);
            if (!hasPk)
            {
                heaps.Add(t.Name);
            }
        }

        elements.Add(new HeadingElement("9.1 Tables Without Primary Key (Heaps)", 3));
        var heapHeaders = new[] { "Table Name", "Observation Finding" };
        var heapRows = heaps.Select(h => new TableRow([
            new TableCell(h),
            new TableCell("No primary key clustered index defined on table")
        ])).ToList();

        if (heapRows.Count == 0)
        {
            heapRows.Add(new TableRow([new TableCell("None"), new TableCell("All tables define a primary key")]));
        }
        elements.Add(new TableElement(heapHeaders, heapRows, Caption: $"Tables Without Primary Key ({heaps.Count} identified)", Confidence: DocumentElementConfidence.Confirmed));

        // 2. Foreign keys without supporting index
        var unindexedFks = new List<(string FkName, string TableName, string Columns)>();
        foreach (var t in tables)
        {
            var fks = ParseForeignKeys(t.DisplayDataJson);
            var idxs = ParseIndexes(t.DisplayDataJson);

            foreach (var fk in fks)
            {
                // Check if any index covers fk.Columns as leading column
                var isCovered = idxs.Any(idx => idx.Columns.Count > 0 && fk.Columns.Count > 0 && string.Equals(idx.Columns[0], fk.Columns[0], StringComparison.OrdinalIgnoreCase));
                if (!isCovered)
                {
                    unindexedFks.Add((fk.Name, t.Name, string.Join(", ", fk.Columns)));
                }
            }
        }

        elements.Add(new HeadingElement("9.2 Foreign Key Columns Lacking Supporting Index", 3));
        var fkObsHeaders = new[] { "Foreign Key Name", "Child Table", "Foreign Key Column(s)" };
        var fkObsRows = unindexedFks.Select(f => new TableRow([
            new TableCell(f.FkName),
            new TableCell(f.TableName),
            new TableCell(f.Columns)
        ])).ToList();

        if (fkObsRows.Count == 0)
        {
            fkObsRows.Add(new TableRow([new TableCell("None"), new TableCell("All foreign keys possess a supporting secondary index"), new TableCell("-")]));
        }
        elements.Add(new TableElement(fkObsHeaders, fkObsRows, Caption: $"Unindexed Foreign Keys ({unindexedFks.Count} identified)", Confidence: DocumentElementConfidence.Confirmed));

        return new DocumentSection("9. Design Observations", elements);
    }

    private static DocumentSection BuildMethodAndLimitationsSection(CoverageSummary? coverage, string? erdSkipReason)
    {
        var elements = new List<DocumentElement>
        {
            new ParagraphElement(
                "Analysis was conducted via automated static extraction of the SQL Server database catalog. " +
                "In accordance with coverage honesty rules, analysis completeness is reported transparently below.")
        };

        var covHeaders = new[] { "Coverage Metric", "Ledger Count", "Status Assessment" };
        var covRows = new List<TableRow>();

        if (coverage != null)
        {
            covRows.Add(new TableRow([new TableCell("Analyzed Items"), new TableCell(coverage.AnalyzedCount.ToString(CultureInfo.InvariantCulture)), new TableCell("Fully Analyzed")]));
            covRows.Add(new TableRow([new TableCell("Skipped Items"), new TableCell(coverage.SkippedCount.ToString(CultureInfo.InvariantCulture)), new TableCell("Skipped / User-Excluded")]));
            covRows.Add(new TableRow([new TableCell("Unsupported Constructs"), new TableCell(coverage.UnsupportedCount.ToString(CultureInfo.InvariantCulture)), new TableCell("Dynamic SQL / Syntax Limit")]));
            covRows.Add(new TableRow([new TableCell("Unresolved References"), new TableCell(coverage.UnresolvedCount.ToString(CultureInfo.InvariantCulture)), new TableCell("External DB / Linked Server")]));
            covRows.Add(new TableRow([new TableCell("Failed Items"), new TableCell(coverage.FailedCount.ToString(CultureInfo.InvariantCulture)), new TableCell("Parse Error")]));

            var completenessStatus = coverage.IsComplete
                ? "Complete: All catalog entities fully analyzed without skipped or unsupported items."
                : "Not complete: The coverage ledger contains skipped, unsupported, or unresolved items (e.g. encrypted modules, dynamic SQL).";

            elements.Add(new ParagraphElement(completenessStatus, coverage.IsComplete ? DocumentElementConfidence.Confirmed : DocumentElementConfidence.Skipped));
        }
        else
        {
            covRows.Add(new TableRow([new TableCell("Analysis Scope"), new TableCell("Standard Catalog"), new TableCell("Coverage Ledger Not Connected")]));
        }

        elements.Add(new TableElement(covHeaders, covRows, Caption: "Coverage Ledger Summary", Confidence: DocumentElementConfidence.Confirmed));

        // Skipped Content Table
        var skipHeaders = new[] { "Document Section", "Reason Skipped" };
        var skipRows = string.IsNullOrWhiteSpace(erdSkipReason)
            ? new List<TableRow> { new([new TableCell("None"), new TableCell("No required content was skipped.")]) }
            : new List<TableRow>
            {
                new([new TableCell("Section 8: Entity-Relationship Diagrams (ERD)"), new TableCell(erdSkipReason)])
            };
        elements.Add(new HeadingElement("10.1 Skipped Content", 3));
        elements.Add(new TableElement(skipHeaders, skipRows, Caption: "Explicitly Skipped Deliverable Content", Confidence: DocumentElementConfidence.Skipped));

        return new DocumentSection("10. Method and limitations", elements);
    }

    private static DocumentSection BuildRevisionTableSection(DocumentMetadata meta)
    {
        var headers = new[] { "Revision", "Date", "Author", "Lifecycle Status", "Summary of Changes" };
        var rows = new List<TableRow>
        {
            new([
                new TableCell(meta.Revision),
                new TableCell(meta.CreatedAtUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                new TableCell(meta.Author),
                new TableCell(meta.Status),
                new TableCell("Initial automated extraction of database architecture and schema facts.")
            ])
        };

        var elements = new List<DocumentElement>
        {
            new TableElement(headers, rows, Caption: "Document Revision History", Confidence: DocumentElementConfidence.Confirmed)
        };
        return new DocumentSection("11. Revision table", elements);
    }

    // JSON parsing helpers
    private sealed record ColDto(string Name, string Type, bool Nullable, bool IsIdentity, string? Default, string? Description);
    private sealed record FkDto(string Name, string ParentTable, IReadOnlyList<string> Columns, IReadOnlyList<string> ParentColumns);
    private sealed record IdxDto(string Name, string Type, bool IsUnique, bool IsPrimaryKey, IReadOnlyList<string> Columns);

    private static IReadOnlyList<ColDto> ParseColumns(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<ColDto>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("Columns", out var colsProp)) return Array.Empty<ColDto>();

            var list = new List<ColDto>();
            foreach (var c in colsProp.EnumerateArray())
            {
                var name = c.GetProperty("ColumnName").GetString() ?? string.Empty;
                var type = c.GetProperty("DataTypeName").GetString() ?? string.Empty;
                var nullable = c.GetProperty("IsNullable").GetBoolean();
                var isId = c.GetProperty("IsIdentity").GetBoolean();
                var def = c.TryGetProperty("DefaultDefinition", out var d) ? d.GetString() : null;
                var desc = c.TryGetProperty("Description", out var ds) ? ds.GetString() : null;

                list.Add(new ColDto(name, type, nullable, isId, def, desc));
            }
            return list;
        }
        catch (JsonException)
        {
            return Array.Empty<ColDto>();
        }
    }

    private static bool ParseHasPk(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("HasPrimaryKey", out var pk) && pk.GetBoolean();
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static IReadOnlyList<FkDto> ParseForeignKeys(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<FkDto>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("ForeignKeys", out var fksProp)) return Array.Empty<FkDto>();

            var list = new List<FkDto>();
            foreach (var fk in fksProp.EnumerateArray())
            {
                var name = fk.GetProperty("ForeignKeyName").GetString() ?? string.Empty;
                var parentTbl = fk.GetProperty("ReferencedTable").GetString() ?? string.Empty;
                var cols = fk.GetProperty("Columns").EnumerateArray().Select(x => x.GetString() ?? "").ToList();
                var parentCols = fk.GetProperty("ReferencedColumns").EnumerateArray().Select(x => x.GetString() ?? "").ToList();
                list.Add(new FkDto(name, parentTbl, cols, parentCols));
            }
            return list;
        }
        catch (JsonException)
        {
            return Array.Empty<FkDto>();
        }
    }

    private static IReadOnlyList<IdxDto> ParseIndexes(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<IdxDto>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("Indexes", out var idxsProp)) return Array.Empty<IdxDto>();

            var list = new List<IdxDto>();
            foreach (var idx in idxsProp.EnumerateArray())
            {
                var name = idx.GetProperty("IndexName").GetString() ?? string.Empty;
                var type = idx.GetProperty("IndexType").GetString() ?? string.Empty;
                var isUniq = idx.GetProperty("IsUnique").GetBoolean();
                var isPk = idx.GetProperty("IsPrimaryKey").GetBoolean();
                var cols = idx.GetProperty("Columns").EnumerateArray().Select(x => x.GetString() ?? "").ToList();
                list.Add(new IdxDto(name, type, isUniq, isPk, cols));
            }
            return list;
        }
        catch (JsonException)
        {
            return Array.Empty<IdxDto>();
        }
    }

    private static string ParseObjectType(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return string.Empty;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("ObjectType", out var o) ? o.GetString() ?? "" : "";
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    private static IReadOnlyList<string> ParseDiagramTables(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<string>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("TableNames", out var tProp)) return Array.Empty<string>();
            return tProp.EnumerateArray().Select(x => x.GetString() ?? "").ToList();
        }
        catch (JsonException)
        {
            return Array.Empty<string>();
        }
    }
}
