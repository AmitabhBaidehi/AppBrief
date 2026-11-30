using System.Globalization;
using System.Xml.Linq;
using AppBrief.Diagrams.Scene;

namespace AppBrief.Diagrams.Rendering;

/// <summary>
/// Exports a laid-out <see cref="DiagramScene"/> to an editable draw.io (.drawio) mxGraph XML document (FR-DGM-07).
/// </summary>
public static class DrawIoExporter
{
    public static string Export(DiagramScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);

        var root = new XElement("root",
            new XElement("mxCell", new XAttribute("id", "0")),
            new XElement("mxCell", new XAttribute("id", "1"), new XAttribute("parent", "0")));

        var cellIds = new Dictionary<string, string>(StringComparer.Ordinal);
        int nextId = 2;

        if (scene.Groups is not null)
        {
            foreach (var group in scene.Groups.OrderBy(g => g.Y).ThenBy(g => g.X))
            {
                var id = (nextId++).ToString(CultureInfo.InvariantCulture);
                var label = string.Join("\n", group.TextRuns.Select(t => t.Text));
                root.Add(CreateVertexCell(id, "1", label, group.X, group.Y, group.Width, group.Height,
                    $"swimlane;startSize=28;fillColor={group.FillHex};strokeColor={group.BorderHex};rounded=1;"));
            }
        }

        foreach (var shape in scene.Shapes.OrderBy(s => s.Y).ThenBy(s => s.X))
        {
            var id = (nextId++).ToString(CultureInfo.InvariantCulture);
            cellIds[shape.Id.Value] = id;
            var label = string.Join("\n", shape.TextRuns.Select(t => t.Text));
            root.Add(CreateVertexCell(id, "1", label, shape.X, shape.Y, shape.Width, shape.Height,
                $"rounded=1;whiteSpace=wrap;html=0;fillColor={shape.FillHex};strokeColor={shape.BorderHex};"));
        }

        foreach (var conn in scene.Connectors.OrderBy(c => c.SourceId.Value, StringComparer.Ordinal).ThenBy(c => c.TargetId.Value, StringComparer.Ordinal))
        {
            var id = (nextId++).ToString(CultureInfo.InvariantCulture);
            var sourceCell = cellIds.TryGetValue(conn.SourceId.Value, out var sId) ? sId : null;
            var targetCell = cellIds.TryGetValue(conn.TargetId.Value, out var tId) ? tId : null;
            var dashed = conn.IsDashed ? "dashed=1;" : string.Empty;
            var style = $"edgeStyle=orthogonalEdgeStyle;rounded=0;orthogonalLoop=1;jettySize=auto;{dashed}strokeColor={conn.StrokeHex};";

            var edgeCell = new XElement("mxCell",
                new XAttribute("id", id),
                new XAttribute("value", conn.Label?.Text ?? string.Empty),
                new XAttribute("style", style),
                new XAttribute("edge", "1"),
                new XAttribute("parent", "1"));

            if (sourceCell is not null) edgeCell.Add(new XAttribute("source", sourceCell));
            if (targetCell is not null) edgeCell.Add(new XAttribute("target", targetCell));

            var geom = new XElement("mxGeometry",
                new XAttribute("relative", "1"),
                new XAttribute("as", "geometry"));

            if (conn.Points.Count > 2)
            {
                var pts = new XElement("Array", new XAttribute("as", "points"));
                for (int i = 1; i < conn.Points.Count - 1; i++)
                {
                    pts.Add(new XElement("mxPoint",
                        new XAttribute("x", conn.Points[i].X.ToString("F1", CultureInfo.InvariantCulture)),
                        new XAttribute("y", conn.Points[i].Y.ToString("F1", CultureInfo.InvariantCulture))));
                }
                geom.Add(pts);
            }

            edgeCell.Add(geom);
            root.Add(edgeCell);
        }

        var doc = new XDocument(
            new XElement("mxfile",
                new XAttribute("host", "diagrams.net"),
                new XElement("diagram",
                    new XAttribute("id", "diagram-1"),
                    new XAttribute("name", scene.Title),
                    new XElement("mxGraphModel",
                        new XAttribute("dx", "1200"),
                        new XAttribute("dy", "800"),
                        new XAttribute("grid", "1"),
                        new XAttribute("gridSize", "10"),
                        root))));

        return doc.ToString(SaveOptions.None);
    }

    private static XElement CreateVertexCell(
        string id,
        string parent,
        string label,
        double x,
        double y,
        double w,
        double h,
        string style) =>
        new("mxCell",
            new XAttribute("id", id),
            new XAttribute("value", label),
            new XAttribute("style", style),
            new XAttribute("vertex", "1"),
            new XAttribute("parent", parent),
            new XElement("mxGeometry",
                new XAttribute("x", x.ToString("F1", CultureInfo.InvariantCulture)),
                new XAttribute("y", y.ToString("F1", CultureInfo.InvariantCulture)),
                new XAttribute("width", w.ToString("F1", CultureInfo.InvariantCulture)),
                new XAttribute("height", h.ToString("F1", CultureInfo.InvariantCulture)),
                new XAttribute("as", "geometry")));
}
