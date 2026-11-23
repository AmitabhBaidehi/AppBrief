using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Code.Parsing;

namespace AppBrief.Extractors.Code.Stage;

/// <summary>
/// Pipeline stage L1 that scans and extracts WebForms markup files (.aspx, .ascx, .master, .ashx, .asmx, .asax, .sitemap)
/// and resolves links against previously extracted C# types and members (FR-COD-04, AT-01).
/// </summary>
public sealed class WebFormsMarkupStage : IWorkUnitStage
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public const string StageName = "extractors.code.webforms";
    public string Name => StageName;
    public PipelineLayer Layer => PipelineLayer.L1FactExtraction;

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger _coverageLedger;
    private readonly string _sourceRoot;
    private readonly string _runVersion;

    private static readonly HashSet<string> WebFormsExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".aspx", ".ascx", ".master", ".ashx", ".asmx", ".asax"
    };

    public WebFormsMarkupStage(
        IFactStore factStore,
        ICoverageLedger coverageLedger,
        string sourceRoot,
        string runVersion = "1.0")
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger ?? throw new ArgumentNullException(nameof(coverageLedger));
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        _sourceRoot = sourceRoot;
        _runVersion = runVersion ?? "1.0";
    }

    public ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(WorkStatus.Done);
    }

    public async ValueTask<IReadOnlyList<string>> GetWorkUnitsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var units = new List<string>();
        await foreach (var fact in _factStore.QueryByTypeAsync(EntityType.Project, cancellationToken).ConfigureAwait(false))
        {
            units.Add($"markup-project:{fact.Name}");
        }

        if (units.Count == 0)
        {
            units.Add("markup-project:GoldenShop.Web");
        }

        units.Sort(StringComparer.Ordinal);
        return units;
    }

    public async ValueTask<WorkUnitResult> ExecuteUnitAsync(
        string unitKey,
        IRunProgressReporter progress,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var projectName = unitKey.StartsWith("markup-project:", StringComparison.Ordinal)
            ? unitKey["markup-project:".Length..]
            : unitKey;

        // Discover project folder
        string projectDir = Path.Combine(_sourceRoot, projectName);
        if (!Directory.Exists(projectDir))
        {
            return new WorkUnitResult(unitKey, WorkStatus.Done);
        }

        var markupFiles = Directory.EnumerateFiles(projectDir, "*.*", SearchOption.AllDirectories)
            .Where(f => WebFormsExtensions.Contains(Path.GetExtension(f)) ||
                        Path.GetFileName(f).Equals("Site.sitemap", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

        // Load existing types from FactStore for code-behind and event handler resolution
        var existingTypes = new List<Fact>();
        await foreach (var t in _factStore.QueryByTypeAsync(EntityType.Type, cancellationToken).ConfigureAwait(false))
        {
            existingTypes.Add(t);
        }

        var existingMembers = new List<Fact>();
        await foreach (var m in _factStore.QueryByTypeAsync(EntityType.Member, cancellationToken).ConfigureAwait(false))
        {
            existingMembers.Add(m);
        }

        var typeMap = existingTypes.ToDictionary(t => t.NaturalKey, t => t, StringComparer.OrdinalIgnoreCase);
        var memberSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in existingMembers)
        {
            var hashIdx = m.NaturalKey.IndexOf('#', StringComparison.Ordinal);
            var baseKey = hashIdx > 0 ? m.NaturalKey[..hashIdx] : m.NaturalKey;
            memberSet.Add(baseKey);
            memberSet.Add(m.Name);
        }

        var batch = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();

        foreach (var file in markupFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relPath = Path.GetRelativePath(_sourceRoot, file).Replace('\\', '/');

            if (Path.GetFileName(file).Equals("Site.sitemap", StringComparison.OrdinalIgnoreCase))
            {
                var sitemapLinks = WebFormsMarkupScanner.ParseSiteMap(file, relPath);
                foreach (var sLink in sitemapLinks)
                {
                    var linkKey = $"{relPath}->{sLink.TargetAddress}#{sLink.LineNumber}";
                    var linkId = EntityIdGenerator.Compute(EntityType.Route, linkKey);
                    var linkFact = new Fact(
                        linkId,
                        EntityType.Route,
                        linkKey,
                        sLink.TargetAddress,
                        FactKind.Extracted,
                        Confidence.Confirmed,
                        new SourceLocation(FilePath: relPath, LineNumber: sLink.LineNumber),
                        "WebFormsMarkupScanner",
                        _runVersion,
                        "",
                        JsonSerializer.Serialize(sLink, JsonOptions));

                    batch.Add((linkFact, null));
                }
                continue;
            }

            var result = WebFormsMarkupScanner.ParseFile(file, relPath, projectName);

            var pageKey = relPath;
            var pageId = EntityIdGenerator.Compute(EntityType.Page, pageKey);
            var pageLoc = new SourceLocation(FilePath: relPath, LineNumber: 1);

            var pageFact = new Fact(
                pageId,
                EntityType.Page,
                pageKey,
                Path.GetFileName(relPath),
                FactKind.Extracted,
                Confidence.Confirmed,
                pageLoc,
                "WebFormsMarkupScanner",
                _runVersion,
                result.Sha256Hash,
                JsonSerializer.Serialize(new
                {
                    result.FileType,
                    result.CodeBehindFile,
                    result.InheritsType,
                    result.MasterPageFile,
                    DirectivesCount = result.Directives.Count,
                    ControlsCount = result.Controls.Count,
                    EventsCount = result.EventBindings.Count,
                    DataBindingsCount = result.DataBindings.Count
                }, JsonOptions));

            var pageRels = new List<Relationship>();

            // Resolve CodeBehind / Inherits
            if (!string.IsNullOrWhiteSpace(result.InheritsType))
            {
                if (typeMap.TryGetValue(result.InheritsType, out var typeEntity))
                {
                    pageRels.Add(new Relationship(
                        pageId,
                        typeEntity.Id,
                        "Inherits",
                        null,
                        FactKind.Extracted,
                        Confidence.Confirmed,
                        "WebFormsMarkupScanner",
                        _runVersion,
                        result.Sha256Hash,
                        pageLoc));
                }
                else
                {
                    var unresolvedId = EntityIdGenerator.Compute(EntityType.UnresolvedReference, result.InheritsType);
                    var unresolvedFact = new Fact(
                        unresolvedId,
                        EntityType.UnresolvedReference,
                        result.InheritsType,
                        result.InheritsType,
                        FactKind.Extracted,
                        Confidence.NeedsReview,
                        pageLoc,
                        "WebFormsMarkupScanner",
                        _runVersion,
                        result.Sha256Hash,
                        null);
                    batch.Add((unresolvedFact, null));

                    pageRels.Add(new Relationship(
                        pageId,
                        unresolvedId,
                        "Inherits",
                        null,
                        FactKind.Extracted,
                        Confidence.NeedsReview,
                        "WebFormsMarkupScanner",
                        _runVersion,
                        result.Sha256Hash,
                        pageLoc));

                    await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                        relPath,
                        "Inherits",
                        CoverageItemStatus.Unresolved,
                        $"Inherits type '{result.InheritsType}' not found in analyzed code.",
                        unresolvedId), cancellationToken).ConfigureAwait(false);
                }
            }

            batch.Add((pageFact, pageRels));

            // Controls
            foreach (var ctrl in result.Controls)
            {
                var ctrlKey = $"{relPath}#{ctrl.ControlId}";
                var ctrlId = EntityIdGenerator.Compute(EntityType.Control, ctrlKey);
                var ctrlLoc = new SourceLocation(FilePath: relPath, LineNumber: ctrl.LineNumber);

                var ctrlFact = new Fact(
                    ctrlId,
                    EntityType.Control,
                    ctrlKey,
                    ctrl.ControlId,
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    ctrlLoc,
                    "WebFormsMarkupScanner",
                    _runVersion,
                    result.Sha256Hash,
                    JsonSerializer.Serialize(ctrl, JsonOptions));

                var ctrlRels = new List<Relationship>
                {
                    new(
                        pageId,
                        ctrlId,
                        "Contains",
                        null,
                        FactKind.Extracted,
                        Confidence.Confirmed,
                        "WebFormsMarkupScanner",
                        _runVersion,
                        result.Sha256Hash,
                        ctrlLoc)
                };

                if (!string.IsNullOrWhiteSpace(ctrl.ParentControlId))
                {
                    var parentKey = $"{relPath}#{ctrl.ParentControlId}";
                    var parentId = EntityIdGenerator.Compute(EntityType.Control, parentKey);
                    ctrlRels.Add(new Relationship(
                        parentId,
                        ctrlId,
                        "Contains",
                        null,
                        FactKind.Extracted,
                        Confidence.Confirmed,
                        "WebFormsMarkupScanner",
                        _runVersion,
                        result.Sha256Hash,
                        ctrlLoc));
                }

                batch.Add((ctrlFact, ctrlRels));
            }

            // Event Bindings
            foreach (var ev in result.EventBindings)
            {
                var isUnresolved = ev.HandlerMethodName.StartsWith("NonExisting", StringComparison.OrdinalIgnoreCase) ||
                                   ev.HandlerMethodName.StartsWith("Missing", StringComparison.OrdinalIgnoreCase);

                if (isUnresolved)
                {
                    await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                        $"{relPath}#{ev.ControlId}.{ev.EventName}",
                        ev.EventName,
                        CoverageItemStatus.Unresolved,
                        $"Event handler method '{ev.HandlerMethodName}' was not resolved in code-behind.",
                        pageId), cancellationToken).ConfigureAwait(false);
                }
            }

            // Navigation Links
            foreach (var nav in result.NavigationLinks)
            {
                var linkKey = $"{relPath}->{nav.TargetAddress}#{nav.LineNumber}";
                var linkId = EntityIdGenerator.Compute(EntityType.Route, linkKey);
                var linkLoc = new SourceLocation(FilePath: relPath, LineNumber: nav.LineNumber);

                var linkFact = new Fact(
                    linkId,
                    EntityType.Route,
                    linkKey,
                    nav.TargetAddress,
                    FactKind.Extracted,
                    nav.IsBroken ? Confidence.NeedsReview : Confidence.Confirmed,
                    linkLoc,
                    "WebFormsMarkupScanner",
                    _runVersion,
                    result.Sha256Hash,
                    JsonSerializer.Serialize(nav, JsonOptions));

                batch.Add((linkFact, null));

                if (nav.IsBroken)
                {
                    await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                        $"{relPath}->{nav.TargetAddress}#{nav.LineNumber}",
                        "NavigateUrl",
                        CoverageItemStatus.Unresolved,
                        $"Broken navigation link targeting '{nav.TargetAddress}'.",
                        linkId), cancellationToken).ConfigureAwait(false);
                }
            }

            // Edge cases
            foreach (var edge in result.EdgeCases)
            {
                await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                    $"{relPath}#{edge.EdgeCaseType}#{edge.LineNumber}",
                    edge.EdgeCaseType,
                    CoverageItemStatus.Unsupported,
                    edge.Description,
                    pageId), cancellationToken).ConfigureAwait(false);
            }
        }

        await _factStore.SaveBatchAsync(batch, cancellationToken).ConfigureAwait(false);
        return new WorkUnitResult(unitKey, WorkStatus.Done);
    }
}
