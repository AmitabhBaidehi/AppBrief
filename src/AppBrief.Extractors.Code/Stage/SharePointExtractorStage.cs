using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Security;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Code.Parsing;

namespace AppBrief.Extractors.Code.Stage;

/// <summary>
/// Pipeline stage for extracting SharePoint 2016 artifacts into the Fact Store (FR-COD-07).
/// Operates per project work unit ("sharepoint-project:<projectName>").
/// </summary>
public sealed class SharePointExtractorStage : IWorkUnitStage
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public const string StageName = "extractors.code.sharepoint";
    public string Name => StageName;
    public PipelineLayer Layer => PipelineLayer.L1FactExtraction;

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger _coverageLedger;
    private readonly string _sourceRoot;
    private readonly string _runVersion;

    public SharePointExtractorStage(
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
            units.Add($"sharepoint-project:{fact.Name}");
        }

        if (units.Count == 0)
        {
            foreach (var projFile in Directory.EnumerateFiles(_sourceRoot, "*.csproj", SearchOption.AllDirectories))
            {
                var projName = Path.GetFileNameWithoutExtension(projFile);
                units.Add($"sharepoint-project:{projName}");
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
        cancellationToken.ThrowIfCancellationRequested();
        var projectName = unitKey.StartsWith("sharepoint-project:", StringComparison.Ordinal)
            ? unitKey["sharepoint-project:".Length..]
            : unitKey;

        string projectDir = Path.Combine(_sourceRoot, projectName);
        if (!Directory.Exists(projectDir))
        {
            return new WorkUnitResult(unitKey, WorkStatus.Done);
        }

        var relativeProjectPath = Path.GetRelativePath(_sourceRoot, projectDir).Replace('\\', '/');
        var allFiles = Directory.EnumerateFiles(projectDir, "*.*", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

        // Check if project has any SharePoint files (.package, .feature, .webpart, etc.)
        bool hasSp = allFiles.Any(f => f.EndsWith(".package", StringComparison.OrdinalIgnoreCase) ||
                                       f.EndsWith(".feature", StringComparison.OrdinalIgnoreCase) ||
                                       f.EndsWith(".webpart", StringComparison.OrdinalIgnoreCase));
        if (!hasSp)
        {
            return new WorkUnitResult(unitKey, WorkStatus.Done);
        }

        SharePointExtractionResult result;
        try
        {
            result = SharePointExtractor.Extract(projectDir, relativeProjectPath, projectName, allFiles, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // FR-COD-01: failure isolation
            await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                relativeProjectPath,
                "Project",
                CoverageItemStatus.Skipped,
                $"SharePoint extraction error in {relativeProjectPath}: {ex.Message}"), cancellationToken).ConfigureAwait(false);

            return new WorkUnitResult(unitKey, WorkStatus.Failed);
        }

        var batch = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();

        // 1. Package
        Fact? packageFact = null;
        if (result.Package != null)
        {
            var p = result.Package;
            var naturalKey = $"sharepoint-package:{projectName}:{p.Name}";
            var pkgId = EntityIdGenerator.Compute(EntityType.Feature, naturalKey);
            var loc = new SourceLocation(FilePath: p.RelativeFilePath, LineNumber: p.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                p.Name,
                p.SolutionId,
                p.FeaturesCount,
                p.RelativeFilePath,
                p.LineNumber
            }, JsonOptions);

            packageFact = new Fact(
                pkgId,
                EntityType.Feature,
                naturalKey,
                p.Name,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "SharePointExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((packageFact, null));
        }

        // 2. Features
        foreach (var f in result.Features)
        {
            var naturalKey = $"sharepoint-feature:{projectName}:{f.Id}";
            var featId = EntityIdGenerator.Compute(EntityType.Feature, naturalKey);
            var loc = new SourceLocation(FilePath: f.RelativeFilePath, LineNumber: f.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                f.Id,
                f.Title,
                f.Scope,
                f.ReceiverClass,
                f.ElementManifests,
                f.RelativeFilePath,
                f.LineNumber
            }, JsonOptions);

            var featFact = new Fact(
                featId,
                EntityType.Feature,
                naturalKey,
                f.Title,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "SharePointExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((featFact, null));
        }

        // 3. Fields
        foreach (var fld in result.Fields)
        {
            var naturalKey = $"sharepoint-field:{projectName}:{fld.Id}";
            var fldId = EntityIdGenerator.Compute(EntityType.Column, naturalKey);
            var loc = new SourceLocation(FilePath: fld.RelativeFilePath, LineNumber: fld.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                fld.Id,
                fld.Name,
                fld.Type,
                fld.Group,
                fld.RelativeFilePath,
                fld.LineNumber
            }, JsonOptions);

            var fldFact = new Fact(
                fldId,
                EntityType.Column,
                naturalKey,
                fld.Name,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "SharePointExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fldFact, null));
        }

        // 4. ContentTypes
        foreach (var ct in result.ContentTypes)
        {
            var naturalKey = $"sharepoint-contenttype:{projectName}:{ct.Id}";
            var ctId = EntityIdGenerator.Compute(EntityType.Type, naturalKey);
            var loc = new SourceLocation(FilePath: ct.RelativeFilePath, LineNumber: ct.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                ct.Id,
                ct.Name,
                ct.Group,
                ct.FieldsCount,
                ct.RelativeFilePath,
                ct.LineNumber
            }, JsonOptions);

            var ctFact = new Fact(
                ctId,
                EntityType.Type,
                naturalKey,
                ct.Name,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "SharePointExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((ctFact, null));
        }

        // 5. ListTemplates
        foreach (var lt in result.ListTemplates)
        {
            var naturalKey = $"sharepoint-listtemplate:{projectName}:{lt.Name}";
            var ltId = EntityIdGenerator.Compute(EntityType.Table, naturalKey);
            var loc = new SourceLocation(FilePath: lt.RelativeFilePath, LineNumber: lt.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                lt.Name,
                lt.DisplayName,
                lt.Type,
                lt.RelativeFilePath,
                lt.LineNumber
            }, JsonOptions);

            var ltFact = new Fact(
                ltId,
                EntityType.Table,
                naturalKey,
                lt.Name,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "SharePointExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((ltFact, null));
        }

        // 6. ListInstances
        foreach (var li in result.ListInstances)
        {
            var naturalKey = $"sharepoint-listinstance:{projectName}:{li.ListPath}";
            var liId = EntityIdGenerator.Compute(EntityType.Table, naturalKey);
            var loc = new SourceLocation(FilePath: li.RelativeFilePath, LineNumber: li.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                li.Title,
                Url = li.ListPath,
                li.TemplateType,
                li.RelativeFilePath,
                li.LineNumber
            }, JsonOptions);

            var liFact = new Fact(
                liId,
                EntityType.Table,
                naturalKey,
                li.Title,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "SharePointExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((liFact, null));
        }

        // 7. CustomActions
        foreach (var ca in result.CustomActions)
        {
            var naturalKey = $"sharepoint-customaction:{projectName}:{ca.Id}";
            var caId = EntityIdGenerator.Compute(EntityType.Integration, naturalKey);
            var loc = new SourceLocation(FilePath: ca.RelativeFilePath, LineNumber: ca.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                ca.Id,
                ca.Location,
                ca.RegistrationType,
                ca.RegistrationId,
                ca.RelativeFilePath,
                ca.LineNumber
            }, JsonOptions);

            var caFact = new Fact(
                caId,
                EntityType.Integration,
                naturalKey,
                ca.Id,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "SharePointExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((caFact, null));
        }

        // 8. Receivers
        foreach (var r in result.Receivers)
        {
            var naturalKey = $"sharepoint-receiver:{projectName}:{r.Name}";
            var rId = EntityIdGenerator.Compute(EntityType.Member, naturalKey);
            var loc = new SourceLocation(FilePath: r.RelativeFilePath, LineNumber: r.LineNumber);
            var confidence = r.IsResolved ? Confidence.Confirmed : Confidence.Inferred;
            var displayData = JsonSerializer.Serialize(new
            {
                r.Name,
                r.Type,
                r.Class,
                r.Assembly,
                r.IsResolved,
                r.RelativeFilePath,
                r.LineNumber
            }, JsonOptions);

            var rFact = new Fact(
                rId,
                EntityType.Member,
                naturalKey,
                r.Name,
                FactKind.Extracted,
                confidence,
                loc,
                ExtractionMethod: "SharePointExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((rFact, null));

            if (!r.IsResolved)
            {
                await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                    r.Name,
                    "SharePointReceiver",
                    CoverageItemStatus.Unresolved,
                    $"Event receiver class '{r.Class}' not found in project sources.",
                    rId), cancellationToken).ConfigureAwait(false);
            }
        }

        // 9. TimerJobs
        foreach (var j in result.TimerJobs)
        {
            var naturalKey = $"sharepoint-job:{projectName}:{j.Class}";
            var jId = EntityIdGenerator.Compute(EntityType.Type, naturalKey);
            var loc = new SourceLocation(FilePath: j.RelativeFilePath, LineNumber: j.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                j.Name,
                j.Class,
                j.JobNameConstant,
                j.RelativeFilePath,
                j.LineNumber
            }, JsonOptions);

            var jFact = new Fact(
                jId,
                EntityType.Type,
                naturalKey,
                j.Name,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "SharePointExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((jFact, null));
        }

        // 10. WebParts
        foreach (var wp in result.WebParts)
        {
            var naturalKey = $"sharepoint-webpart:{projectName}:{wp.Name}";
            var wpId = EntityIdGenerator.Compute(EntityType.Control, naturalKey);
            var loc = new SourceLocation(FilePath: wp.RelativeFilePath, LineNumber: wp.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                wp.Name,
                wp.Title,
                wp.Class,
                wp.RelativeFilePath,
                wp.LineNumber
            }, JsonOptions);

            var wpFact = new Fact(
                wpId,
                EntityType.Control,
                naturalKey,
                wp.Name,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "SharePointExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((wpFact, null));
        }

        // 11. ApplicationPages
        foreach (var ap in result.ApplicationPages)
        {
            var naturalKey = $"sharepoint-apppage:{projectName}:{ap.PagePath}";
            var apId = EntityIdGenerator.Compute(EntityType.Page, naturalKey);
            var loc = new SourceLocation(FilePath: ap.RelativeFilePath, LineNumber: ap.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                Url = ap.PagePath,
                ap.Class,
                ap.RelativeFilePath,
                ap.LineNumber
            }, JsonOptions);

            var apFact = new Fact(
                apId,
                EntityType.Page,
                naturalKey,
                ap.PagePath,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "SharePointExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((apFact, null));
        }

        // 12. Edge cases -> Coverage ledger as unsupported / skipped
        foreach (var ec in result.EdgeCases)
        {
            await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                ec,
                "SharePointEdgeCase",
                CoverageItemStatus.Unsupported,
                $"SharePoint edge case or unparsed element: {ec}"), cancellationToken).ConfigureAwait(false);
        }

        await _factStore.SaveBatchAsync(batch, cancellationToken).ConfigureAwait(false);
        return new WorkUnitResult(unitKey, WorkStatus.Done);
    }
}
