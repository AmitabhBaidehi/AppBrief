using System.Text.Json;
using AppBrief.Contracts.Generation;
using AppBrief.Core.Providers;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Providers;

[TestFixture]
public sealed class ProviderTests
{
    [Test]
    public void DefaultProfiles_KeepCloudModelsEmptyAndMarkUrlsUnverified()
    {
        var catalog = ProviderProfileCatalog.Load(FindProfileFile());

        Assert.Multiple(() =>
        {
            foreach (var id in new List<string> { "gemini", "groq", "openrouter", "nvidia" })
            {
                var profile = catalog.Get(id);
                Assert.That(profile.IsCloud, Is.True);
                Assert.That(profile.ModelId, Is.Empty);
                Assert.That(profile.Comment, Does.Contain("Not verified against live service"));
                Assert.That(profile.ApiKeyEnvVar, Is.Not.Empty);
            }

            Assert.That(catalog.Get("ollama").BaseUrl.AbsoluteUri, Is.EqualTo("http://localhost:11434/"));
            Assert.That(catalog.Get("ollama").IsCloud, Is.False);
            Assert.That(catalog.Get("ollama").MaxInputTokens, Is.EqualTo(4000));
            Assert.That(catalog.Get("groq").MaxInputTokens, Is.EqualTo(8000));
            Assert.That(catalog.Get("mock").IsCloud, Is.False);
        });
    }

    [Test]
    public async Task OpenAiCompatibleProvider_SendsBearerMessagesTemperatureAndMaxTokens()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var profile = CloudProfile();
        var provider = new OpenAiCompatibleProvider(profile, client, () => "CANARY-SECRET-123");

        var result = await provider.GenerateAsync(Request(), CancellationToken.None);
        using var body = JsonDocument.Parse(handler.LastRequestJson!);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.InputTokens, Is.EqualTo(40));
            Assert.That(result.OutputTokens, Is.EqualTo(18));
            Assert.That(body.RootElement.GetProperty("model").GetString(), Is.EqualTo("model-test"));
            Assert.That(body.RootElement.GetProperty("temperature").GetDouble(), Is.EqualTo(0.2));
            Assert.That(body.RootElement.GetProperty("max_tokens").GetInt32(), Is.EqualTo(256));
            Assert.That(handler.LastRequestJson, Does.Not.Contain("CANARY-SECRET-123"));
        });
    }

    [TestCase(MockHttpScenario.ServerUnavailable)]
    [TestCase(MockHttpScenario.TooManyRequests)]
    public async Task TransientHttpFailure_IsRetriedExactlyOnce(MockHttpScenario scenario)
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { scenario, MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var provider = new OpenAiCompatibleProvider(LocalProfile(), client, retryDelay: TimeSpan.Zero);

        var result = await provider.GenerateAsync(Request(), CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(handler.RequestCount, Is.EqualTo(2));
    }

    [Test]
    public async Task PersistentServerFailure_ReturnsSafeFailureAfterOneRetry()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ServerUnavailable, MockHttpScenario.ServerUnavailable });
        using var client = new HttpClient(handler);
        var provider = new OpenAiCompatibleProvider(CloudProfile(), client, () => "CANARY-SECRET-123", retryDelay: TimeSpan.Zero);

        var result = await provider.GenerateAsync(Request(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorCode, Is.EqualTo("HTTP_503"));
            Assert.That(result.ErrorMessage, Does.Not.Contain("CANARY-SECRET-123"));
            Assert.That(handler.RequestCount, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task CloudProfileWithoutModelTag_FailsWithoutGuessingOrSending()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var profile = CloudProfile() with { ModelId = string.Empty };
        var provider = new OpenAiCompatibleProvider(profile, client, () => "test-key");

        var result = await provider.GenerateAsync(Request() with { ModelTag = null }, CancellationToken.None);

        Assert.That(result.ErrorCode, Is.EqualTo("MODEL_REQUIRED"));
        Assert.That(handler.RequestCount, Is.Zero);
    }

    [Test]
    public async Task Timeout_IsRetriedExactlyOnce()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.Timeout, MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromMilliseconds(30) };
        var provider = new OpenAiCompatibleProvider(LocalProfile(), client, retryDelay: TimeSpan.Zero);

        var result = await provider.GenerateAsync(Request(), CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(handler.RequestCount, Is.EqualTo(2));
    }

    [Test]
    public async Task SchemaInvalidOutput_GetsOneRetryWithOnlyValidationErrorsAdded()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ExtraUnknownField, MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var provider = new OpenAiCompatibleProvider(LocalProfile(), client, retryDelay: TimeSpan.Zero);
        var request = Request() with { JsonSchemaName = "AISectionOutput" };

        var result = await provider.GenerateAsync(request, CancellationToken.None);
        using var body = JsonDocument.Parse(handler.LastRequestJson!);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(handler.RequestCount, Is.EqualTo(2));
            Assert.That(body.RootElement.GetProperty("messages")[1].GetProperty("content").GetString(), Does.Contain("does not satisfy"));
        });
    }

    [Test]
    public async Task MalformedHttpResponse_ReturnsSafeFailure()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.MalformedHttpResponse });
        using var client = new HttpClient(handler);
        var provider = new OpenAiCompatibleProvider(LocalProfile(), client);

        var result = await provider.GenerateAsync(Request(), CancellationToken.None);

        Assert.That(result.ErrorCode, Is.EqualTo("MALFORMED_RESPONSE"));
    }

    [Test]
    public async Task Ollama_UsesApiChatJsonModeAndDiscoversInstalledModelNames()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var provider = new OllamaProvider(new ProviderProfile("ollama", "ollama", new Uri("http://localhost:11434"), "", null, false, "test", 8192), client);
        var capabilities = await provider.DiscoverCapabilitiesAsync(CancellationToken.None);
        var result = await provider.GenerateAsync(Request() with { ModelTag = "qwen2.5:14b" }, CancellationToken.None);
        using var body = JsonDocument.Parse(handler.LastRequestJson!);

        Assert.Multiple(() =>
        {
            Assert.That(capabilities.ModelTag, Is.EqualTo("qwen2.5:14b"));
            Assert.That(result.Success, Is.True);
            Assert.That(result.InputTokens, Is.EqualTo(40));
            Assert.That(body.RootElement.GetProperty("stream").GetBoolean(), Is.False);
            Assert.That(body.RootElement.GetProperty("format").GetString(), Is.EqualTo("json"));
            Assert.That(body.RootElement.GetProperty("options").GetProperty("num_predict").GetInt32(), Is.EqualTo(256));
            Assert.That(body.RootElement.GetProperty("options").GetProperty("num_ctx").GetInt32(), Is.EqualTo(8192));
        });
    }

    private static ProviderProfile CloudProfile() =>
        new("test-cloud", "openai-compatible", new Uri("https://provider.invalid/v1"), "model-test", "TEST_KEY", true, "test");

    private static ProviderProfile LocalProfile() =>
        new("test-local", "openai-compatible", new Uri("http://mock.local"), "model-test", null, false, "test");

    private static GenerationRequest Request() =>
        new("P1", "B1", "S1", "Return valid JSON.", 256, null);

    private static string FindProfileFile()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, ProviderProfileCatalog.DefaultFileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Provider profiles file was not found from the test directory.");
    }
}
