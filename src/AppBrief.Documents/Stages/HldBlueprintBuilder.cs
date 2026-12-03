using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Diagrams;
using AppBrief.Documents.Model;
using AppBrief.Documents.Validation;
using AppBrief.Documents.Writers;

namespace AppBrief.Documents.Stages;

/// <summary>
/// Builds the curated 15-section HLD (D04) deterministically from Fact Store facts and optional source root.
/// </summary>
public static partial class HldBlueprintBuilder
{
    private static readonly string[] ScopeHeaders = ["Artifact Kind", "Count", "Evidence Basis"];
    private static readonly string[] CapabilityHeaders = ["Capability", "Folder / Service", "Items", "Sample"];
    private static readonly string[] ProjectRespHeaders = ["Project", "Responsibility", "Key Elements", "Dependency Direction"];
    private static readonly string[] TechStackHeaders = ["Area", "Technology", "Version / Evidence", "Source"];
    private static readonly string[] DataDomainHeaders = ["Domain", "Representative Tables", "Count"];
    private static readonly string[] IntegrationHeaders = ["Integration / Job", "Kind", "Target / Detail", "Source"];
    private static readonly string[] SecurityHeaders = ["Control Area", "Observed Mechanism", "Evidence"];
    private static readonly string[] DeploymentHeaders = ["Category", "Item / Key Name", "Notes"];
    private static readonly string[] RiskHeaders = ["Finding", "Why it matters", "Recommended action"];
    private static readonly string[] SourceRefHeaders = ["Item", "Kind", "Location"];
    private static readonly string[] PieSummaryHeaders = ["Domain", "Tables"];
    private static readonly Regex SqlTableRegex = new(@"CREATE\s+TABLE\s+(?:\[?[A-Za-z0-9_]+\]?\.)?\[?([A-Za-z0-9_]+)\]?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex SqlProcRegex = new(@"CREATE\s+(?:OR\s+ALTER\s+)?PROC(?:EDURE)?\s+(?:\[?[A-Za-z0-9_]+\]?\.)?\[?([A-Za-z0-9_]+)\]?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IReadOnlyList<HldSectionBlueprint> CreateBlueprint() => new[]
    {
        new HldSectionBlueprint("executive-summary", "1. Executive Summary", BuildExecutiveSummaryAsync),
        new HldSectionBlueprint("scope-evidence", "2. Scope and Evidence", BuildScopeAndEvidenceAsync),
        new HldSectionBlueprint("business-capabilities", "3. Business Capabilities", BuildBusinessCapabilitiesAsync),
        new HldSectionBlueprint("system-context", "4. System Context", BuildSystemContextAsync),
        new HldSectionBlueprint("architecture-style", "5. Architecture Style and Project Responsibilities", BuildArchitectureStyleAsync),
        new HldSectionBlueprint("technology-stack", "6. Technology Stack", BuildTechnologyStackAsync),
        new HldSectionBlueprint("logical-architecture", "7. Logical Component Architecture", BuildLogicalArchitectureAsync),
        new HldSectionBlueprint("key-runtime-flows", "8. Key Runtime Flows", BuildKeyRuntimeFlowsAsync),
        new HldSectionBlueprint("data-architecture", "9. Data Architecture", BuildDataArchitectureAsync),
        new HldSectionBlueprint("integrations-scheduling", "10. Integration and Scheduled Processing", BuildIntegrationsAsync),
        new HldSectionBlueprint("security-controls", "11. Security Architecture - Observed Controls", BuildSecurityControlsAsync),
        new HldSectionBlueprint("deployment-view", "12. Deployment View", BuildDeploymentViewAsync),
        new HldSectionBlueprint("architecture-risks", "13. Architecture Risks", BuildArchitectureRisksAsync),
        new HldSectionBlueprint("assumptions-open-items", "14. Assumptions and Open Validation Items", BuildAssumptionsAsync),
        new HldSectionBlueprint("source-references", "15. Source References", BuildSourceReferencesAsync)
    };

    public static async Task<(IReadOnlyList<DocumentSection> Sections, HldBuildContext Context)> BuildAsync(
        string projectName,
        string? sourceRoot,
        IReadOnlyList<Fact> rawFacts,
        IFactStore factStore,
        IDiagramArtifactService? diagramArtifacts,
        CancellationToken ct = default)
    {
        var filtered = FactReadFilter.FilterAndDedupe(rawFacts);
        var ctx = new HldBuildContext(
            projectName,
            sourceRoot,
            rawFacts,
            filtered.Facts,
            filtered.CallSiteCountsByFactId,
            factStore,
            diagramArtifacts);

        var sections = new List<DocumentSection>();
        foreach (var bp in CreateBlueprint())
        {
            ct.ThrowIfCancellationRequested();
            sections.Add(await bp.Builder(ctx).ConfigureAwait(false));
        }

        return (sections, ctx);
    }

    private static ValueTask<DocumentSection> BuildExecutiveSummaryAsync(HldBuildContext ctx)
    {
        var projects = ctx.Facts.Where(f => f.Type == EntityType.Project).Select(f => f.Name).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n).ToArray();
        var tables = ctx.Facts.Count(f => f.Type == EntityType.Table);
        var procs = ctx.Facts.Count(f => f.Type == EntityType.Procedure);
        if (tables == 0) tables = ExtractSqlObjectNames(ctx.SourceRoot, SqlTableRegex).Count;
        if (procs == 0) procs = ExtractSqlObjectNames(ctx.SourceRoot, SqlProcRegex).Count;
        var pages = ctx.Facts.Count(f => f.Type == EntityType.Page);
        var types = ctx.Facts.Count(f => f.Type == EntityType.Type);

        var projList = projects.Length > 0 ? string.Join(", ", projects) : ctx.ProjectName;
        var layers = projects.Length > 1 ? "multi-project layered architecture" : "single-project architecture";
        var text = string.Format(
            CultureInfo.InvariantCulture,
            "{0} is structured as a {1} comprising {2} project(s) ({3}), {4} extracted types, and {5} UI/Web pages, backed by {6} script-derived database tables and {7} stored procedures.",
            ctx.ProjectName, layers, projects.Length, projList, types, pages, tables, procs);

        return ValueTask.FromResult(new DocumentSection("1. Executive Summary", new DocumentElement[]
        {
            new ParagraphElement(text, DocumentElementConfidence.Confirmed)
        }));
    }

    private static ValueTask<DocumentSection> BuildScopeAndEvidenceAsync(HldBuildContext ctx)
    {
        var projects = ctx.Facts.Count(f => f.Type == EntityType.Project);
        var csFiles = ctx.Facts
            .Select(f => f.Location.FilePath)
            .Where(p => !string.IsNullOrWhiteSpace(p) && p.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
        var aspxPages = ctx.Facts.Count(f => f.Type == EntityType.Page);
        var sqlFiles = CountSourceFiles(ctx.SourceRoot, ".sql");
        if (sqlFiles == 0)
        {
            sqlFiles = ctx.Facts
                .Select(f => f.Location.FilePath)
                .Where(p => !string.IsNullOrWhiteSpace(p) && p.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
        }
        var tables = ctx.Facts.Count(f => f.Type == EntityType.Table);
        var procs = ctx.Facts.Count(f => f.Type == EntityType.Procedure);
        if (tables == 0) tables = ExtractSqlObjectNames(ctx.SourceRoot, SqlTableRegex).Count;
        if (procs == 0) procs = ExtractSqlObjectNames(ctx.SourceRoot, SqlProcRegex).Count;

        var rows = new[]
        {
            Row("Projects", projects.ToString(CultureInfo.InvariantCulture), "Solution / .csproj inventory"),
            Row("C# source files (with facts)", csFiles.ToString(CultureInfo.InvariantCulture), "Roslyn syntax extraction (build/temp folders excluded)"),
            Row("ASPX / Web pages", aspxPages.ToString(CultureInfo.InvariantCulture), "WebForms / MVC page inventory"),
            Row("SQL scripts", sqlFiles.ToString(CultureInfo.InvariantCulture), "Database script files"),
            Row("Tables", tables.ToString(CultureInfo.InvariantCulture), "Script-derived, not proof of live DB"),
            Row("Stored procedures", procs.ToString(CultureInfo.InvariantCulture), "Script-derived, not proof of live DB")
        };

        return ValueTask.FromResult(new DocumentSection("2. Scope and Evidence", new DocumentElement[]
        {
            new ParagraphElement("All architectural findings are derived deterministically from static source and SQL scripts (script-derived, not proof of live DB).", DocumentElementConfidence.Confirmed),
            ctx.BuildCappedTable("2. Scope and Evidence", ScopeHeaders, rows, "Evidence inventory")
        }));
    }

    private static ValueTask<DocumentSection> BuildBusinessCapabilitiesAsync(HldBuildContext ctx)
    {
        var map = LoadCapabilityMap();
        var items = ctx.Facts.Where(f => f.Type is EntityType.Page or EntityType.ServiceOperation).ToList();
        foreach (var item in items.Take(20)) ctx.TrackSource(item);

        var groups = items
            .GroupBy(f => MapCapability(f, map), StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var rows = groups.Select(g =>
        {
            var folders = g.Select(ExtractWebFolderOrService)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(3);
            var sample = g.Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase).Take(2);
            return new TableRow(new[]
            {
                new TableCell(g.Key),
                new TableCell(string.Join(", ", folders)),
                new TableCell(g.Count().ToString(CultureInfo.InvariantCulture)),
                new TableCell(string.Join(", ", sample))
            });
        }).ToArray();

        var elements = new List<DocumentElement>();
        if (rows.Length == 0)
        {
            elements.Add(new ParagraphElement("No page or service capability facts extracted.", DocumentElementConfidence.Skipped));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("3. Business Capabilities", CapabilityHeaders, rows, "Business capability map"));
        }
        return ValueTask.FromResult(new DocumentSection("3. Business Capabilities", elements));
    }

    private static async ValueTask<DocumentSection> BuildSystemContextAsync(HldBuildContext ctx)
    {
        var graph = await RecoveryDiagramBuilder.BuildSystemContextAsync(ctx.FactStore, ctx.ProjectName).ConfigureAwait(false);
        var elements = new List<DocumentElement>();
        if (graph.Nodes.Count > 0)
        {
            var mermaid = MermaidDiagramExporter.ToFlowchart(graph, "LR");
            if (ctx.DiagramArtifacts is not null)
            {
                try
                {
                    var artifact = await ctx.DiagramArtifacts.RenderAsync(graph).ConfigureAwait(false);
                    elements.Add(new DiagramImageElement(artifact, $"{ctx.ProjectName} System Context", mermaid));
                }
                catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
                {
                    elements.Add(new MermaidDiagramElement(mermaid, $"{ctx.ProjectName} System Context"));
                }
            }
            else
            {
                elements.Add(new MermaidDiagramElement(mermaid, $"{ctx.ProjectName} System Context"));
            }
        }
        else
        {
            elements.Add(new ParagraphElement("No system context nodes extracted.", DocumentElementConfidence.Skipped));
        }
        return new DocumentSection("4. System Context", elements);
    }

    private static async ValueTask<DocumentSection> BuildArchitectureStyleAsync(HldBuildContext ctx)
    {
        var projects = ctx.Facts.Where(f => f.Type == EntityType.Project).OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList();
        var projById = projects.ToDictionary(p => p.Id);
        var rows = new List<TableRow>();

        foreach (var p in projects)
        {
            ctx.TrackSource(p);
            var outgoing = new List<string>();
            await foreach (var rel in ctx.FactStore.QueryOutgoingRelationshipsAsync(p.Id, "References").ConfigureAwait(false))
            {
                if (projById.TryGetValue(rel.TargetId, out var target)) outgoing.Add(target.Name);
            }

            var resp = InferProjectResponsibility(p.Name);
            var keyElems = string.Join(", ", ctx.Facts
                .Where(f => f.Type == EntityType.Type && (f.Location.FilePath ?? "").Contains(p.Name, StringComparison.OrdinalIgnoreCase))
                .Select(f => f.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(3));
            var depDir = outgoing.Count > 0 ? $"-> {string.Join(", ", outgoing.OrderBy(n => n))}" : "Leaf / No project refs";

            rows.Add(new TableRow(new[]
            {
                new TableCell(p.Name),
                new TableCell(resp),
                new TableCell(string.IsNullOrWhiteSpace(keyElems) ? "Core project" : keyElems),
                new TableCell(depDir)
            }));
        }

        var elements = new List<DocumentElement>();
        if (rows.Count == 0)
        {
            elements.Add(new ParagraphElement("No project facts extracted.", DocumentElementConfidence.Skipped));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("5. Architecture Style and Project Responsibilities", ProjectRespHeaders, rows, "Project responsibilities"));
        }
        return new DocumentSection("5. Architecture Style and Project Responsibilities", elements);
    }

    private static ValueTask<DocumentSection> BuildTechnologyStackAsync(HldBuildContext ctx)
    {
        var rows = new List<TableRow>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddTech(string area, string tech, string version, string source)
        {
            if (seen.Add($"{area}:{tech}"))
            {
                rows.Add(new TableRow(new[] { new TableCell(area), new TableCell(tech), new TableCell(version), new TableCell(source) }));
            }
        }

        if (!string.IsNullOrWhiteSpace(ctx.SourceRoot) && Directory.Exists(ctx.SourceRoot))
        {
            foreach (var csproj in Directory.EnumerateFiles(ctx.SourceRoot, "*.csproj", SearchOption.AllDirectories).Take(10))
            {
                var rel = Path.GetRelativePath(ctx.SourceRoot, csproj).Replace('\\', '/');
                if (FactReadFilter.IsIgnoredArtifactPath(rel)) continue;
                try
                {
                    var doc = XDocument.Load(csproj);
                    var tfm = doc.Descendants().FirstOrDefault(e => e.Name.LocalName is "TargetFramework" or "TargetFrameworkVersion")?.Value;
                    if (!string.IsNullOrWhiteSpace(tfm)) AddTech("Runtime", ".NET Framework / .NET", tfm, rel);
                    foreach (var pkg in doc.Descendants().Where(e => e.Name.LocalName == "PackageReference"))
                    {
                        var id = pkg.Attribute("Include")?.Value;
                        var ver = pkg.Attribute("Version")?.Value ?? "referenced";
                        if (!string.IsNullOrWhiteSpace(id)) AddTech(ClassifyPackageArea(id), id, ver, rel);
                    }
                }
                catch (Exception ex) when (ex is IOException or System.Xml.XmlException) { }
            }

            foreach (var pkgCfg in Directory.EnumerateFiles(ctx.SourceRoot, "packages.config", SearchOption.AllDirectories).Take(5))
            {
                var rel = Path.GetRelativePath(ctx.SourceRoot, pkgCfg).Replace('\\', '/');
                if (FactReadFilter.IsIgnoredArtifactPath(rel)) continue;
                try
                {
                    var doc = XDocument.Load(pkgCfg);
                    foreach (var pkg in doc.Descendants("package"))
                    {
                        var id = pkg.Attribute("id")?.Value;
                        var ver = pkg.Attribute("version")?.Value ?? "referenced";
                        if (!string.IsNullOrWhiteSpace(id)) AddTech(ClassifyPackageArea(id), id, ver, rel);
                    }
                }
                catch (Exception ex) when (ex is IOException or System.Xml.XmlException) { }
            }
        }

        if (ctx.Facts.Any(f => f.Type == EntityType.Page && f.Name.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase)))
        {
            AddTech("Web Framework", "ASP.NET WebForms", "Observed (.aspx)", "Web pages");
        }
        if (ctx.Facts.Any(f => f.Type == EntityType.Table || f.Type == EntityType.Procedure))
        {
            AddTech("Database", "SQL Server (T-SQL)", "Script-derived", "SQL scripts");
        }
        if (ctx.Facts.Any(f => f.Type == EntityType.Integration && f.Name.Contains("Sql", StringComparison.OrdinalIgnoreCase)))
        {
            AddTech("Data Access", "ADO.NET (SqlConnection/SqlCommand)", "Observed", "Data layer");
        }

        var elements = new List<DocumentElement>();
        if (rows.Count == 0)
        {
            elements.Add(new ParagraphElement("No technology stack metadata extracted.", DocumentElementConfidence.Skipped));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("6. Technology Stack", TechStackHeaders, rows, "Technology stack"));
        }
        return ValueTask.FromResult(new DocumentSection("6. Technology Stack", elements));
    }

    private static async ValueTask<DocumentSection> BuildLogicalArchitectureAsync(HldBuildContext ctx)
    {
        var graph = await Phase2DiagramBuilder.BuildLayerDiagramAsync(ctx.FactStore, ctx.ProjectName).ConfigureAwait(false);
        var elements = new List<DocumentElement>();
        if (graph.Nodes.Count > 0)
        {
            var mermaid = MermaidDiagramExporter.ToFlowchart(graph, "TB");
            if (ctx.DiagramArtifacts is not null)
            {
                try
                {
                    var artifact = await ctx.DiagramArtifacts.RenderAsync(graph).ConfigureAwait(false);
                    elements.Add(new DiagramImageElement(artifact, $"{ctx.ProjectName} Layered Architecture", mermaid));
                }
                catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
                {
                    elements.Add(new MermaidDiagramElement(mermaid, $"{ctx.ProjectName} Layered Architecture"));
                }
            }
            else
            {
                elements.Add(new MermaidDiagramElement(mermaid, $"{ctx.ProjectName} Layered Architecture"));
            }
        }

        if (!string.IsNullOrWhiteSpace(ctx.SourceRoot) && Directory.Exists(ctx.SourceRoot))
        {
            var topDirs = Directory.GetDirectories(ctx.SourceRoot)
                .Select(Path.GetFileName)
                .Where(n => !string.IsNullOrWhiteSpace(n) && !n.StartsWith('.') && !FactReadFilter.IsIgnoredArtifactPath(n))
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .Take(12)
                .ToArray();
            if (topDirs.Length > 0)
            {
                elements.Add(new ParagraphElement($"Top-level folders: {string.Join(", ", topDirs)}", DocumentElementConfidence.Confirmed));
            }
        }

        return new DocumentSection("7. Logical Component Architecture", elements);
    }

    private static ValueTask<DocumentSection> BuildKeyRuntimeFlowsAsync(HldBuildContext ctx)
    {
        var elements = new List<DocumentElement>();

        // 8.1 Authentication / Page Access
        var loginPage = ctx.Facts.FirstOrDefault(f => f.Type == EntityType.Page && f.Name.Contains("Login", StringComparison.OrdinalIgnoreCase));
        var basePage = ctx.Facts.FirstOrDefault(f => f.Type == EntityType.Type && f.Name.Contains("BasePage", StringComparison.OrdinalIgnoreCase));
        var authHelper = ctx.Facts.FirstOrDefault(f => f.Type == EntityType.Type && f.Name.Contains("Authorization", StringComparison.OrdinalIgnoreCase));
        var authSummary = $"8.1 Authentication & Page Access: Login={(loginPage?.Name ?? "not detected")}, BasePage={(basePage?.Name ?? "not detected")}, AuthHelper={(authHelper?.Name ?? "not detected")}.";
        elements.Add(new ParagraphElement(authSummary, DocumentElementConfidence.Confirmed));

        // 8.2 Main workflow: router/service with most guard facts
        var rules = ctx.Facts.Where(f => f.Type == EntityType.Rule).ToList();
        var topClassGroup = rules
            .GroupBy(ExtractRuleTypeName, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault();

        if (topClassGroup is not null)
        {
            elements.Add(new ParagraphElement($"8.2 Primary Workflow ({topClassGroup.Key}, {topClassGroup.Count()} guard/rule facts):", DocumentElementConfidence.Confirmed));
            var sbSeq = new StringBuilder();
            sbSeq.AppendLine("sequenceDiagram");
            sbSeq.AppendLine("    participant Client");
            sbSeq.AppendLine(CultureInfo.InvariantCulture, $"    participant {MermaidDiagramExporter.SanitizeNodeId(topClassGroup.Key)} as {MermaidDiagramExporter.EscapeLabel(topClassGroup.Key, 40)}");
            sbSeq.AppendLine("    participant DataStore");
            var step = 1;
            foreach (var r in topClassGroup.Take(6))
            {
                var label = MermaidDiagramExporter.EscapeLabel(r.Name, 50);
                elements.Add(new ParagraphElement($"  {step++}. {label} ({DocumentPageBudgets.FormatRelativeLocation(r)})", DocumentElementConfidence.Confirmed));
                sbSeq.AppendLine(CultureInfo.InvariantCulture, $"    {MermaidDiagramExporter.SanitizeNodeId(topClassGroup.Key)}->>DataStore: {label}");
            }
            elements.Add(new MermaidDiagramElement(sbSeq.ToString().TrimEnd(), $"{topClassGroup.Key} Runtime Sequence"));
        }
        else
        {
            elements.Add(new ParagraphElement("8.2 Primary Workflow: No guard/flow facts found in analysed inputs.", DocumentElementConfidence.Skipped));
        }

        // 8.3 Data-access pattern
        var repos = ctx.Facts.Where(f => f.Type == EntityType.Type && (f.Name.Contains("Repository", StringComparison.OrdinalIgnoreCase) || f.Name.Contains("Db", StringComparison.OrdinalIgnoreCase))).Select(f => f.Name).Take(4).ToArray();
        var dataText = repos.Length > 0
            ? $"8.3 Data-Access Pattern: Repository/connection types observed ({string.Join(", ", repos)})."
            : "8.3 Data-Access Pattern: Direct ADO.NET / SQL script pattern observed.";
        elements.Add(new ParagraphElement(dataText, DocumentElementConfidence.Confirmed));

        return ValueTask.FromResult(new DocumentSection("8. Key Runtime Flows", elements));
    }

    private static ValueTask<DocumentSection> BuildDataArchitectureAsync(HldBuildContext ctx)
    {
        var tableNames = ctx.Facts.Where(f => f.Type == EntityType.Table).Select(f => f.Name).ToList();
        if (tableNames.Count == 0)
        {
            tableNames = ExtractSqlObjectNames(ctx.SourceRoot, SqlTableRegex).ToList();
        }
        tableNames.Sort(StringComparer.OrdinalIgnoreCase);

        var domains = tableNames
            .GroupBy(ClassifyTableDomainName, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var elements = new List<DocumentElement>();
        if (domains.Count == 0)
        {
            elements.Add(new ParagraphElement("No script-derived tables extracted.", DocumentElementConfidence.Skipped));
        }
        else
        {
            var rows = domains.Select(g => new TableRow(new[]
            {
                new TableCell(g.Key),
                new TableCell(string.Join(", ", g.Take(4))),
                new TableCell(g.Count().ToString(CultureInfo.InvariantCulture))
            })).ToArray();
            elements.Add(ctx.BuildCappedTable("9. Data Architecture", DataDomainHeaders, rows, "Data domains"));

            var slices = domains.Take(10).Select(g => (g.Key, g.Count())).ToList();
            if (domains.Count > 10) slices.Add(("Other", domains.Skip(10).Sum(g => g.Count())));
            elements.Add(new MermaidDiagramElement(MermaidDiagramExporter.ToPieChart("Tables per Domain", slices), "Tables per Domain"));
            elements.Add(ctx.BuildCappedTable("9. Data Architecture", PieSummaryHeaders,
                slices.Select(s => new TableRow(new[] { new TableCell(s.Item1), new TableCell(s.Item2.ToString(CultureInfo.InvariantCulture)) })).ToArray(),
                "Table count per domain", 12));
        }
        elements.Add(new ParagraphElement("Limitation: Table and procedure counts are script-derived from SQL files and not proof of live database state.", DocumentElementConfidence.Confirmed));
        return ValueTask.FromResult(new DocumentSection("9. Data Architecture", elements));
    }

    private static ValueTask<DocumentSection> BuildIntegrationsAsync(HldBuildContext ctx)
    {
        var rows = new List<TableRow>();
        foreach (var svc in ctx.Facts.Where(f => f.Type == EntityType.ServiceOperation).Take(10))
        {
            ctx.TrackSource(svc);
            rows.Add(Row(svc.Name, "Service / ASMX / Handler", svc.ExtractionMethod, DocumentPageBudgets.FormatRelativeLocation(svc)));
        }
        foreach (var integ in ctx.Facts.Where(f => f.Type == EntityType.Integration && !f.Name.Contains("Sql", StringComparison.OrdinalIgnoreCase)).Take(12))
        {
            ctx.TrackSource(integ);
            var count = ctx.CallSiteCounts.GetValueOrDefault(integ.Id.Value, 1);
            rows.Add(Row(integ.Name, "Integration", $"{count} call site(s)", DocumentPageBudgets.FormatRelativeLocation(integ)));
        }
        foreach (var sched in ctx.Facts.Where(f => f.Type == EntityType.Type && (f.Name.Contains("Scheduler", StringComparison.OrdinalIgnoreCase) || f.Name.Contains("Job", StringComparison.OrdinalIgnoreCase))).Take(5))
        {
            ctx.TrackSource(sched);
            rows.Add(Row(sched.Name, "Scheduled / Job", "In-process type", DocumentPageBudgets.FormatRelativeLocation(sched)));
        }

        var elements = new List<DocumentElement>();
        if (rows.Count == 0)
        {
            elements.Add(new ParagraphElement("No external integrations or scheduled jobs detected.", DocumentElementConfidence.Skipped));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("10. Integration and Scheduled Processing", IntegrationHeaders, rows, "Integrations and jobs"));
        }
        return ValueTask.FromResult(new DocumentSection("10. Integration and Scheduled Processing", elements));
    }

    private static async ValueTask<DocumentSection> BuildSecurityControlsAsync(HldBuildContext ctx)
    {
        var rows = new List<TableRow>();
        foreach (var t in ctx.Facts.Where(f => f.Type == EntityType.Type
            && !DeterministicRiskSecurityRules.IsExcludedDtoOrEnumType(f)
            && (f.Name.Contains("Auth", StringComparison.OrdinalIgnoreCase)
                || f.Name.Contains("Csrf", StringComparison.OrdinalIgnoreCase)
                || f.Name.Contains("Permission", StringComparison.OrdinalIgnoreCase)
                || f.Name.Contains("Throttle", StringComparison.OrdinalIgnoreCase)
                || f.Name.Contains("RateLimit", StringComparison.OrdinalIgnoreCase))).Take(15))
        {
            ctx.TrackSource(t);
            rows.Add(new TableRow(new[]
            {
                new TableCell(DeterministicRiskSecurityRules.InferSecurityErrorRole(t.Name)),
                new TableCell(t.Name),
                new TableCell(DocumentPageBudgets.FormatRelativeLocation(t))
            }));
        }

        if (!string.IsNullOrWhiteSpace(ctx.SourceRoot) && File.Exists(Path.Combine(ctx.SourceRoot, "ITM.Web", "Web.config")))
        {
            // Also check any Web.config for cookie flags / headers
        }
        if (!string.IsNullOrWhiteSpace(ctx.SourceRoot) && Directory.Exists(ctx.SourceRoot))
        {
            foreach (var cfg in Directory.EnumerateFiles(ctx.SourceRoot, "Web.config", SearchOption.AllDirectories).Take(3))
            {
                var rel = Path.GetRelativePath(ctx.SourceRoot, cfg).Replace('\\', '/');
                if (FactReadFilter.IsIgnoredArtifactPath(rel)) continue;
                try
                {
                    var text = await File.ReadAllTextAsync(cfg).ConfigureAwait(false);
                    if (text.Contains("httpOnlyCookies", StringComparison.OrdinalIgnoreCase))
                        rows.Add(new TableRow(new[] { new TableCell("Cookie Flags"), new TableCell("httpOnlyCookies / requireSSL"), new TableCell(rel) }));
                    if (text.Contains("Content-Security-Policy", StringComparison.OrdinalIgnoreCase))
                        rows.Add(new TableRow(new[] { new TableCell("Security Headers"), new TableCell("Content-Security-Policy"), new TableCell(rel) }));
                    if (text.Contains("X-Frame-Options", StringComparison.OrdinalIgnoreCase))
                        rows.Add(new TableRow(new[] { new TableCell("Security Headers"), new TableCell("X-Frame-Options"), new TableCell(rel) }));
                }
                catch (IOException) { }
            }
        }

        var elements = new List<DocumentElement>();
        if (rows.Count == 0)
        {
            elements.Add(new ParagraphElement("No explicit security controls extracted.", DocumentElementConfidence.Skipped));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("11. Security Architecture - Observed Controls", SecurityHeaders, rows, "Observed security controls"));
        }
        return new DocumentSection("11. Security Architecture - Observed Controls", elements);
    }

    private static ValueTask<DocumentSection> BuildDeploymentViewAsync(HldBuildContext ctx)
    {
        var rows = new List<TableRow>
        {
            new(new[] { new TableCell("Hosting"), new TableCell("IIS / ASP.NET Web Application"), new TableCell("Inferred from WebForms / Web.config") })
        };

        var cfgKeys = ctx.Facts.Where(f => f.Type == EntityType.ConfigurationSetting).Select(f => f.Name).Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToArray();
        if (cfgKeys.Length > 0)
        {
            rows.Add(new TableRow(new[] { new TableCell("Config Keys (names only)"), new TableCell(string.Join(", ", cfgKeys)), new TableCell("Values omitted for security") }));
        }

        var outbound = ctx.Facts.Where(f => f.Type == EntityType.Integration).Select(f => f.Name.Split(':')[0]).Distinct(StringComparer.OrdinalIgnoreCase).Take(6).ToArray();
        if (outbound.Length > 0)
        {
            rows.Add(new TableRow(new[] { new TableCell("Outbound Dependencies"), new TableCell(string.Join(", ", outbound)), new TableCell("SQL / SMTP / HTTP / FileSystem") }));
        }

        return ValueTask.FromResult(new DocumentSection("12. Deployment View", new DocumentElement[]
        {
            ctx.BuildCappedTable("12. Deployment View", DeploymentHeaders, rows, "Deployment topology & config keys")
        }));
    }

    private static ValueTask<DocumentSection> BuildArchitectureRisksAsync(HldBuildContext ctx)
    {
        var risks = HldRiskCatalogue.Evaluate(ctx.Facts, ctx.SourceRoot);
        var consistency = Understanding.ConsistencyChecker.Evaluate(ctx.Facts, ctx.SourceRoot);

        var rows = risks.Select(r => new TableRow(new[]
        {
            new TableCell(r.Finding),
            new TableCell(r.WhyItMatters),
            new TableCell(r.RecommendedAction)
        }))
        .Concat(consistency
            .Where(c => !c.RuleId.Equals("CONS-AUTH", StringComparison.Ordinal)
                && !c.RuleId.Equals("CONS-SESSION", StringComparison.Ordinal)
                && !c.RuleId.Equals("CONS-PROCS", StringComparison.Ordinal))
            .Select(c => new TableRow(new[]
            {
                new TableCell($"[{c.RuleId} {c.Severity}] {c.Finding}"),
                new TableCell($"Inconsistency between {c.LeftEvidence} and {c.RightEvidence}."),
                new TableCell(c.RecommendedAction)
            })))
        .ToArray();

        var elements = new List<DocumentElement>();
        if (rows.Length == 0)
        {
            elements.Add(new ParagraphElement("No deterministic architecture risks triggered.", DocumentElementConfidence.Confirmed));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("13. Architecture Risks", RiskHeaders, rows, "Architecture risk register", 25, DocumentElementConfidence.Inferred));
        }
        return ValueTask.FromResult(new DocumentSection("13. Architecture Risks", elements));
    }

    private static ValueTask<DocumentSection> BuildAssumptionsAsync(HldBuildContext ctx)
    {
        var items = new[]
        {
            "Database schema, table counts, and stored procedure lists are script-derived and require live DB verification.",
            "Runtime authentication mode, IIS bindings, and secret protection must be confirmed in target deployment environments.",
            "Any unmapped UI pages under 'Other' in Business Capabilities should be reviewed with domain owners."
        };
        return ValueTask.FromResult(new DocumentSection("14. Assumptions and Open Validation Items",
            items.Select(i => (DocumentElement)new ParagraphElement(i, DocumentElementConfidence.Inferred)).ToArray()));
    }

    private static ValueTask<DocumentSection> BuildSourceReferencesAsync(HldBuildContext ctx)
    {
        var rows = ctx.SourceReferences
            .Distinct()
            .OrderBy(r => r.Location, StringComparer.OrdinalIgnoreCase)
            .Select(r => new TableRow(new[] { new TableCell(r.Item), new TableCell(r.Kind), new TableCell(r.Location) }))
            .ToArray();

        var elements = new List<DocumentElement>();
        if (rows.Length == 0)
        {
            elements.Add(new ParagraphElement("No source references recorded.", DocumentElementConfidence.Skipped));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("15. Source References", SourceRefHeaders, rows, "Source references (first 25; full list in overflow CSV/JSON)", 25));
        }
        return ValueTask.FromResult(new DocumentSection("15. Source References", elements));
    }

    private static Dictionary<string, string> LoadCapabilityMap()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "resources", "capability-map.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "resources", "capability-map.json")
        };
        foreach (var path in candidates)
        {
            if (File.Exists(path))
            {
                try
                {
                    var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
                    if (dict is not null) return dict;
                }
                catch (Exception ex) when (ex is IOException or JsonException) { }
            }
        }
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    private static string MapCapability(Fact fact, Dictionary<string, string> map)
    {
        var haystack = $"{fact.Location.FilePath} {fact.Name}";
        foreach (var kvp in map)
        {
            if (haystack.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase))
            {
                return kvp.Value;
            }
        }
        return "Other";
    }

    private static string ExtractWebFolderOrService(Fact fact)
    {
        var path = (fact.Location.FilePath ?? string.Empty).Replace('\\', '/');
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2) return parts[^2];
        return fact.Type == EntityType.ServiceOperation ? fact.Name : "Root";
    }

    private static string InferProjectResponsibility(string name)
    {
        if (name.Contains("Web", StringComparison.OrdinalIgnoreCase) || name.Contains("UI", StringComparison.OrdinalIgnoreCase))
            return "Presentation (UI, pages, handlers, APIs)";
        if (name.Contains("Business", StringComparison.OrdinalIgnoreCase) || name.Contains("Service", StringComparison.OrdinalIgnoreCase))
            return "Business logic, workflows, and services";
        if (name.Contains("Data", StringComparison.OrdinalIgnoreCase) || name.Contains("Dal", StringComparison.OrdinalIgnoreCase))
            return "Data access, repositories, and SQL execution";
        if (name.Contains("Common", StringComparison.OrdinalIgnoreCase) || name.Contains("Core", StringComparison.OrdinalIgnoreCase))
            return "Shared models, logging, and utilities";
        return "Application module";
    }

    private static string ClassifyPackageArea(string pkgId)
    {
        if (pkgId.Contains("Json", StringComparison.OrdinalIgnoreCase)) return "JSON Serialization";
        if (pkgId.Contains("OpenXml", StringComparison.OrdinalIgnoreCase) || pkgId.Contains("Spire", StringComparison.OrdinalIgnoreCase)) return "Document / Office";
        if (pkgId.Contains("Sql", StringComparison.OrdinalIgnoreCase) || pkgId.Contains("Entity", StringComparison.OrdinalIgnoreCase)) return "Data Access";
        return "Library / UI";
    }

    private static string ClassifyTableDomainName(string tableName)
    {
        var name = tableName;
        var dot = name.IndexOf('.', StringComparison.Ordinal);
        if (dot >= 0) name = name[(dot + 1)..];

        if (name.Contains("Bug", StringComparison.OrdinalIgnoreCase) || name.Contains("Issue", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Task", StringComparison.OrdinalIgnoreCase) || name.Contains("WorkBoard", StringComparison.OrdinalIgnoreCase))
            return "Work & Defect Tracking";
        if (name.Contains("Review", StringComparison.OrdinalIgnoreCase) || name.Contains("Comment", StringComparison.OrdinalIgnoreCase))
            return "Code Review";
        if (name.Contains("Leave", StringComparison.OrdinalIgnoreCase) || name.Contains("Holiday", StringComparison.OrdinalIgnoreCase))
            return "Leave & Attendance";
        if (name.Contains("Project", StringComparison.OrdinalIgnoreCase) || name.Contains("Milestone", StringComparison.OrdinalIgnoreCase) || name.Contains("Plan", StringComparison.OrdinalIgnoreCase))
            return "Projects & Planning";
        if (name.Contains("User", StringComparison.OrdinalIgnoreCase) || name.Contains("Role", StringComparison.OrdinalIgnoreCase) || name.Contains("Mfa", StringComparison.OrdinalIgnoreCase) || name.Contains("Activity", StringComparison.OrdinalIgnoreCase))
            return "Users, Roles & Auth";
        if (name.Contains("Campaign", StringComparison.OrdinalIgnoreCase) || name.Contains("Email", StringComparison.OrdinalIgnoreCase) || name.Contains("Notification", StringComparison.OrdinalIgnoreCase))
            return "Notifications & Campaigns";
        if (name.Contains("Lookup", StringComparison.OrdinalIgnoreCase) || name.Contains("Master", StringComparison.OrdinalIgnoreCase))
            return "Master Lookups";
        return "Core / Other";
    }

    private static string ExtractRuleTypeName(Fact rule)
    {
        if (!string.IsNullOrWhiteSpace(rule.DisplayDataJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(rule.DisplayDataJson);
                if (doc.RootElement.TryGetProperty("ContainingType", out var prop) && prop.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(prop.GetString()))
                    return prop.GetString()!;
            }
            catch (JsonException) { }
        }
        return !string.IsNullOrWhiteSpace(rule.Location.FilePath)
            ? Path.GetFileNameWithoutExtension(rule.Location.FilePath)
            : "Workflow";
    }

    private static HashSet<string> ExtractSqlObjectNames(string? sourceRoot, Regex pattern)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(sourceRoot) || !Directory.Exists(sourceRoot)) return names;
        foreach (var sql in Directory.EnumerateFiles(sourceRoot, "*.sql", SearchOption.AllDirectories))
        {
            if (FactReadFilter.IsIgnoredArtifactPath(sql)) continue;
            try
            {
                foreach (Match m in pattern.Matches(File.ReadAllText(sql)))
                {
                    var name = m.Groups[1].Value.Trim();
                    if (!string.IsNullOrWhiteSpace(name)) names.Add(name);
                }
            }
            catch (IOException) { }
        }
        return names;
    }

    private static int CountSourceFiles(string? sourceRoot, string ext)
    {
        if (string.IsNullOrWhiteSpace(sourceRoot) || !Directory.Exists(sourceRoot)) return 0;
        return Directory.EnumerateFiles(sourceRoot, "*" + ext, SearchOption.AllDirectories)
            .Count(p => !FactReadFilter.IsIgnoredArtifactPath(p));
    }

    private static TableRow Row(params string[] cells) =>
        new(cells.Select(c => new TableCell(c)).ToArray());
}
