using AppBrief.Contracts.Diagrams;
using AppBrief.Diagrams.Checking;
using AppBrief.Diagrams.Rendering;
using AppBrief.Diagrams.Scene;

namespace AppBrief.Diagrams.Engine;

/// <summary>
/// Selected candidate and aggregated evaluation of diagram layout options.
/// </summary>
public sealed record OrchestrationResult(
    string SelectedStrategy,
    DiagramScene Scene,
    DiagramCheckReport Report,
    PagePlanResult PagePlan,
    IReadOnlyList<(string Strategy, DiagramScene Scene, DiagramCheckReport Report, PagePlanResult PagePlan)> Candidates);

/// <summary>
/// Orchestrates multiple diagram layout engines according to the fallback strategy (SRS Section 9).
/// Evaluates each engine's output against DiagramChecker and selects the best compliant layout.
/// </summary>
public sealed class LayoutOrchestrator
{
    private readonly MsaglPlacementEngine _msaglHybrid;
    private readonly LayeredLayoutEngine _inHouseLayered;
    private readonly PagePlanner _pagePlanner;

    public LayoutOrchestrator(
        MsaglPlacementEngine? msaglHybrid = null,
        LayeredLayoutEngine? inHouseLayered = null,
        PagePlanner? pagePlanner = null)
    {
        _msaglHybrid = msaglHybrid ?? new MsaglPlacementEngine();
        _inHouseLayered = inHouseLayered ?? new LayeredLayoutEngine();
        _pagePlanner = pagePlanner ?? new PagePlanner();
    }

    public OrchestrationResult Orchestrate(DiagramGraph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);

        var candidates = new List<(string Strategy, DiagramScene Scene, DiagramCheckReport Report, PagePlanResult PagePlan)>();

        // 1. In-house engine (supports Bands mode naturally, and layered layout)
        var inHouseScene = _inHouseLayered.BuildScene(graph);
        var inHousePlan = _pagePlanner.Plan(inHouseScene.TotalWidth);
        var inHouseChecker = new DiagramChecker(inHousePlan.Target);
        var inHouseReport = inHouseChecker.Check(inHouseScene);
        candidates.Add(("InHouseLayered", inHouseScene, inHouseReport, inHousePlan));

        // 2. MSAGL Hybrid (only for non-Band graphs)
        if (graph.Mode != LayoutMode.Bands)
        {
            var msaglScene = _msaglHybrid.BuildScene(graph);
            var msaglPlan = _pagePlanner.Plan(msaglScene.TotalWidth);
            var msaglChecker = new DiagramChecker(msaglPlan.Target);
            var msaglReport = msaglChecker.Check(msaglScene);
            candidates.Add(("MsaglHybrid", msaglScene, msaglReport, msaglPlan));
        }

        // Selection: fewest check errors, then lowest crossing count
        var sorted = candidates.OrderBy(c => c.Report.Findings.Count(f => f.Severity == CheckSeverity.Error))
                               .ThenBy(c => c.Report.Metrics.EdgeCrossings)
                               .ThenBy(c => c.Report.Metrics.TotalBends)
                               .ToList();

        var best = sorted[0];
        return new OrchestrationResult(best.Strategy, best.Scene, best.Report, best.PagePlan, candidates);
    }
}
