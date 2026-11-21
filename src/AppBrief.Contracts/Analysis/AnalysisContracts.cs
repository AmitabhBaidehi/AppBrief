using AppBrief.Contracts.Facts;

namespace AppBrief.Contracts.Analysis;

/// <summary>
/// Context passed to a technology analyzer during detection or execution.
/// </summary>
/// <param name="SourceRootPath">Root directory of the application source code.</param>
/// <param name="DetectedFrameworks">Set of detected target frameworks or technologies.</param>
public sealed record AnalysisContext(
    string SourceRootPath,
    IReadOnlySet<string> DetectedFrameworks);

/// <summary>
/// Plug-in interface for technology-specific code analyzers (NFR-MNT-01).
/// </summary>
public interface ITechnologyAnalyzer
{
    /// <summary>
    /// Unique plug-in identifier (e.g. webforms, mvc-core, sharepoint2016).
    /// </summary>
    string Id { get; }

    /// <summary>
    /// Human-readable display name.
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    /// Analyzer version string.
    /// </summary>
    string Version { get; }

    /// <summary>
    /// Determines whether this technology is present in the specified source context.
    /// </summary>
    /// <param name="context">Analysis context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask<bool> DetectAsync(AnalysisContext context, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes analysis, producing facts to the fact writer.
    /// </summary>
    /// <param name="context">Analysis context.</param>
    /// <param name="writer">Target fact writer.</param>
    /// <param name="progress">Progress callback reporting discrete items processed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask AnalyzeAsync(
        AnalysisContext context,
        IFactWriter writer,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);
}
