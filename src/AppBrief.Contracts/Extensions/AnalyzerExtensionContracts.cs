using AppBrief.Contracts.Facts;

namespace AppBrief.Contracts.Extensions;

/// <summary>Versioned metadata describing an analyzer extension (FR-EXT-01).</summary>
public sealed record AnalyzerExtensionDescriptor(
    string ExtensionId,
    string Name,
    Version Version,
    Version MinHostVersion,
    IReadOnlyList<string> SupportedExtensions);

/// <summary>Compatibility check result before activating an extension (FR-EXT-01).</summary>
public sealed record AnalyzerCompatibilityResult(
    string ExtensionId,
    bool IsCompatible,
    string? Reason);

/// <summary>Result of executing an analyzer extension with fault isolation (FR-EXT-01).</summary>
public sealed record AnalyzerExtensionOutcome(
    string ExtensionId,
    bool Executed,
    bool Succeeded,
    string? ErrorMessage,
    IReadOnlyList<Fact> Facts);

/// <summary>
/// Stable contract for plug-in analyzer extensions (FR-EXT-01).
/// Extensions receive read-only source access and return extracted facts without mutating the core pipeline.
/// </summary>
public interface IAnalyzerExtension
{
    AnalyzerExtensionDescriptor Descriptor { get; }

    Task<AnalyzerExtensionOutcome> AnalyzeAsync(
        string sourceRoot,
        string projectName,
        string runVersion,
        CancellationToken cancellationToken = default);
}
