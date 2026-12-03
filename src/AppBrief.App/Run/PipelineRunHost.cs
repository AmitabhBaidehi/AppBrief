using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Net.Http;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Contracts.Workspace;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Security;
using AppBrief.App.Services;
using AppBrief.Core.Providers;
using AppBrief.Documents.Stages;
using AppBrief.Extractors.Code.Stage;
using AppBrief.Extractors.Database.Catalog;
using AppBrief.Extractors.Database.Stage;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;

namespace AppBrief.App.Run;

/// <summary>
/// Builds plans from the existing stages and runs them through <see cref="PipelineEngine"/>.
/// Resume after a cancel needs the engine run-state store, which is not wired yet (FR-PRG-06 partial).
/// </summary>
public sealed class PipelineRunHost : IRunHost, IDisposable
{
    /// <summary>Plan step that writes the documents.</summary>
    public const string DocumentsStepId = "documents.write";

    private readonly IWorkspaceService _workspace;
    private readonly ISecureSecretStore? _secureSecretStore;
    private readonly AppBrief.Core.Extensions.AnalyzerExtensionHost? _extensionHost;
    private readonly IDiagramArtifactService? _diagramArtifacts;
    private readonly ModelHealthStore? _modelHealthStore;
    private readonly Func<ProviderProfile, ProjectProcessingPolicy?, ProviderRuntime>? _providerRuntimeFactory;
    private readonly SemaphoreSlim _initLock = new(1, 1);

    private RunRequest? _request;
    private RunPlan? _lastPlan;
    private IReadOnlyList<IPipelineStage>? _lastStages;
    private SqliteFactStore? _factStore;
    private SqliteCoverageLedger? _coverageLedger;
    private SqliteEntityCoverageLedger? _entityCoverage;
    private SqliteRunStateStore? _runStateStore;
    private HttpClient? _providerHttpClient;
    private IDocumentArtifactSink? _sink;
    private IRunProgressReporter? _activeReporter;
    private string? _cachedSourceRoot;
    private CodeStageSelection? _cachedCodeStages;
    private bool _skipExtractionForPlan;
    private bool _disposed;

    /// <summary>
    /// Initializes the host.
    /// </summary>
    /// <param name="workspace">Workspace service.</param>
    public PipelineRunHost(
        IWorkspaceService workspace,
        IDiagramArtifactService? diagramArtifacts = null,
        Func<ProviderProfile, ProjectProcessingPolicy?, ProviderRuntime>? providerRuntimeFactory = null,
        ISecureSecretStore? secureSecretStore = null,
        AppBrief.Core.Extensions.AnalyzerExtensionHost? extensionHost = null,
        ModelHealthStore? modelHealthStore = null)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        _secureSecretStore = secureSecretStore;
        _diagramArtifacts = diagramArtifacts;
        _modelHealthStore = modelHealthStore;
        _providerRuntimeFactory = providerRuntimeFactory;
        _extensionHost = extensionHost;
    }

    /// <summary>Gets what the document stage did in the last run.</summary>
    public DocumentStageOutcome? LastDocumentOutcome { get; private set; }

    /// <summary>
    /// Attaches the receiver that publishes each document as soon as it is ready (FR-PRG-05).
    /// </summary>
    /// <param name="sink">Receiver, usually the live run view model.</param>
    public void AttachArtifactSink(IDocumentArtifactSink sink)
    {
        _sink = sink ?? throw new ArgumentNullException(nameof(sink));
    }

    /// <inheritdoc />
    public bool CanResume => _runStateStore is not null && _lastPlan is not null && _lastStages is not null;

    /// <inheritdoc />
    public RunPlan CreatePlan(RunRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        _request = request;
        _cachedSourceRoot = null;
        _cachedCodeStages = null;
        _skipExtractionForPlan = request.SkipExtractionIfFactsExist && HasExistingExtractedFacts(request);
        var steps = new List<PlanStep>();

        if (!_skipExtractionForPlan && !string.IsNullOrWhiteSpace(request.SourceRoot))
        {
            var codeStages = GetCodeStages(request.SourceRoot);
            var csharpStepId = new StepId("code.csharp");
            steps.Add(new PlanStep(new StepId("code.inventory"), new StageId(CodeInventoryStage.StageName), PipelineLayer.L0Inventory, Array.Empty<StepId>()));
            steps.Add(new PlanStep(csharpStepId, new StageId(CSharpExtractorStage.StageName), PipelineLayer.L1FactExtraction, new[] { new StepId("code.inventory") }));
            if (codeStages.HasWebForms)
            {
                steps.Add(new PlanStep(new StepId("code.webforms"), new StageId(WebFormsMarkupStage.StageName), PipelineLayer.L1FactExtraction, new[] { csharpStepId }));
            }
            if (codeStages.HasMvcCore)
            {
                steps.Add(new PlanStep(new StepId("code.mvccore"), new StageId(MvcCoreExtractorStage.StageName), PipelineLayer.L1FactExtraction, new[] { csharpStepId }));
            }
            if (codeStages.HasSharePoint)
            {
                steps.Add(new PlanStep(new StepId("code.sharepoint"), new StageId(SharePointExtractorStage.StageName), PipelineLayer.L1FactExtraction, new[] { csharpStepId }));
            }
            if (codeStages.HasWebServices)
            {
                steps.Add(new PlanStep(new StepId("code.webservices"), new StageId(WebServicesExtractorStage.StageName), PipelineLayer.L1FactExtraction, new[] { csharpStepId }));
            }
        }

        if (!_skipExtractionForPlan && request.Database is not null)
        {
            steps.Add(new PlanStep(new StepId("db.catalog"), new StageId("extractors.database.catalog"), PipelineLayer.L1FactExtraction, Array.Empty<StepId>()));
            steps.Add(new PlanStep(new StepId("db.modules"), new StageId(DatabaseModuleParsingStage.StageName), PipelineLayer.L1FactExtraction, new[] { new StepId("db.catalog") }));
            steps.Add(new PlanStep(new StepId("db.subjectareas"), new StageId(DatabaseSubjectAreaStage.StageName), PipelineLayer.L2Analysis, new[] { new StepId("db.modules") }));
        }

        var projectSettings = _workspace.ReadProjectFile(request.WorkspaceRoot);
        if (!_skipExtractionForPlan && projectSettings.SuppliedDocuments is { Count: > 0 })
        {
            steps.Add(new PlanStep(new StepId("documents.supplied.parse"), new StageId(SuppliedDocumentParsingStage.StageName), PipelineLayer.L1FactExtraction, Array.Empty<StepId>()));
        }

        if (!_skipExtractionForPlan && steps.Count == 0)
        {
            throw new InvalidOperationException("There is nothing to analyse. What to do: add a source folder or a database on the Inputs screen.");
        }

        steps.Add(new PlanStep(
            new StepId(DocumentsStepId),
            new StageId(DocumentWritingStage.StageName),
            PipelineLayer.L3Writing,
            steps.Select(step => step.Id).ToList()));
        if (!_skipExtractionForPlan && _diagramArtifacts is not null && NeedsStandaloneDiagrams(request))
        {
            steps.Add(new PlanStep(
                new StepId("diagrams.write"),
                new StageId(DiagramWritingStage.StageName),
                PipelineLayer.L3Writing,
                steps.Where(s => s.Id.Value != DocumentsStepId).Select(s => s.Id).ToList()));
        }

        return RunPlanBuilder.Build(new RunId("run-" + Guid.NewGuid().ToString("N")), steps);
    }

    /// <inheritdoc />
    public async Task<RunExecutionResult> ExecuteAsync(RunPlan plan, IRunProgressReporter reporter, PipelinePauseTokenSource pauseToken, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var request = _request ?? throw new InvalidOperationException("No run request was prepared. What to do: start the analysis again from the Inputs screen.");
        await EnsureStoresAsync(request.WorkspaceRoot, cancellationToken).ConfigureAwait(false);

        var factStore = _factStore!;
        var ledger = _coverageLedger!;
        var stages = new List<IPipelineStage>();

        var skipExtraction = _skipExtractionForPlan;
        if (!skipExtraction && !string.IsNullOrWhiteSpace(request.SourceRoot))
        {
            var codeStages = GetCodeStages(request.SourceRoot);
            stages.Add(new CodeInventoryStage(factStore, ledger, request.SourceRoot));
            stages.Add(new CSharpExtractorStage(factStore, ledger, request.SourceRoot));
            if (codeStages.HasWebForms)
            {
                stages.Add(new WebFormsMarkupStage(factStore, ledger, request.SourceRoot));
            }
            if (codeStages.HasMvcCore)
            {
                stages.Add(new MvcCoreExtractorStage(factStore, ledger, request.SourceRoot));
            }
            if (codeStages.HasSharePoint)
            {
                stages.Add(new SharePointExtractorStage(factStore, ledger, request.SourceRoot));
            }
            if (codeStages.HasWebServices)
            {
                stages.Add(new WebServicesExtractorStage(factStore, ledger, request.SourceRoot));
            }
        }

        if (!skipExtraction && request.Database is not null)
        {
            var databaseName = string.IsNullOrWhiteSpace(request.DatabaseName) ? request.Database.Database : request.DatabaseName;
            stages.Add(new DatabaseCatalogExtractorStage(new SqlServerCatalogDataSource(request.Database), factStore, request.Database.Server, databaseName));
            stages.Add(new DatabaseModuleParsingStage(factStore, ledger, databaseName));
            stages.Add(new DatabaseSubjectAreaStage(factStore, databaseName));
        }

        var layout = _workspace.OpenWorkspace(request.WorkspaceRoot);
        var projectSettings = _workspace.ReadProjectFile(request.WorkspaceRoot);
        if (!skipExtraction && projectSettings.SuppliedDocuments is { Count: > 0 })
        {
            stages.Add(new SuppliedDocumentParsingStage(factStore, ledger, layout.RootDirectory, projectSettings.SuppliedDocuments));
        }
        var databaseForDocuments = request.Database is null
            ? null
            : string.IsNullOrWhiteSpace(request.DatabaseName) ? request.Database.Database : request.DatabaseName;

        var selectedAiDocument = request.SelectedDocumentIds is null
            || request.SelectedDocumentIds.Contains(10)
            || request.SelectedDocumentIds.Contains(11)
            || request.SelectedDocumentIds.Contains(12)
            || request.SelectedDocumentIds.Contains(16);
        var maxConcurrentAiProducers = 1;
        using var readCachedFactStore = new CachedReadOnlyFactStore(factStore);
        var producers = new List<IDocumentProducer>
        {
            new ExporterDocumentProducer(1, readCachedFactStore, ledger, request.ProjectName, null, TimeProvider.System, _entityCoverage),
            new ExporterDocumentProducer(2, readCachedFactStore, ledger, request.ProjectName, databaseForDocuments, TimeProvider.System, _entityCoverage, _diagramArtifacts),
            new ExporterDocumentProducer(3, readCachedFactStore, ledger, request.ProjectName, null, TimeProvider.System, _entityCoverage),
            new ExporterDocumentProducer(4, readCachedFactStore, ledger, request.ProjectName, null, TimeProvider.System, _entityCoverage),
            new ExporterDocumentProducer(5, readCachedFactStore, ledger, request.ProjectName, null, TimeProvider.System, _entityCoverage),
            new ExporterDocumentProducer(15, readCachedFactStore, ledger, request.ProjectName, null, TimeProvider.System, _entityCoverage)
        };
        foreach (var extraId in new[] { 6, 7, 8, 9, 13, 14 })
        {
            if (request.SelectedDocumentIds is null || request.SelectedDocumentIds.Contains(extraId))
            {
                producers.Add(new ExporterDocumentProducer(extraId, readCachedFactStore, ledger, request.ProjectName, null, TimeProvider.System, _entityCoverage));
            }
        }
            if (selectedAiDocument)
        {
            var profileFile = Path.Combine(AppContext.BaseDirectory, ProviderProfileCatalog.DefaultFileName);
            var catalog = ProviderProfileCatalog.Load(profileFile);
            var profileId = string.IsNullOrWhiteSpace(projectSettings.ProviderProfileId) ? "ollama" : projectSettings.ProviderProfileId;
            var userProfiles = new AppBrief.App.Services.UserProviderProfilesStore().Load();
            var profile = userProfiles.Profiles.FirstOrDefault(item => item.Id.Equals(profileId, StringComparison.OrdinalIgnoreCase))
                ?? catalog.Get(profileId);
            if (!string.Equals(profile.Id, "ollama", StringComparison.OrdinalIgnoreCase))
            {
                maxConcurrentAiProducers = 2;
            }
            ProviderRuntime runtime;
            var documentModelTag = ModelCatalogRules.NormalizeModelId(profile.Id, projectSettings.ProviderModelTag);
            if (_providerRuntimeFactory is not null)
            {
                runtime = _providerRuntimeFactory(profile, projectSettings.ProcessingPolicy);
            }
            else
            {
                _providerHttpClient ??= new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
                Func<ProviderProfile, string?> keyFor = p =>
                    _secureSecretStore is not null && _secureSecretStore.TryGet($"ai/{p.Id}", out var saved) && !string.IsNullOrWhiteSpace(saved)
                        ? saved.Trim()
                        : string.IsNullOrWhiteSpace(p.ApiKeyEnvVar) ? null : Environment.GetEnvironmentVariable(p.ApiKeyEnvVar)?.Trim();

                var effectivePolicy = projectSettings.ProcessingPolicy is { Mode: AppBrief.Contracts.Generation.ProcessingMode.CloudAllowed, CloudConsentRecordedAtUtc: not null } policy
                    ? policy with { Classification = DataClassification.Synthetic }
                    : projectSettings.ProcessingPolicy;

                var primaryModel = ModelCatalogRules.NormalizeModelId(profile.Id, FirstNonEmpty(projectSettings.ProviderModelTag, ModelTagFor(profile.Id, userProfiles.ModelTags), profile.ModelId));
                if (!string.IsNullOrWhiteSpace(primaryModel))
                {
                    profile = profile with { ModelId = primaryModel };
                }

                var primaryRuntime = ProviderAccessGate.Create(profile, effectivePolicy, _providerHttpClient, () => keyFor(profile));
                var providers = new Dictionary<string, ITextGenerationProvider>(StringComparer.OrdinalIgnoreCase)
                {
                    [profile.Id] = primaryRuntime.Provider
                };
                var order = new List<string> { profile.Id };
                var modelsByProvider = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    [profile.Id] = profile.ModelId
                };
                var allowCloud = effectivePolicy?.Mode == AppBrief.Contracts.Generation.ProcessingMode.CloudAllowed
                    && effectivePolicy?.CloudConsentRecordedAtUtc is not null;

                var disabledBuiltIns = new HashSet<string>(userProfiles.DisabledBuiltInIds, StringComparer.OrdinalIgnoreCase);
                var alternatives = ProviderFailoverPlan.Order(
                    profile,
                    catalog.Profiles.Concat(userProfiles.Profiles),
                    disabledBuiltIns,
                    userProfiles.ModelTags);
                foreach (var alt in alternatives)
                {
                    // Failover only reaches a provider the user actually configured: guessing model names on
                    // another vendor returns HTTP 400/404 and burns that provider's quota.
                    var model = alt.ModelId;
                    if (string.IsNullOrWhiteSpace(model))
                    {
                        continue;
                    }

                    if (alt.IsCloud && (!allowCloud || string.IsNullOrWhiteSpace(keyFor(alt))))
                    {
                        continue;
                    }

                    var configured = alt with { ModelId = model };
                    providers[configured.Id] = ProviderAccessGate.Create(configured, effectivePolicy, _providerHttpClient, () => keyFor(configured)).Provider;
                    modelsByProvider[configured.Id] = configured.ModelId;
                    order.Add(configured.Id);
                }

                // Ensure local ollama is tried last if we started with a cloud provider.
                if (profile.IsCloud && order.Contains("ollama", StringComparer.OrdinalIgnoreCase))
                {
                    order.RemoveAll(id => string.Equals(id, "ollama", StringComparison.OrdinalIgnoreCase));
                    order.Add("ollama");
                }

                var candidateModelsByProvider = BuildCandidateModelsByProvider(order, modelsByProvider);
                var taskRoutes = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
                if (order.Contains("ollama", StringComparer.OrdinalIgnoreCase) && order.Count > 1)
                {
                    var mapOrder = new List<string> { "ollama" };
                    mapOrder.AddRange(order.Where(id => !string.Equals(id, "ollama", StringComparison.OrdinalIgnoreCase)));
                    taskRoutes["ChunkMap"] = mapOrder;
                }
                var router = new AiProviderRouter(
                    providers,
                    order,
                    taskRoutes: taskRoutes,
                    maxParallelism: 4,
                    candidateModelsByProvider: candidateModelsByProvider,
                    statusCallback: msg =>
                    {
                        _modelHealthStore?.RecordRouterStatus(msg);
                        _activeReporter?.ReportProgress(new RunProgressSnapshot("ai.router", 0, 0, msg));
                    });
                runtime = new ProviderRuntime(router, primaryRuntime.Status, primaryRuntime.DiscoverCapabilitiesAsync);
            }
            if (_providerRuntimeFactory is null && !projectSettings.AiReplayOnly && runtime.Provider.GetCapabilities().SupportsJsonMode)
            {
                try
                {
                    var preflight = await ProviderPreflightChecker.CheckAsync(runtime.Provider, documentModelTag, cancellationToken).ConfigureAwait(false);
                    if (!preflight.Passed)
                    {
                        reporter.ReportProgress(new RunProgressSnapshot("ai.preflight", 1, 1, $"AI check warning ({preflight.ProviderName}): {preflight.FailureReason}"));
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex) when (ex is HttpRequestException or TimeoutException or InvalidOperationException)
                {
                    reporter.ReportProgress(new RunProgressSnapshot("ai.preflight", 1, 1, $"AI check skipped: {ex.Message}"));
                }
            }
            producers.Add(new ProjectOverviewDocumentProducer(
                readCachedFactStore,
                request.ProjectName,
                StableProjectId(layout.RootDirectory),
                layout.RootDirectory,
                runtime,
                documentModelTag,
                projectSettings.AiReplayOnly,
                diagramArtifacts: _diagramArtifacts,
                useWarmCache: true));
            foreach (var documentNumber in new[] { 10, 11, 12 })
            {
                producers.Add(new MultiSectionAiDocumentProducer(
                    documentNumber,
                    readCachedFactStore,
                    request.ProjectName,
                    StableProjectId(layout.RootDirectory),
                    layout.RootDirectory,
                    runtime,
                    documentModelTag,
                    projectSettings.AiReplayOnly,
                    diagramArtifacts: _diagramArtifacts,
                    useWarmCache: true,
                    deterministicSections: documentNumber is 11 or 12));
            }
        }
        if (request.SelectedDocumentIds is not null)
        {
            producers = producers.Where(producer => request.SelectedDocumentIds.Contains(producer.DocumentNumber)).ToList();
        }

        var documentInputs = new DocumentStageInputs(
            !string.IsNullOrWhiteSpace(request.SourceRoot),
            request.Database is not null,
            request.ProjectName,
            databaseForDocuments);

        var documentStage = new DocumentWritingStage(
            producers,
            documentInputs,
            Path.Combine(layout.OutputsDirectory, DocumentWritingStage.RevisionFolder),
            _sink,
            TimeProvider.System,
            maxConcurrentAiProducers);
        stages.Add(documentStage);
        if (!skipExtraction && _diagramArtifacts is not null && NeedsStandaloneDiagrams(request))
        {
            stages.Add(new DiagramWritingStage(
                readCachedFactStore,
                _diagramArtifacts,
                request.ProjectName,
                Path.Combine(layout.OutputsDirectory, DocumentWritingStage.RevisionFolder)));
        }

        _lastPlan = plan;
        _lastStages = stages;
        _activeReporter = reporter;
        try
        {
            var baselineSnapshotPath = Path.Combine(layout.RootDirectory, "last-run-facts.json");
            var baselineFacts = await LoadFactSnapshotAsync(baselineSnapshotPath, cancellationToken).ConfigureAwait(false);
            var startedAt = TimeProvider.System.GetUtcNow();
            var engine = new PipelineEngine(stages, new PipelineEngineOptions(RunStateStore: _runStateStore, WorkspaceRoot: layout.RootDirectory));
            var result = await engine.ExecuteAsync(plan, reporter, pauseToken, cancellationToken).ConfigureAwait(false);
            LastDocumentOutcome = documentStage.LastOutcome;

            if (_extensionHost is not null && !string.IsNullOrWhiteSpace(request.SourceRoot))
            {
                var extOutcomes = await _extensionHost.ExecuteAllAsync(
                    request.SourceRoot,
                    request.ProjectName,
                    plan.RunId.Value,
                    cancellationToken).ConfigureAwait(false);
                var extFacts = extOutcomes
                    .Where(o => o.Succeeded && o.Facts.Count > 0)
                    .SelectMany(o => o.Facts)
                    .Select(f => (f, (IEnumerable<Relationship>?)null))
                    .ToList();
                if (extFacts.Count > 0)
                {
                    await factStore.SaveBatchAsync(extFacts, cancellationToken).ConfigureAwait(false);
                }
            }

            var currentFacts = await CollectCurrentFactsAsync(factStore, cancellationToken).ConfigureAwait(false);
            var comparison = AppBrief.Core.Analysis.RunComparisonService.Compare(baselineFacts, currentFacts);
            var comparisonPath = Path.Combine(layout.RootDirectory, "run-comparison.json");
            await File.WriteAllTextAsync(
                comparisonPath,
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    Added = comparison.Added.Count,
                    Modified = comparison.Modified.Count,
                    Removed = comparison.Removed.Count,
                    comparison.UnchangedCount
                }),
                cancellationToken).ConfigureAwait(false);
            await SaveFactSnapshotAsync(baselineSnapshotPath, currentFacts, cancellationToken).ConfigureAwait(false);
            if (!skipExtraction && request.Database is not null)
            {
                try
                {
                    using var watermarkCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    watermarkCts.CancelAfter(TimeSpan.FromSeconds(5));
                    var watermark = await new SqlServerCatalogDataSource(request.Database).ReadSchemaWatermarkAsync(watermarkCts.Token).ConfigureAwait(false);
                    await File.WriteAllTextAsync(Path.Combine(layout.RootDirectory, "last-db-watermark.txt"), watermark, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
                {
                    // Do not fail a completed run if watermark persistence fails.
                }
            }

            var durationSeconds = Math.Max(0, (TimeProvider.System.GetUtcNow() - startedAt).TotalSeconds);
            var tools = new Services.DocumentWorkspaceTools(layout.RootDirectory, TimeProvider.System);
            var outcomeLabel = result.Status.ToString();
            var avgQuality = ComputeAverageQualityScore(Path.Combine(layout.OutputsDirectory, DocumentWritingStage.RevisionFolder));
            await tools.RecordRunHistoryAsync(
                new Services.RunHistoryEntry(plan.RunId.Value, startedAt, durationSeconds, outcomeLabel, avgQuality),
                cancellationToken).ConfigureAwait(false);
            await tools.RecordAuditEntryAsync(
                Environment.UserName,
                "PipelineRun",
                request.ProjectName,
                outcomeLabel,
                cancellationToken).ConfigureAwait(false);

            return result;
        }
        finally
        {
            _activeReporter = null;
        }
    }

    private static Dictionary<string, IReadOnlyList<string>> BuildCandidateModelsByProvider(
        IReadOnlyList<string> order,
        IReadOnlyDictionary<string, string?> modelsByProvider)
    {
        var map = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var providerId in order)
        {
            map[providerId] = modelsByProvider.TryGetValue(providerId, out var model) && !string.IsNullOrWhiteSpace(model)
                ? new[] { model.Trim() }
                : Array.Empty<string>();
        }
        return map;
    }

    private static string? ModelTagFor(string providerId, IReadOnlyDictionary<string, string>? tags) =>
        tags is not null && tags.TryGetValue(providerId, out var tag) && !string.IsNullOrWhiteSpace(tag)
            ? tag.Trim()
            : null;

    private static string? FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

    /// <summary>
    /// Standalone diagram files are only written when the run asks for more than the HLD (DOC-11)
    /// and LLD (DOC-12); those two documents render their own diagram sections.
    /// </summary>
    private static bool NeedsStandaloneDiagrams(RunRequest request) =>
        request.SelectedDocumentIds is null || request.SelectedDocumentIds.Any(id => id is not (11 or 12));

    private static string StableProjectId(string workspaceRoot)
    {
        var normalized = Path.GetFullPath(workspaceRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return "project-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)))[..20];
    }

    private sealed record CodeStageSelection(bool HasWebForms, bool HasMvcCore, bool HasSharePoint, bool HasWebServices);

    private CodeStageSelection GetCodeStages(string sourceRoot)
    {
        if (_cachedCodeStages is not null && string.Equals(_cachedSourceRoot, sourceRoot, StringComparison.OrdinalIgnoreCase))
        {
            return _cachedCodeStages;
        }

        _cachedSourceRoot = sourceRoot;
        _cachedCodeStages = DetectCodeStages(sourceRoot);
        return _cachedCodeStages;
    }

    private bool HasExistingExtractedFacts(RunRequest request)
    {
        var layout = _workspace.OpenWorkspace(request.WorkspaceRoot);
        var snapshotPath = Path.Combine(layout.RootDirectory, "last-run-facts.json");
        if (!File.Exists(layout.FactStorePath) || !File.Exists(snapshotPath))
        {
            return false;
        }

        if (request.Database is not null)
        {
            var dbWatermarkPath = Path.Combine(layout.RootDirectory, "last-db-watermark.txt");
            if (!File.Exists(dbWatermarkPath))
            {
                return false;
            }

            try
            {
                var savedWatermark = File.ReadAllText(dbWatermarkPath).Trim();
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                var liveWatermark = Task.Run(
                    () => new SqlServerCatalogDataSource(request.Database).ReadSchemaWatermarkAsync(cts.Token).AsTask(),
                    cts.Token).GetAwaiter().GetResult();
                if (!string.Equals(savedWatermark, liveWatermark, StringComparison.Ordinal))
                {
                    return false;
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return false;
            }
        }

        if (string.IsNullOrWhiteSpace(request.SourceRoot) || !Directory.Exists(request.SourceRoot))
        {
            return true;
        }

        var snapshotUtc = File.GetLastWriteTimeUtc(snapshotPath);
        var excludedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "bin", "obj", ".git", "packages", "node_modules", ".vs" };
        var stack = new Stack<string>();
        stack.Push(request.SourceRoot);
        try
        {
            while (stack.Count > 0)
            {
                var dir = stack.Pop();
                foreach (var subDir in Directory.EnumerateDirectories(dir))
                {
                    if (!excludedDirs.Contains(Path.GetFileName(subDir)))
                    {
                        stack.Push(subDir);
                    }
                }

                foreach (var file in Directory.EnumerateFiles(dir))
                {
                    var ext = Path.GetExtension(file);
                    if (ext.Equals(".cs", StringComparison.OrdinalIgnoreCase)
                        || ext.Equals(".vb", StringComparison.OrdinalIgnoreCase)
                        || ext.Equals(".csproj", StringComparison.OrdinalIgnoreCase)
                        || ext.Equals(".vbproj", StringComparison.OrdinalIgnoreCase)
                        || ext.Equals(".sln", StringComparison.OrdinalIgnoreCase)
                        || ext.Equals(".slnx", StringComparison.OrdinalIgnoreCase)
                        || ext.Equals(".aspx", StringComparison.OrdinalIgnoreCase)
                        || ext.Equals(".cshtml", StringComparison.OrdinalIgnoreCase)
                        || ext.Equals(".config", StringComparison.OrdinalIgnoreCase))
                    {
                        if (File.GetLastWriteTimeUtc(file) > snapshotUtc)
                        {
                            return false;
                        }
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        return true;
    }

    private static CodeStageSelection DetectCodeStages(string sourceRoot)
    {
        if (!Directory.Exists(sourceRoot))
        {
            return new CodeStageSelection(false, false, false, false);
        }

        bool hasWebForms = false, hasMvcCore = false, hasSharePoint = false, hasWebServices = false;
        var excludedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "bin", "obj", ".git", "packages", "node_modules", ".vs" };
        var stack = new Stack<string>();
        stack.Push(sourceRoot);

        while (stack.Count > 0 && !(hasWebForms && hasMvcCore && hasSharePoint && hasWebServices))
        {
            var dir = stack.Pop();
            foreach (var sub in Directory.EnumerateDirectories(dir).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
            {
                if (!excludedDirs.Contains(Path.GetFileName(sub)))
                {
                    stack.Push(sub);
                }
            }

            foreach (var file in Directory.EnumerateFiles(dir).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                var name = Path.GetFileName(file);
                var ext = Path.GetExtension(file);

                if (!hasWebForms && (ext.Equals(".aspx", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".ascx", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".master", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".ashx", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".asax", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("web.sitemap", StringComparison.OrdinalIgnoreCase)))
                {
                    hasWebForms = true;
                }

                if (!hasMvcCore && (ext.Equals(".cshtml", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".razor", StringComparison.OrdinalIgnoreCase)))
                {
                    hasMvcCore = true;
                }

                if (!hasSharePoint && (ext.Equals(".package", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".feature", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".webpart", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("Feature.xml", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("Elements.xml", StringComparison.OrdinalIgnoreCase)))
                {
                    hasSharePoint = true;
                }

                if (!hasWebServices && (ext.Equals(".asmx", StringComparison.OrdinalIgnoreCase)
                    || ext.Equals(".svc", StringComparison.OrdinalIgnoreCase)))
                {
                    hasWebServices = true;
                }

                if (ext.Equals(".csproj", StringComparison.OrdinalIgnoreCase))
                {
                    var text = File.ReadAllText(file);
                    if (!hasMvcCore && (text.Contains("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase) || text.Contains("System.Web.Mvc", StringComparison.OrdinalIgnoreCase)))
                    {
                        hasMvcCore = true;
                    }
                    if (!hasSharePoint && text.Contains("Microsoft.SharePoint", StringComparison.OrdinalIgnoreCase))
                    {
                        hasSharePoint = true;
                    }
                    if (!hasWebServices && text.Contains("System.ServiceModel", StringComparison.OrdinalIgnoreCase))
                    {
                        hasWebServices = true;
                    }
                }
                else if (!hasWebServices && ext.Equals(".cs", StringComparison.OrdinalIgnoreCase))
                {
                    var text = File.ReadAllText(file);
                    if (text.Contains("[ServiceContract", StringComparison.Ordinal)
                        || text.Contains("[WebService", StringComparison.Ordinal)
                        || text.Contains("[ApiController", StringComparison.Ordinal)
                        || text.Contains(": ApiController", StringComparison.Ordinal))
                    {
                        hasWebServices = true;
                    }
                }
                else if (!hasWebServices && ext.Equals(".config", StringComparison.OrdinalIgnoreCase))
                {
                    var text = File.ReadAllText(file);
                    if (text.Contains("<system.serviceModel", StringComparison.OrdinalIgnoreCase))
                    {
                        hasWebServices = true;
                    }
                }
            }
        }

        return new CodeStageSelection(hasWebForms, hasMvcCore, hasSharePoint, hasWebServices);
    }

    /// <inheritdoc />
    public async Task<RunExecutionResult> ResumeAsync(IRunProgressReporter reporter, PipelinePauseTokenSource pauseToken, CancellationToken cancellationToken)
    {
        if (_runStateStore is null || _lastPlan is null || _lastStages is null || _request is null)
        {
            throw new InvalidOperationException("No paused or interrupted run is available to resume. Start the analysis from the Inputs screen.");
        }

        var layout = _workspace.OpenWorkspace(_request.WorkspaceRoot);
        var engine = new PipelineEngine(_lastStages, new PipelineEngineOptions(RunStateStore: _runStateStore, WorkspaceRoot: layout.RootDirectory));
        return await engine.ResumeAsync(_lastPlan.RunId, reporter, pauseToken, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<CoverageSummary> ReadCoverageAsync(CancellationToken cancellationToken)
    {
        if (_coverageLedger is null)
        {
            return new CoverageSummary(0, 0, 0, 0, 0, 0, true, "No coverage recorded yet.");
        }

        return await _coverageLedger.GetSummaryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public string LogsDirectory(string workspaceRoot)
    {
        return _workspace.OpenWorkspace(workspaceRoot).LogsDirectory;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _runStateStore?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _entityCoverage?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _coverageLedger?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _factStore?.Dispose();
        _providerHttpClient?.Dispose();
        _initLock.Dispose();
        _disposed = true;
    }

    private async Task EnsureStoresAsync(string workspaceRoot, CancellationToken cancellationToken)
    {
        if (_factStore is not null && _coverageLedger is not null)
        {
            return;
        }

        await _initLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_factStore is not null && _coverageLedger is not null)
            {
                return;
            }

            var layout = _workspace.OpenWorkspace(workspaceRoot);
            var factStore = new SqliteFactStore(layout.FactStorePath);
            await factStore.InitializeAsync(cancellationToken).ConfigureAwait(false);
            var ledger = new SqliteCoverageLedger(Path.Combine(layout.RootDirectory, "coverage.db"));
            await ledger.InitializeAsync(cancellationToken).ConfigureAwait(false);
            var entityCoverage = new SqliteEntityCoverageLedger(Path.Combine(layout.RootDirectory, "entity-coverage.db"));
            await entityCoverage.InitializeAsync(cancellationToken).ConfigureAwait(false);
            var runStateStore = new SqliteRunStateStore(Path.Combine(layout.RootDirectory, "run-state.db"));
            await runStateStore.InitializeAsync(cancellationToken).ConfigureAwait(false);

            _factStore = factStore;
            _coverageLedger = ledger;
            _entityCoverage = entityCoverage;
            _runStateStore = runStateStore;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private static async Task<IReadOnlyList<Fact>> LoadFactSnapshotAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path)) return Array.Empty<Fact>();
        try
        {
            var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            return System.Text.Json.JsonSerializer.Deserialize<List<Fact>>(json) ?? new List<Fact>();
        }
        catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException)
        {
            return Array.Empty<Fact>();
        }
    }

    private static async Task SaveFactSnapshotAsync(string path, IReadOnlyList<Fact> facts, CancellationToken cancellationToken)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(facts);
        await File.WriteAllTextAsync(path, json, cancellationToken).ConfigureAwait(false);
    }

    private static readonly EntityType[] TrackedSnapshotTypes =
    {
        EntityType.Project, EntityType.Type, EntityType.Feature, EntityType.Rule,
        EntityType.Table, EntityType.View, EntityType.Procedure, EntityType.Requirement, EntityType.Document
    };

    private static async Task<IReadOnlyList<Fact>> CollectCurrentFactsAsync(IFactStore store, CancellationToken cancellationToken)
    {
        var list = new List<Fact>();
        foreach (var type in TrackedSnapshotTypes)
        {
            await foreach (var fact in store.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false))
            {
                list.Add(fact);
            }
        }
        return list;
    }

    private static double ComputeAverageQualityScore(string outputDir)
    {
        if (!Directory.Exists(outputDir)) return 100.0;
        var scores = new List<double>();
        foreach (var file in Directory.EnumerateFiles(outputDir, "DOC-*-quality.json", SearchOption.TopDirectoryOnly))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(file));
                if (doc.RootElement.TryGetProperty("QualityScore", out var prop) && prop.TryGetDouble(out var score))
                {
                    scores.Add(score);
                }
            }
            catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException)
            {
                // Ignore malformed quality sidecar without failing the run.
            }
        }
        return scores.Count > 0 ? Math.Round(scores.Average(), 2) : 100.0;
    }

    private sealed class CachedReadOnlyFactStore(IFactStore inner) : IFactStore
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<EntityType, Task<IReadOnlyList<Fact>>> _byType = new();

        public ValueTask InitializeAsync(CancellationToken cancellationToken = default) => inner.InitializeAsync(cancellationToken);
        public ValueTask SaveFactAsync(Fact fact, IEnumerable<Relationship>? relationships = null, CancellationToken cancellationToken = default) => inner.SaveFactAsync(fact, relationships, cancellationToken);
        public ValueTask SaveBatchAsync(IEnumerable<(Fact Fact, IEnumerable<Relationship>? Relationships)> facts, CancellationToken cancellationToken = default) => inner.SaveBatchAsync(facts, cancellationToken);
        public ValueTask<Fact?> GetFactByIdAsync(EntityId id, CancellationToken cancellationToken = default) => inner.GetFactByIdAsync(id, cancellationToken);

        public async IAsyncEnumerable<Fact> QueryByTypeAsync(EntityType type, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var task = _byType.GetOrAdd(type, t => LoadByTypeAsync(t, CancellationToken.None));
            var items = await task.ConfigureAwait(false);
            foreach (var item in items)
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return item;
            }
        }

        private async Task<IReadOnlyList<Fact>> LoadByTypeAsync(EntityType type, CancellationToken cancellationToken)
        {
            var list = new List<Fact>();
            await foreach (var fact in inner.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false))
            {
                list.Add(fact);
            }
            return list;
        }

        public IAsyncEnumerable<Fact> QueryByModuleAsync(string moduleName, CancellationToken cancellationToken = default) => inner.QueryByModuleAsync(moduleName, cancellationToken);
        public IAsyncEnumerable<Fact> QueryByLayerAsync(FactKind kind, CancellationToken cancellationToken = default) => inner.QueryByLayerAsync(kind, cancellationToken);
        public IAsyncEnumerable<Fact> QueryByFeatureAsync(string featureKey, CancellationToken cancellationToken = default) => inner.QueryByFeatureAsync(featureKey, cancellationToken);
        public IAsyncEnumerable<Fact> QueryByTableAsync(string tableName, CancellationToken cancellationToken = default) => inner.QueryByTableAsync(tableName, cancellationToken);
        public ValueTask<EntityId> EnsureUnresolvedAsync(EntityType expectedType, string naturalKey, string hintName, SourceLocation referencedFrom, string reason, CancellationToken cancellationToken = default) => inner.EnsureUnresolvedAsync(expectedType, naturalKey, hintName, referencedFrom, reason, cancellationToken);
        public IAsyncEnumerable<Fact> QueryUnresolvedAsync(CancellationToken cancellationToken = default) => inner.QueryUnresolvedAsync(cancellationToken);
        public IAsyncEnumerable<Relationship> QueryOutgoingRelationshipsAsync(EntityId sourceId, string? relationshipType = null, CancellationToken cancellationToken = default) => inner.QueryOutgoingRelationshipsAsync(sourceId, relationshipType, cancellationToken);
        public IAsyncEnumerable<Relationship> QueryIncomingRelationshipsAsync(EntityId targetId, string? relationshipType = null, CancellationToken cancellationToken = default) => inner.QueryIncomingRelationshipsAsync(targetId, relationshipType, cancellationToken);
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
