using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AppBrief.Contracts.Diagrams;
using AppBrief.Diagrams.Engine;
using AppBrief.Diagrams.Rendering;

namespace AppBrief.App.Services;

/// <summary>Creates the SVG and print-resolution PNG used by diagrams across generated outputs.</summary>
public sealed class DiagramArtifactService : IDiagramArtifactService
{
    private readonly LayoutOrchestrator _layout;
    private readonly SvgRenderer _svg;
    private readonly PngRenderer _png;
    private readonly ConcurrentDictionary<string, DiagramImageArtifact> _cache = new(StringComparer.Ordinal);

    public DiagramArtifactService(
        LayoutOrchestrator? layout = null,
        SvgRenderer? svg = null,
        PngRenderer? png = null)
    {
        _layout = layout ?? new LayoutOrchestrator();
        _svg = svg ?? new SvgRenderer();
        _png = png ?? new PngRenderer();
    }

    public ValueTask<DiagramImageArtifact> RenderAsync(DiagramGraph graph, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(graph);
        cancellationToken.ThrowIfCancellationRequested();
        var cacheKey = ComputeCacheKey(graph);
        if (_cache.TryGetValue(cacheKey, out var cached))
        {
            return ValueTask.FromResult(cached);
        }

        var scene = _layout.Orchestrate(graph).Scene;
        var artifact = new DiagramImageArtifact(
            _svg.Render(scene),
            _png.Render(scene, scale: 300.0 / 96.0),
            graph.AltText,
            scene.TotalWidth,
            scene.TotalHeight,
            DrawIoExporter.Export(scene));
        cancellationToken.ThrowIfCancellationRequested();
        _cache.TryAdd(cacheKey, artifact);
        return ValueTask.FromResult(artifact);
    }

    private static string ComputeCacheKey(DiagramGraph graph)
    {
        var json = JsonSerializer.Serialize(graph);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }
}
