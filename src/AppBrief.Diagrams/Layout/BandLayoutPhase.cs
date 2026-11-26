using AppBrief.Contracts.Diagrams;

namespace AppBrief.Diagrams.Layout;

/// <summary>
/// Phase 8: Group and Band Mode container layout. Stacks architectural layers as horizontal container bands
/// with contained nodes positioned in wrapping rows (Presentation -> Business -> Data -> Integration -> Infrastructure).
/// </summary>
public static class BandLayoutPhase
{
    public static (double TotalWidth, double TotalHeight, List<Scene.SceneShape> Groups) Execute(
        List<LayoutNode> nodes,
        IReadOnlyList<DiagramGroup> declaredGroups,
        Styling.DiagramTheme theme,
        double maxBandWidthPx = 1100.0,
        double nodeSpacing = 24.0)
    {
        double headerMarginY = 85.0;
        double marginX = 40.0;
        double curY = headerMarginY;
        double bandWidth = Math.Max(maxBandWidthPx, 880.0);

        var groupsOut = new List<Scene.SceneShape>();

        // Layer ordering per architecture standard
        var orderedLayers = new[]
        {
            DiagramLayer.Presentation,
            DiagramLayer.BusinessAndServices,
            DiagramLayer.Data,
            DiagramLayer.Integration,
            DiagramLayer.Infrastructure
        };

        foreach (var layer in orderedLayers)
        {
            var layerNodes = nodes.Where(n => n.DomainLayer == layer).OrderBy(n => n.Id, StringComparer.Ordinal).ToList();
            if (layerNodes.Count == 0) continue;

            string groupTitle = layer switch
            {
                DiagramLayer.Presentation => "Presentation Layer",
                DiagramLayer.BusinessAndServices => "Business & Services Layer",
                DiagramLayer.Data => "Data Layer",
                DiagramLayer.Integration => "Integration & External Services",
                DiagramLayer.Infrastructure => "Infrastructure & Cross-Cutting",
                _ => layer.ToString()
            };

            double innerX = marginX + 24.0;
            double innerY = curY + 56.0;
            double rowHeight = 0.0;
            double curX = innerX;

            // Compute total row width to space nodes nicely without collision
            foreach (var node in layerNodes)
            {
                if (curX + node.Width > (marginX + bandWidth - 24.0) && curX > innerX)
                {
                    // Wrap to next line inside group
                    curX = innerX;
                    innerY += rowHeight + nodeSpacing + 12.0;
                    rowHeight = 0.0;
                }

                node.X = curX;
                node.Y = innerY;

                curX += node.Width + nodeSpacing + 20.0;
                if (node.Height > rowHeight) rowHeight = node.Height;
            }

            double groupHeight = (innerY + rowHeight + 24.0) - curY;
            var groupStyle = theme.GetGroupStyle(layer);

            var titleText = new Scene.SceneText(
                groupTitle,
                marginX + 20.0,
                curY + 22.0,
                theme.GroupTitleFontSizePt,
                theme.ForestHeader,
                IsBold: true);

            groupsOut.Add(new Scene.SceneShape(
                new Contracts.Facts.EntityId($"group_{layer}"),
                marginX,
                curY,
                bandWidth,
                groupHeight,
                groupStyle.FillHex,
                groupStyle.BorderHex,
                theme.GroupCornerRadius,
                new[] { titleText },
                IsGroup: true));

            curY += groupHeight + 110.0; // Reserve visible orthogonal routing lanes between architectural bands.
        }

        double totalW = bandWidth + (marginX * 2.0);
        double totalH = curY + 30.0;

        return (totalW, totalH, groupsOut);
    }
}
