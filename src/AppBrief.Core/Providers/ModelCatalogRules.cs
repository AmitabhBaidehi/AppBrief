namespace AppBrief.Core.Providers;

/// <summary>
/// Provider-aware rules that keep a discovered model list honest: only models the provider
/// actually offers for text chat are shown, and nothing is labelled "best for" without evidence.
/// </summary>
public static class ModelCatalogRules
{
    /// <summary>Model families the provider no longer serves at all; ids from these are never offered.</summary>
    private static readonly string[] GeminiRetiredPrefixes =
    {
        "gemini-pro",
        "gemini-1.0",
        "gemini-1.5",
        "text-bison",
        "chat-bison",
        "code-bison"
    };

    /// <summary>Non-chat endpoints a model list usually mixes in; they cannot write a document.</summary>
    private static readonly string[] UtilityMarkers =
    {
        "embedding",
        "embed-",
        "whisper",
        "-tts",
        "tts-",
        "speech",
        "transcribe",
        "moderation",
        "rerank",
        "guard",
        "dall-e",
        "gpt-image",
        "imagen",
        "-image",
        "image-",
        "veo-",
        "sora",
        "-audio",
        "audio-",
        "native-audio",
        "realtime",
        "-live",
        "aqa",
        "text-to-",
        "deplot",
        "kosmos",
        "antigravity",
        "deep-research",
        "computer-use",
        "learnlm",
        "robotics",
        "lyria"
    };

    /// <summary>Gets a value indicating whether the model is a non-chat utility endpoint.</summary>
    public static bool IsUtilityModel(string modelId) =>
        !string.IsNullOrWhiteSpace(modelId)
        && UtilityMarkers.Any(marker => modelId.Contains(marker, StringComparison.OrdinalIgnoreCase));

    /// <summary>Gets a value indicating whether the provider has retired this model id.</summary>
    public static bool IsKnownRetired(string providerId, string modelId)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            return false;
        }

        var id = StripModelsPrefix(modelId);
        return providerId.ToUpperInvariant() switch
        {
            "GEMINI" => GeminiRetiredPrefixes.Any(prefix => id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)),
            _ => false
        };
    }

    /// <summary>
    /// Gemini's model list returns ids such as "models/gemini-2.5-flash", but the chat endpoint only
    /// accepts "gemini-2.5-flash". Keeping the prefixed form made a valid model fail with HTTP 404,
    /// so every id is normalized before it is shown, saved or sent.
    /// </summary>
    public static string NormalizeModelId(string providerId, string? modelId)
    {
        var id = modelId?.Trim() ?? string.Empty;
        return providerId.ToUpperInvariant() switch
        {
            "GEMINI" => StripModelsPrefix(id),
            _ => id
        };
    }

    /// <summary>
    /// Gets a value indicating whether the model is genuinely usable on the provider's free use:
    /// OpenRouter only exposes its ":free" variants, every other configured provider is limited to
    /// the models its own list returns.
    /// </summary>
    public static bool IsFreeModel(string providerId, string modelId) =>
        providerId.ToUpperInvariant() switch
        {
            "OPENROUTER" => modelId.Contains(":free", StringComparison.OrdinalIgnoreCase),
            _ => true
        };

    /// <summary>Gets the truthful availability label shown beside a model.</summary>
    public static string AvailabilityLabel(string providerId, bool isLocal)
    {
        if (isLocal)
        {
            return "Local";
        }

        return providerId.ToUpperInvariant() switch
        {
            "GEMINI" or "GROQ" => "Free tier",
            "OPENROUTER" => "Free",
            "NVIDIA" => "Trial credits",
            _ => "Provider account"
        };
    }

    private static string StripModelsPrefix(string modelId)
    {
        var id = modelId.Trim();
        return id.StartsWith("models/", StringComparison.OrdinalIgnoreCase) ? id["models/".Length..] : id;
    }
}
