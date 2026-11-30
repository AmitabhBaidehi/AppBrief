using AppBrief.Contracts.Generation;

namespace AppBrief.Core.Providers;

/// <summary>Result of a provider preflight probe (FR-AI-08).</summary>
public sealed record PreflightCheckResult(
    string ProviderName,
    bool Passed,
    string? FailureReason,
    TimeSpan? Elapsed);

/// <summary>
/// Sends a lightweight structured-output probe to verify a provider can respond with valid JSON before a run starts (FR-AI-08).
/// </summary>
public static class ProviderPreflightChecker
{
    public static async Task<PreflightCheckResult> CheckAsync(
        ITextGenerationProvider provider,
        string? modelTag = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(provider);
        var caps = provider.GetCapabilities();
        var request = new GenerationRequest(
            "preflight-probe",
            "preflight",
            "Preflight",
            "Return exactly the JSON object: {\"ok\":true}",
            32,
            null,
            modelTag,
            0.0);

        var result = await provider.GenerateAsync(request, cancellationToken).ConfigureAwait(false);
        return result.Success
            ? new PreflightCheckResult(caps.ProviderName, true, null, result.Elapsed)
            : new PreflightCheckResult(caps.ProviderName, false, $"{result.ErrorCode}: {result.ErrorMessage}", result.Elapsed);
    }
}
