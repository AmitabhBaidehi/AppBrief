using System.Globalization;
using System.Text.Json;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 1: Inventory and Technology Stack (SRS section 8 catalog row, FR-GEN-03, FR-GEN-04,
/// FR-GEN-10, FR-QG-04, FR-QG-10, FR-EXP-03, FR-EXP-05).
/// Deterministically constructs the document model from Fact Store facts only: no model is involved and no
/// data is invented. Categories without facts are reported under "Not determined" in the Method section.
/// </summary>
public sealed class InventoryAndTechnologyStackGenerator
{
    private readonly IFactStore _factStore;
    private readonly TimeProvider _timeProvider;

    public InventoryAndTechnologyStackGenerator(IFactStore factStore, TimeProvider? timeProvider = null)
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

        var now = _timeProvider.GetUtcNow();

        var projectFacts = await LoadAsync(EntityType.Project, cancellationToken).ConfigureAwait(false);
        var documentFacts = await LoadAsync(EntityType.Document, cancellationToken).ConfigureAwait(false);
        var moduleFacts = await LoadAsync(EntityType.Module, cancellationToken).ConfigureAwait(false);
        var configFacts = await LoadAsync(EntityType.ConfigurationSetting, cancellationToken).ConfigureAwait(false);

        var projects = projectFacts.Select(ParseProject).OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
        var files = documentFacts.Select(ParseFile).OrderBy(f => f.Path, StringComparer.Ordinal).ToList();
        var thirdParty = BuildThirdPartyLibraries(projects);
        var configFiles = configFacts
            .Select(f => f.Location.FilePath ?? f.NaturalKey)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToList();

        var metadata = new DocumentMetadata(
            Title: InventoryDocumentTemplate.DocumentTitle,
            ProjectName: projectName,
            DocumentId: InventoryDocumentTemplate.DocumentId,
            Revision: revision,
            CreatedAtUtc: now);

        var notDetermined = new List<(string Category, string Reason)>();
        var sections = new List<DocumentSection>();

        foreach (var template in InventoryDocumentTemplate.Sections)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!template.IsDeterministic)
            {
                throw new NotSupportedException($"Section '{template.SectionId}' is AI-written and is not produced in Phase 1.");
            }

            sections.Add(template.SectionId switch
            {
                "projects" => BuildProjectsSection(projects),
                "files" => BuildFilesSection(files),
                "target-frameworks" => BuildTargetFrameworksSection(projects, notDetermined),
                "packages" => BuildPackagesSection(projects, notDetermined),
                "third-party-libraries" => BuildThirdPartyLibrariesSection(thirdParty, notDetermined),
                "build-deployment" => BuildBuildAndDeploymentSection(configFiles, notDetermined),
                "revision" => BuildRevisionTableSection(metadata, projectFacts.Count, documentFacts.Count, moduleFacts.Count, configFacts.Count),
                "method" => BuildMethodAndLimitationsSection(projectFacts.Count, documentFacts.Count, moduleFacts.Count, configFacts.Count, files, notDetermined),
                _ => throw new NotSupportedException($"Section template '{template.SectionId}' has no deterministic builder.")
            });
        }

        var allFactIds = projectFacts.Concat(documentFacts).Concat(moduleFacts).Concat(configFacts)
            .Select(fact => fact.Id.Value)
            .ToList();

        var factIdsBySection = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            ["1. Projects"] = Ids(projectFacts),
            ["2. Files and lines of code by project"] = Ids(documentFacts).Concat(Ids(projectFacts)).ToList(),
            ["3. Target frameworks"] = Ids(projectFacts),
            ["4. Packages and versions"] = Ids(projectFacts).Concat(Ids(moduleFacts)).ToList(),
            ["5. Third-party libraries"] = Ids(moduleFacts),
            ["6. Build and deployment artefacts"] = Ids(configFacts),
            ["7. Revision table"] = allFactIds,
            ["8. Method and limitations"] = allFactIds
        };

        return SectionFacts.Attach(new DocumentModel(metadata, sections), factIdsBySection);
    }

    private static IReadOnlyList<string> Ids(IEnumerable<Fact> facts) =>
        facts.Select(fact => fact.Id.Value).ToList();

    private async Task<List<Fact>> LoadAsync(EntityType type, CancellationToken cancellationToken)
    {
        var facts = new List<Fact>();
        await foreach (var fact in _factStore.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false))
        {
            facts.Add(fact);
        }

        facts.Sort((a, b) => string.CompareOrdinal(a.NaturalKey, b.NaturalKey));
        return facts;
    }

    private static DocumentSection BuildProjectsSection(IReadOnlyList<ProjectEntry> projects)
    {
        var elements = new List<DocumentElement>
        {
            new ParagraphElement(
                projects.Count == 0
                    ? "No project facts were extracted from the analysed codebase for this run."
                    : $"The inventory identified {projects.Count.ToString(CultureInfo.InvariantCulture)} project(s) from the analysed solution and project files.",
                projects.Count == 0 ? DocumentElementConfidence.Skipped : DocumentElementConfidence.Confirmed)
        };

        if (projects.Count > 0)
        {
            var rows = projects.Select(p => new TableRow(new[]
            {
                new TableCell(p.Name),
                new TableCell(p.RelativePath),
                new TableCell(string.IsNullOrWhiteSpace(p.ProjectStyle) ? "Not recorded" : p.ProjectStyle),
                new TableCell(p.TargetFrameworks.Count == 0 ? "Not recorded" : string.Join(", ", p.TargetFrameworks)),
                new TableCell(p.ProjectReferences.Count == 0 ? "None" : string.Join(", ", p.ProjectReferences))
            })).ToList();

            elements.Add(new TableElement(
                Headers("Project", "Path", "Project style", "Target frameworks", "Project references"),
                rows,
                Caption: "Project Inventory",
                Confidence: DocumentElementConfidence.Confirmed));
        }

        return new DocumentSection("1. Projects", elements);
    }

    private static DocumentSection BuildFilesSection(IReadOnlyList<FileEntry> files)
    {
        var totalLines = files.Sum(f => f.LineCount);
        var elements = new List<DocumentElement>
        {
            new ParagraphElement(
                $"The inventory identified {files.Count.ToString(CultureInfo.InvariantCulture)} included source file(s) totalling " +
                $"{totalLines.ToString(CultureInfo.InvariantCulture)} lines of code. Included source files are the files admitted by the " +
                "source inventory include rules; markup, configuration and excluded directories are counted elsewhere.",
                files.Count == 0 ? DocumentElementConfidence.Skipped : DocumentElementConfidence.Confirmed)
        };

        if (files.Count > 0)
        {
            var rows = files
                .GroupBy(f => f.ProjectName, StringComparer.Ordinal)
                .OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => new TableRow(new[]
                {
                    new TableCell(string.IsNullOrWhiteSpace(g.Key) ? "Unassigned" : g.Key),
                    new TableCell(g.Count().ToString(CultureInfo.InvariantCulture)),
                    new TableCell(g.Sum(f => f.LineCount).ToString(CultureInfo.InvariantCulture)),
                    new TableCell(g.Count(f => f.IsDesignerFile).ToString(CultureInfo.InvariantCulture))
                }))
                .ToList();

            elements.Add(new TableElement(
                Headers("Project", "Files", "Lines of code", "Designer-generated files"),
                rows,
                Caption: "Files and Lines of Code by Project",
                Confidence: DocumentElementConfidence.Confirmed));
        }

        return new DocumentSection("2. Files and lines of code by project", elements);
    }

    private static DocumentSection BuildTargetFrameworksSection(
        IReadOnlyList<ProjectEntry> projects,
        List<(string Category, string Reason)> notDetermined)
    {
        var rows = new List<TableRow>();
        foreach (var project in projects)
        {
            foreach (var framework in project.TargetFrameworks)
            {
                rows.Add(new TableRow(new[] { new TableCell(project.Name), new TableCell(framework) }));
            }
        }

        if (rows.Count == 0)
        {
            notDetermined.Add(("Target frameworks", "No project fact declares a target framework for this run."));
            return new DocumentSection("3. Target frameworks", new List<DocumentElement>
            {
                new ParagraphElement("Not determined: no project fact declares a target framework in the Fact Store.", DocumentElementConfidence.Skipped)
            });
        }

        return new DocumentSection("3. Target frameworks", new List<DocumentElement>
        {
            new ParagraphElement(
                $"{rows.Count.ToString(CultureInfo.InvariantCulture)} target framework declaration(s) were read from the project facts.",
                DocumentElementConfidence.Confirmed),
            new TableElement(
                Headers("Project", "Target framework"),
                rows,
                Caption: "Target Frameworks by Project",
                Confidence: DocumentElementConfidence.Confirmed)
        });
    }

    private static DocumentSection BuildPackagesSection(
        IReadOnlyList<ProjectEntry> projects,
        List<(string Category, string Reason)> notDetermined)
    {
        var rows = new List<TableRow>();
        foreach (var project in projects)
        {
            foreach (var package in project.Packages)
            {
                rows.Add(new TableRow(new[]
                {
                    new TableCell(project.Name),
                    new TableCell(package.PackageId),
                    new TableCell(string.IsNullOrWhiteSpace(package.Version) ? "Not recorded" : package.Version)
                }));
            }
        }

        if (rows.Count == 0)
        {
            notDetermined.Add(("Packages and versions", "No package reference facts are present for this run."));
            return new DocumentSection("4. Packages and versions", new List<DocumentElement>
            {
                new ParagraphElement("Not determined: no package reference facts are present in the Fact Store.", DocumentElementConfidence.Skipped)
            });
        }

        return new DocumentSection("4. Packages and versions", new List<DocumentElement>
        {
            new ParagraphElement(
                $"{rows.Count.ToString(CultureInfo.InvariantCulture)} package reference(s) were read from the project facts.",
                DocumentElementConfidence.Confirmed),
            new TableElement(
                Headers("Project", "Package", "Version"),
                rows,
                Caption: "Package References and Versions",
                Confidence: DocumentElementConfidence.Confirmed)
        });
    }

    private static DocumentSection BuildThirdPartyLibrariesSection(
        IReadOnlyList<ThirdPartyLibrary> libraries,
        List<(string Category, string Reason)> notDetermined)
    {
        if (libraries.Count == 0)
        {
            notDetermined.Add(("Third-party libraries", "No NuGet package references are present for this run."));
            return new DocumentSection("5. Third-party libraries", new List<DocumentElement>
            {
                new ParagraphElement("Not determined: no third-party library facts are present in the Fact Store.", DocumentElementConfidence.Skipped)
            });
        }

        var rows = libraries.Select(l => new TableRow(new[]
        {
            new TableCell(l.PackageId),
            new TableCell(l.Versions.Count == 0 ? "Not recorded" : string.Join(", ", l.Versions)),
            new TableCell(l.ProjectCount.ToString(CultureInfo.InvariantCulture))
        })).ToList();

        return new DocumentSection("5. Third-party libraries", new List<DocumentElement>
        {
            new ParagraphElement(
                $"{libraries.Count.ToString(CultureInfo.InvariantCulture)} distinct third-party librar(y/ies) are referenced through NuGet package references.",
                DocumentElementConfidence.Confirmed),
            new TableElement(
                Headers("Library", "Version(s)", "Referencing projects"),
                rows,
                Caption: "Third-Party Library Inventory",
                Confidence: DocumentElementConfidence.Confirmed)
        });
    }

    private static DocumentSection BuildBuildAndDeploymentSection(
        IReadOnlyList<string> configurationFiles,
        List<(string Category, string Reason)> notDetermined)
    {
        var elements = new List<DocumentElement>();

        if (configurationFiles.Count > 0)
        {
            elements.Add(new ParagraphElement(
                $"{configurationFiles.Count.ToString(CultureInfo.InvariantCulture)} configuration artefact(s) were recorded as configuration setting facts.",
                DocumentElementConfidence.Confirmed));

            var rows = configurationFiles
                .Select(path => new TableRow(new[] { new TableCell(path), new TableCell("ConfigurationSetting facts extracted") }))
                .ToList();

            elements.Add(new TableElement(
                Headers("Configuration artefact", "Evidence"),
                rows,
                Caption: "Configuration Artefacts",
                Confidence: DocumentElementConfidence.Confirmed));
        }

        elements.Add(new ParagraphElement(
            "Compiled outputs (bin/obj), publish artefacts and deployment scripts are not inventoried by the source inventory " +
            "stage, so no build or deployment artefact facts exist for this run.",
            DocumentElementConfidence.Skipped));

        notDetermined.Add((
            "Build and deployment artefacts",
            "Compiled outputs, publish artefacts and deployment scripts are excluded from the source inventory."));

        return new DocumentSection("6. Build and deployment artefacts", elements);
    }

    private static DocumentSection BuildRevisionTableSection(
        DocumentMetadata metadata,
        int projectCount,
        int documentCount,
        int moduleCount,
        int configCount)
    {
        var inputs = $"Project ({projectCount.ToString(CultureInfo.InvariantCulture)}), " +
            $"Document ({documentCount.ToString(CultureInfo.InvariantCulture)}), " +
            $"Module ({moduleCount.ToString(CultureInfo.InvariantCulture)}), " +
            $"ConfigurationSetting ({configCount.ToString(CultureInfo.InvariantCulture)}) facts";

        var rows = new List<TableRow>
        {
            new(new[]
            {
                new TableCell(metadata.Revision),
                new TableCell(metadata.CreatedAtUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                new TableCell(metadata.Author),
                new TableCell(metadata.Status),
                new TableCell(inputs)
            })
        };

        return new DocumentSection("7. Revision table", new List<DocumentElement>
        {
            new TableElement(
                Headers("Revision", "Generation date", "Author", "Lifecycle status", "Inputs used"),
                rows,
                Caption: "Document Revision and Generation Record",
                Confidence: DocumentElementConfidence.Confirmed)
        });
    }

    private static DocumentSection BuildMethodAndLimitationsSection(
        int projectCount,
        int documentCount,
        int moduleCount,
        int configCount,
        IReadOnlyList<FileEntry> files,
        IReadOnlyList<(string Category, string Reason)> notDetermined)
    {
        var elements = new List<DocumentElement>
        {
            new ParagraphElement(
                "Method: every statement in this document was produced deterministically from the analysed codebase and configuration. " +
                "No language model was involved and no data was invented.",
                DocumentElementConfidence.Confirmed),
            new ParagraphElement(
                "Confidence summary: statements and tables derived directly from extracted facts are labelled Confirmed; " +
                "categories with no facts are labelled Skipped and listed below as not determined.",
                DocumentElementConfidence.Confirmed)
        };

        var inputRows = new List<TableRow>
        {
            new(new[] { new TableCell("Project facts"), new TableCell("EntityType.Project"), new TableCell(projectCount.ToString(CultureInfo.InvariantCulture)) }),
            new(new[] { new TableCell("Included source file facts"), new TableCell("EntityType.Document"), new TableCell(documentCount.ToString(CultureInfo.InvariantCulture)) }),
            new(new[] { new TableCell("NuGet package facts"), new TableCell("EntityType.Module"), new TableCell(moduleCount.ToString(CultureInfo.InvariantCulture)) }),
            new(new[] { new TableCell("Configuration setting facts"), new TableCell("EntityType.ConfigurationSetting"), new TableCell(configCount.ToString(CultureInfo.InvariantCulture)) }),
            new(new[] { new TableCell("Designer-generated files (included)"), new TableCell("EntityType.Document"), new TableCell(files.Count(f => f.IsDesignerFile).ToString(CultureInfo.InvariantCulture)) })
        };

        elements.Add(new HeadingElement("8.1 Inputs used", 3));
        elements.Add(new TableElement(
            Headers("Input", "Fact type", "Count"),
            inputRows,
            Caption: "Inputs Used by This Export",
            Confidence: DocumentElementConfidence.Confirmed));

        elements.Add(new HeadingElement("8.2 Not determined", 3));
        if (notDetermined.Count == 0)
        {
            elements.Add(new ParagraphElement("All catalogued categories had facts for this run.", DocumentElementConfidence.Confirmed));
        }
        else
        {
            var notDeterminedRows = notDetermined
                .OrderBy(n => n.Category, StringComparer.Ordinal)
                .Select(n => new TableRow(new[] { new TableCell(n.Category), new TableCell(n.Reason) }))
                .ToList();

            elements.Add(new TableElement(
                Headers("Category", "Reason"),
                notDeterminedRows,
                Caption: "Categories That Could Not Be Determined",
                Confidence: DocumentElementConfidence.Skipped));
        }

        elements.Add(new ParagraphElement(
            "Exclusions: files under excluded directories (bin, obj, packages) and excluded file suffixes are not part of the " +
            "inventory and are therefore outside this document's scope.",
            DocumentElementConfidence.Confirmed));

        return new DocumentSection("8. Method and limitations", elements);
    }

    private static IReadOnlyList<ThirdPartyLibrary> BuildThirdPartyLibraries(IReadOnlyList<ProjectEntry> projects)
    {
        var byPackage = new Dictionary<string, (HashSet<string> Versions, HashSet<string> Projects)>(StringComparer.Ordinal);

        foreach (var project in projects)
        {
            foreach (var package in project.Packages)
            {
                if (!byPackage.TryGetValue(package.PackageId, out var entry))
                {
                    entry = (new HashSet<string>(StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal));
                    byPackage[package.PackageId] = entry;
                }

                if (!string.IsNullOrWhiteSpace(package.Version))
                {
                    entry.Versions.Add(package.Version);
                }
                entry.Projects.Add(project.Name);
            }
        }

        return byPackage
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => new ThirdPartyLibrary(
                kv.Key,
                kv.Value.Versions.OrderBy(v => v, StringComparer.Ordinal).ToList(),
                kv.Value.Projects.Count))
            .ToList();
    }

    private static string[] Headers(params string[] values) => values;

    private static ProjectEntry ParseProject(Fact fact)
    {
        var name = fact.Name;
        var relativePath = string.Empty;
        var style = string.Empty;
        var frameworks = new List<string>();
        var references = new List<string>();
        var packages = new List<PackageEntry>();

        if (!string.IsNullOrWhiteSpace(fact.DisplayDataJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(fact.DisplayDataJson);
                var root = doc.RootElement;
                relativePath = ReadString(root, "RelativePath") ?? string.Empty;
                style = ReadString(root, "ProjectStyle") ?? string.Empty;
                frameworks.AddRange(ReadStringArray(root, "TargetFrameworks"));
                references.AddRange(ReadStringArray(root, "ProjectReferences"));

                foreach (var entry in ReadStringArray(root, "PackageReferences"))
                {
                    var separator = entry.IndexOf('@', StringComparison.Ordinal);
                    if (separator < 0)
                    {
                        packages.Add(new PackageEntry(entry, string.Empty));
                    }
                    else
                    {
                        packages.Add(new PackageEntry(entry[..separator], entry[(separator + 1)..]));
                    }
                }
            }
            catch (JsonException)
            {
                // Malformed display data: fall back to the fact name only. The fact's own provenance still applies.
            }
        }

        packages.Sort((a, b) =>
        {
            var byId = string.CompareOrdinal(a.PackageId, b.PackageId);
            return byId != 0 ? byId : string.CompareOrdinal(a.Version, b.Version);
        });

        return new ProjectEntry(name, relativePath, style, frameworks, references, packages);
    }

    private static FileEntry ParseFile(Fact fact)
    {
        var path = fact.Location.FilePath ?? fact.NaturalKey;
        var projectName = string.Empty;
        var lineCount = 0;
        var isDesigner = false;

        if (!string.IsNullOrWhiteSpace(fact.DisplayDataJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(fact.DisplayDataJson);
                var root = doc.RootElement;
                projectName = ReadString(root, "ProjectName") ?? string.Empty;
                if (root.TryGetProperty("LineCount", out var lineProp) && lineProp.TryGetInt32(out var lines))
                {
                    lineCount = lines;
                }
                if (root.TryGetProperty("IsDesignerFile", out var designerProp) && designerProp.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    isDesigner = designerProp.GetBoolean();
                }
            }
            catch (JsonException)
            {
                // Malformed display data: the file is still counted with zero known lines.
            }
        }

        return new FileEntry(path, projectName, lineCount, isDesigner);
    }

    private static string? ReadString(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
    }

    private static IReadOnlyList<string> ReadStringArray(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<string>();
        }

        return prop.EnumerateArray()
            .Where(x => x.ValueKind == JsonValueKind.String)
            .Select(x => x.GetString()!)
            .ToList();
    }

    private sealed record PackageEntry(string PackageId, string Version);

    private sealed record ProjectEntry(
        string Name,
        string RelativePath,
        string ProjectStyle,
        IReadOnlyList<string> TargetFrameworks,
        IReadOnlyList<string> ProjectReferences,
        IReadOnlyList<PackageEntry> Packages);

    private sealed record FileEntry(string Path, string ProjectName, int LineCount, bool IsDesignerFile);

    private sealed record ThirdPartyLibrary(string PackageId, IReadOnlyList<string> Versions, int ProjectCount);
}
