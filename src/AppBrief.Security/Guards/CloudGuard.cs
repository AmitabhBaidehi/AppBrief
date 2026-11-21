using AppBrief.Contracts.Security;

namespace AppBrief.Security.Guards;

/// <summary>
/// Placeholder implementation for cloud restrictions.
/// </summary>
public sealed class CloudGuard : ICloudGuard
{
    /// <inheritdoc />
    public ProcessingMode ActiveMode => ProcessingMode.OfflineLocal;

    /// <inheritdoc />
    public bool IsCloudAllowed(string projectId)
    {
        // Phase 1: Cloud is strictly disabled by default (FR-SEC-01, FR-SEC-02, AT-18).
        return false;
    }
}
