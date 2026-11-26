using AppBrief.Contracts.Generation;

namespace AppBrief.Core.Providers;

/// <summary>Creates one selected provider behind the project's data-handling policy; no fallback is performed.</summary>
public static class ProviderAccessGate
{
    public static ProviderRuntime Create(
        ProviderProfile profile,
        ProjectProcessingPolicy? processingPolicy,
        HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(httpClient);
        var policy = processingPolicy ?? ProjectProcessingPolicy.Default;
        var provider = ProviderFactory.Create(profile, httpClient);
        return new ProviderRuntime(
            new GatedProvider(profile, policy, provider),
            new ProviderStatus(policy.Mode, policy.Classification, profile.Id, profile.ModelId));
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
}

public sealed record ProviderRuntime(ITextGenerationProvider Provider, ProviderStatus Status)
{
    public ProviderStatus StatusFor(GenerationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Status with
        {
            ModelTag = !string.IsNullOrWhiteSpace(request.ModelTag) ? request.ModelTag : Status.ModelTag
        };
    }
}
