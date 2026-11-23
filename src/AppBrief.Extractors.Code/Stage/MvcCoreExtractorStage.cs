using System.Text.Json;
using System.Xml;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Security;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Code.Parsing;

namespace AppBrief.Extractors.Code.Stage;

/// <summary>
/// Pipeline stage L1 that extracts ASP.NET MVC and ASP.NET Core controllers, actions, routes, areas,
/// Razor views, models, filters, dependency injection registrations, and middleware pipeline (FR-COD-05).
/// </summary>
public sealed class MvcCoreExtractorStage : IWorkUnitStage
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public const string StageName = "extractors.code.mvccore";
    public string Name => StageName;
    public PipelineLayer Layer => PipelineLayer.L1FactExtraction;

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger _coverageLedger;
    private readonly string _sourceRoot;
    private readonly string _runVersion;

    public MvcCoreExtractorStage(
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
            units.Add($"mvc-project:{fact.Name}");
        }

        if (units.Count == 0)
        {
            // Discover folders with .csproj
            foreach (var projFile in Directory.EnumerateFiles(_sourceRoot, "*.csproj", SearchOption.AllDirectories))
            {
                var projName = Path.GetFileNameWithoutExtension(projFile);
                units.Add($"mvc-project:{projName}");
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
        var projectName = unitKey.StartsWith("mvc-project:", StringComparison.Ordinal)
            ? unitKey["mvc-project:".Length..]
            : unitKey;

        // Discover project folder
        string projectDir = Path.Combine(_sourceRoot, projectName);
        if (!Directory.Exists(projectDir))
        {
            return new WorkUnitResult(unitKey, WorkStatus.Done);
        }

        var relativeProjectPath = Path.GetRelativePath(_sourceRoot, projectDir).Replace('\\', '/');

        var csFiles = Directory.EnumerateFiles(projectDir, "*.cs", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

        var cshtmlFiles = Directory.EnumerateFiles(projectDir, "*.cshtml", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

        MvcExtractionResult result;
        try
        {
            result = MvcCoreExtractor.Extract(
                projectDir,
                relativeProjectPath,
                projectName,
                csFiles,
                cshtmlFiles,
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // FR-COD-01: failure isolation
            await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                relativeProjectPath,
                "Project",
                CoverageItemStatus.Skipped,
                $"Extraction failed and was skipped: {ex.Message}"), cancellationToken).ConfigureAwait(false);

            return new WorkUnitResult(unitKey, WorkStatus.Done);
        }

        var batch = new List<(Fact Fact, IEnumerable<Relationship>? Relationships)>();

        // 1. Controllers
        foreach (var ctrl in result.Controllers)
        {
            var naturalKey = $"{ctrl.OwningProject}:{ctrl.Name}";
            var ctrlId = EntityIdGenerator.Compute(EntityType.Type, naturalKey);
            var loc = new SourceLocation(FilePath: ctrl.RelativeFilePath, LineNumber: ctrl.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                ctrl.Name,
                ctrl.Area,
                ctrl.RoutePrefix,
                File = ctrl.RelativeFilePath,
                Line = ctrl.LineNumber
            }, JsonOptions);

            var fact = new Fact(
                ctrlId,
                EntityType.Type,
                naturalKey,
                ctrl.Name,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "RoslynMvc",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        // 2. Actions & Routes
        foreach (var act in result.Actions)
        {
            var actionKey = $"{act.ControllerName}.{act.ActionName}({act.HttpVerb})";
            var actionId = EntityIdGenerator.Compute(EntityType.Member, $"{act.ControllerName}:{actionKey}");
            var loc = new SourceLocation(FilePath: act.RelativeFilePath, LineNumber: act.LineNumber);

            var displayData = JsonSerializer.Serialize(new
            {
                Action = act.ActionName,
                Controller = act.ControllerName,
                HttpVerb = act.HttpVerb,
                act.Route,
                act.Roles,
                Line = act.LineNumber,
                File = act.RelativeFilePath,
                act.ReturnType,
                act.ParameterTypes
            }, JsonOptions);

            var actionFact = new Fact(
                actionId,
                EntityType.Member,
                actionKey,
                act.ActionName,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "RoslynMvc",
                _runVersion,
                SourceHash: "",
                displayData);

            // Also emit Route entity
            var routeKey = $"{act.HttpVerb}:{act.Route}";
            var routeId = EntityIdGenerator.Compute(EntityType.Route, routeKey);
            var routeDisplay = JsonSerializer.Serialize(new
            {
                act.Route,
                Verb = act.HttpVerb,
                Controller = act.ControllerName,
                Action = act.ActionName,
                Line = act.LineNumber
            }, JsonOptions);

            var routeFact = new Fact(
                routeId,
                EntityType.Route,
                routeKey,
                act.Route,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "RoslynMvc",
                _runVersion,
                SourceHash: "",
                routeDisplay);

            var rels = new List<Relationship>
            {
                new(actionId, routeId, "ExposesRoute", null, FactKind.Extracted, Confidence.Confirmed, "RoslynMvc", _runVersion, "", loc)
            };

            if (act.ControllerName != "MinimalApi")
            {
                var ctrlId = EntityIdGenerator.Compute(EntityType.Type, $"{projectName}:{act.ControllerName}");
                rels.Add(new(actionId, ctrlId, "BelongsTo", null, FactKind.Extracted, Confidence.Confirmed, "RoslynMvc", _runVersion, "", loc));
            }

            batch.Add((routeFact, null));
            batch.Add((actionFact, rels));
        }

        // 3. Razor Views & Pages
        foreach (var v in result.RazorViews)
        {
            var pageId = EntityIdGenerator.Compute(EntityType.Page, v.RelativePath);
            var loc = new SourceLocation(FilePath: v.RelativePath);
            var displayData = JsonSerializer.Serialize(new
            {
                Path = v.RelativePath,
                ModelType = v.ModelType,
                Layout = v.Layout,
                v.ViewType
            }, JsonOptions);

            var fact = new Fact(
                pageId,
                EntityType.Page,
                v.RelativePath,
                Path.GetFileName(v.RelativePath),
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "RazorViewScanner",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        foreach (var p in result.RazorPages)
        {
            var pageId = EntityIdGenerator.Compute(EntityType.Page, p.RelativePath);
            var loc = new SourceLocation(FilePath: p.RelativePath);
            var displayData = JsonSerializer.Serialize(new
            {
                File = p.RelativePath,
                p.ModelClass,
                p.Route
            }, JsonOptions);

            var fact = new Fact(
                pageId,
                EntityType.Page,
                p.RelativePath,
                Path.GetFileName(p.RelativePath),
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "RazorPageScanner",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        // 4. View Links
        foreach (var vl in result.ViewLinks)
        {
            var linkKey = $"{vl.RelativeFilePath}->{vl.Controller}/{vl.Action}";
            var linkId = EntityIdGenerator.Compute(EntityType.Route, linkKey);
            var loc = new SourceLocation(FilePath: vl.RelativeFilePath, LineNumber: vl.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                File = vl.RelativeFilePath,
                vl.Action,
                vl.Controller,
                vl.LineNumber,
                vl.IsBroken
            }, JsonOptions);

            var linkFact = new Fact(
                linkId,
                EntityType.Route,
                linkKey,
                $"{vl.Controller}/{vl.Action}",
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "RazorViewLinker",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((linkFact, null));

            if (vl.IsBroken)
            {
                await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                    $"{vl.RelativeFilePath}:{vl.LineNumber}",
                    "ViewActionLink",
                    CoverageItemStatus.Unresolved,
                    $"Action '{vl.Action}' on controller '{vl.Controller}' referenced in view does not exist."), cancellationToken).ConfigureAwait(false);
            }
        }

        // 5. DI Registrations
        foreach (var di in result.DiRegistrations)
        {
            var naturalKey = $"{di.RelativeFilePath}:{di.LineNumber}:{di.ServiceType}->{di.ImplementationType}";
            var diId = EntityIdGenerator.Compute(EntityType.ConfigurationSetting, naturalKey);
            var loc = new SourceLocation(FilePath: di.RelativeFilePath, LineNumber: di.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                di.ServiceType,
                di.ImplementationType,
                di.Lifetime,
                di.Pattern,
                File = di.RelativeFilePath,
                Line = di.LineNumber
            }, JsonOptions);

            var fact = new Fact(
                diId,
                EntityType.ConfigurationSetting,
                naturalKey,
                di.ServiceType,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "RoslynDi",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        // 6. Middleware pipeline
        foreach (var mw in result.PipelineMiddlewares)
        {
            var naturalKey = $"{mw.RelativeFilePath}:{mw.Order}:{mw.MiddlewareName}";
            var mwId = EntityIdGenerator.Compute(EntityType.ConfigurationSetting, naturalKey);
            var loc = new SourceLocation(FilePath: mw.RelativeFilePath, LineNumber: mw.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                Middleware = mw.MiddlewareName,
                mw.Order,
                Line = mw.LineNumber,
                File = mw.RelativeFilePath
            }, JsonOptions);

            var fact = new Fact(
                mwId,
                EntityType.ConfigurationSetting,
                naturalKey,
                mw.MiddlewareName,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "RoslynMiddleware",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        // 7. Filters
        foreach (var flt in result.Filters)
        {
            var naturalKey = $"{flt.RelativeFilePath}:{flt.LineNumber}:{flt.FilterName}";
            var fltId = EntityIdGenerator.Compute(EntityType.ConfigurationSetting, naturalKey);
            var loc = new SourceLocation(FilePath: flt.RelativeFilePath, LineNumber: flt.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                flt.FilterName,
                flt.Scope,
                File = flt.RelativeFilePath,
                Line = flt.LineNumber
            }, JsonOptions);

            var fact = new Fact(
                fltId,
                EntityType.ConfigurationSetting,
                naturalKey,
                flt.FilterName,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "RoslynFilter",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        // Save batch
        await _factStore.SaveBatchAsync(batch, cancellationToken).ConfigureAwait(false);

        return new WorkUnitResult(unitKey, WorkStatus.Done);
    }
}
