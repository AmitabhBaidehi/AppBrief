using System.Text;
using System.Text.RegularExpressions;
using AppBrief.Diagrams.Measurement;

namespace AppBrief.Diagrams.Formatting;

/// <summary>
/// Wraps node labels, titles, and identifier strings cleanly across word boundaries,
/// underscores, dots, and camelCase humps without truncating.
/// </summary>
public static class LabelWrapper
{
    /// <summary>
    /// Wraps a label into at most maxLines so that each line's measured width fits within maxWidthPx.
    /// </summary>
    /// <param name="text">Input label.</param>
    /// <param name="measurer">Text measurement service.</param>
    /// <param name="fontSizePt">Font size in points.</param>
    /// <param name="isBold">Whether bold text.</param>
    /// <param name="maxWidthPx">Maximum allowed line width in pixels.</param>
    /// <param name="maxLines">Maximum number of lines.</param>
    /// <returns>Sequence of wrapped lines.</returns>
    public static IReadOnlyList<string> WrapLabel(
        string text,
        ITextMeasurer measurer,
        double fontSizePt,
        bool isBold = false,
        double maxWidthPx = 240.0,
        int maxLines = 3)
    {
        ArgumentNullException.ThrowIfNull(measurer);

        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<string>();
        }

        var (totalW, _) = measurer.MeasureText(text, fontSizePt, isBold);
        if (totalW <= maxWidthPx)
        {
            return new[] { text };
        }

        // Tokenize into natural break tokens (words, dots, underscores, camelCase)
        var tokens = Tokenize(text);
        var lines = new List<string>();
        var currentLine = new StringBuilder();

        foreach (var token in tokens)
        {
            var candidate = currentLine.Length == 0 ? token : currentLine.ToString() + token;
            var (candW, _) = measurer.MeasureText(candidate, fontSizePt, isBold);

            if (candW <= maxWidthPx || currentLine.Length == 0)
            {
                currentLine.Append(token);
            }
            else
            {
                if (lines.Count + 1 >= maxLines)
                {
                    // Reached max line budget, keep appending to last line
                    currentLine.Append(token);
                }
                else
                {
                    lines.Add(currentLine.ToString().TrimEnd());
                    currentLine.Clear();
                    currentLine.Append(token.TrimStart());
                }
            }
        }

        if (currentLine.Length > 0)
        {
            lines.Add(currentLine.ToString().TrimEnd());
        }

        return lines;
    }

    private static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        // Tokenize into natural break tokens: words, camelCase humps, numbers, punctuation, spaces, or any other sequence
        var pattern = @"([A-Z][a-z0-9]+|[A-Z]+(?=[A-Z][a-z0-9]|\b)|[a-z0-9]+|[\._\-\&<>" + "\"" + @"'\/\\#@:;,~!\?\+\*\=\(\)\[\]\{\}]+|\s+|[^\s\w]+)";
        var matches = Regex.Matches(text, pattern);

        var matchedLen = 0;
        foreach (Match m in matches)
        {
            tokens.Add(m.Value);
            matchedLen += m.Length;
        }

        // If any characters were missed, fallback to words separated by whitespace or the raw string
        if (tokens.Count == 0 || matchedLen < text.Length)
        {
            tokens.Clear();
            var parts = Regex.Split(text, @"(?<=\s)|(?=\s)");
            foreach (var p in parts)
            {
                if (!string.IsNullOrEmpty(p))
                {
                    tokens.Add(p);
                }
            }
        }

        return tokens;
    }
}
