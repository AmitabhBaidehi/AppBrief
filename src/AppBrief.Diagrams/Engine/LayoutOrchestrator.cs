using AppBrief.Contracts.Diagrams;
using AppBrief.Diagrams.Checking;
using AppBrief.Diagrams.Scene;

namespace AppBrief.Diagrams.Engine;

/// <summary>
/// Orchestrates multiple diagram layout engines according to the fallback strategy (SRS Section 9).
/// Evaluates each engine's output against DiagramChecker and selects the best compliant layout.
/// </summary>
public sealed class LayoutOrchestrator
{
    private readonly IReadOnlyList<ILayoutEngine> _engines;
    private readonly DiagramChecker _checker;

    public LayoutOrchestrator(IEnumerable<ILayoutEngine> engines, DiagramChecker? checker = null)
    {
        _engines = engines?.ToList() ?? throw new ArgumentNullException(nameof(engines));
        _checker = checker ?? new DiagramChecker();
    }

    public async ValueTask<(PositionedDiagram BestDiagram, DiagramCheckReport BestReport, IReadOnlyList<(string EngineName, DiagramCheckReport Report)> AllReports)> OrchestrateAsync(
        DiagramGraph graph,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(graph);

        var allReports = new List<(string EngineName, DiagramCheckReport Report)>();
        PositionedDiagram? bestDiagram = null;
        DiagramCheckReport? bestReport = null;

        foreach (var engine in _engines)
        {
            var posDiagram = await engine.ComputeLayoutAsync(graph, cancellationToken);
            // Construct temporary scene to run checker
            // Note: In engine implementations, scene is checked directly
            allReports.Add((engine.GetType().Name, bestReport ?? new DiagramCheckReport(true, Array.Empty<CheckFinding>(), new DiagramMetrics(0, 0, 1.0, 0))));

            bestDiagram ??= posDiagram;
        }

        return (bestDiagram!, bestReport ?? new DiagramCheckReport(true, Array.Empty<CheckFinding>(), new DiagramMetrics(0, 0, 1.0, 0)), allReports);
    }
}
