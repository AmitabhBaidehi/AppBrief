using System.Text.Json;
using System.Text.RegularExpressions;
using AppBrief.Contracts.Facts;

namespace AppBrief.Documents.Understanding;

public sealed record CapabilitySummaryRow(
    string Capability,
    IReadOnlyList<string> Pages,
    IReadOnlyList<string> Services);

/// <summary>
/// Derives business capabilities from UI text (Site.Master nav links, ASPX titles/headers/labels/buttons, folders)
/// with resources/capability-map.json as an editable override.
/// </summary>
public static class UiCapabilityExtractor
{
    private static readonly Regex TitleRegex = new(@"<title[^>]*>\s*([^<]+?)\s*</title>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex HeadingRegex = new(@"<h[12][^>]*>\s*([^<]+?)\s*</h[12]>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex ButtonLabelRegex = new(@"(?:asp:Button|asp:Label|asp:HyperLink|asp:MenuItem)[^>]*?\bText\s*=\s*""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex MasterHrefRegex = new(@"<a[^>]*?\bhref\s*=\s*""([^""#][^""]*)""[^>]*>\s*([^<]{2,60}?)\s*</a>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IReadOnlyList<CapabilitySummaryRow> Extract(
        IReadOnlyList<Fact> facts,
        string? sourceRoot,
        string? capabilityMapPath = null)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var overrideMap = LoadCapabilityMap(capabilityMapPath);
        var pageTextSignals = ReadUiTextSignals(sourceRoot);

        var byCapability = new Dictionary<string, (HashSet<string> Pages, HashSet<string> Services)>(StringComparer.OrdinalIgnoreCase);

        void AddItem(string capability, string name, bool isService)
        {
            if (!byCapability.TryGetValue(capability, out var bucket))
            {
                bucket = (new HashSet<string>(StringComparer.OrdinalIgnoreCase), new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                byCapability[capability] = bucket;
            }
            if (isService) bucket.Services.Add(name);
            else bucket.Pages.Add(name);
        }

        foreach (var page in facts.Where(f => f.Type == EntityType.Page))
        {
            var rel = (page.Location.FilePath ?? page.Name).Replace('\\', '/');
            var uiText = pageTextSignals.FirstOrDefault(kvp => rel.EndsWith(kvp.Key, StringComparison.OrdinalIgnoreCase)).Value;
            var cap = ResolveCapability($"{rel} {page.Name} {uiText}", overrideMap);
            AddItem(cap, page.Name, isService: false);
        }

        foreach (var svc in facts.Where(f => f.Type == EntityType.ServiceOperation))
        {
            var rel = (svc.Location.FilePath ?? svc.Name).Replace('\\', '/');
            var cap = ResolveCapability($"{rel} {svc.Name}", overrideMap);
            AddItem(cap, svc.Name, isService: true);
        }

        return byCapability
            .OrderByDescending(kvp => kvp.Value.Pages.Count + kvp.Value.Services.Count)
            .ThenBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kvp => new CapabilitySummaryRow(
                kvp.Key,
                kvp.Value.Pages.OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToArray(),
                kvp.Value.Services.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToArray()))
            .ToArray();
    }

    private static Dictionary<string, string> ReadUiTextSignals(string? sourceRoot)
    {
        var signals = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(sourceRoot) || !Directory.Exists(sourceRoot)) return signals;

        foreach (var file in Directory.EnumerateFiles(sourceRoot, "*.*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(sourceRoot, file).Replace('\\', '/');
            if (Stages.FactReadFilter.IsIgnoredArtifactPath(rel)) continue;
            if (!file.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase)
                && !file.EndsWith(".master", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            try
            {
                var content = File.ReadAllText(file);
                if (file.EndsWith(".master", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (Match m in MasterHrefRegex.Matches(content))
                    {
                        var href = m.Groups[1].Value.TrimStart('~', '/');
                        var text = m.Groups[2].Value.Trim();
                        if (!string.IsNullOrWhiteSpace(href) && !string.IsNullOrWhiteSpace(text))
                        {
                            signals[href] = signals.TryGetValue(href, out var prev) ? $"{prev} {text}" : text;
                        }
                    }
                    continue;
                }

                var parts = new List<string>();
                var title = TitleRegex.Match(content);
                if (title.Success) parts.Add(title.Groups[1].Value.Trim());
                foreach (Match h in HeadingRegex.Matches(content).Take(2)) parts.Add(h.Groups[1].Value.Trim());
                foreach (Match b in ButtonLabelRegex.Matches(content).Take(4)) parts.Add(b.Groups[1].Value.Trim());
                if (parts.Count > 0)
                {
                    signals[rel] = string.Join(" ", parts);
                }
            }
            catch (IOException) { }
        }
        return signals;
    }

    private static string ResolveCapability(string combinedText, Dictionary<string, string> overrideMap)
    {
        foreach (var kvp in overrideMap)
        {
            if (combinedText.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase))
            {
                return kvp.Value;
            }
        }
        return "Other";
    }

    private static Dictionary<string, string> LoadCapabilityMap(string? explicitPath)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(explicitPath)) candidates.Add(explicitPath);
        candidates.Add(Path.Combine(AppContext.BaseDirectory, "resources", "capability-map.json"));
        candidates.Add(Path.Combine(Directory.GetCurrentDirectory(), "resources", "capability-map.json"));

        foreach (var path in candidates)
        {
            if (File.Exists(path))
            {
                try
                {
                    var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path));
                    if (dict is not null) return dict;
                }
                catch (Exception ex) when (ex is IOException or JsonException) { }
            }
        }
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }
}
