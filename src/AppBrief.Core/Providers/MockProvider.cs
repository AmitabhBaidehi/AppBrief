using AppBrief.Contracts.Generation;

namespace AppBrief.Core.Providers;

public sealed class MockProvider : ITextGenerationProvider
{
    private readonly OpenAiCompatibleProvider _inner;

    public MockProvider(HttpClient httpClient, string modelId = "mock-scripted")
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _inner = new OpenAiCompatibleProvider(
            new ProviderProfile("mock", "mock", new Uri("http://mock.local"), modelId, null, false, "Deterministic scripted HTTP handler."),
            httpClient,
            apiKeyResolver: static () => null);
    }

    public ProviderCapabilities GetCapabilities() => _inner.GetCapabilities();

    public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken) =>
        _inner.GenerateAsync(request, cancellationToken);
}

public enum MockHttpScenario
{
    ValidOutput,
    ServerUnavailable,
    Timeout,
    TooManyRequests,
    MalformedJson,
    MalformedHttpResponse,
    ExtraUnknownField,
    FakeFactId,
    WrongAnchor,
    SlowResponse,
    EmptyResponse
}

/// <summary>Scripted HTTP handler for deterministic provider protocol tests; it never opens a socket.</summary>
public sealed class ScriptedMockHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<MockHttpScenario> _scenarios;
    private readonly TimeSpan _slowResponseDelay;
    private readonly string? _validOutputJson;
    private readonly object _sync = new();
    private int _requestCount;
    private string? _lastRequestJson;
    private Uri? _lastRequestUri;

    public ScriptedMockHttpMessageHandler(
        IEnumerable<MockHttpScenario> scenarios,
        TimeSpan? slowResponseDelay = null,
        string? validOutputJson = null)
    {
        ArgumentNullException.ThrowIfNull(scenarios);
        _scenarios = new Queue<MockHttpScenario>(scenarios);
        _slowResponseDelay = slowResponseDelay ?? TimeSpan.FromMilliseconds(150);
        _validOutputJson = validOutputJson;
    }

    public int RequestCount => Volatile.Read(ref _requestCount);
    public string? LastRequestJson => Volatile.Read(ref _lastRequestJson);
    public Uri? LastRequestUri => Volatile.Read(ref _lastRequestUri);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _requestCount);
        Volatile.Write(ref _lastRequestUri, request.RequestUri);
        if (request.Content is not null)
        {
            Volatile.Write(ref _lastRequestJson, await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
        }

        if (request.RequestUri?.AbsolutePath.EndsWith("/api/tags", StringComparison.Ordinal) == true)
        {
            return JsonResponse("{\"models\":[{\"name\":\"qwen2.5:14b\"}]}");
        }

        var scenario = DequeueScenario();
        if (scenario == MockHttpScenario.Timeout)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken).ConfigureAwait(false);
        }

        if (scenario == MockHttpScenario.SlowResponse)
        {
            await Task.Delay(_slowResponseDelay, cancellationToken).ConfigureAwait(false);
        }

        if (scenario == MockHttpScenario.ServerUnavailable)
        {
            return new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable);
        }

        if (scenario == MockHttpScenario.TooManyRequests)
        {
            var limited = new HttpResponseMessage(System.Net.HttpStatusCode.TooManyRequests);
            limited.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.Zero);
            return limited;
        }

        if (scenario == MockHttpScenario.MalformedHttpResponse)
        {
            return JsonResponse("{");
        }

        if (request.RequestUri?.AbsolutePath.EndsWith("/api/chat", StringComparison.Ordinal) == true)
        {
            var output = scenario == MockHttpScenario.ValidOutput && _validOutputJson is not null
                ? _validOutputJson
                : GetCompletionContent(scenario);
            var ollamaResponse = new
            {
                model = "qwen2.5:14b",
                message = new { role = "assistant", content = output },
                done = true,
                prompt_eval_count = 40,
                eval_count = 18
            };
            return JsonResponse(System.Text.Json.JsonSerializer.Serialize(ollamaResponse));
        }

        var content = scenario == MockHttpScenario.ValidOutput && _validOutputJson is not null
            ? _validOutputJson
            : GetCompletionContent(scenario);
        var inputTokens = _validOutputJson is null ? 40 : Math.Max(1, (_lastRequestJson?.Length ?? 0) / 4);
        var outputTokens = _validOutputJson is null ? 18 : Math.Max(1, content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length);
        var response = new
        {
            model = "mock-scripted",
            choices = new[] { new { message = new { role = "assistant", content }, finish_reason = "stop" } },
            usage = new { prompt_tokens = inputTokens, completion_tokens = outputTokens, total_tokens = inputTokens + outputTokens }
        };
        return JsonResponse(System.Text.Json.JsonSerializer.Serialize(response));
    }

    private MockHttpScenario DequeueScenario()
    {
        lock (_sync)
        {
            return _scenarios.Count == 0 ? MockHttpScenario.ValidOutput : _scenarios.Dequeue();
        }
    }

    private static string GetCompletionContent(MockHttpScenario scenario)
    {
        const string valid = "{\"bundleId\":\"B1\",\"sectionId\":\"S1\",\"title\":\"Summary\",\"statements\":[{\"statementId\":\"ST1\",\"text\":\"The Orders table stores OrderId.\",\"classification\":\"EvidenceBased\",\"factIds\":[\"FACT-1\"],\"claimIds\":[],\"confidence\":0.9,\"reviewRequired\":false}],\"openQuestions\":[],\"limitations\":[]}";
        return scenario switch
        {
            MockHttpScenario.ValidOutput or MockHttpScenario.SlowResponse or MockHttpScenario.ServerUnavailable or MockHttpScenario.TooManyRequests or MockHttpScenario.Timeout => valid,
            MockHttpScenario.ExtraUnknownField => valid[..^1] + ",\"unexpected\":true}",
            MockHttpScenario.FakeFactId => valid.Replace("FACT-1", "FAKE-ID", StringComparison.Ordinal),
            MockHttpScenario.WrongAnchor => valid.Replace("Orders", "Customers", StringComparison.Ordinal).Replace("OrderId", "CustomerId", StringComparison.Ordinal),
            MockHttpScenario.EmptyResponse => string.Empty,
            MockHttpScenario.MalformedJson => "{ malformed model JSON",
            MockHttpScenario.MalformedHttpResponse => "{",
            _ => valid
        };
    }

    private static HttpResponseMessage JsonResponse(string json) => new(System.Net.HttpStatusCode.OK)
    {
        Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
    };
}
