namespace AppBrief.Contracts.Generation;

public enum ProcessingMode
{
    LocalOnly,
    CloudAllowed
}

public enum DataClassification
{
    Confidential,
    Synthetic
}

/// <summary>Non-secret, per-project controls for where generation requests may be sent.</summary>
public sealed record ProjectProcessingPolicy(
    ProcessingMode Mode = ProcessingMode.LocalOnly,
    DataClassification Classification = DataClassification.Confidential,
    DateTimeOffset? CloudConsentRecordedAtUtc = null,
    string? CloudDisclosureText = null)
{
    public static ProjectProcessingPolicy Default { get; } = new();

    public ProjectProcessingPolicy GrantCloudAccess(TimeProvider timeProvider, string disclosureText)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(disclosureText);
        return this with
        {
            Mode = ProcessingMode.CloudAllowed,
            CloudConsentRecordedAtUtc = timeProvider.GetUtcNow(),
            CloudDisclosureText = disclosureText.Trim()
        };
    }
}

public sealed record ProviderStatus(
    ProcessingMode Mode,
    DataClassification Classification,
    string ProviderId,
    string ModelTag,
    int MaxInputTokens = 8000);
