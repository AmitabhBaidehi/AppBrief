using System.Globalization;
using System.Security;
using System.Text;
using AppBrief.Diagrams.Scene;
using AppBrief.Diagrams.Styling;

namespace AppBrief.Diagrams.Rendering;

/// <summary>
/// Deterministic SVG renderer converting DiagramScene directly into SVG markup (FR-DGM-03).
/// </summary>
public sealed class SvgRenderer
{
    private readonly DiagramTheme _theme;

    public SvgRenderer(DiagramTheme? theme = null)
    {
        _theme = theme ?? DiagramTheme.Default;
    }

    public string Render(DiagramScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);

        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();

        // SVG Root with viewBox and accessibility elements
        sb.AppendFormat(inv, "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{0:F2}\" height=\"{1:F2}\" viewBox=\"0 0 {0:F2} {1:F2}\">\n",
            scene.TotalWidth, scene.TotalHeight);

        // Accessibility tags
        sb.AppendFormat(inv, "  <title>{0}</title>\n", SecurityElement.Escape(scene.Title));
        sb.AppendFormat(inv, "  <desc>{0}</desc>\n", SecurityElement.Escape(scene.AltText));

        // Embedded Defs for Arrowhead marker
        sb.Append("  <defs>\n");
        sb.Append("    <marker id=\"arrow\" viewBox=\"0 0 10 10\" refX=\"9\" refY=\"5\" markerWidth=\"6\" markerHeight=\"6\" orient=\"auto-start-reverse\">\n");
        sb.AppendFormat(inv, "      <path d=\"M 0 1 L 10 5 L 0 9 z\" fill=\"{0}\" />\n", _theme.InkPrimary);
        sb.Append("    </marker>\n");
        sb.Append("  </defs>\n");

        // Background canvas
        sb.AppendFormat(inv, "  <rect width=\"100%\" height=\"100%\" fill=\"{0}\" />\n", _theme.BackgroundCream);

        // Header Title and Caption
        sb.AppendFormat(inv, "  <text x=\"32.00\" y=\"40.00\" font-family=\"{0}\" font-size=\"{1:F2}pt\" font-weight=\"bold\" fill=\"{2}\">{3}</text>\n",
            _theme.FontTitle, _theme.TitleFontSizePt, _theme.ForestHeader, SecurityElement.Escape(scene.Title));

        if (!string.IsNullOrWhiteSpace(scene.Caption))
        {
            sb.AppendFormat(inv, "  <text x=\"32.00\" y=\"60.00\" font-family=\"{0}\" font-size=\"{1:F2}pt\" fill=\"{2}\">{3}</text>\n",
                _theme.FontBody, _theme.CaptionFontSizePt, _theme.TextMuted, SecurityElement.Escape(scene.Caption));
        }

        // Render Groups (drawn first as background containers)
        if (scene.Groups != null)
        {
            foreach (var group in scene.Groups.OrderBy(g => g.Y).ThenBy(g => g.X))
            {
                RenderGroup(sb, group, inv);
            }
        }

        // Render Shapes (sorted stably by Y then X for deterministic markup)
        foreach (var shape in scene.Shapes.OrderBy(s => s.Y).ThenBy(s => s.X))
        {
            RenderShape(sb, shape, inv);
        }

        // Render Connectors
        foreach (var conn in scene.Connectors.OrderBy(c => c.SourceId.Value).ThenBy(c => c.TargetId.Value))
        {
            RenderConnector(sb, conn, inv);
        }

        // Render Legend (if present)
        foreach (var legend in scene.LegendShapes)
        {
            RenderShape(sb, legend, inv);
        }

        sb.Append("</svg>\n");
        return sb.ToString();
    }

    private void RenderShape(StringBuilder sb, SceneShape shape, CultureInfo inv)
    {
        sb.AppendFormat(inv, "  <g id=\"shape_{0}\" data-role=\"node\" data-id=\"{0}\">\n", SecurityElement.Escape(shape.Id.Value));
        sb.AppendFormat(inv, "    <rect x=\"{0:F2}\" y=\"{1:F2}\" width=\"{2:F2}\" height=\"{3:F2}\" rx=\"{4:F2}\" ry=\"{4:F2}\" fill=\"{5}\" stroke=\"{6}\" stroke-width=\"1.5\" />\n",
            shape.X, shape.Y, shape.Width, shape.Height, shape.CornerRadius, shape.FillHex, shape.BorderHex);

        foreach (var text in shape.TextRuns)
        {
            var weight = text.IsBold ? " font-weight=\"bold\"" : string.Empty;
            double measuredW = text.MeasuredWidth > 0 ? text.MeasuredWidth : (text.Text.Length * 6.5);
            var textLengthAttr = string.Format(inv, " textLength=\"{0:F2}\" lengthAdjust=\"spacingAndGlyphs\"", measuredW);

            sb.AppendFormat(inv, "    <text data-role=\"node-text\" x=\"{0:F2}\" y=\"{1:F2}\" font-family=\"{2}\" font-size=\"{3:F2}pt\" fill=\"{4}\"{5}{6}>{7}</text>\n",
                text.X, text.Y, _theme.FontBody, text.FontSizePt, text.ColorHex, weight, textLengthAttr, SecurityElement.Escape(text.Text));
        }

        sb.Append("  </g>\n");
    }

    private void RenderGroup(StringBuilder sb, SceneShape group, CultureInfo inv)
    {
        sb.AppendFormat(inv, "  <g id=\"group_{0}\" data-role=\"group\" data-id=\"{0}\">\n", SecurityElement.Escape(group.Id.Value));
        sb.AppendFormat(inv, "    <rect x=\"{0:F2}\" y=\"{1:F2}\" width=\"{2:F2}\" height=\"{3:F2}\" rx=\"{4:F2}\" ry=\"{4:F2}\" fill=\"{5}\" stroke=\"{6}\" stroke-width=\"1.5\" />\n",
            group.X, group.Y, group.Width, group.Height, group.CornerRadius, group.FillHex, group.BorderHex);

        foreach (var text in group.TextRuns)
        {
            double measuredW = text.MeasuredWidth > 0 ? text.MeasuredWidth : (text.Text.Length * 7.5);
            var textLengthAttr = string.Format(inv, " textLength=\"{0:F2}\" lengthAdjust=\"spacingAndGlyphs\"", measuredW);
            sb.AppendFormat(inv, "    <text data-role=\"group-title\" x=\"{0:F2}\" y=\"{1:F2}\" font-family=\"{2}\" font-size=\"{3:F2}pt\" font-weight=\"bold\" fill=\"{4}\"{5}>{6}</text>\n",
                text.X, text.Y, _theme.FontBody, text.FontSizePt, text.ColorHex, textLengthAttr, SecurityElement.Escape(text.Text));
        }

        sb.Append("  </g>\n");
    }

    private void RenderConnector(StringBuilder sb, SceneConnector conn, CultureInfo inv)
    {
        if (conn.Points.Count < 2) return;

        var pathData = new StringBuilder();
        pathData.AppendFormat(inv, "M {0:F2} {1:F2}", conn.Points[0].X, conn.Points[0].Y);
        for (int i = 1; i < conn.Points.Count; i++)
        {
            pathData.AppendFormat(inv, " L {0:F2} {1:F2}", conn.Points[i].X, conn.Points[i].Y);
        }

        var dashAttr = conn.IsDashed ? " stroke-dasharray=\"5,3\"" : string.Empty;
        sb.AppendFormat(inv, "  <path data-role=\"edge\" data-from=\"{0}\" data-to=\"{1}\" d=\"{2}\" stroke=\"{3}\" stroke-width=\"1.5\" fill=\"none\" marker-end=\"url(#arrow)\"{4} />\n",
            SecurityElement.Escape(conn.SourceId.Value), SecurityElement.Escape(conn.TargetId.Value), pathData, conn.StrokeHex, dashAttr);

        if (conn.Label != null)
        {
            double measuredW = conn.Label.MeasuredWidth > 0 ? conn.Label.MeasuredWidth : (conn.Label.Text.Length * 6.5);
            if (conn.Label.IsPadded)
            {
                double padMarginX = 3.0;
                double padMarginY = 2.0;
                double padW = measuredW + (padMarginX * 2.0);
                double padH = (conn.Label.FontSizePt * 1.25) + (padMarginY * 2.0);
                double padX = conn.Label.X - (measuredW / 2.0) - padMarginX;
                double padY = conn.Label.Y - (conn.Label.FontSizePt * 0.9) - padMarginY;
                sb.AppendFormat(inv, "  <rect data-role=\"edge-label-pad\" data-from=\"{0}\" data-to=\"{1}\" x=\"{2:F2}\" y=\"{3:F2}\" width=\"{4:F2}\" height=\"{5:F2}\" fill=\"{6}\" stroke=\"none\" rx=\"2.0\" ry=\"2.0\" />\n",
                    SecurityElement.Escape(conn.SourceId.Value), SecurityElement.Escape(conn.TargetId.Value),
                    padX, padY, padW, padH, _theme.PaperContent);
            }

            var textLengthAttr = string.Format(inv, " textLength=\"{0:F2}\" lengthAdjust=\"spacingAndGlyphs\"", measuredW);
            sb.AppendFormat(inv, "  <text data-role=\"edge-label\" data-from=\"{0}\" data-to=\"{1}\" x=\"{2:F2}\" y=\"{3:F2}\" font-family=\"{4}\" font-size=\"{5:F2}pt\" fill=\"{6}\" text-anchor=\"middle\"{7}>{8}</text>\n",
                SecurityElement.Escape(conn.SourceId.Value), SecurityElement.Escape(conn.TargetId.Value),
                conn.Label.X, conn.Label.Y, _theme.FontBody, conn.Label.FontSizePt, conn.Label.ColorHex, textLengthAttr, SecurityElement.Escape(conn.Label.Text));
        }
    }
}
