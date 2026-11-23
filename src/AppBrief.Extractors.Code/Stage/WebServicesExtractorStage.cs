using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Security;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Code.Parsing;

namespace AppBrief.Extractors.Code.Stage;

/// <summary>
/// Pipeline stage L1 that extracts ASMX web methods, WCF contracts and endpoints, Web API controllers,
/// and produces an interface catalogue (FR-COD-06).
/// </summary>
public sealed class WebServicesExtractorStage : IWorkUnitStage
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public const string StageName = "extractors.code.webservices";
    public string Name => StageName;
    public PipelineLayer Layer => PipelineLayer.L1FactExtraction;

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger _coverageLedger;
    private readonly string _sourceRoot;
    private readonly string _runVersion;

    public WebServicesExtractorStage(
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
            units.Add($"service-project:{fact.Name}");
        }

        if (units.Count == 0)
        {
            foreach (var projFile in Directory.EnumerateFiles(_sourceRoot, "*.csproj", SearchOption.AllDirectories))
            {
                var projName = Path.GetFileNameWithoutExtension(projFile);
                units.Add($"service-project:{projName}");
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
        var projectName = unitKey.StartsWith("service-project:", StringComparison.Ordinal)
            ? unitKey["service-project:".Length..]
            : unitKey;

        string projectDir = Path.Combine(_sourceRoot, projectName);
        if (!Directory.Exists(projectDir))
        {
            return new WorkUnitResult(unitKey, WorkStatus.Done);
        }

        var relativeProjectPath = Path.GetRelativePath(_sourceRoot, projectDir).Replace('\\', '/');

        var csFiles = Directory.EnumerateFiles(projectDir, "*.cs", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

        var configFiles = Directory.EnumerateFiles(projectDir, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".config", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

        ServicesExtractionResult result;
        try
        {
            result = WebServicesExtractor.Extract(
                projectDir,
                relativeProjectPath,
                projectName,
                csFiles,
                configFiles,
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

        // 1. Service Contracts
        foreach (var sc in result.ServiceContracts)
        {
            var naturalKey = $"{sc.OwningProject}:{sc.Name}";
            var scId = EntityIdGenerator.Compute(EntityType.Type, naturalKey);
            var loc = new SourceLocation(FilePath: sc.RelativePath, LineNumber: sc.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                sc.Name,
                sc.ContractType,
                sc.Namespace,
                sc.TargetNamespace,
                sc.RelativePath,
                sc.LineNumber
            }, JsonOptions);

            var fact = new Fact(
                scId,
                EntityType.Type,
                naturalKey,
                sc.Name,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "WebServicesExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        // 2. Service Operations
        foreach (var op in result.Operations)
        {
            var opKey = $"{op.ServiceName}:{op.MessageName ?? op.OperationName}";
            var opId = EntityIdGenerator.Compute(EntityType.ServiceOperation, opKey);
            var loc = new SourceLocation(FilePath: op.RelativePath, LineNumber: op.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                Service = op.ServiceName,
                Name = op.OperationName,
                op.MessageName,
                op.IsOneWay,
                op.FaultContract,
                Line = op.LineNumber,
                op.ReturnType,
                op.ParameterTypes
            }, JsonOptions);

            var fact = new Fact(
                opId,
                EntityType.ServiceOperation,
                opKey,
                op.OperationName,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "WebServicesExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            var serviceId = EntityIdGenerator.Compute(EntityType.Type, $"{projectName}:{op.ServiceName}");
            var rels = new List<Relationship>
            {
                new(opId, serviceId, "OperationOf", null, FactKind.Extracted, Confidence.Confirmed, "WebServicesExtractor", _runVersion, "", loc)
            };

            batch.Add((fact, rels));
        }

        // 3. Data Contracts
        foreach (var dc in result.DataContracts)
        {
            var dcId = EntityIdGenerator.Compute(EntityType.Type, $"{projectName}:{dc.Name}");
            var loc = new SourceLocation(FilePath: dc.RelativePath, LineNumber: dc.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                dc.Name,
                dc.Namespace,
                dc.RelativePath,
                dc.LineNumber
            }, JsonOptions);

            var fact = new Fact(
                dcId,
                EntityType.Type,
                $"{projectName}:{dc.Name}",
                dc.Name,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "WebServicesExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        // 4. Config Endpoints
        foreach (var ep in result.ConfigEndpoints)
        {
            var epKey = $"{ep.Service}:{ep.Contract}:{ep.Binding}:{ep.Address}";
            var epId = EntityIdGenerator.Compute(EntityType.ConfigurationSetting, epKey);
            var loc = new SourceLocation(FilePath: ep.RelativePath, LineNumber: ep.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                ep.Service,
                ep.Binding,
                ep.Contract,
                ep.Address,
                Line = ep.LineNumber
            }, JsonOptions);

            var fact = new Fact(
                epId,
                EntityType.ConfigurationSetting,
                epKey,
                ep.Contract,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "WcfConfigParser",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        // 5. Unresolved Endpoints
        foreach (var u in result.UnresolvedEndpoints)
        {
            await _coverageLedger.RecordEntryAsync(new CoverageEntry(
                $"{u.RelativePath}:{u.Service}",
                "WcfEndpoint",
                CoverageItemStatus.Unresolved,
                $"{u.Reason}: contract '{u.Contract}'"), cancellationToken).ConfigureAwait(false);

            await _factStore.EnsureUnresolvedAsync(
                EntityType.UnresolvedReference,
                u.Contract,
                u.Contract,
                new SourceLocation(FilePath: u.RelativePath),
                u.Reason,
                cancellationToken).ConfigureAwait(false);
        }

        // 6. Web API Controllers
        foreach (var wc in result.WebApiControllers)
        {
            var wcId = EntityIdGenerator.Compute(EntityType.Type, $"{projectName}:{wc.Name}");
            var loc = new SourceLocation(FilePath: wc.RelativePath, LineNumber: wc.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                wc.Name,
                wc.RoutePrefix,
                wc.RelativePath,
                wc.LineNumber
            }, JsonOptions);

            var fact = new Fact(
                wcId,
                EntityType.Type,
                $"{projectName}:{wc.Name}",
                wc.Name,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "WebApiExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        // 7. Web API Actions
        foreach (var wa in result.WebApiActions)
        {
            var waKey = $"{wa.ControllerName}.{wa.ActionName}({wa.Verb})";
            var waId = EntityIdGenerator.Compute(EntityType.Member, $"{wa.ControllerName}:{waKey}");
            var loc = new SourceLocation(FilePath: wa.RelativePath, LineNumber: wa.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                Controller = wa.ControllerName,
                Name = wa.ActionName,
                wa.Verb,
                wa.Route,
                Line = wa.LineNumber,
                wa.ReturnType,
                wa.ParameterTypes
            }, JsonOptions);

            var fact = new Fact(
                waId,
                EntityType.Member,
                waKey,
                wa.ActionName,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "WebApiExtractor",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        // 8. Interface Catalogue (Store as Fact Store entities and relationships)
        foreach (var cat in result.CatalogueItems)
        {
            var catKey = $"{cat.InterfaceOrServiceName}:{cat.OperationName}:{cat.VerbOrAction}";
            var catId = EntityIdGenerator.Compute(EntityType.Integration, catKey);
            var loc = new SourceLocation(FilePath: cat.RelativeFilePath, LineNumber: cat.LineNumber);
            var displayData = JsonSerializer.Serialize(new
            {
                cat.InterfaceOrServiceName,
                cat.OperationName,
                cat.VerbOrAction,
                cat.InputTypes,
                cat.OutputType,
                cat.EndpointAddress,
                File = cat.RelativeFilePath,
                Line = cat.LineNumber
            }, JsonOptions);

            var fact = new Fact(
                catId,
                EntityType.Integration,
                catKey,
                cat.OperationName,
                FactKind.Extracted,
                Confidence.Confirmed,
                loc,
                ExtractionMethod: "InterfaceCatalogue",
                _runVersion,
                SourceHash: "",
                displayData);

            batch.Add((fact, null));
        }

        await _factStore.SaveBatchAsync(batch, cancellationToken).ConfigureAwait(false);

        return new WorkUnitResult(unitKey, WorkStatus.Done);
    }
}
