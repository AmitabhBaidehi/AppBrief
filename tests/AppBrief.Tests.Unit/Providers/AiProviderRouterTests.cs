using AppBrief.Contracts.Generation;
using AppBrief.Core.Providers;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Providers;

[TestFixture]
public sealed class AiProviderRouterTests
{
    private static readonly string[] DefaultP2Order = { "p2" };
    private static readonly string[] DefaultMockOrder = { "mock" };
    private static readonly string[] OverviewRouteOrder = { "p1", "p2" };

    private sealed class StubProvider(string id, Func<GenerationRequest, GenerationResult> handler) : ITextGenerationProvider
    {
        public ProviderCapabilities GetCapabilities() => new(false, true, true, 4096, 1024, id, id + "-model");
        public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken) => Task.FromResult(handler(request));
    }

    [Test]
    public async Task RouteAsync_UsesTaskRoute_AndFailsOverOnProviderError()
    {
        var providers = new Dictionary<string, ITextGenerationProvider>(StringComparer.OrdinalIgnoreCase)
        {
            ["p1"] = new StubProvider("p1", req => new GenerationResult(false, null, "RATE_LIMIT", "429", 10, 0, TimeSpan.FromMilliseconds(5), "p1", "m1")),
            ["p2"] = new StubProvider("p2", req => new GenerationResult(true, "{\"ok\":true}", null, null, 20, 15, TimeSpan.FromMilliseconds(10), "p2", "m2")),
        };
        var routes = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["ProjectOverview"] = OverviewRouteOrder
        };

        var router = new AiProviderRouter(providers, DefaultP2Order, routes, maxParallelism: 2);
        var req = new GenerationRequest("proj", "b1", "s1", "prompt", 512, "ProjectSummary.v1");

        var routed = await router.RouteAsync(req, "ProjectOverview", CancellationToken.None);
        Assert.That(routed.Result.Success, Is.True);
        Assert.That(routed.Result.ProviderName, Is.EqualTo("p2"));
        Assert.That(routed.Attempts.Count, Is.EqualTo(2));

        var telemetry = router.GetTelemetry();
        Assert.That(telemetry.TotalRequests, Is.EqualTo(1));
        Assert.That(telemetry.SucceededRequests, Is.EqualTo(1));
        Assert.That(telemetry.FailoverCount, Is.EqualTo(1));
        Assert.That(telemetry.TotalInputTokens, Is.EqualTo(30));
        Assert.That(telemetry.TotalOutputTokens, Is.EqualTo(15));
    }

    [Test]
    public async Task ExecuteBatchAsync_CompletesAllRequestsWithBoundedParallelism()
    {
        var providers = new Dictionary<string, ITextGenerationProvider>(StringComparer.OrdinalIgnoreCase)
        {
            ["mock"] = new StubProvider("mock", req => new GenerationResult(true, "{}", null, null, 5, 5, TimeSpan.FromMilliseconds(1), "mock", "m"))
        };
        var router = new AiProviderRouter(providers, DefaultMockOrder, maxParallelism: 2);
        var batch = Enumerable.Range(1, 5)
            .Select(i => (new GenerationRequest("p", "b", $"s{i}", "hi", 100, null), (string?)null))
            .ToList();

        var results = await router.ExecuteBatchAsync(batch, CancellationToken.None);
        Assert.That(results.Count, Is.EqualTo(5));
        Assert.That(results.All(r => r.Result.Success), Is.True);
    }
}
