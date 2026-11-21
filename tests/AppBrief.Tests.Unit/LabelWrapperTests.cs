using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Formatting;
using AppBrief.Diagrams.Measurement;
using AppBrief.Diagrams.Rendering;
using AppBrief.Diagrams.Scene;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public class LabelWrapperTests
{
    private sealed class DummyMeasurer : ITextMeasurer
    {
        public (double Width, double Height) MeasureText(string text, double fontSizePt, bool isBold = false)
        {
            // Simple mock: 7px width per char, 14px height
            return (text.Length * 7.0, 14.0);
        }
    }

    [Test]
    public void WrapLabel_PreservesSpecialCharacters_IncludingAmpersandAndPunctuation()
    {
        var measurer = new DummyMeasurer();
        var input = "Warehouse Inventory & Stock Control <Special> \"Quotes\" 'Single' / Path \\ Esc";

        // Wrapped with large maxWidth
        var lines = LabelWrapper.WrapLabel(input, measurer, 10.0, false, maxWidthPx: 1000.0, maxLines: 5);
        var combined = string.Join(" ", lines);

        Assert.That(combined, Does.Contain("&"));
        Assert.That(combined, Does.Contain("<Special>"));
        Assert.That(combined, Does.Contain("\"Quotes\""));
        Assert.That(combined, Does.Contain("'Single'"));
    }

    [Test]
    public void SvgRenderer_EscapesSpecialCharactersInLabels_ProducingValidXml()
    {
        var shape = new SceneShape(
            new EntityId("S1"),
            10, 10, 200, 100,
            "#ffffff", "#000000",
            8.0,
            new[]
            {
                new SceneText("Warehouse & Stock <Tag> \"Val\"", 20, 30, 10.0, "#000000", false, 150)
            });

        var scene = new DiagramScene("Title", "Cap", "Alt", 500, 300, new[] { shape }, Array.Empty<SceneConnector>(), Array.Empty<SceneShape>());

        var renderer = new SvgRenderer();
        var svg = renderer.Render(scene);

        Assert.That(svg, Does.Contain("&amp;"));
        Assert.That(svg, Does.Contain("&lt;Tag&gt;"));
        Assert.That(svg, Does.Not.Contain(" <Tag> "));

        // Verify valid XML
        var doc = new System.Xml.XmlDocument();
        doc.LoadXml(svg);
        Assert.That(doc.DocumentElement, Is.Not.Null);
    }
}
