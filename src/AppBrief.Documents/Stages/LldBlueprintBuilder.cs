using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Diagrams;
using AppBrief.Documents.Model;
using AppBrief.Documents.Understanding;
using AppBrief.Documents.Validation;
using AppBrief.Documents.Writers;

namespace AppBrief.Documents.Stages;

/// <summary>
/// Builds the curated 16-section LLD (D05) deterministically on top of the Understanding layer.
/// </summary>
public static class LldBlueprintBuilder
{
    private static readonly string[] DepHeaders = ["Project", "References", "Layer"];
    private static readonly string[] EntryPointHeaders = ["Group / Kind", "Count", "Sample Entry Points"];
    private static readonly string[] ServiceHeaders = ["Service", "Responsibility", "Key Methods"];
    private static readonly string[] UiModuleHeaders = ["Capability", "Pages", "Services"];
    private static readonly string[] DbDomainHeaders = ["Domain", "Tables", "Repositories", "Procedures"];
    private static readonly string[] ErrorLogHeaders = ["Component", "Role", "Location"];
    private static readonly string[] ConfigHeaders = ["Key Name", "Category", "Source"];
    private static readonly string[] DebtHeaders = ["Priority", "Finding", "Developer action"];
    private static readonly string[] ChangeGuideHeaders = ["Change Type", "Preferred Layer", "Target Project / Folder"];
    private static readonly string[] VerifyHeaders = ["Check ID", "Verification Item", "Evidence / Target"];
    private static readonly string[] SourceRefHeaders = ["Item", "Kind", "Location"];

    private static readonly Regex SqlTableRegex = new(@"CREATE\s+TABLE\s+(?:\[?[A-Za-z0-9_]+\]?\.)?\[?([A-Za-z0-9_]+)\]?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex SqlProcRegex = new(@"CREATE\s+(?:OR\s+ALTER\s+)?PROC(?:EDURE)?\s+(?:\[?[A-Za-z0-9_]+\]?\.)?\[?([A-Za-z0-9_]+)\]?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IReadOnlyList<string> ExpectedSectionTitles { get; } = new[]
    {
        "1. Purpose and Reading Guide",
        "2. Project Dependency Map",
        "3. Web Layer Entry Points",
        "4. Login and Session Flow",
        "5. Authorization and Project Scope",
        "6. Data Access Pattern",
        "7. Business Services Responsibilities",
        "8. Detailed Workflows",
        "9. UI Module Inventory",
        "10. Database Domain Map",
        "11. Error Handling and Logging",
        "12. Configuration",
        "13. Known Gaps, Technical Debt, and Security Findings",
        "14. Developer Change Guide",
        "15. Verification Checklist",
        "16. Source References"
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

        var flows = await FlowAnalyzer.AnalyzeTopFlowsAsync(ctx.Facts, factStore, 3, ct).ConfigureAwait(false);
        var risks = HldRiskCatalogue.Evaluate(ctx.Facts, sourceRoot);
        var consistency = ConsistencyChecker.Evaluate(ctx.Facts, sourceRoot);

        var sections = new List<DocumentSection>
        {
            BuildPurposeSection(ctx),
            await BuildProjectDependencySectionAsync(ctx).ConfigureAwait(false),
            BuildWebEntryPointsSection(ctx),
            BuildLoginSessionSection(ctx),
            BuildAuthorizationSection(ctx),
            BuildDataAccessSection(ctx),
            BuildBusinessServicesSection(ctx),
            BuildDetailedWorkflowsSection(ctx, flows),
            BuildUiModuleInventorySection(ctx),
            BuildDatabaseDomainMapSection(ctx),
            BuildErrorHandlingSection(ctx),
            BuildConfigurationSection(ctx),
            BuildTechnicalDebtSection(ctx, risks, consistency),
            BuildDeveloperChangeGuideSection(ctx),
            BuildVerificationChecklistSection(ctx, risks, consistency),
            BuildSourceReferencesSection(ctx)
        };

        return (sections, ctx);
    }

    private static DocumentSection BuildPurposeSection(HldBuildContext ctx) =>
        new("1. Purpose and Reading Guide", new DocumentElement[]
        {
            new ParagraphElement(
                $"This Low-Level Design (LLD) documents the internal structure, runtime workflows, business rules, data access, and technical debt of {ctx.ProjectName}. Sections 2–7 cover static structure; Sections 8–10 trace runtime workflows and data domains; Sections 11–16 cover cross-cutting controls, risks, developer change guidance, and source references.",
                DocumentElementConfidence.Confirmed)
        });

    private static async Task<DocumentSection> BuildProjectDependencySectionAsync(HldBuildContext ctx)
    {
        var elements = new List<DocumentElement>();
        var graph = await RecoveryDiagramBuilder.BuildComponentDependencyAsync(ctx.FactStore, ctx.ProjectName).ConfigureAwait(false);
        if (graph.Nodes.Count > 0)
        {
            var mermaid = MermaidDiagramExporter.ToFlowchart(graph, "LR");
            if (ctx.DiagramArtifacts is not null)
            {
                try
                {
                    var artifact = await ctx.DiagramArtifacts.RenderAsync(graph).ConfigureAwait(false);
                    elements.Add(new DiagramImageElement(artifact, $"{ctx.ProjectName} Project Dependency Map", mermaid));
                }
                catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
                {
                    elements.Add(new MermaidDiagramElement(mermaid, $"{ctx.ProjectName} Project Dependency Map"));
                }
            }
            else
            {
                elements.Add(new MermaidDiagramElement(mermaid, $"{ctx.ProjectName} Project Dependency Map"));
            }
        }

        var projects = ctx.Facts.Where(f => f.Type == EntityType.Project).OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList();
        var projById = projects.ToDictionary(p => p.Id);
        var rows = new List<TableRow>();
        foreach (var p in projects)
        {
            ctx.TrackSource(p);
            var refs = new List<string>();
            await foreach (var rel in ctx.FactStore.QueryOutgoingRelationshipsAsync(p.Id, "References").ConfigureAwait(false))
            {
                if (projById.TryGetValue(rel.TargetId, out var t)) refs.Add(t.Name);
            }
            rows.Add(Row(p.Name, refs.Count > 0 ? string.Join(", ", refs.OrderBy(r => r)) : "None", InferLayer(p.Name)));
        }

        if (rows.Count > 0)
        {
            elements.Add(ctx.BuildCappedTable("2. Project Dependency Map", DepHeaders, rows, "Project dependencies"));
        }
        else if (elements.Count == 0)
        {
            elements.Add(new ParagraphElement("No project dependency facts extracted.", DocumentElementConfidence.Skipped));
        }

        return new DocumentSection("2. Project Dependency Map", elements);
    }

    private static DocumentSection BuildWebEntryPointsSection(HldBuildContext ctx)
    {
        var pages = ctx.Facts.Where(f => f.Type == EntityType.Page).ToList();
        var services = ctx.Facts.Where(f => f.Type == EntityType.ServiceOperation).ToList();
        var handlers = ctx.Facts.Where(f => f.Type == EntityType.Member && ((f.Location.FilePath ?? "").EndsWith(".ashx.cs", StringComparison.OrdinalIgnoreCase) || f.Name.Contains("Handler", StringComparison.OrdinalIgnoreCase))).ToList();
        var startup = ctx.Facts.Where(f => f.Type == EntityType.Member && (f.Location.FilePath ?? "").Contains("Global.asax", StringComparison.OrdinalIgnoreCase)).ToList();

        var rows = new List<TableRow>
        {
            Row("ASPX Pages", pages.Count.ToString(CultureInfo.InvariantCulture), string.Join(", ", pages.Select(p => p.Name).Take(4))),
            Row("ASMX / WebMethods", services.Count.ToString(CultureInfo.InvariantCulture), string.Join(", ", services.Select(s => s.Name).Take(4))),
            Row("HTTP / ASHX Handlers", handlers.Count.ToString(CultureInfo.InvariantCulture), string.Join(", ", handlers.Select(h => h.Name).Take(4))),
            Row("Global.asax Startup", startup.Count.ToString(CultureInfo.InvariantCulture), string.Join(", ", startup.Select(s => s.Name).Take(4)))
        };

        return new DocumentSection("3. Web Layer Entry Points", new DocumentElement[]
        {
            new ParagraphElement($"Total entry points: {pages.Count} ASPX pages, {services.Count} service operations, {handlers.Count} handlers.", DocumentElementConfidence.Confirmed),
            ctx.BuildCappedTable("3. Web Layer Entry Points", EntryPointHeaders, rows, "Web entry point groups")
        });
    }

    private static DocumentSection BuildLoginSessionSection(HldBuildContext ctx)
    {
        var login = ctx.Facts.FirstOrDefault(f => f.Type == EntityType.Page && f.Name.Contains("Login", StringComparison.OrdinalIgnoreCase));
        var basePage = ctx.Facts.FirstOrDefault(f => f.Type == EntityType.Type && f.Name.Contains("BasePage", StringComparison.OrdinalIgnoreCase));
        var sessionType = ctx.Facts.FirstOrDefault(f => f.Type == EntityType.Type && f.Name.Contains("Session", StringComparison.OrdinalIgnoreCase));

        var elements = new List<DocumentElement>
        {
            new ParagraphElement($"1. User navigates to {login?.Name ?? "Login page"} ({(login is not null ? DocumentPageBudgets.FormatRelativeLocation(login) : "Web")}).", DocumentElementConfidence.Confirmed),
            new ParagraphElement($"2. Credentials/identity are validated and stored via {sessionType?.Name ?? "ASP.NET Session"} (InProc default).", DocumentElementConfidence.Confirmed),
            new ParagraphElement($"3. Subsequent requests inherit {basePage?.Name ?? "Page"} lifecycle checks before rendering.", DocumentElementConfidence.Confirmed),
            new MermaidDiagramElement(
                "sequenceDiagram\n    participant Browser\n    participant LoginPage\n    participant Session\n    participant BasePage\n    Browser->>LoginPage: Submit credentials\n    LoginPage->>Session: Store user/role context\n    Browser->>BasePage: Request protected page\n    BasePage->>Session: Validate active session",
                "Login and Session Sequence")
        };
        return new DocumentSection("4. Login and Session Flow", elements);
    }

    private static DocumentSection BuildAuthorizationSection(HldBuildContext ctx)
    {
        var authTypes = ctx.Facts.Where(f => f.Type == EntityType.Type
            && !DeterministicRiskSecurityRules.IsExcludedDtoOrEnumType(f)
            && (f.Name.Contains("Auth", StringComparison.OrdinalIgnoreCase)
                || f.Name.Contains("Permission", StringComparison.OrdinalIgnoreCase)
                || f.Name.Contains("Role", StringComparison.OrdinalIgnoreCase))).Take(15).ToList();
        var roles = ctx.Facts.Where(f => f.Type == EntityType.Role).Select(f => f.Name).Distinct(StringComparer.OrdinalIgnoreCase).Take(10).ToArray();

        var elements = new List<DocumentElement>();
        if (roles.Length > 0)
        {
            elements.Add(new ParagraphElement($"Observed roles: {string.Join(", ", roles)}.", DocumentElementConfidence.Confirmed));
        }
        if (authTypes.Count > 0)
        {
            var rows = authTypes.Select(t => Row(t.Name, DeterministicRiskSecurityRules.InferSecurityErrorRole(t.Name), DocumentPageBudgets.FormatRelativeLocation(t))).ToArray();
            elements.Add(ctx.BuildCappedTable("5. Authorization and Project Scope", ErrorLogHeaders, rows, "Authorization components"));
        }
        else
        {
            elements.Add(new ParagraphElement("Authorization relies on Web.config rules and page-level checks.", DocumentElementConfidence.Inferred));
        }
        return new DocumentSection("5. Authorization and Project Scope", elements);
    }

    private static DocumentSection BuildDataAccessSection(HldBuildContext ctx)
    {
        var repos = ctx.Facts.Where(f => f.Type == EntityType.Type
            && (f.Name.Contains("Repository", StringComparison.OrdinalIgnoreCase) || f.Name.Contains("Db", StringComparison.OrdinalIgnoreCase))).Take(15).ToList();
        var sqlCount = ctx.Facts.Count(f => f.Type == EntityType.Integration && f.Name.Contains("Sql", StringComparison.OrdinalIgnoreCase));

        var elements = new List<DocumentElement>
        {
            new ParagraphElement($"Data access uses ADO.NET (SqlConnection/SqlCommand) across {repos.Count} repository/DB helper type(s) and {sqlCount} SQL call site(s).", DocumentElementConfidence.Confirmed)
        };
        if (repos.Count > 0)
        {
            var rows = repos.Select(r => Row(r.Name, "Repository / Connection Helper", DocumentPageBudgets.FormatRelativeLocation(r))).ToArray();
            elements.Add(ctx.BuildCappedTable("6. Data Access Pattern", ErrorLogHeaders, rows, "Repositories and data helpers"));
        }
        return new DocumentSection("6. Data Access Pattern", elements);
    }

    private static DocumentSection BuildBusinessServicesSection(HldBuildContext ctx)
    {
        var services = ctx.Facts.Where(f => f.Type == EntityType.Type
            && !DeterministicRiskSecurityRules.IsExcludedDtoOrEnumType(f)
            && (f.Name.EndsWith("Service", StringComparison.OrdinalIgnoreCase)
                || f.Name.EndsWith("Router", StringComparison.OrdinalIgnoreCase)
                || f.Name.EndsWith("Manager", StringComparison.OrdinalIgnoreCase)
                || f.Name.EndsWith("Helper", StringComparison.OrdinalIgnoreCase)))
            .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var members = ctx.Facts.Where(f => f.Type == EntityType.Member).ToList();
        var rows = services.Select(s =>
        {
            ctx.TrackSource(s);
            var keyMethods = members
                .Where(m => m.Name.StartsWith(s.Name + ".", StringComparison.OrdinalIgnoreCase))
                .Select(m => m.Name[(s.Name.Length + 1)..])
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(4);
            var resp = s.Name.Contains("Router", StringComparison.OrdinalIgnoreCase)
                ? "Orchestrates status transitions & permissions"
                : $"Domain logic for {s.Name.Replace("Service", "", StringComparison.OrdinalIgnoreCase)}";
            return Row(s.Name, resp, string.Join(", ", keyMethods));
        }).ToArray();

        var elements = new List<DocumentElement>();
        if (rows.Length == 0)
        {
            elements.Add(new ParagraphElement("No dedicated *Service/*Router types extracted.", DocumentElementConfidence.Skipped));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("7. Business Services Responsibilities", ServiceHeaders, rows, "Business services"));
        }
        return new DocumentSection("7. Business Services Responsibilities", elements);
    }

    private static DocumentSection BuildDetailedWorkflowsSection(HldBuildContext ctx, IReadOnlyList<BusinessWorkflow> flows)
    {
        var elements = new List<DocumentElement>();
        if (flows.Count == 0)
        {
            elements.Add(new ParagraphElement("No detailed workflows with call/guard facts extracted.", DocumentElementConfidence.Skipped));
            return new DocumentSection("8. Detailed Workflows", elements);
        }

        elements.Add(new ParagraphElement($"Top {flows.Count} runtime workflows ranked by reachable stored procedures and guard/decision complexity:", DocumentElementConfidence.Confirmed));

        for (var i = 0; i < flows.Count; i++)
        {
            var flow = flows[i];
            elements.Add(new HeadingElement($"8.{i + 1} {flow.EntryPointName}", 3));
            foreach (var step in flow.Steps)
            {
                elements.Add(new ParagraphElement(step, DocumentElementConfidence.Confirmed));
            }
            elements.Add(new MermaidDiagramElement(flow.SequenceMermaid, $"{flow.EntryPointName} Sequence"));
            if (flow.BusinessRules.Count > 0)
            {
                var table = GuardTranslator.BuildBusinessRulesTable(flow.BusinessRules, $"{flow.EntryPointName} business rules");
                elements.Add(ctx.BuildCappedTable($"8.{i + 1} {flow.EntryPointName}", table.Headers, table.Rows, table.Caption));
            }
        }
        return new DocumentSection("8. Detailed Workflows", elements);
    }

    private static DocumentSection BuildUiModuleInventorySection(HldBuildContext ctx)
    {
        var caps = UiCapabilityExtractor.Extract(ctx.Facts, ctx.SourceRoot);
        var rows = caps.Select(c => Row(
            c.Capability,
            c.Pages.Count > 0 ? string.Join(", ", c.Pages.Take(4)) : "None",
            c.Services.Count > 0 ? string.Join(", ", c.Services.Take(3)) : "None")).ToArray();

        var elements = new List<DocumentElement>();
        if (rows.Length == 0)
        {
            elements.Add(new ParagraphElement("No UI module capabilities extracted.", DocumentElementConfidence.Skipped));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("9. UI Module Inventory", UiModuleHeaders, rows, "UI modules by capability"));
        }
        return new DocumentSection("9. UI Module Inventory", elements);
    }

    private static DocumentSection BuildDatabaseDomainMapSection(HldBuildContext ctx)
    {
        var tableNames = ctx.Facts.Where(f => f.Type == EntityType.Table).Select(f => f.Name).ToList();
        if (tableNames.Count == 0) tableNames = ExtractSqlNames(ctx.SourceRoot, SqlTableRegex);
        var procNames = ctx.Facts.Where(f => f.Type == EntityType.Procedure).Select(f => f.Name).ToList();
        if (procNames.Count == 0) procNames = ExtractSqlNames(ctx.SourceRoot, SqlProcRegex);
        var repos = ctx.Facts.Where(f => f.Type == EntityType.Type && f.Name.Contains("Repository", StringComparison.OrdinalIgnoreCase)).Select(f => f.Name).ToList();

        var domains = tableNames.GroupBy(ClassifyDomain, StringComparer.OrdinalIgnoreCase).OrderByDescending(g => g.Count()).ToList();
        var elements = new List<DocumentElement>();
        if (domains.Count == 0)
        {
            elements.Add(new ParagraphElement("No database tables extracted.", DocumentElementConfidence.Skipped));
            return new DocumentSection("10. Database Domain Map", elements);
        }

        var rows = domains.Select(g =>
        {
            var domainRepos = repos.Where(r => r.Contains(g.Key.Split(' ')[0], StringComparison.OrdinalIgnoreCase)).Take(2);
            var domainProcs = procNames.Where(p => p.Contains(g.Key.Split(' ')[0], StringComparison.OrdinalIgnoreCase)).Take(3);
            return Row(
                g.Key,
                string.Join(", ", g.Take(3)),
                string.Join(", ", domainRepos),
                string.Join(", ", domainProcs));
        }).ToArray();
        elements.Add(ctx.BuildCappedTable("10. Database Domain Map", DbDomainHeaders, rows, "Database domain map"));

        // Mermaid ER only for top 8 tables
        var sbEr = new StringBuilder();
        sbEr.AppendLine("erDiagram");
        foreach (var t in tableNames.Take(8))
        {
            var clean = new string(t.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
            if (!string.IsNullOrWhiteSpace(clean))
            {
                sbEr.AppendLine(CultureInfo.InvariantCulture, $"    {clean} {{ int Id PK }}");
            }
        }
        elements.Add(new MermaidDiagramElement(sbEr.ToString().TrimEnd(), "Top 8 Tables ER Overview"));
        return new DocumentSection("10. Database Domain Map", elements);
    }

    private static DocumentSection BuildErrorHandlingSection(HldBuildContext ctx)
    {
        var loggers = ctx.Facts.Where(f => f.Type == EntityType.Type
            && !DeterministicRiskSecurityRules.IsExcludedDtoOrEnumType(f)
            && (f.Name.Contains("Logger", StringComparison.OrdinalIgnoreCase) || f.Name.Contains("Error", StringComparison.OrdinalIgnoreCase))).Take(10).ToList();
        var rows = loggers.Select(l => Row(l.Name, "Error / Logging", DocumentPageBudgets.FormatRelativeLocation(l))).ToArray();

        var elements = new List<DocumentElement>();
        if (rows.Length == 0)
        {
            elements.Add(new ParagraphElement("Standard try/catch and ASP.NET error handling observed.", DocumentElementConfidence.Inferred));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("11. Error Handling and Logging", ErrorLogHeaders, rows, "Error and logging components"));
        }
        return new DocumentSection("11. Error Handling and Logging", elements);
    }

    private static DocumentSection BuildConfigurationSection(HldBuildContext ctx)
    {
        var keys = ctx.Facts.Where(f => f.Type == EntityType.ConfigurationSetting).GroupBy(f => f.Name, StringComparer.OrdinalIgnoreCase).Take(25).ToList();
        var elements = new List<DocumentElement>();
        if (keys.Count == 0)
        {
            elements.Add(new ParagraphElement("Configuration keys managed in Web.config / App.config (values omitted).", DocumentElementConfidence.Inferred));
        }
        else
        {
            var rows = keys.Select(g => Row(g.Key, "Config Key (name only)", DocumentPageBudgets.FormatRelativeLocation(g.First()))).ToArray();
            elements.Add(ctx.BuildCappedTable("12. Configuration", ConfigHeaders, rows, "Configuration keys (values omitted)"));
        }
        return new DocumentSection("12. Configuration", elements);
    }

    private static DocumentSection BuildTechnicalDebtSection(
        HldBuildContext ctx,
        IReadOnlyList<HldRiskItem> risks,
        IReadOnlyList<ConsistencyFinding> consistency)
    {
        var rows = new List<TableRow>();
        foreach (var r in risks)
        {
            rows.Add(Row(r.Severity, r.Finding, r.RecommendedAction));
        }
        foreach (var c in consistency)
        {
            rows.Add(Row(c.Severity, $"[{c.RuleId}] {c.Finding}", c.RecommendedAction));
        }

        var elements = new List<DocumentElement>();
        if (rows.Count == 0)
        {
            elements.Add(new ParagraphElement("No technical debt or consistency findings detected.", DocumentElementConfidence.Confirmed));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("13. Known Gaps, Technical Debt, and Security Findings", DebtHeaders, rows, "Technical debt & consistency register", 25, DocumentElementConfidence.Inferred));
        }
        return new DocumentSection("13. Known Gaps, Technical Debt, and Security Findings", elements);
    }

    private static DocumentSection BuildDeveloperChangeGuideSection(HldBuildContext ctx)
    {
        var projects = ctx.Facts.Where(f => f.Type == EntityType.Project).Select(f => f.Name).ToArray();
        var web = projects.FirstOrDefault(p => p.Contains("Web", StringComparison.OrdinalIgnoreCase)) ?? "Web";
        var biz = projects.FirstOrDefault(p => p.Contains("Business", StringComparison.OrdinalIgnoreCase)) ?? "Business";
        var data = projects.FirstOrDefault(p => p.Contains("Data", StringComparison.OrdinalIgnoreCase)) ?? "Data";
        var common = projects.FirstOrDefault(p => p.Contains("Common", StringComparison.OrdinalIgnoreCase)) ?? "Common";

        var rows = new[]
        {
            Row("Add/modify UI screen", "Presentation", $"{web} (*.aspx / *.aspx.cs)"),
            Row("Add/modify workflow rule", "Business", $"{biz}/Services"),
            Row("Add/modify SQL / SP call", "Data Access", $"{data}/Repositories + Database/*.sql"),
            Row("Add shared DTO / logger", "Common / Core", $"{common}")
        };

        return new DocumentSection("14. Developer Change Guide", new DocumentElement[]
        {
            ctx.BuildCappedTable("14. Developer Change Guide", ChangeGuideHeaders, rows, "Change placement guide")
        });
    }

    private static DocumentSection BuildVerificationChecklistSection(
        HldBuildContext ctx,
        IReadOnlyList<HldRiskItem> risks,
        IReadOnlyList<ConsistencyFinding> consistency)
    {
        var rows = risks.Select(r => Row(r.Id, r.RecommendedAction, r.Severity))
            .Concat(consistency.Take(5).Select(c => Row(c.RuleId, c.RecommendedAction, c.LeftEvidence)))
            .ToArray();

        var elements = new List<DocumentElement>();
        if (rows.Length == 0)
        {
            elements.Add(new ParagraphElement("Verify build, unit tests, and deployment configuration.", DocumentElementConfidence.Confirmed));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("15. Verification Checklist", VerifyHeaders, rows, "Pre-release verification checklist"));
        }
        return new DocumentSection("15. Verification Checklist", elements);
    }

    private static DocumentSection BuildSourceReferencesSection(HldBuildContext ctx)
    {
        var rows = ctx.SourceReferences
            .Distinct()
            .OrderBy(r => r.Location, StringComparer.OrdinalIgnoreCase)
            .Select(r => Row(r.Item, r.Kind, r.Location))
            .ToArray();

        var elements = new List<DocumentElement>();
        if (rows.Length == 0)
        {
            elements.Add(new ParagraphElement("No source references recorded.", DocumentElementConfidence.Skipped));
        }
        else
        {
            elements.Add(ctx.BuildCappedTable("16. Source References", SourceRefHeaders, rows, "Source references (first 25; full list in overflow CSV/JSON)", 25));
        }
        return new DocumentSection("16. Source References", elements);
    }

    private static List<string> ExtractSqlNames(string? sourceRoot, Regex pattern)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(sourceRoot) || !Directory.Exists(sourceRoot)) return new List<string>();
        foreach (var sql in Directory.EnumerateFiles(sourceRoot, "*.sql", SearchOption.AllDirectories))
        {
            if (FactReadFilter.IsIgnoredArtifactPath(sql)) continue;
            try
            {
                foreach (Match m in pattern.Matches(File.ReadAllText(sql))) set.Add(m.Groups[1].Value.Trim());
            }
            catch (IOException) { }
        }
        return set.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static string InferLayer(string name)
    {
        if (name.Contains("Web", StringComparison.OrdinalIgnoreCase)) return "Presentation";
        if (name.Contains("Business", StringComparison.OrdinalIgnoreCase)) return "Business";
        if (name.Contains("Data", StringComparison.OrdinalIgnoreCase)) return "DataAccess";
        return "Common / Core";
    }

    private static string ClassifyDomain(string tableName)
    {
        var n = tableName.Contains('.', StringComparison.Ordinal) ? tableName[(tableName.IndexOf('.', StringComparison.Ordinal) + 1)..] : tableName;
        if (n.Contains("Bug", StringComparison.OrdinalIgnoreCase) || n.Contains("Issue", StringComparison.OrdinalIgnoreCase) || n.Contains("Task", StringComparison.OrdinalIgnoreCase)) return "Work & Defect Tracking";
        if (n.Contains("Review", StringComparison.OrdinalIgnoreCase)) return "Code Review";
        if (n.Contains("Leave", StringComparison.OrdinalIgnoreCase)) return "Leave & Attendance";
        if (n.Contains("Project", StringComparison.OrdinalIgnoreCase) || n.Contains("Milestone", StringComparison.OrdinalIgnoreCase) || n.Contains("Plan", StringComparison.OrdinalIgnoreCase)) return "Projects & Planning";
        if (n.Contains("User", StringComparison.OrdinalIgnoreCase) || n.Contains("Role", StringComparison.OrdinalIgnoreCase) || n.Contains("Mfa", StringComparison.OrdinalIgnoreCase)) return "Users & Auth";
        if (n.Contains("Campaign", StringComparison.OrdinalIgnoreCase) || n.Contains("Email", StringComparison.OrdinalIgnoreCase)) return "Notifications";
        return "Core / Other";
    }

    private static TableRow Row(params string[] cells) =>
        new(cells.Select(c => new TableCell(c)).ToArray());
}
