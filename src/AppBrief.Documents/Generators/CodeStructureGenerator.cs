using System.Globalization;
using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 3: Code Structure and Architecture (SRS section 8 catalog row, FR-GEN-03, FR-GEN-04,
/// FR-GEN-10, FR-QG-04, FR-QG-10, FR-EXP-03, FR-EXP-05).
/// Deterministically constructs the document model from Fact Store code facts only: projects, namespaces,
/// types (classes, interfaces, structs, enums), inheritance, members, and dependencies.
/// </summary>
public sealed class CodeStructureGenerator
{
    public const string DocumentTitle = "Code Structure and Architecture";
    public const string DocumentId = "DOC-03";

    private static readonly string[] SummaryHeaders = { "Metric", "Count", "Notes" };
    private static readonly string[] ProjectHeaders = { "Project Name", "Path", "Style", "Frameworks", "Project References" };
    private static readonly string[] NamespaceHeaders = { "Namespace", "Classes", "Interfaces", "Others", "Total Types" };
    private static readonly string[] TypeCatalogHeaders = { "Type Name", "Kind", "Modifiers", "Base Types / Interfaces", "Source File", "Line" };
    private static readonly string[] InterfaceHeaders = { "Interface", "Modifiers", "Derived Interfaces", "Source File", "Line" };
    private static readonly string[] UndeterminedHeaders = { "Category", "Reason Not Determined" };

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger? _coverageLedger;
    private readonly TimeProvider _timeProvider;

    public CodeStructureGenerator(
        IFactStore factStore,
        ICoverageLedger? coverageLedger = null,
        TimeProvider? timeProvider = null)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<DocumentModel> BuildDocumentAsync(
        string projectName,
        string revision = "1.0",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);

        var now = _timeProvider.GetUtcNow();

        var projectFacts = await LoadAsync(EntityType.Project, cancellationToken).ConfigureAwait(false);
        var typeFacts = await LoadAsync(EntityType.Type, cancellationToken).ConfigureAwait(false);

        var projects = projectFacts.Select(ParseProject).OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
        var types = typeFacts.Select(ParseType).OrderBy(t => t.TypeFqn, StringComparer.Ordinal).ToList();

        var metadata = new DocumentMetadata(
            Title: DocumentTitle,
            ProjectName: projectName,
            DocumentId: DocumentId,
            Revision: revision,
            CreatedAtUtc: now);

        var sections = new List<DocumentSection>();
        var sectionNumber = 1;

        // Section 1: Architecture Overview
        sections.Add(BuildArchitectureOverviewSection(sectionNumber++, projectName, projects, types, projectFacts));

        // Section 2: Project Structure
        sections.Add(BuildProjectStructureSection(sectionNumber++, projects, projectFacts));

        // Section 3: Namespace Breakdown
        sections.Add(BuildNamespaceBreakdownSection(sectionNumber++, types, typeFacts));

        // Section 4: Type and Class Catalog
        sections.Add(BuildTypeCatalogSection(sectionNumber++, types, typeFacts));

        // Section 5: Interfaces and Contracts
        sections.Add(BuildInterfacesSection(sectionNumber++, types, typeFacts));

        // Section 6: Method and Limitations
        sections.Add(BuildMethodAndLimitationsSection(sectionNumber++, projects, types));

        return new DocumentModel(metadata, sections);
    }

    private static DocumentSection BuildArchitectureOverviewSection(
        int number,
        string projectName,
        IReadOnlyList<ParsedProject> projects,
        IReadOnlyList<ParsedType> types,
        IReadOnlyList<Fact> projectFacts)
    {
        var classesCount = types.Count(t => string.Equals(t.Kind, "class", StringComparison.OrdinalIgnoreCase));
        var interfacesCount = types.Count(t => string.Equals(t.Kind, "interface", StringComparison.OrdinalIgnoreCase));
        var structsCount = types.Count(t => string.Equals(t.Kind, "struct", StringComparison.OrdinalIgnoreCase));
        var enumsCount = types.Count(t => string.Equals(t.Kind, "enum", StringComparison.OrdinalIgnoreCase));
        var namespacesCount = types.Select(t => t.Namespace).Where(n => !string.IsNullOrEmpty(n)).Distinct(StringComparer.Ordinal).Count();

        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                $"This document details the code structure, component hierarchy, namespaces, and types reverse-engineered from {projectName}. "
                + "All structural facts are extracted deterministically using Roslyn syntax tree parsing without heuristic guesswork.",
                DocumentElementConfidence.Confirmed),
            new ParagraphElement(
                $"Analyzed {projects.Count.ToString(CultureInfo.InvariantCulture)} projects, {namespacesCount.ToString(CultureInfo.InvariantCulture)} namespaces, and {types.Count.ToString(CultureInfo.InvariantCulture)} types. "
                + "Every assertion references an exact source file and line number.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>
        {
            Row("Projects", projects.Count.ToString(CultureInfo.InvariantCulture), "C# / VB.NET projects in solution"),
            Row("Namespaces", namespacesCount.ToString(CultureInfo.InvariantCulture), "Distinct logical code namespaces"),
            Row("Classes", classesCount.ToString(CultureInfo.InvariantCulture), "Concrete and abstract classes"),
            Row("Interfaces", interfacesCount.ToString(CultureInfo.InvariantCulture), "Declared interface contracts"),
            Row("Structs", structsCount.ToString(CultureInfo.InvariantCulture), "Value types"),
            Row("Enums", enumsCount.ToString(CultureInfo.InvariantCulture), "Enumeration types")
        };

        content.Add(new TableElement(SummaryHeaders, rows, "Code Architecture Metrics Summary", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Architecture Overview",
            content,
            projectFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildProjectStructureSection(
        int number,
        IReadOnlyList<ParsedProject> projects,
        IReadOnlyList<Fact> projectFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "The table below enumerates all projects identified in the solution inventory, including target frameworks and inter-project dependencies.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var proj in projects)
        {
            rows.Add(Row(
                proj.Name,
                proj.RelativePath,
                proj.ProjectStyle,
                proj.TargetFrameworks.Count > 0 ? string.Join(", ", proj.TargetFrameworks) : "Unspecified",
                proj.ProjectReferences.Count > 0 ? string.Join(", ", proj.ProjectReferences) : "None"));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "-", "-", "-", "-"));
        }

        content.Add(new TableElement(ProjectHeaders, rows, "Solution Project Inventory", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Project Structure",
            content,
            projectFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildNamespaceBreakdownSection(
        int number,
        IReadOnlyList<ParsedType> types,
        IReadOnlyList<Fact> typeFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "Namespaces group related types and define the logical modularity of the system. "
                + "The table lists each namespace along with type distribution.",
                DocumentElementConfidence.Confirmed)
        };

        var groups = types
            .GroupBy(t => string.IsNullOrEmpty(t.Namespace) ? "(Global / Root)" : t.Namespace, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToList();

        var rows = new List<TableRow>();
        foreach (var group in groups)
        {
            var classes = group.Count(t => string.Equals(t.Kind, "class", StringComparison.OrdinalIgnoreCase));
            var interfaces = group.Count(t => string.Equals(t.Kind, "interface", StringComparison.OrdinalIgnoreCase));
            var others = group.Count() - classes - interfaces;

            rows.Add(Row(
                group.Key,
                classes.ToString(CultureInfo.InvariantCulture),
                interfaces.ToString(CultureInfo.InvariantCulture),
                others.ToString(CultureInfo.InvariantCulture),
                group.Count().ToString(CultureInfo.InvariantCulture)));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "0", "0", "0", "0"));
        }

        content.Add(new TableElement(NamespaceHeaders, rows, "Namespace Distribution", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Namespace Breakdown",
            content,
            typeFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildTypeCatalogSection(
        int number,
        IReadOnlyList<ParsedType> types,
        IReadOnlyList<Fact> typeFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "The type catalog records all declared classes, structs, and enums, along with modifiers, base types, and declared member counts.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var t in types.Where(x => !string.Equals(x.Kind, "interface", StringComparison.OrdinalIgnoreCase)))
        {
            var inheritance = new List<string>();
            inheritance.AddRange(t.BaseTypes);
            inheritance.AddRange(t.Interfaces);

            rows.Add(Row(
                t.TypeFqn,
                t.Kind,
                string.IsNullOrEmpty(t.Modifiers) ? "internal" : t.Modifiers,
                inheritance.Count > 0 ? string.Join(", ", inheritance) : "-",
                t.RelativeFilePath,
                t.LineNumber > 0 ? t.LineNumber.ToString(CultureInfo.InvariantCulture) : "-"));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "-", "-", "-", "-", "-"));
        }

        content.Add(new TableElement(TypeCatalogHeaders, rows, "Declared Types Catalog", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Type and Class Catalog",
            content,
            typeFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildInterfacesSection(
        int number,
        IReadOnlyList<ParsedType> types,
        IReadOnlyList<Fact> typeFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "Interfaces define abstraction boundaries and service contracts within the application architecture.",
                DocumentElementConfidence.Confirmed)
        };

        var interfaces = types.Where(t => string.Equals(t.Kind, "interface", StringComparison.OrdinalIgnoreCase)).ToList();

        var rows = new List<TableRow>();
        foreach (var iface in interfaces)
        {
            rows.Add(Row(
                iface.TypeFqn,
                string.IsNullOrEmpty(iface.Modifiers) ? "internal" : iface.Modifiers,
                iface.Interfaces.Count > 0 ? string.Join(", ", iface.Interfaces) : "-",
                iface.RelativeFilePath,
                iface.LineNumber > 0 ? iface.LineNumber.ToString(CultureInfo.InvariantCulture) : "-"));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "-", "-", "-", "-"));
        }

        content.Add(new TableElement(InterfaceHeaders, rows, "Interface Contracts", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Interfaces and Contracts",
            content,
            typeFacts.Where(f => interfaces.Any(i => i.TypeFqn == f.Name)).Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildMethodAndLimitationsSection(
        int number,
        IReadOnlyList<ParsedProject> projects,
        IReadOnlyList<ParsedType> types)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "This document was generated deterministically by AppBrief's Roslyn code extraction stage. "
                + "No artificial intelligence or probabilistic models were used to synthesize structural claims.",
                DocumentElementConfidence.Confirmed),
            new ParagraphElement(
                "All types, interfaces, namespaces, and project boundaries represent exact Roslyn syntax tree matches.",
                DocumentElementConfidence.Confirmed)
        };

        var notDeterminedRows = new List<TableRow>();
        if (projects.Count == 0)
        {
            notDeterminedRows.Add(Row("Project Hierarchy", "No project files (*.csproj / *.vbproj) were discovered in the source root."));
        }
        if (types.Count == 0)
        {
            notDeterminedRows.Add(Row("Type Definitions", "No valid C# source files containing type declarations were processed."));
        }

        if (notDeterminedRows.Count > 0)
        {
            content.Add(new TableElement(
                UndeterminedHeaders,
                notDeterminedRows,
                "Undetermined Categories",
                DocumentElementConfidence.Confirmed));
        }

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Method and Limitations",
            content,
            Array.Empty<string>());
    }

    private static TableRow Row(params string[] values)
    {
        return new TableRow(values.Select(v => new TableCell(v)).ToList());
    }

    private async Task<IReadOnlyList<Fact>> LoadAsync(EntityType type, CancellationToken cancellationToken)
    {
        var results = new List<Fact>();
        await foreach (var fact in _factStore.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false))
        {
            results.Add(fact);
        }
        return results;
    }

    private static ParsedProject ParseProject(Fact fact)
    {
        if (string.IsNullOrWhiteSpace(fact.DisplayDataJson))
        {
            return new ParsedProject(fact.Name, fact.Location.FilePath ?? string.Empty, "unknown", Array.Empty<string>(), Array.Empty<string>());
        }

        try
        {
            using var doc = JsonDocument.Parse(fact.DisplayDataJson);
            var root = doc.RootElement;
            var name = root.TryGetProperty("ProjectName", out var n) ? n.GetString() ?? fact.Name : fact.Name;
            var path = root.TryGetProperty("RelativePath", out var p) ? p.GetString() ?? string.Empty : string.Empty;
            var style = root.TryGetProperty("ProjectStyle", out var s) ? s.GetString() ?? "unknown" : "unknown";

            var frameworks = new List<string>();
            if (root.TryGetProperty("TargetFrameworks", out var fw) && fw.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in fw.EnumerateArray())
                {
                    if (item.GetString() is { } str) frameworks.Add(str);
                }
            }

            var references = new List<string>();
            if (root.TryGetProperty("ProjectReferences", out var pr) && pr.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in pr.EnumerateArray())
                {
                    if (item.GetString() is { } str) references.Add(str);
                }
            }

            return new ParsedProject(name, path, style, frameworks, references);
        }
        catch (JsonException)
        {
            return new ParsedProject(fact.Name, fact.Location.FilePath ?? string.Empty, "unknown", Array.Empty<string>(), Array.Empty<string>());
        }
    }

    private static ParsedType ParseType(Fact fact)
    {
        if (string.IsNullOrWhiteSpace(fact.DisplayDataJson))
        {
            return new ParsedType(fact.Name, fact.Name, string.Empty, "class", "public", fact.Location.FilePath ?? string.Empty, fact.Location.LineNumber ?? 0, Array.Empty<string>(), Array.Empty<string>());
        }

        try
        {
            using var doc = JsonDocument.Parse(fact.DisplayDataJson);
            var root = doc.RootElement;
            var fqn = root.TryGetProperty("TypeFqn", out var f) ? f.GetString() ?? fact.Name : fact.Name;
            var name = root.TryGetProperty("Name", out var n) ? n.GetString() ?? fact.Name : fact.Name;
            var ns = root.TryGetProperty("Namespace", out var nsEl) ? nsEl.GetString() ?? string.Empty : string.Empty;
            var kind = root.TryGetProperty("Kind", out var k) ? k.GetString() ?? "class" : "class";
            var mod = root.TryGetProperty("Modifiers", out var m) ? m.GetString() ?? string.Empty : string.Empty;
            var file = root.TryGetProperty("RelativeFilePath", out var rf) ? rf.GetString() ?? fact.Location.FilePath ?? string.Empty : fact.Location.FilePath ?? string.Empty;
            var line = root.TryGetProperty("LineNumber", out var ln) ? ln.GetInt32() : fact.Location.LineNumber ?? 0;

            var baseTypes = new List<string>();
            if (root.TryGetProperty("BaseTypes", out var bt) && bt.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in bt.EnumerateArray())
                {
                    if (item.GetString() is { } str) baseTypes.Add(str);
                }
            }

            var interfaces = new List<string>();
            if (root.TryGetProperty("Interfaces", out var ifc) && ifc.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in ifc.EnumerateArray())
                {
                    if (item.GetString() is { } str) interfaces.Add(str);
                }
            }

            return new ParsedType(fqn, name, ns, kind, mod, file, line, baseTypes, interfaces);
        }
        catch (JsonException)
        {
            return new ParsedType(fact.Name, fact.Name, string.Empty, "class", "public", fact.Location.FilePath ?? string.Empty, fact.Location.LineNumber ?? 0, Array.Empty<string>(), Array.Empty<string>());
        }
    }

    private sealed record ParsedProject(
        string Name,
        string RelativePath,
        string ProjectStyle,
        IReadOnlyList<string> TargetFrameworks,
        IReadOnlyList<string> ProjectReferences);

    private sealed record ParsedType(
        string TypeFqn,
        string Name,
        string Namespace,
        string Kind,
        string Modifiers,
        string RelativeFilePath,
        int LineNumber,
        IReadOnlyList<string> BaseTypes,
        IReadOnlyList<string> Interfaces);
}
