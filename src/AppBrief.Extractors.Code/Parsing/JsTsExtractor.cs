using System.Text.RegularExpressions;
using AppBrief.Core.Security;

namespace AppBrief.Extractors.Code.Parsing;

public sealed record DiscoveredJsEndpoint(string Kind, string Target, string RelativeFilePath, int LineNumber);

/// <summary>
/// Extracts client-side JavaScript/TypeScript AJAX endpoints and exported functions without executing code (FR-COD-09).
/// </summary>
public static class JsTsExtractor
{
    private static readonly Regex FetchRegex = new(@"\bfetch\s*\(\s*['""`]([^'""`]+)['""`]", RegexOptions.Compiled);
    private static readonly Regex AjaxRegex = new(@"\$\.ajax\s*\(\s*\{[^}]*?\burl\s*:\s*['""`]([^'""`]+)['""`]", RegexOptions.Compiled | RegexOptions.Singleline);
    private static readonly Regex AxiosRegex = new(@"\baxios\.(?:get|post|put|delete|patch)\s*\(\s*['""`]([^'""`]+)['""`]", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex ExportFnRegex = new(@"^\s*export\s+(?:async\s+)?function\s+([A-Za-z0-9_$]+)", RegexOptions.Compiled);

    public static IReadOnlyList<DiscoveredJsEndpoint> Extract(string relativeFilePath, string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var results = new List<DiscoveredJsEndpoint>();
        var lines = content.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var lineNo = i + 1;
            foreach (Match m in FetchRegex.Matches(line))
                results.Add(new DiscoveredJsEndpoint("fetch", SecretMasker.Mask(m.Groups[1].Value), relativeFilePath, lineNo));
            foreach (Match m in AxiosRegex.Matches(line))
                results.Add(new DiscoveredJsEndpoint("axios", SecretMasker.Mask(m.Groups[1].Value), relativeFilePath, lineNo));
            foreach (Match m in ExportFnRegex.Matches(line))
                results.Add(new DiscoveredJsEndpoint("export-function", m.Groups[1].Value, relativeFilePath, lineNo));
        }

        foreach (Match m in AjaxRegex.Matches(content))
        {
            results.Add(new DiscoveredJsEndpoint("jquery-ajax", SecretMasker.Mask(m.Groups[1].Value), relativeFilePath, 1));
        }

        return results;
    }
}
