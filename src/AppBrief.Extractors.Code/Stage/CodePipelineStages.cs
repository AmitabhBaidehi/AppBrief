using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Code.Parsing;
using AppBrief.Extractors.Code.Scanning;

namespace AppBrief.Extractors.Code.Stage;

/// <summary>
/// Pipeline stage L0 that scans the source repository inventory (solutions, projects, files, exclusions)
/// and writes project and file inventory facts (FR-INP-03, FR-INP-08, FR-INP-09).
/// </summary>
public sealed class CodeInventoryStage : IPipelineStage
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public const string StageName = "extractors.code.inventory";
    public string Name => StageName;
    public PipelineLayer Layer => PipelineLayer.L0Inventory;

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger _coverageLedger;
    private readonly string _sourceRoot;
    private readonly CodeExtractorOptions _options;
    private readonly string _runVersion;

    public CodeInventoryStage(
        IFactStore factStore,
        ICoverageLedger coverageLedger,
        string sourceRoot,
        CodeExtractorOptions? options = null,
        string runVersion = "1.0")
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger ?? throw new ArgumentNullException(nameof(coverageLedger));
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        _sourceRoot = sourceRoot;
        _options = options ?? new CodeExtractorOptions();
        _runVersion = runVersion ?? "1.0";
    }

    public async ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        progress?.ReportProgress(new RunProgressSnapshot(Name, 0, 1, "Scanning source inventory"));

        var inventory = await SourceInventoryScanner.ScanAsync(_sourceRoot, _options, cancellationToken).ConfigureAwait(false);

        var batch = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();
        var projectReferenceRelationships = new List<Relationship>();
        var discoveredProjectNames = inventory.Projects.Select(project => project.ProjectName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // 1. Projects
        foreach (var proj in inventory.Projects)
        {
            var projId = EntityIdGenerator.Compute(EntityType.Project, proj.ProjectName);
            var loc = new SourceLocation(FilePath: proj.RelativePath);
            var displayData = JsonSerializer.Serialize(new
            {
                proj.ProjectName,
                proj.RelativePath,
                proj.ProjectStyle,
                proj.TargetFrameworks,
                proj.ProjectReferences,
                PackageReferences = proj.PackageReferences.Select(p => $"{p.PackageId}@{p.Version}").ToList()
            }, JsonOptions);

            var projFact = new Fact(
                projId,
                EntityType.Project,
                proj.ProjectName,
                proj.ProjectName,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "Roslyn",
                _runVersion,
                SourceHash: "",
                displayData);

            var rels = new List<Relationship>();

            // Project references
            foreach (var pref in proj.ProjectReferences)
            {
                if (!discoveredProjectNames.Contains(pref))
                {
                    var warning = $"Unresolved project reference: {proj.ProjectName} -> {pref}";
                    await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                        $"{proj.RelativePath} -> {pref}",
                        "ProjectReference",
                        CoverageItemStatus.Unresolved,
                        warning,
                        projId), cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var targetId = EntityIdGenerator.Compute(EntityType.Project, pref);
                projectReferenceRelationships.Add(new Relationship(
                    projId,
                    targetId,
                    "References",
                    MetadataJson: null,
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    "Roslyn",
                    _runVersion,
                    SourceHash: "",
                    loc));
            }

            // Package references
            foreach (var pkg in proj.PackageReferences)
            {
                var pkgKey = $"nuget:{pkg.PackageId}:{pkg.Version}";
                var pkgId = EntityIdGenerator.Compute(EntityType.Module, pkgKey);
                var pkgFact = new Fact(
                    pkgId,
                    EntityType.Module,
                    pkgKey,
                    pkg.PackageId,
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    loc,
                    "Roslyn",
                    _runVersion,
                    "",
                    JsonSerializer.Serialize(pkg, JsonOptions));

                batch.Add((pkgFact, null));

                rels.Add(new Relationship(
                    projId,
                    pkgId,
                    "References",
                    MetadataJson: null,
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    "Roslyn",
                    _runVersion,
                    "",
                    loc));
            }

            // Missing assembly references (FR-COD-18)
            foreach (var asm in proj.AssemblyReferences)
            {
                if (asm.IsMissingRequired)
                {
                    await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                        $"{proj.RelativePath}:{asm.AssemblyName}",
                        "AssemblyReference",
                        CoverageItemStatus.Unresolved,
                        $"Missing required assembly: '{asm.AssemblyName}' (HintPath: {asm.HintPath ?? "none"}).",
                        projId), cancellationToken).ConfigureAwait(false);
                }
            }

            batch.Add((projFact, rels));
        }

        // 2. Included Files
        foreach (var file in inventory.IncludedFiles)
        {
            var fileId = EntityIdGenerator.Compute(EntityType.Document, file.RelativePath);
            var loc = new SourceLocation(FilePath: file.RelativePath);
            var fileFact = new Fact(
                fileId,
                EntityType.Document,
                file.RelativePath,
                Path.GetFileName(file.RelativePath),
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                "Roslyn",
                _runVersion,
                file.Sha256Hash,
                JsonSerializer.Serialize(new
                {
                    file.RelativePath,
                    file.ProjectName,
                    file.LineCount,
                    file.Sha256Hash,
                    file.IsDesignerFile
                }, JsonOptions));

            var projId = EntityIdGenerator.Compute(EntityType.Project, file.ProjectName);
            var rels = new List<Relationship>();
            if (discoveredProjectNames.Contains(file.ProjectName))
            {
                rels.Add(new Relationship(
                    projId,
                    fileId,
                    "Contains",
                    null,
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    "Roslyn",
                    _runVersion,
                    file.Sha256Hash,
                    loc));
            }
            else
            {
                var warning = $"Unresolved project ownership: {file.RelativePath} -> {file.ProjectName}";
                await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                    $"{file.RelativePath} -> {file.ProjectName}",
                    "ProjectFileOwnership",
                    CoverageItemStatus.Unresolved,
                    warning), cancellationToken).ConfigureAwait(false);
            }

            batch.Add((fileFact, rels));
        }

        // 3. Excluded items (FR-INP-09)
        foreach (var excl in inventory.ExcludedItems)
        {
            await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                excl.RelativePath,
                excl.IsDirectory ? "DirectoryExclusion" : "FileExclusion",
                CoverageItemStatus.Skipped,
                $"Excluded by default exclusion rule: '{excl.ExclusionRule}'"), cancellationToken).ConfigureAwait(false);
        }

        // The batch writes each relationship immediately after its fact. Defer project-to-project edges until
        // every inventory entity has been written, so a valid target later in sort order already exists.
        if (projectReferenceRelationships.Count > 0)
        {
            var last = batch[^1];
            batch[^1] = (last.Fact, (last.Relationships ?? Array.Empty<Relationship>())
                .Concat(projectReferenceRelationships).ToArray());
        }

        // Save batch
        await _factStore.SaveBatchAsync(batch, cancellationToken).ConfigureAwait(false);
        progress?.ReportProgress(new RunProgressSnapshot(Name, 1, 1, "Completed source inventory"));

        return WorkStatus.Done;
    }
}

/// <summary>
/// Pipeline stage L1 that performs syntax tree analysis and config parsing per project (FR-COD-01, FR-COD-03, FR-COD-08).
/// Emits types, members, configuration facts, and reflection pattern coverage entries (FR-COV-01, AT-01, AT-20).
/// Supports work units per project, deterministic SHA-256 caching per file (FR-INP-11), and parallel file parsing.
/// </summary>
public sealed class CSharpExtractorStage : IWorkUnitStage
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public const string StageName = "extractors.code.csharp";
    public string Name => StageName;
    public PipelineLayer Layer => PipelineLayer.L1FactExtraction;

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger _coverageLedger;
    private readonly string _sourceRoot;
    private readonly CodeExtractorOptions _options;
    private readonly string _runVersion;

    public CSharpExtractorStage(
        IFactStore factStore,
        ICoverageLedger coverageLedger,
        string sourceRoot,
        CodeExtractorOptions? options = null,
        string runVersion = "1.0")
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger ?? throw new ArgumentNullException(nameof(coverageLedger));
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        _sourceRoot = sourceRoot;
        _options = options ?? new CodeExtractorOptions();
        _runVersion = runVersion ?? "1.0";
    }

    public ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(WorkStatus.Done);
    }

    public async ValueTask<IReadOnlyList<string>> GetWorkUnitsAsync(CancellationToken cancellationToken = default)
    {
        var units = new List<string>();
        await foreach (var fact in _factStore.QueryByTypeAsync(EntityType.Project, cancellationToken).ConfigureAwait(false))
        {
            units.Add($"extract-project:{fact.Name}");
        }

        if (units.Count == 0)
        {
            var inventory = await SourceInventoryScanner.ScanAsync(_sourceRoot, _options, cancellationToken).ConfigureAwait(false);
            foreach (var p in inventory.Projects)
            {
                units.Add($"extract-project:{p.ProjectName}");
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
        cancellationToken.ThrowIfCancellationRequested();

        var projectName = unitKey.StartsWith("extract-project:", StringComparison.Ordinal)
            ? unitKey["extract-project:".Length..]
            : unitKey;

        progress?.ReportProgress(new RunProgressSnapshot(Name, 0, 1, $"Extracting code for project {projectName}"));

        var batch = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();

        // 1. Parse config files for this project (web.config, app.config)
        var projDir = Path.Combine(_sourceRoot, projectName);
        if (Directory.Exists(projDir))
        {
            var configFiles = Directory.EnumerateFiles(projDir, "*.config", SearchOption.AllDirectories)
                .OrderBy(c => c, StringComparer.Ordinal);

            foreach (var cfg in configFiles)
            {
                var relCfg = Path.GetRelativePath(_sourceRoot, cfg).Replace('\\', '/');
                var entries = await ConfigFileParser.ParseConfigFileAsync(cfg, relCfg, projectName, cancellationToken).ConfigureAwait(false);
                foreach (var e in entries)
                {
                    var naturalKey = $"{e.OwningProject}:{e.Section}:{e.Key}";
                    var cfgId = EntityIdGenerator.Compute(EntityType.ConfigurationSetting, naturalKey);
                    var loc = new SourceLocation(FilePath: e.RelativeFilePath);
                    var cfgFact = new Fact(
                        cfgId,
                        EntityType.ConfigurationSetting,
                        naturalKey,
                        e.Key,
                        FactKind.Extracted,
                        Confidence.Confirmed,
                        loc,
                        "ConfigFileParser",
                        _runVersion,
                        "",
                        JsonSerializer.Serialize(e, JsonOptions));

                    batch.Add((cfgFact, null));
                }
            }
        }

        // 2. Discover C# files for this project
        var filesToParse = new List<(string relativePath, string fullPath, string hash)>();
        await foreach (var f in _factStore.QueryByTypeAsync(EntityType.Document, cancellationToken).ConfigureAwait(false))
        {
            if (f.Location.FilePath != null && f.Location.FilePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                if (f.DisplayDataJson != null && f.DisplayDataJson.Contains($"\"ProjectName\":\"{projectName}\"", StringComparison.OrdinalIgnoreCase))
                {
                    var fullPath = Path.Combine(_sourceRoot, f.Location.FilePath.Replace('/', Path.DirectorySeparatorChar));
                    filesToParse.Add((f.Location.FilePath, fullPath, f.SourceHash));
                }
            }
        }

        if (filesToParse.Count == 0 && Directory.Exists(projDir))
        {
            // Direct discovery fallback
            var codeFiles = Directory.EnumerateFiles(projDir, "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".vb", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.Ordinal);

            foreach (var codeFile in codeFiles)
            {
                var rel = Path.GetRelativePath(_sourceRoot, codeFile).Replace('\\', '/');
                filesToParse.Add((rel, codeFile, ""));
            }
        }

        // 3. Parallel extraction of C# and VB.NET files (FR-COD-01, FR-COD-19, NFR-PRF-02)
        var extractionResults = new System.Collections.Concurrent.ConcurrentBag<FileExtractionResult>();
        var semanticInputs = new System.Collections.Concurrent.ConcurrentBag<(string RelativePath, string SourceText)>();
        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = _options.MaxDegreeOfParallelism,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(filesToParse, parallelOptions, async (file, ct) =>
        {
            if (!File.Exists(file.fullPath)) return;

            var text = await File.ReadAllTextAsync(file.fullPath, ct).ConfigureAwait(false);
            var isVb = file.relativePath.EndsWith(".vb", StringComparison.OrdinalIgnoreCase);
            if (!isVb)
            {
                semanticInputs.Add((file.relativePath, text));
            }
            var result = isVb
                ? VbNetSyntaxExtractor.ExtractFile(file.fullPath, file.relativePath, projectName, text, ct)
                : CSharpSyntaxExtractor.ExtractFile(file.fullPath, file.relativePath, projectName, text, ct);
            extractionResults.Add(result);
        }).ConfigureAwait(false);

        var semanticEdges = SemanticCallGraphResolver.Resolve(
            semanticInputs.OrderBy(item => item.RelativePath, StringComparer.Ordinal).ToList(),
            cancellationToken);

        // 4. Deterministic sorting and fact emission
        var sortedResults = extractionResults.OrderBy(r => r.RelativeFilePath, StringComparer.Ordinal).ToList();
        var memberIdsByShortKey = new Dictionary<string, List<EntityId>>(StringComparer.Ordinal);
        var memberIdsByName = new Dictionary<string, List<EntityId>>(StringComparer.Ordinal);

        foreach (var res in sortedResults)
        {
            var fileLoc = new SourceLocation(FilePath: res.RelativeFilePath);
            var fileId = EntityIdGenerator.Compute(EntityType.Document, res.RelativeFilePath);

            // Record syntax errors if any
            if (res.HasSyntaxErrors)
            {
                await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                    res.RelativeFilePath,
                    "SyntaxError",
                    CoverageItemStatus.Failed,
                    $"C# syntax error: {string.Join("; ", res.ErrorMessages)}",
                    fileId), cancellationToken).ConfigureAwait(false);
                // Do not emit types from files with syntax errors (skip broken AST fragments)
                continue;
            }

            // Record reflection patterns as coverage entries (FR-COV-01, AT-20)
            foreach (var refl in res.ReflectionPatterns)
            {
                await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                    $"{refl.RelativeFilePath}:{refl.LineNumber}",
                    "ReflectionPattern",
                    CoverageItemStatus.Unsupported,
                    $"Unsupported reflection pattern '{refl.PatternType}' at line {refl.LineNumber}: {refl.Reason}",
                    fileId), cancellationToken).ConfigureAwait(false);
            }

            // Record Analyzed entry in coverage ledger if no errors
            if (!res.HasSyntaxErrors)
            {
                await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                    res.RelativeFilePath,
                    "SourceFile",
                    CoverageItemStatus.Analyzed,
                    null,
                    fileId), cancellationToken).ConfigureAwait(false);
            }

            // Persist types and members
            foreach (var type in res.Types)
            {
                var layer = LayerClassifier.Classify(type, res.DataAccessUsages, res.EntryPoints);
                var typeId = EntityIdGenerator.Compute(EntityType.Type, type.TypeFqn);
                var typeLoc = new SourceLocation(FilePath: type.RelativeFilePath, LineNumber: type.LineNumber);
                var typeFact = new Fact(
                    typeId,
                    EntityType.Type,
                    type.TypeFqn,
                    type.Name,
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    typeLoc,
                    "Roslyn",
                    _runVersion,
                    res.Sha256Hash,
                    JsonSerializer.Serialize(new
                    {
                        type.TypeFqn,
                        type.Name,
                        type.Kind,
                        type.Namespace,
                        type.RelativeFilePath,
                        type.LineNumber,
                        type.BaseTypes,
                        type.Interfaces,
                        type.Members,
                        Layer = layer
                    }, JsonOptions));

                var typeRels = new List<Relationship>
                {
                    new(
                        fileId,
                        typeId,
                        "Contains",
                        null,
                        FactKind.Extracted,
                        Confidence.Confirmed,
                        "Roslyn",
                        _runVersion,
                        res.Sha256Hash,
                        typeLoc)
                };

                // Base types & interfaces (record unresolved or external types under UnresolvedReference or let metadata record them)
                foreach (var bt in type.BaseTypes)
                {
                    var baseId = EntityIdGenerator.Compute(EntityType.UnresolvedReference, bt);
                    var baseFact = new Fact(
                        baseId,
                        EntityType.UnresolvedReference,
                        bt,
                        bt,
                        FactKind.Extracted,
                        Confidence.Inferred,
                        typeLoc,
                        "Roslyn",
                        _runVersion,
                        res.Sha256Hash,
                        null);
                    batch.Add((baseFact, null));

                    typeRels.Add(new Relationship(
                        typeId,
                        baseId,
                        "Inherits",
                        null,
                        FactKind.Extracted,
                        Confidence.Confirmed,
                        "Roslyn",
                        _runVersion,
                        res.Sha256Hash,
                        typeLoc));
                }

                foreach (var iface in type.Interfaces)
                {
                    var ifaceId = EntityIdGenerator.Compute(EntityType.UnresolvedReference, iface);
                    var ifaceFact = new Fact(
                        ifaceId,
                        EntityType.UnresolvedReference,
                        iface,
                        iface,
                        FactKind.Extracted,
                        Confidence.Inferred,
                        typeLoc,
                        "Roslyn",
                        _runVersion,
                        res.Sha256Hash,
                        null);
                    batch.Add((ifaceFact, null));

                    typeRels.Add(new Relationship(
                        typeId,
                        ifaceId,
                        "Implements",
                        null,
                        FactKind.Extracted,
                        Confidence.Confirmed,
                        "Roslyn",
                        _runVersion,
                        res.Sha256Hash,
                        typeLoc));
                }

                batch.Add((typeFact, typeRels));

                // Members
                foreach (var m in type.Members)
                {
                    var memberKey = $"{type.TypeFqn}.{m.Name}#{m.LineNumber}";
                    var memberId = EntityIdGenerator.Compute(EntityType.Member, memberKey);
                    var memberLoc = new SourceLocation(FilePath: type.RelativeFilePath, LineNumber: m.LineNumber);
                    var memberFact = new Fact(
                        memberId,
                        EntityType.Member,
                        memberKey,
                        m.Name,
                        FactKind.Extracted,
                        Confidence.Confirmed,
                        memberLoc,
                        "Roslyn",
                        _runVersion,
                        res.Sha256Hash,
                        JsonSerializer.Serialize(m, JsonOptions));

                    var memberRels = new List<Relationship>
                    {
                        new(
                            typeId,
                            memberId,
                            "Contains",
                            null,
                            FactKind.Extracted,
                            Confidence.Confirmed,
                            "Roslyn",
                            _runVersion,
                            res.Sha256Hash,
                            memberLoc)
                    };

                    batch.Add((memberFact, memberRels));
                    if (!memberIdsByShortKey.TryGetValue($"{type.Name}.{m.Name}", out var shortList))
                    {
                        shortList = new List<EntityId>();
                        memberIdsByShortKey[$"{type.Name}.{m.Name}"] = shortList;
                    }
                    shortList.Add(memberId);

                    if (!string.Equals(type.Kind, "interface", StringComparison.Ordinal))
                    {
                        if (!memberIdsByName.TryGetValue(m.Name, out var nameList))
                        {
                            nameList = new List<EntityId>();
                            memberIdsByName[m.Name] = nameList;
                        }
                        nameList.Add(memberId);
                    }
                }
            }

            foreach (var da in res.DataAccessUsages ?? Array.Empty<DiscoveredDataAccess>())
            {
                var daKey = $"{projectName}:data:{da.RelativeFilePath}:{da.LineNumber}:{da.TargetName}";
                var daId = EntityIdGenerator.Compute(EntityType.Integration, daKey);
                var daLoc = new SourceLocation(FilePath: da.RelativeFilePath, LineNumber: da.LineNumber);
                var daFact = new Fact(
                    daId,
                    EntityType.Integration,
                    daKey,
                    $"{da.Technology}:{da.TargetName}",
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    daLoc,
                    "Roslyn",
                    _runVersion,
                    res.Sha256Hash,
                    JsonSerializer.Serialize(da, JsonOptions));
                batch.Add((daFact, null));
            }

            foreach (var ep in res.EntryPoints ?? Array.Empty<DiscoveredEntryPoint>())
            {
                var epKey = $"{projectName}:entry:{ep.RelativeFilePath}:{ep.LineNumber}:{ep.Name}";
                var epId = EntityIdGenerator.Compute(EntityType.Feature, epKey);
                var epLoc = new SourceLocation(FilePath: ep.RelativeFilePath, LineNumber: ep.LineNumber);
                var epFact = new Fact(
                    epId,
                    EntityType.Feature,
                    epKey,
                    string.IsNullOrWhiteSpace(ep.ContainingType) ? ep.Name : $"{ep.ContainingType}.{ep.Name}",
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    epLoc,
                    "Roslyn",
                    _runVersion,
                    res.Sha256Hash,
                    JsonSerializer.Serialize(ep, JsonOptions));
                batch.Add((epFact, null));
            }

            foreach (var rule in res.BusinessRules ?? Array.Empty<DiscoveredBusinessRule>())
            {
                var ruleKey = $"{projectName}:rule:{rule.RelativeFilePath}:{rule.LineNumber}:{rule.ContainingMember}";
                var ruleId = EntityIdGenerator.Compute(EntityType.Rule, ruleKey);
                var ruleLoc = new SourceLocation(FilePath: rule.RelativeFilePath, LineNumber: rule.LineNumber);
                var ruleFact = new Fact(
                    ruleId,
                    EntityType.Rule,
                    ruleKey,
                    $"{rule.Kind}: {rule.ConditionExpression} -> {rule.Outcome}",
                    FactKind.Extracted,
                    Confidence.Inferred,
                    ruleLoc,
                    "Roslyn",
                    _runVersion,
                    res.Sha256Hash,
                    JsonSerializer.Serialize(rule, JsonOptions));
                batch.Add((ruleFact, null));
            }

            foreach (var role in res.RoleRules ?? Array.Empty<DiscoveredRoleRule>())
            {
                var roleKey = $"{projectName}:role:{role.RelativeFilePath}:{role.LineNumber}:{role.RoleOrPolicy}";
                var roleId = EntityIdGenerator.Compute(EntityType.Role, roleKey);
                var roleLoc = new SourceLocation(FilePath: role.RelativeFilePath, LineNumber: role.LineNumber);
                var roleFact = new Fact(
                    roleId,
                    EntityType.Role,
                    roleKey,
                    $"{role.Kind}: {role.RoleOrPolicy}",
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    roleLoc,
                    "Roslyn",
                    _runVersion,
                    res.Sha256Hash,
                    JsonSerializer.Serialize(role, JsonOptions));
                batch.Add((roleFact, null));
            }

            foreach (var ext in res.ExternalIntegrations ?? Array.Empty<DiscoveredExternalIntegration>())
            {
                var extKey = $"{projectName}:ext:{ext.RelativeFilePath}:{ext.LineNumber}:{ext.Kind}:{ext.Target}";
                var extId = EntityIdGenerator.Compute(EntityType.Integration, extKey);
                var extLoc = new SourceLocation(FilePath: ext.RelativeFilePath, LineNumber: ext.LineNumber);
                var extFact = new Fact(
                    extId,
                    EntityType.Integration,
                    extKey,
                    $"{ext.Kind}:{ext.Target}",
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    extLoc,
                    "Roslyn",
                    _runVersion,
                    res.Sha256Hash,
                    JsonSerializer.Serialize(ext, JsonOptions));
                batch.Add((extFact, null));
            }

            foreach (var mvp in res.MvpBindings ?? Array.Empty<DiscoveredMvpBinding>())
            {
                var mvpKey = $"{projectName}:mvp:{mvp.RelativeFilePath}:{mvp.LineNumber}:{mvp.PresenterType}:{mvp.ViewInterface}";
                var mvpId = EntityIdGenerator.Compute(EntityType.Module, mvpKey);
                var mvpLoc = new SourceLocation(FilePath: mvp.RelativeFilePath, LineNumber: mvp.LineNumber);
                var mvpFact = new Fact(
                    mvpId,
                    EntityType.Module,
                    mvpKey,
                    $"MVP:{mvp.PresenterType}<->{mvp.ViewInterface}",
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    mvpLoc,
                    "Roslyn",
                    _runVersion,
                    res.Sha256Hash,
                    JsonSerializer.Serialize(mvp, JsonOptions));
                batch.Add((mvpFact, null));
            }
        }

        // 5. Emit method call-graph relationships (FR-COD-11) after all project members are indexed
        var callRelationships = new List<Relationship>();
        var semanticByFileLine = semanticEdges
            .Where(edge => edge.IsSemanticallyResolved)
            .GroupBy(edge => (edge.RelativeFilePath, edge.LineNumber))
            .ToDictionary(group => group.Key, group => group.ToList());

        foreach (var res in sortedResults)
        {
            foreach (var call in res.MethodCalls ?? Array.Empty<DiscoveredMethodCall>())
            {
                if (!memberIdsByShortKey.TryGetValue($"{call.CallerTypeName}.{call.CallerMethodName}", out var callers) || callers.Count == 0)
                {
                    continue;
                }
                var callerId = callers[0];
                if (!memberIdsByName.TryGetValue(call.TargetName, out var targets) || targets.Count == 0)
                {
                    continue;
                }

                var callLoc = new SourceLocation(FilePath: call.RelativeFilePath, LineNumber: call.CallLine);
                var hasSemanticMatch = semanticByFileLine.TryGetValue((call.RelativeFilePath, call.CallLine), out var matchedSemantic)
                    && matchedSemantic.Any(e => e.TargetSymbol.EndsWith($".{call.TargetName}", StringComparison.Ordinal));
                var confidence = targets.Count == 1 ? Confidence.Confirmed : Confidence.Inferred;
                var method = hasSemanticMatch && targets.Count == 1 ? "RoslynSemanticModel" : "Roslyn";
                foreach (var targetId in targets)
                {
                    if (targetId == callerId) continue;
                    callRelationships.Add(new Relationship(
                        callerId,
                        targetId,
                        "Calls",
                        targets.Count > 1 ? "Candidate" : null,
                        FactKind.Extracted,
                        confidence,
                        method,
                        _runVersion,
                        res.Sha256Hash,
                        callLoc));
                }
            }
        }

        if (callRelationships.Count > 0 && batch.Count > 0)
        {
            var last = batch[^1];
            batch[^1] = (last.Fact, (last.Relationships ?? Array.Empty<Relationship>()).Concat(callRelationships).ToArray());
        }

        // Persist resolved receiver-typed call chains, procedure calls, and table touches
        var resolvedGraph = Understanding.CallChainResolver.ResolveFromSourceRoot(_sourceRoot);
        var resolvedRels = new List<Relationship>();
        var batchFactIds = batch.Select(b => b.Fact.Id).ToHashSet();
        var seenRelKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var edge in resolvedGraph.CallEdges)
        {
            if (memberIdsByShortKey.TryGetValue($"{edge.CallerType}.{edge.CallerMethod}", out var callers)
                && memberIdsByShortKey.TryGetValue($"{edge.TargetType}.{edge.TargetMethod}", out var targets)
                && callers.Count > 0 && targets.Count > 0
                && batchFactIds.Contains(callers[0]) && batchFactIds.Contains(targets[0])
                && callers[0] != targets[0])
            {
                var key = $"{callers[0].Value}->{targets[0].Value}:Calls";
                if (!seenRelKeys.Add(key)) continue;
                var loc = new SourceLocation(FilePath: edge.RelativeFilePath, LineNumber: edge.LineNumber);
                resolvedRels.Add(new Relationship(
                    callers[0], targets[0], "Calls", "ReceiverResolved", FactKind.Extracted, Confidence.Confirmed,
                    "CallChainResolver", _runVersion, string.Empty, loc));
            }
        }
        foreach (var pe in resolvedGraph.ProcedureEdges)
        {
            if (memberIdsByShortKey.TryGetValue($"{pe.CallerType}.{pe.CallerMethod}", out var callers)
                && callers.Count > 0 && batchFactIds.Contains(callers[0]))
            {
                var procId = EntityIdGenerator.Compute(EntityType.Procedure, pe.ProcedureName);
                var loc = new SourceLocation(FilePath: pe.RelativeFilePath, LineNumber: pe.LineNumber);
                if (batchFactIds.Add(procId))
                {
                    batch.Add((new Fact(procId, EntityType.Procedure, pe.ProcedureName, pe.ProcedureName, FactKind.Extracted, Confidence.Inferred, loc, "CallChainResolver", _runVersion, string.Empty), null));
                }
                var key = $"{callers[0].Value}->{procId.Value}:ExecutesProcedure";
                if (!seenRelKeys.Add(key)) continue;
                resolvedRels.Add(new Relationship(
                    callers[0], procId, "ExecutesProcedure", null, FactKind.Extracted, Confidence.Confirmed,
                    "CallChainResolver", _runVersion, string.Empty, loc));
            }
        }
        foreach (var pt in resolvedGraph.ProcedureTableEdges)
        {
            var procId = EntityIdGenerator.Compute(EntityType.Procedure, pt.ProcedureName);
            var tblId = EntityIdGenerator.Compute(EntityType.Table, pt.TableName);
            var loc = new SourceLocation(FilePath: pt.RelativeFilePath, LineNumber: pt.LineNumber);
            if (batchFactIds.Add(procId))
            {
                batch.Add((new Fact(procId, EntityType.Procedure, pt.ProcedureName, pt.ProcedureName, FactKind.Extracted, Confidence.Inferred, loc, "CallChainResolver", _runVersion, string.Empty), null));
            }
            if (batchFactIds.Add(tblId))
            {
                batch.Add((new Fact(tblId, EntityType.Table, pt.TableName, pt.TableName, FactKind.Extracted, Confidence.Inferred, loc, "CallChainResolver", _runVersion, string.Empty), null));
            }
            var key = $"{procId.Value}->{tblId.Value}:TouchesTable";
            if (!seenRelKeys.Add(key)) continue;
            resolvedRels.Add(new Relationship(
                procId, tblId, "TouchesTable", null, FactKind.Extracted, Confidence.Confirmed,
                "CallChainResolver", _runVersion, string.Empty, loc));
        }
        if (resolvedRels.Count > 0 && batch.Count > 0)
        {
            var last = batch[^1];
            batch[^1] = (last.Fact, (last.Relationships ?? Array.Empty<Relationship>()).Concat(resolvedRels).ToArray());
        }

        if (Directory.Exists(projDir))
        {
            var jsTsFiles = Directory.EnumerateFiles(projDir, "*.*", SearchOption.AllDirectories)
                .Where(f => (f.EndsWith(".js", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".ts", StringComparison.OrdinalIgnoreCase))
                    && !f.EndsWith(".min.js", StringComparison.OrdinalIgnoreCase)
                    && !f.Contains($"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.Ordinal);
            foreach (var jsFile in jsTsFiles)
            {
                var relJs = Path.GetRelativePath(_sourceRoot, jsFile).Replace('\\', '/');
                var jsText = await File.ReadAllTextAsync(jsFile, cancellationToken).ConfigureAwait(false);
                foreach (var ep in JsTsExtractor.Extract(relJs, jsText))
                {
                    var jsKey = $"{projectName}:js:{ep.RelativeFilePath}:{ep.LineNumber}:{ep.Kind}:{ep.Target}";
                    var jsId = EntityIdGenerator.Compute(EntityType.Integration, jsKey);
                    var jsLoc = new SourceLocation(FilePath: ep.RelativeFilePath, LineNumber: ep.LineNumber);
                    batch.Add((new Fact(
                        jsId, EntityType.Integration, jsKey, $"{ep.Kind}:{ep.Target}",
                        FactKind.Extracted, Confidence.Confirmed, jsLoc, "JsTsExtractor", _runVersion, string.Empty,
                        JsonSerializer.Serialize(ep, JsonOptions)), null));
                }
            }
        }

        await _factStore.SaveBatchAsync(batch, cancellationToken).ConfigureAwait(false);
        return new WorkUnitResult(unitKey, WorkStatus.Done);
    }
}
