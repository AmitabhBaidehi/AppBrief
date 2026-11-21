using AppBrief.Diagrams.Formatting;
using AppBrief.Diagrams.Measurement;
using AppBrief.Diagrams.Styling;

namespace AppBrief.Diagrams.Layout;

/// <summary>
/// Phase 1: Calculates node bounding box dimensions using wrapped titles, ERD column rows, and font metrics.
/// </summary>
public static class NodeSizingPhase
{
    public static void Execute(
        IEnumerable<LayoutNode> nodes,
        ITextMeasurer measurer,
        DiagramTheme theme,
        double maxNodeWidthPx = 240.0)
    {
        ArgumentNullException.ThrowIfNull(measurer);
        ArgumentNullException.ThrowIfNull(theme);

        foreach (var node in nodes.Where(n => !n.IsDummy))
        {
            // Wrap title lines cleanly
            var wrappedLines = LabelWrapper.WrapLabel(
                node.Title,
                measurer,
                theme.NodeTitleFontSizePt,
                isBold: true,
                maxWidthPx: maxNodeWidthPx,
                maxLines: 3);

            node.WrappedTitleLines = wrappedLines;

            double maxW = 110.0;
            foreach (var line in wrappedLines)
            {
                var (lw, _) = measurer.MeasureText(line, theme.NodeTitleFontSizePt, isBold: true);
                if (lw + 28.0 > maxW) maxW = lw + 28.0;
            }

            double totalH = 20.0 + (wrappedLines.Count * 18.0);

            foreach (var body in node.BodyLines)
            {
                var (bw, _) = measurer.MeasureText(body, theme.NodeBodyFontSizePt, isBold: false);
                if (bw + 28.0 > maxW) maxW = bw + 28.0;
                totalH += 18.0;
            }

            node.Width = maxW;
            node.Height = totalH;
        }
    }
}
