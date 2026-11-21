using AppBrief.Diagrams.Measurement;

namespace AppBrief.Diagrams.Layout;

/// <summary>
/// Node element being processed by the in-house layout engine.
/// </summary>
public sealed class LayoutNode
{
    public string Id { get; }
    public string Title { get; }
    public IReadOnlyList<string> WrappedTitleLines { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> BodyLines { get; }
    public int LayerIndex { get; set; }
    public int OrderInLayer { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public bool IsDummy { get; set; }
    public string? GroupId { get; set; }
    public Contracts.Diagrams.DiagramLayer DomainLayer { get; set; }

    public LayoutNode(
        string id,
        string title,
        IReadOnlyList<string>? bodyLines = null,
        string? groupId = null,
        Contracts.Diagrams.DiagramLayer domainLayer = Contracts.Diagrams.DiagramLayer.Presentation,
        bool isDummy = false)
    {
        Id = id;
        Title = title;
        BodyLines = bodyLines ?? Array.Empty<string>();
        GroupId = groupId;
        DomainLayer = domainLayer;
        IsDummy = isDummy;
    }
}

/// <summary>
/// Edge element connecting layout nodes.
/// </summary>
public sealed class LayoutEdge
{
    public string Id { get; }
    public LayoutNode Source { get; }
    public LayoutNode Target { get; }
    public string? Label { get; }
    public bool IsDashed { get; }
    public bool IsReversed { get; set; }
    public List<(double X, double Y)> Waypoints { get; } = new();

    public LayoutEdge(string id, LayoutNode source, LayoutNode target, string? label = null, bool isDashed = false)
    {
        Id = id;
        Source = source;
        Target = target;
        Label = label;
        IsDashed = isDashed;
    }
}
