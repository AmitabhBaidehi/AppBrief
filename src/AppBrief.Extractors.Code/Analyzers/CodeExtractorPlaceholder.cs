using AppBrief.Contracts.Analysis;
using AppBrief.Contracts.Facts;

namespace AppBrief.Extractors.Code.Analyzers;

/// <summary>
/// Placeholder for C# and .NET technology code extractors to be implemented in Milestone M4.
/// </summary>
public sealed class CodeExtractorPlaceholder : ITechnologyAnalyzer
{
    /// <inheritdoc />
    public string Id => "code-extractor-placeholder";

    /// <inheritdoc />
    public string DisplayName => "Code Extractor (Placeholder)";

    /// <inheritdoc />
    public string Version => "0.1.0";

    /// <inheritdoc />
    public ValueTask<bool> DetectAsync(AnalysisContext context, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Code extractor implementation is scheduled for Milestone M4.");
    }

    /// <inheritdoc />
    public ValueTask AnalyzeAsync(AnalysisContext context, IFactWriter writer, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Code extractor implementation is scheduled for Milestone M4.");
    }
}
