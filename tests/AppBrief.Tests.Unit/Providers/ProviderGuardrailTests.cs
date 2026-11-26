using System.Net;
using System.Text.Json;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Contracts;
using AppBrief.Core.Providers;
using AppBrief.Core.Workspace;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Providers;

[TestFixture]
public sealed class ProviderGuardrailTests
{
    [Test]
    public async Task LocalOnly_BlocksCloudAndMakesNoHttpCalls()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var runtime = ProviderAccessGate.Create(CloudProfile(), ProjectProcessingPolicy.Default, client);

        var result = await runtime.Provider.GenerateAsync(Request(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorCode, Is.EqualTo("CLOUD_DISABLED"));
            Assert.That(handler.RequestCount, Is.Zero);
            Assert.That(runtime.Status.Mode, Is.EqualTo(ProcessingMode.LocalOnly));
            Assert.That(runtime.Status.ProviderId, Is.EqualTo("cloud-test"));
        });
    }

    [Test]
    public async Task CloudAllowedWithConfidentialData_IsBlockedBeforeHttp()
    {
        var policy = GrantedPolicy(DataClassification.Confidential);
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var runtime = ProviderAccessGate.Create(CloudProfile(), policy, client);

        var result = await runtime.Provider.GenerateAsync(Request(), CancellationToken.None);

        Assert.That(result.ErrorCode, Is.EqualTo("CLOUD_DATA_CLASSIFICATION_BLOCKED"));
        Assert.That(handler.RequestCount, Is.Zero);
    }

    [Test]
    public async Task CloudAllowedWithSyntheticAndRecordedConsent_AllowsSelectedCloudProvider()
    {
        var previous = Environment.GetEnvironmentVariable("APPBRIEF_TEST_CLOUD_KEY");
        Environment.SetEnvironmentVariable("APPBRIEF_TEST_CLOUD_KEY", "CANARY-SECRET-123");
        try
        {
            using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ValidOutput });
            using var client = new HttpClient(handler);
            var policy = GrantedPolicy(DataClassification.Synthetic);
            var runtime = ProviderAccessGate.Create(CloudProfile(), policy, client);

            var result = await runtime.Provider.GenerateAsync(Request(), CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(result.Success, Is.True);
                Assert.That(handler.RequestCount, Is.EqualTo(1));
                Assert.That(runtime.Status.Mode, Is.EqualTo(ProcessingMode.CloudAllowed));
                Assert.That(runtime.Status.Classification, Is.EqualTo(DataClassification.Synthetic));
                Assert.That(runtime.Status.ModelTag, Is.EqualTo("model-test"));
                Assert.That(runtime.StatusFor(Request() with { ModelTag = "request-model" }).ModelTag, Is.EqualTo("request-model"));
                Assert.That(policy.CloudConsentRecordedAtUtc, Is.EqualTo(DateTimeOffset.Parse("2026-11-26T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture)));
                Assert.That(policy.CloudDisclosureText, Does.Contain("Synthetic fixture data"));
            });
        }
        finally
        {
            Environment.SetEnvironmentVariable("APPBRIEF_TEST_CLOUD_KEY", previous);
        }
    }

    [Test]
    public async Task LocalOnly_BlocksNonLocalProviderHostBeforeHandlerCanSend()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var profile = new ProviderProfile("remote-ollama", "ollama", new Uri("http://ollama-host:11434"), "qwen-test", null, false, "test");
        var runtime = ProviderAccessGate.Create(profile, ProjectProcessingPolicy.Default, client);

        var result = await runtime.Provider.GenerateAsync(Request(), CancellationToken.None);

        Assert.That(result.ErrorCode, Is.EqualTo("NON_LOCAL_NETWORK_BLOCKED"));
        Assert.That(handler.RequestCount, Is.Zero);
    }

    [Test]
    public void LocalOnly_BlocksRemoteOllamaCapabilityDiscoveryBeforeHttp()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var profile = new ProviderProfile("remote-ollama", "ollama", new Uri("http://ollama-host:11434"), "", null, false, "test");
        var runtime = ProviderAccessGate.Create(profile, ProjectProcessingPolicy.Default, client);

        Assert.ThrowsAsync<ProviderAccessDeniedException>(async () =>
            await runtime.DiscoverCapabilitiesAsync(CancellationToken.None));
        Assert.That(handler.RequestCount, Is.Zero);
    }

    [Test]
    public async Task LocalOnly_AllowsLoopbackProviderWithoutAnyNonLocalDestination()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var profile = new ProviderProfile("ollama-local", "openai-compatible", new Uri("http://127.0.0.1:11434/v1"), "model-test", null, false, "test");
        var runtime = ProviderAccessGate.Create(profile, ProjectProcessingPolicy.Default, client);

        var result = await runtime.Provider.GenerateAsync(Request(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(handler.RequestCount, Is.EqualTo(1));
            Assert.That(handler.LastRequestUri!.IsLoopback, Is.True);
        });
    }

    [Test]
    public async Task LocalOnlyHasNoNonLocalOutboundCallAndDoesNotFallbackToCloud()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ValidOutput });
        using var client = new HttpClient(handler);
        var runtime = ProviderAccessGate.Create(CloudProfile(), ProjectProcessingPolicy.Default, client);

        var result = await runtime.Provider.GenerateAsync(Request(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo("CLOUD_DISABLED"));
            Assert.That(runtime.Status.ProviderId, Is.EqualTo("cloud-test"));
            Assert.That(handler.RequestCount, Is.Zero);
        });
    }

    [Test]
    public async Task ApiKeyCanary_IsAbsentFromFailureResultAndSerializedResult()
    {
        var previous = Environment.GetEnvironmentVariable("APPBRIEF_TEST_CLOUD_KEY");
        Environment.SetEnvironmentVariable("APPBRIEF_TEST_CLOUD_KEY", "CANARY-SECRET-123");
        try
        {
            using var handler = new CanaryFailureHandler();
            using var client = new HttpClient(handler);
            var policy = GrantedPolicy(DataClassification.Synthetic);
            var runtime = ProviderAccessGate.Create(CloudProfile(), policy, client);
            var result = await runtime.Provider.GenerateAsync(Request(), CancellationToken.None);
            var serialized = JsonSerializer.Serialize(result);

            Assert.Multiple(() =>
            {
                Assert.That(result.Success, Is.False);
                Assert.That(result.ErrorMessage, Does.Not.Contain("CANARY-SECRET-123"));
                Assert.That(serialized, Does.Not.Contain("CANARY-SECRET-123"));
                Assert.That(handler.RequestCount, Is.EqualTo(2));
            });
        }
        finally
        {
            Environment.SetEnvironmentVariable("APPBRIEF_TEST_CLOUD_KEY", previous);
        }
    }

    [TestCase(MockHttpScenario.FakeFactId, CitationIssueCodes.UnknownId)]
    [TestCase(MockHttpScenario.WrongAnchor, CitationIssueCodes.AnchorMismatch)]
    public async Task MockCitationScenarios_AreRejectedAndDowngraded(MockHttpScenario scenario, string expectedCode)
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { scenario });
        using var client = new HttpClient(handler);
        var provider = new MockProvider(client);
        var generated = await provider.GenerateAsync(Request(), CancellationToken.None);
        var validator = new CitationValidator(new ContractSchemaValidator());
        var result = validator.ValidateJson(generated.OutputJson!, Bundle(), Facts(), Claims(), out var normalized);

        Assert.Multiple(() =>
        {
            Assert.That(generated.Success, Is.True);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Issues.Any(issue => issue.Code == expectedCode), Is.True);
            Assert.That(result.AcceptedStatementCount, Is.Zero);
            Assert.That(normalized!.Statements[0].Classification, Is.EqualTo("Unknown"));
            Assert.That(normalized.Statements[0].ReviewRequired, Is.True);
        });
    }

    [Test]
    public async Task MockExtraField_IsRejectedByRawValidatorAndDowngraded()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.ExtraUnknownField });
        using var client = new HttpClient(handler);
        var generated = await new MockProvider(client).GenerateAsync(Request(), CancellationToken.None);
        var result = new CitationValidator(new ContractSchemaValidator())
            .ValidateJson(generated.OutputJson!, Bundle(), Facts(), Claims(), out var normalized);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Issues.Any(issue => issue.Code == CitationIssueCodes.SchemaInvalid), Is.True);
            Assert.That(normalized!.Statements[0].Classification, Is.EqualTo("Unknown"));
            Assert.That(normalized.Statements[0].ReviewRequired, Is.True);
        });
    }

    [Test]
    public async Task MockMalformedModelJson_IsRejectedWithoutAcceptingAnyStatement()
    {
        using var handler = new ScriptedMockHttpMessageHandler(new[] { MockHttpScenario.MalformedJson });
        using var client = new HttpClient(handler);
        var generated = await new MockProvider(client).GenerateAsync(Request(), CancellationToken.None);
        var result = new CitationValidator(new ContractSchemaValidator())
            .ValidateJson(generated.OutputJson!, Bundle(), Facts(), Claims(), out var normalized);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.AcceptedStatementCount, Is.Zero);
            Assert.That(result.Issues.Any(issue => issue.Code == CitationIssueCodes.SchemaInvalid), Is.True);
            Assert.That(normalized, Is.Null);
        });
    }

    [Test]
    public void NewWorkspace_PersistsDefaultLocalOnlyConfidentialPolicy()
    {
        var workspaceRoot = Path.Combine(Path.GetTempPath(), "AppBrief-provider-policy-" + Guid.NewGuid().ToString("N"));
        try
        {
            var workspace = new WorkspaceService();
            workspace.CreateWorkspace(workspaceRoot, "Synthetic test project");
            var project = workspace.ReadProjectFile(workspaceRoot);

            Assert.That(project.ProcessingPolicy, Is.EqualTo(ProjectProcessingPolicy.Default));
        }
        finally
        {
            if (Directory.Exists(workspaceRoot))
            {
                Directory.Delete(workspaceRoot, recursive: true);
            }
        }
    }

    [Test]
    public void WorkspacePersistsCloudConsentTimestampAndDisclosure()
    {
        var workspaceRoot = Path.Combine(Path.GetTempPath(), "AppBrief-provider-consent-" + Guid.NewGuid().ToString("N"));
        try
        {
            var workspace = new WorkspaceService();
            workspace.CreateWorkspace(workspaceRoot, "Synthetic consent test");
            var project = workspace.ReadProjectFile(workspaceRoot);
            var policy = GrantedPolicy(DataClassification.Synthetic);
            workspace.SaveProjectFile(workspaceRoot, project with { ProcessingPolicy = policy });

            var persisted = workspace.ReadProjectFile(workspaceRoot).ProcessingPolicy;
            Assert.Multiple(() =>
            {
                Assert.That(persisted?.Mode, Is.EqualTo(ProcessingMode.CloudAllowed));
                Assert.That(persisted?.Classification, Is.EqualTo(DataClassification.Synthetic));
                Assert.That(persisted?.CloudConsentRecordedAtUtc, Is.EqualTo(policy.CloudConsentRecordedAtUtc));
                Assert.That(persisted?.CloudDisclosureText, Is.EqualTo(policy.CloudDisclosureText));
            });
        }
        finally
        {
            if (Directory.Exists(workspaceRoot))
            {
                Directory.Delete(workspaceRoot, recursive: true);
            }
        }
    }

    private static ProviderProfile CloudProfile() =>
        new("cloud-test", "openai-compatible", new Uri("https://provider.invalid/v1"), "model-test", "APPBRIEF_TEST_CLOUD_KEY", true, "test");

    private static ProjectProcessingPolicy GrantedPolicy(DataClassification classification) =>
        new ProjectProcessingPolicy(Classification: classification)
            .GrantCloudAccess(new FixedTimeProvider(DateTimeOffset.Parse("2026-11-26T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture)), "Synthetic fixture data may be sent to the selected cloud provider.");

    private static GenerationRequest Request() =>
        new("P1", "B1", "S1", "Return the sample section as JSON.", 256, null);

    private static EvidenceBundle Bundle() => new(
        "B1", "P1", "ProjectSummary",
        new EvidenceFact[] { new("FACT-1", "Table", "Orders", "Orders table OrderId column", Array.Empty<EvidenceSourceReference>()) },
        Array.Empty<EvidenceClaim>(),
        new List<string> { "FACT-1" },
        new List<string>(),
        2048, "1.0", DateTimeOffset.Parse("2026-11-26T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture));

    private static IReadOnlyDictionary<string, FactRecord> Facts() => new Dictionary<string, FactRecord>(StringComparer.Ordinal)
    {
        ["FACT-1"] = new("FACT-1", "Table", "Orders", "dbo.Orders table Orders OrderId column")
    };

    private static IReadOnlyDictionary<string, ClaimRecord> Claims() => new Dictionary<string, ClaimRecord>(StringComparer.Ordinal);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class CanaryFailureHandler : HttpMessageHandler
    {
        private int _requestCount;
        public int RequestCount => Volatile.Read(ref _requestCount);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _requestCount);
            throw new HttpRequestException("Connection failed while using CANARY-SECRET-123.");
        }
    }
}
