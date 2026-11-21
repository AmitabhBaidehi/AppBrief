using AppBrief.Contracts.Analysis;
using AppBrief.Contracts.Facts;

namespace AppBrief.Extractors.Database.Analyzers;

/// <summary>
/// Placeholder for SQL Server database extractor to be implemented in Milestone M3.
/// </summary>
public sealed class DatabaseExtractorPlaceholder : ITechnologyAnalyzer
{
    /// <inheritdoc />
    public string Id => "database-extractor-placeholder";

    /// <inheritdoc />
    public string DisplayName => "Database Extractor (Placeholder)";

    /// <inheritdoc />
    public string Version => "0.1.0";

    /// <inheritdoc />
    public ValueTask<bool> DetectAsync(AnalysisContext context, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Database extractor implementation is scheduled for Milestone M3.");
    }

    /// <inheritdoc />
    public ValueTask AnalyzeAsync(AnalysisContext context, IFactWriter writer, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Database extractor implementation is scheduled for Milestone M3.");
    }
}
