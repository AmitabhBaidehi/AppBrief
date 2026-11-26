using AppBrief.Contracts.Generation;

namespace AppBrief.Core.Providers;

/// <summary>Creates one selected provider behind the project's data-handling policy; no fallback is performed.</summary>
public static class ProviderAccessGate
{
    public static ProviderRuntime Create(
        ProviderProfile profile,
        ProjectProcessingPolicy? processingPolicy,
        HttpClient httpClient,
        Func<string?>? apiKeyResolver = null)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(httpClient);
        var policy = processingPolicy ?? ProjectProcessingPolicy.Default;
        var provider = ProviderFactory.Create(profile, httpClient, apiKeyResolver);
        return new ProviderRuntime(
            new GatedProvider(profile, policy, provider),
            new ProviderStatus(policy.Mode, policy.Classification, profile.Id, profile.ModelId, profile.MaxInputTokens),
            provider is OllamaProvider ollama
                ? cancellationToken => DiscoverCapabilitiesAsync(profile, policy, ollama, cancellationToken)
                : null);
    }

    private sealed class GatedProvider(
        ProviderProfile profile,
        ProjectProcessingPolicy policy,
        ITextGenerationProvider inner) : ITextGenerationProvider
    {
        public ProviderCapabilities GetCapabilities() => inner.GetCapabilities();

        public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            var denial = GetDenial(profile, policy);
            if (denial is not null)
            {
                return Task.FromResult(new GenerationResult(
                    false,
                    null,
                    denial.Value.Code,
                    denial.Value.Message,
                    null,
                    null,
                    TimeSpan.Zero,
                    profile.Id,
                    !string.IsNullOrWhiteSpace(request.ModelTag) ? request.ModelTag : profile.ModelId));
            }

            return inner.GenerateAsync(request, cancellationToken);
        }
    }

    private static (string Code, string Message)? GetDenial(ProviderProfile profile, ProjectProcessingPolicy policy)
    {
        if (profile.IsCloud)
        {
            if (policy.Mode != ProcessingMode.CloudAllowed)
            {
                return ("CLOUD_DISABLED", "Cloud generation is disabled for this project. Enable CloudAllowed explicitly to continue.");
            }

            if (policy.Classification != DataClassification.Synthetic)
            {
                return ("CLOUD_DATA_CLASSIFICATION_BLOCKED", "Cloud generation requires this project to be classified Synthetic.");
            }

            if (policy.CloudConsentRecordedAtUtc is null || string.IsNullOrWhiteSpace(policy.CloudDisclosureText))
            {
                return ("CLOUD_CONSENT_REQUIRED", "Cloud processing requires a recorded opt-in time and disclosure.");
            }
        }

        if (policy.Mode == ProcessingMode.LocalOnly && !string.Equals(profile.Kind, "mock", StringComparison.OrdinalIgnoreCase) && !profile.BaseUrl.IsLoopback)
        {
            return ("NON_LOCAL_NETWORK_BLOCKED", "LocalOnly mode blocks requests to non-local hosts.");
        }

        return null;
    }

    private static async Task<ProviderCapabilities> DiscoverCapabilitiesAsync(
        ProviderProfile profile,
        ProjectProcessingPolicy policy,
        OllamaProvider provider,
        CancellationToken cancellationToken)
    {
        var denial = GetDenial(profile, policy);
        if (denial is not null)
        {
            throw new ProviderAccessDeniedException(denial.Value.Code, denial.Value.Message);
        }

        return await provider.DiscoverCapabilitiesAsync(cancellationToken).ConfigureAwait(false);
    }
}

public sealed record ProviderRuntime(
    ITextGenerationProvider Provider,
    ProviderStatus Status,
    Func<CancellationToken, Task<ProviderCapabilities>>? CapabilityDiscovery = null)
{
    public Task<ProviderCapabilities> DiscoverCapabilitiesAsync(CancellationToken cancellationToken) =>
        CapabilityDiscovery is null
            ? Task.FromResult(Provider.GetCapabilities())
            : CapabilityDiscovery(cancellationToken);

    public ProviderStatus StatusFor(GenerationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Status with
        {
            ModelTag = !string.IsNullOrWhiteSpace(request.ModelTag) ? request.ModelTag : Status.ModelTag
        };
    }
}

public sealed class ProviderAccessDeniedException : InvalidOperationException
{
    public ProviderAccessDeniedException() : this("PROVIDER_ACCESS_DENIED", "Provider access denied.") { }

    public ProviderAccessDeniedException(string message) : this("PROVIDER_ACCESS_DENIED", message) { }

    public ProviderAccessDeniedException(string message, Exception innerException)
        : this("PROVIDER_ACCESS_DENIED", message, innerException) { }

    internal ProviderAccessDeniedException(string code, string message) : base(message)
    {
        Code = code;
    }

    private ProviderAccessDeniedException(string code, string message, Exception innerException) : base(message, innerException)
    {
        Code = code;
    }

    public string Code { get; }
}
