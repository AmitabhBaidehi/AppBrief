using System.Globalization;
using System.Text.RegularExpressions;

namespace AppBrief.Documents.Naming;

/// <summary>
/// Generates deterministic deliverable file names according to configurable pattern (FR-EXP-09).
/// Supported tokens: {project}, {document}, {date}, {rev}.
/// Invalid file name characters are sanitized deterministically.
/// </summary>
public static partial class DocumentFileNaming
{
    private static readonly char[] InvalidChars = Path.GetInvalidFileNameChars();

    public const string DefaultPattern = "{project}-{document}-{date}-{rev}";

    public static string GenerateFileName(
        string projectName,
        string documentName,
        DateTimeOffset date,
        string revision,
        string extension,
        string pattern = DefaultPattern)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(documentName);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);
        ArgumentException.ThrowIfNullOrWhiteSpace(extension);

        var dateStr = date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var sanitizedProject = Sanitize(projectName);
        var sanitizedDocument = Sanitize(documentName);
        var sanitizedRev = Sanitize(revision);

        var name = pattern
            .Replace("{project}", sanitizedProject, StringComparison.OrdinalIgnoreCase)
            .Replace("{document}", sanitizedDocument, StringComparison.OrdinalIgnoreCase)
            .Replace("{date}", dateStr, StringComparison.OrdinalIgnoreCase)
            .Replace("{rev}", sanitizedRev, StringComparison.OrdinalIgnoreCase);

        var sanitizedBase = Sanitize(name);
        var cleanExt = extension.TrimStart('.');
        return $"{sanitizedBase}.{cleanExt}";
    }

    public static string Sanitize(string input)
    {
        if (string.IsNullOrEmpty(input)) return "unnamed";

        var chars = input.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (InvalidChars.Contains(chars[i]) || char.IsWhiteSpace(chars[i]) || chars[i] == '/' || chars[i] == '\\' || chars[i] == ':' || chars[i] == '(' || chars[i] == ')')
            {
                chars[i] = '_';
            }
        }

        var result = new string(chars);
        result = CollapseUnderscoresRegex().Replace(result, "_").Trim('_');
        return string.IsNullOrEmpty(result) ? "item" : result;
    }

    [GeneratedRegex("_+")]
    private static partial Regex CollapseUnderscoresRegex();
}
