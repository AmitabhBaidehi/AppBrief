namespace AppBrief.Core.Providers;

/// <summary>
/// The ordered providers a run falls back to when the selected provider/model fails. Settings shows
/// this same order, so the plan must be the one the run actually uses.
/// </summary>
public static class ProviderFailoverPlan
{
    /// <summary>Builds the failover order for one primary profile, excluding providers with no model.</summary>
    public static IReadOnlyList<ProviderProfile> Order(
        ProviderProfile primary,
        IEnumerable<ProviderProfile> profiles,
        IReadOnlySet<string>? disabledBuiltInIds = null,
        IReadOnlyDictionary<string, string>? modelTags = null)
    {
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(profiles);

        var disabled = disabledBuiltInIds ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var alternatives = profiles
            .GroupBy(profile => profile.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.Last())
            .Where(profile => profile.Enabled
                && !disabled.Contains(profile.Id)
                && !string.Equals(profile.Id, primary.Id, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(profile.Kind, "mock", StringComparison.OrdinalIgnoreCase))
            .Select(profile => profile with { ModelId = ResolveModel(profile, modelTags) })
            .Where(profile => !string.IsNullOrWhiteSpace(profile.ModelId))
            .OrderBy(profile => profile.Id, StringComparer.Ordinal)
            .ToList();

        // A local provider stays the last resort when the primary is a cloud provider.
        if (primary.IsCloud)
        {
            var local = alternatives.FirstOrDefault(profile => profile.Id.Equals("ollama", StringComparison.OrdinalIgnoreCase));
            if (local is not null)
            {
                alternatives.Remove(local);
                alternatives.Add(local);
            }
        }

        return alternatives;
    }

    private static string ResolveModel(ProviderProfile profile, IReadOnlyDictionary<string, string>? modelTags) =>
        modelTags is not null && modelTags.TryGetValue(profile.Id, out var tag) && !string.IsNullOrWhiteSpace(tag)
            ? tag.Trim()
            : profile.ModelId.Trim();
}
