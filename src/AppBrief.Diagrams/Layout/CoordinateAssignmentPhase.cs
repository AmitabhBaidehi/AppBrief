using AppBrief.Contracts.Diagrams;

namespace AppBrief.Diagrams.Layout;

/// <summary>
/// Phase 6 & 7: Assigns 2D canvas coordinates (X, Y) to nodes respecting width and height budgets,
/// compacting layers, and supporting both Direction.TopToBottom and Direction.LeftToRight.
/// </summary>
public static class CoordinateAssignmentPhase
{
    public static (double TotalWidth, double TotalHeight, bool ExceedsBudget, string? Reason) Execute(
        List<List<LayoutNode>> layers,
        DiagramDirection direction,
        double maxWidthBudgetPx = 1400.0,
        double minNodeSpacing = 28.0,
        double layerSpacing = 55.0)
    {
        double headerMarginY = 100.0; // Margin for Title, Caption, and top routing gutter
        double marginX = 35.0;

        if (direction == DiagramDirection.TopToBottom)
        {
            double curY = headerMarginY;
            double maxLayerWidth = 0.0;

            foreach (var layer in layers)
            {
                if (layer.Count == 0) continue;

                double layerHeight = layer.Max(n => n.Height);
                double totalNodesWidth = layer.Sum(n => n.Width) + (Math.Max(0, layer.Count - 1) * minNodeSpacing);

                if (totalNodesWidth > maxLayerWidth)
                {
                    maxLayerWidth = totalNodesWidth;
                }

                double curX = marginX;
                foreach (var node in layer)
                {
                    node.X = curX;
                    node.Y = curY + ((layerHeight - node.Height) / 2.0); // center vertically in rank
                    curX += node.Width + minNodeSpacing;
                }

                curY += layerHeight + layerSpacing;
            }

            double totalW = maxLayerWidth + (marginX * 2.0);
            double totalH = curY - layerSpacing + 50.0;

            bool exceeds = totalW > maxWidthBudgetPx;
            string? reason = exceeds ? $"Layout width {totalW:F1}px exceeds maximum print budget {maxWidthBudgetPx:F1}px." : null;

            return (totalW, totalH, exceeds, reason);
        }
        else // LeftToRight
        {
            double curX = marginX;
            double maxRankHeight = 0.0;

            foreach (var rank in layers)
            {
                if (rank.Count == 0) continue;

                double rankWidth = rank.Max(n => n.Width);
                double totalNodesHeight = rank.Sum(n => n.Height) + (Math.Max(0, rank.Count - 1) * minNodeSpacing);

                if (totalNodesHeight > maxRankHeight)
                {
                    maxRankHeight = totalNodesHeight;
                }

                double curY = headerMarginY;
                foreach (var node in rank)
                {
                    node.X = curX + ((rankWidth - node.Width) / 2.0);
                    node.Y = curY;
                    curY += node.Height + minNodeSpacing;
                }

                curX += rankWidth + layerSpacing;
            }

            double totalW = curX - layerSpacing + marginX;
            double totalH = maxRankHeight + headerMarginY + 50.0;

            bool exceeds = totalW > maxWidthBudgetPx;
            string? reason = exceeds ? $"Layout width {totalW:F1}px exceeds maximum print budget {maxWidthBudgetPx:F1}px." : null;

            return (totalW, totalH, exceeds, reason);
        }
    }
}
