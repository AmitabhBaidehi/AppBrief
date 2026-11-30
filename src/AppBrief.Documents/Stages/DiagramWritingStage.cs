using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Documents.Diagrams;
using AppBrief.Documents.Traceability;

namespace AppBrief.Documents.Stages;

/// <summary>
/// Pipeline stage L3 that generates standalone G02 (System Context) and G03 (Component/Dependency) SVG &amp; PNG diagrams.
/// </summary>
public sealed class DiagramWritingStage : IPipelineStage
{
    public const string StageName = "diagrams.write";

    private readonly IFactStore _factStore;
    private readonly IDiagramArtifactService _diagramService;
    private readonly string _projectName;
    private readonly string _outputDirectory;

    public DiagramWritingStage(
        IFactStore factStore,
        IDiagramArtifactService diagramService,
        string projectName,
        string outputDirectory)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _diagramService = diagramService ?? throw new ArgumentNullException(nameof(diagramService));
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        _projectName = projectName;
        _outputDirectory = outputDirectory;
    }

    public string Name => StageName;
    public PipelineLayer Layer => PipelineLayer.L3Writing;

    public async ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(progress);
        Directory.CreateDirectory(_outputDirectory);

        progress.ReportProgress(new RunProgressSnapshot(Name, 0, 22, "Drawing Database Entity-Relationship diagram"));
        var g01Graph = await RecoveryDiagramBuilder.BuildDatabaseErdAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false);
        if (g01Graph.Nodes.Count > 0)
        {
            var g01Artifact = await _diagramService.RenderAsync(g01Graph, cancellationToken).ConfigureAwait(false);
            await WriteDiagramFilesAsync("G01-Database_ERD", g01Artifact, cancellationToken).ConfigureAwait(false);
        }

        progress.ReportProgress(new RunProgressSnapshot(Name, 1, 22, "Drawing System Context diagram"));
        var g02Graph = await RecoveryDiagramBuilder.BuildSystemContextAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false);
        var g02Artifact = await _diagramService.RenderAsync(g02Graph, cancellationToken).ConfigureAwait(false);
        await WriteDiagramFilesAsync("G02-System_Context", g02Artifact, cancellationToken).ConfigureAwait(false);

        progress.ReportProgress(new RunProgressSnapshot(Name, 2, 22, "Drawing Component Dependency diagram"));
        var g03Graph = await RecoveryDiagramBuilder.BuildComponentDependencyAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false);
        var g03Artifact = await _diagramService.RenderAsync(g03Graph, cancellationToken).ConfigureAwait(false);
        await WriteDiagramFilesAsync("G03-Component_Dependency", g03Artifact, cancellationToken).ConfigureAwait(false);

        progress.ReportProgress(new RunProgressSnapshot(Name, 3, 22, "Drawing Application Flow diagram"));
        var g04Graph = await RecoveryDiagramBuilder.BuildApplicationFlowAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false);
        var g04Artifact = await _diagramService.RenderAsync(g04Graph, cancellationToken).ConfigureAwait(false);
        await WriteDiagramFilesAsync("G04-Application_Flow", g04Artifact, cancellationToken).ConfigureAwait(false);

        progress.ReportProgress(new RunProgressSnapshot(Name, 4, 22, "Drawing Data Flow diagram"));
        var g05Graph = await RecoveryDiagramBuilder.BuildDataFlowAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false);
        var g05Artifact = await _diagramService.RenderAsync(g05Graph, cancellationToken).ConfigureAwait(false);
        await WriteDiagramFilesAsync("G05-Data_Flow", g05Artifact, cancellationToken).ConfigureAwait(false);

        var extendedGraphs = new List<(string BaseName, DiagramGraph Graph)>
        {
            ("D06-Technology_Stack_Map", await Phase2DiagramBuilder.BuildTechnologyStackMapAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D07-ERD_Subject_Area", await Phase2DiagramBuilder.BuildDatabaseSubjectAreaErdAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D08-Database_Object_Dependency", await Phase2DiagramBuilder.BuildObjectDependencyAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D09-Layer_Architecture", await Phase2DiagramBuilder.BuildLayerDiagramAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D10-Module_Map", await Phase2DiagramBuilder.BuildModuleMapAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D11-Container_View", await Phase2DiagramBuilder.BuildContainerViewAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D12-Deployment_View", await Phase2DiagramBuilder.BuildDeploymentViewAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D13-Feature_Tree", await Phase2DiagramBuilder.BuildFeatureTreeAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D14-Screen_Navigation", await Phase2DiagramBuilder.BuildScreenNavigationAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D15-Use_Case", await Phase2DiagramBuilder.BuildUseCaseDiagramAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D16-State_Diagram", await Phase2DiagramBuilder.BuildStateDiagramAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D17-Class_Diagram", await Phase2DiagramBuilder.BuildClassDiagramAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D18-Sequence_Diagram", await Phase2DiagramBuilder.BuildSequenceDiagramAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D19-Logic_Flowchart", await Phase2DiagramBuilder.BuildLogicFlowchartAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false)),
            ("D22-Traceability_View", await Phase3DiagramBuilder.BuildTraceabilityViewAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false))
        };

        var suppliedSteps = new List<string>();
        await foreach (var docFact in _factStore.QueryByTypeAsync(EntityType.Document, cancellationToken).ConfigureAwait(false))
        {
            if (docFact.NaturalKey.StartsWith("supplied:", StringComparison.Ordinal))
            {
                suppliedSteps.Add(docFact.Name);
            }
        }
        var featureSteps = new List<string>();
        await foreach (var feat in _factStore.QueryByTypeAsync(EntityType.Feature, cancellationToken).ConfigureAwait(false))
        {
            featureSteps.Add(feat.Name);
        }

        extendedGraphs.Add(("D20-As_Designed_Flow", Phase3DiagramBuilder.BuildAsDesignedFlow(_projectName, suppliedSteps)));
        var drift = DriftAnalyzer.Compare(suppliedSteps, featureSteps);
        extendedGraphs.Add(("D21-Drift_Comparison", Phase3DiagramBuilder.BuildDriftComparison(_projectName, drift)));

        var step = 5;
        foreach (var (baseName, graph) in extendedGraphs)
        {
            var friendlyName = FormatFriendlyDiagramName(baseName);
            progress.ReportProgress(new RunProgressSnapshot(Name, step++, 22, $"Drawing {friendlyName} diagram"));
            if (graph.Nodes.Count == 0)
            {
                continue;
            }
            var artifact = await _diagramService.RenderAsync(graph, cancellationToken).ConfigureAwait(false);
            await WriteDiagramFilesAsync(baseName, artifact, cancellationToken).ConfigureAwait(false);
        }

        progress.ReportProgress(new RunProgressSnapshot(Name, 22, 22, "All diagrams ready"));
        return WorkStatus.Done;
    }

    private static string FormatFriendlyDiagramName(string baseName)
    {
        var dash = baseName.IndexOf('-', StringComparison.Ordinal);
        var stripped = dash >= 0 && dash + 1 < baseName.Length ? baseName[(dash + 1)..] : baseName;
        return stripped.Replace('_', ' ');
    }

    private async Task WriteDiagramFilesAsync(string baseName, DiagramImageArtifact artifact, CancellationToken ct)
    {
        var svgPath = Path.Combine(_outputDirectory, baseName + ".svg");
        var pngPath = Path.Combine(_outputDirectory, baseName + ".png");
        await File.WriteAllTextAsync(svgPath, artifact.Svg, ct).ConfigureAwait(false);
        await File.WriteAllBytesAsync(pngPath, artifact.Png.ToArray(), ct).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(artifact.DrawIoXml))
        {
            var drawIoPath = Path.Combine(_outputDirectory, baseName + ".drawio");
            await File.WriteAllTextAsync(drawIoPath, artifact.DrawIoXml, ct).ConfigureAwait(false);
        }
    }
}
