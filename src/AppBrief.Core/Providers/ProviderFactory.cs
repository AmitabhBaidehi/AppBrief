using AppBrief.Contracts.Generation;

namespace AppBrief.Core.Providers;

public static class ProviderFactory
{
    public static ITextGenerationProvider Create(ProviderProfile profile, HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(httpClient);
        profile.Validate();

        return profile.Kind.ToUpperInvariant() switch
        {
            "OPENAI-COMPATIBLE" => new OpenAiCompatibleProvider(profile, httpClient),
            "OLLAMA" => new OllamaProvider(profile, httpClient),
            "MOCK" => new MockProvider(httpClient, profile.ModelId),
            _ => throw new ArgumentException($"Unsupported provider kind '{profile.Kind}'.", nameof(profile))
        };
    }
}
