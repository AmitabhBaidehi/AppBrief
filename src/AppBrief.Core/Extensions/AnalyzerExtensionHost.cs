using AppBrief.Contracts.Extensions;
using AppBrief.Contracts.Facts;

namespace AppBrief.Core.Extensions;

/// <summary>
/// Validates extension version compatibility and executes analyzer extensions with strict failure isolation (FR-EXT-01).
/// </summary>
public sealed class AnalyzerExtensionHost
{
    private readonly List<IAnalyzerExtension> _extensions = new();

    public Version HostVersion { get; }

    public AnalyzerExtensionHost(Version? hostVersion = null, IEnumerable<IAnalyzerExtension>? extensions = null)
    {
        HostVersion = hostVersion ?? new Version(1, 0, 0);
        if (extensions is not null)
        {
            foreach (var ext in extensions)
            {
                Register(ext);
            }
        }
    }

    public IReadOnlyList<IAnalyzerExtension> Extensions => _extensions;

    public AnalyzerCompatibilityResult CheckCompatibility(AnalyzerExtensionDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        if (string.IsNullOrWhiteSpace(descriptor.ExtensionId))
        {
            return new AnalyzerCompatibilityResult(descriptor.ExtensionId ?? string.Empty, false, "ExtensionId is required.");
        }

        if (descriptor.MinHostVersion > HostVersion)
        {
            return new AnalyzerCompatibilityResult(
                descriptor.ExtensionId,
                false,
                $"Extension requires host v{descriptor.MinHostVersion}, current host is v{HostVersion}.");
        }

        return new AnalyzerCompatibilityResult(descriptor.ExtensionId, true, null);
    }

    public AnalyzerCompatibilityResult Register(IAnalyzerExtension extension)
    {
        ArgumentNullException.ThrowIfNull(extension);
        var check = CheckCompatibility(extension.Descriptor);
        if (check.IsCompatible)
        {
            _extensions.RemoveAll(e => string.Equals(e.Descriptor.ExtensionId, extension.Descriptor.ExtensionId, StringComparison.OrdinalIgnoreCase));
            _extensions.Add(extension);
        }
        return check;
    }

    public async Task<IReadOnlyList<AnalyzerExtensionOutcome>> ExecuteAllAsync(
        string sourceRoot,
        string projectName,
        string runVersion,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(runVersion);

        var outcomes = new List<AnalyzerExtensionOutcome>();
        foreach (var ext in _extensions.OrderBy(e => e.Descriptor.ExtensionId, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var compat = CheckCompatibility(ext.Descriptor);
            if (!compat.IsCompatible)
            {
                outcomes.Add(new AnalyzerExtensionOutcome(
                    ext.Descriptor.ExtensionId,
                    Executed: false,
                    Succeeded: false,
                    compat.Reason,
                    Array.Empty<Fact>()));
                continue;
            }

            try
            {
                var outcome = await ext.AnalyzeAsync(sourceRoot, projectName, runVersion, cancellationToken).ConfigureAwait(false);
                outcomes.Add(outcome);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or NotSupportedException or UnauthorizedAccessException or FormatException)
            {
                outcomes.Add(new AnalyzerExtensionOutcome(
                    ext.Descriptor.ExtensionId,
                    Executed: true,
                    Succeeded: false,
                    ex.Message,
                    Array.Empty<Fact>()));
            }
        }

        return outcomes;
    }
}
