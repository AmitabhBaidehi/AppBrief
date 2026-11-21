using AppBrief.Contracts.Diagrams;

namespace AppBrief.Diagrams.Engine;

/// <summary>
/// Placeholder for diagram layout engine to be evaluated and implemented in Milestone M1.
/// </summary>
public sealed class DiagramLayoutPlaceholder : ILayoutEngine
{
    /// <inheritdoc />
    public ValueTask<PositionedDiagram> ComputeLayoutAsync(DiagramGraph graph, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Diagram layout engine implementation is scheduled for Milestone M1.");
    }
}
