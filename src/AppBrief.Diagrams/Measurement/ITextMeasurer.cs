using System.Drawing;

namespace AppBrief.Diagrams.Measurement;

/// <summary>
/// Service providing text measurement based on font family and size.
/// </summary>
public interface ITextMeasurer
{
    /// <summary>
    /// Measures the bounding width and height of a single line of text.
    /// </summary>
    /// <param name="text">The string to measure.</param>
    /// <param name="fontSizePt">Font size in points.</param>
    /// <param name="isBold">Whether the font is bold.</param>
    /// <returns>Width and height in points/pixels.</returns>
    (double Width, double Height) MeasureText(string text, double fontSizePt, bool isBold = false);
}
