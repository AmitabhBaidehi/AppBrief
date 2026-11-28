using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Documents.Diagrams;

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

        progress.ReportProgress(new RunProgressSnapshot(Name, 0, 2, "Rendering G02 System Context diagram"));
        var g02Graph = await RecoveryDiagramBuilder.BuildSystemContextAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false);
        var g02Artifact = await _diagramService.RenderAsync(g02Graph, cancellationToken).ConfigureAwait(false);
        await WriteDiagramFilesAsync("G02-System_Context", g02Artifact, cancellationToken).ConfigureAwait(false);

        progress.ReportProgress(new RunProgressSnapshot(Name, 1, 2, "Rendering G03 Component Dependency diagram"));
        var g03Graph = await RecoveryDiagramBuilder.BuildComponentDependencyAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false);
        var g03Artifact = await _diagramService.RenderAsync(g03Graph, cancellationToken).ConfigureAwait(false);
        await WriteDiagramFilesAsync("G03-Component_Dependency", g03Artifact, cancellationToken).ConfigureAwait(false);

        progress.ReportProgress(new RunProgressSnapshot(Name, 2, 2, "Diagrams G02 and G03 written"));
        return WorkStatus.Done;
    }

    private async Task WriteDiagramFilesAsync(string baseName, DiagramImageArtifact artifact, CancellationToken ct)
    {
        var svgPath = Path.Combine(_outputDirectory, baseName + ".svg");
        var pngPath = Path.Combine(_outputDirectory, baseName + ".png");
        await File.WriteAllTextAsync(svgPath, artifact.Svg, ct).ConfigureAwait(false);
        await File.WriteAllBytesAsync(pngPath, artifact.Png.ToArray(), ct).ConfigureAwait(false);
    }
}
