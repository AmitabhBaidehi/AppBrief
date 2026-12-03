using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Pipeline;
using AppBrief.Contracts.Serialization;
using AppBrief.Core.Providers;
using AppBrief.Documents.Context;
using AppBrief.Documents.Model;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Validation;
using AppBrief.Extractors.Code.Stage;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class AppBrief2EngineeringTests
{
    private static readonly string[] SingleFactId = ["FACT_1"];
    private static readonly int[] AiDocumentNumbers = [10, 11, 12];
    [Test]
    public async Task OllamaProvider_DetectsLengthTruncation_AsResponseTruncated()
    {
        var payload = JsonSerializer.Serialize(new
        {
            model = "qwen2.5-coder:3b",
            message = new { role = "assistant", content = "{\"sectionId\":\"architecture\",\"statements\":[{\"statementId\":\"ST-1\"" },
            done_reason = "length",
            prompt_eval_count = 1200,
            eval_count = 2048
        });
        using var handler = new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        });
        using var client = new HttpClient(handler);
        var profile = new ProviderProfile("ollama", "ollama", new Uri("http://localhost:11434"), "qwen2.5-coder:3b", null, false, "test", MaxInputTokens: 4000);
        var provider = new OllamaProvider(profile, client);

        var result = await provider.GenerateAsync(
            new GenerationRequest("proj", "b1", "architecture", "Prompt", 2048, "AISectionOutput"),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorCode, Is.EqualTo("RESPONSE_TRUNCATED"));
            Assert.That(result.FinishReason, Is.EqualTo("length"));
            Assert.That(result.OutputTokens, Is.EqualTo(2048));
        });
    }

    [Test]
    public async Task OpenAiCompatibleProvider_DetectsLengthTruncation_WithoutWastingSchemaRetry()
    {
        var calls = 0;
        var payload = JsonSerializer.Serialize(new
        {
            id = "chatcmpl-1",
            model = "gemini-2.5-flash",
            choices = new[]
            {
                new
                {
                    index = 0,
                    message = new { role = "assistant", content = "{\"sectionId\":\"architecture\",\"statements\":[{\"statementId\":\"ST-1\"" },
                    finish_reason = "length"
                }
            },
            usage = new { prompt_tokens = 1500, completion_tokens = 2048 }
        });
        using var handler = new StubHttpHandler(_ =>
        {
            Interlocked.Increment(ref calls);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
        });
        using var client = new HttpClient(handler);
        var profile = new ProviderProfile("gemini", "openai-compatible", new Uri("https://example.invalid/v1"), "gemini-2.5-flash", "GEMINI_API_KEY", true, "test", MaxInputTokens: 8000);
        var provider = new OpenAiCompatibleProvider(profile, client, apiKeyResolver: () => "test-key");

        var result = await provider.GenerateAsync(
            new GenerationRequest("proj", "b1", "architecture", "Prompt", 2048, "AISectionOutput"),
            CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorCode, Is.EqualTo("RESPONSE_TRUNCATED"));
            Assert.That(result.FinishReason, Is.EqualTo("length"));
        });
    }

    [Test]
    public async Task ChunkedContextSummarizer_CoversAllOverflowChunks_AndCachesLlmMapSummaries()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-MapReduce-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var facts = Enumerable.Range(1, 60)
                .Select(i => new Fact(
                    EntityIdGenerator.Compute(EntityType.Type, $"Module{i % 5}.Service{i:D2}"),
                    i % 10 == 0 ? EntityType.Table : EntityType.Type,
                    $"Module{i % 5}.Service{i:D2}",
                    $"Service{i:D2}",
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    new SourceLocation(FilePath: $"Module{i % 5}/Service{i:D2}.cs", LineNumber: i * 10),
                    "Roslyn",
                    "1.0",
                    "h"))
                .ToArray();

            var primaryFacts = new[] { ContextPackBuilder.ToEvidenceFact(facts[0]) };
            var primaryBundle = new EvidenceBundle(
                "bundle-primary",
                "proj-1",
                "Architecture",
                primaryFacts,
                Array.Empty<EvidenceClaim>(),
                new[] { facts[0].Id.Value },
                Array.Empty<string>(),
                2000,
                "Hld.architecture.v2",
                DateTimeOffset.UtcNow);

            var calls = 0;
            using var handler = new StubHttpHandler(_ =>
            {
                Interlocked.Increment(ref calls);
                var payload = JsonSerializer.Serialize(new
                {
                    model = "qwen2.5-coder:3b",
                    message = new { role = "assistant", content = "{\"summary\":\"Summarized module overflow facts.\"}" },
                    done_reason = "stop",
                    prompt_eval_count = 250,
                    eval_count = 40
                });
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
            });
            using var client = new HttpClient(handler);
            var profile = new ProviderProfile("ollama", "ollama", new Uri("http://localhost:11434"), "qwen2.5-coder:3b", null, false, "test", MaxInputTokens: 2000);
            var provider = new OllamaProvider(profile, client);
            var runtime = new ProviderRuntime(provider, new ProviderStatus(ProcessingMode.LocalOnly, DataClassification.Synthetic, "ollama", "qwen2.5-coder:3b", 2000));
            var cacheDir = Path.Combine(root, "cache");

            var claims1 = await ChunkedContextSummarizer.SummarizeOverflowAsync(
                facts, primaryBundle, runtime, "proj-1", "qwen2.5-coder:3b", cacheDir, false, null, CancellationToken.None);
            var firstCallCount = calls;

            var claims2 = await ChunkedContextSummarizer.SummarizeOverflowAsync(
                facts, primaryBundle, runtime, "proj-1", "qwen2.5-coder:3b", cacheDir, false, null, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(claims1.Count, Is.GreaterThan(7)); // > 6 chunks + cross-module + system synthesis
                Assert.That(claims1.Any(c => c.ClaimId == "cross-module-synthesis"), Is.True);
                Assert.That(claims1.Any(c => c.ClaimId == "system-overflow-synthesis"), Is.True);
                Assert.That(firstCallCount, Is.GreaterThan(0));
                Assert.That(calls, Is.EqualTo(firstCallCount)); // 2nd run served from disk cache
                Assert.That(claims2.Count, Is.EqualTo(claims1.Count));
            });
        }
        finally
        {
            try
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
            catch (IOException)
            {
                // SQLite file handle release can be deferred on Windows.
            }
        }
    }

    [Test]
    public async Task ChunkedContextSummarizer_StopsLiveMapCallsAfterTheFirstProviderFailure()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-MapReduceFailFast-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var facts = Enumerable.Range(1, 60)
                .Select(i => new Fact(
                    EntityIdGenerator.Compute(EntityType.Type, $"Module{i % 5}.Service{i:D2}"),
                    i % 10 == 0 ? EntityType.Table : EntityType.Type,
                    $"Module{i % 5}.Service{i:D2}",
                    $"Service{i:D2}",
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    new SourceLocation(FilePath: $"Module{i % 5}/Service{i:D2}.cs", LineNumber: i * 10),
                    "Roslyn",
                    "1.0",
                    "h"))
                .ToArray();

            var primaryFacts = new[] { ContextPackBuilder.ToEvidenceFact(facts[0]) };
            var primaryBundle = new EvidenceBundle(
                "bundle-primary",
                "proj-1",
                "Architecture",
                primaryFacts,
                Array.Empty<EvidenceClaim>(),
                new[] { facts[0].Id.Value },
                Array.Empty<string>(),
                2000,
                "Hld.architecture.v2",
                DateTimeOffset.UtcNow);

            var calls = 0;
            using var handler = new StubHttpHandler(_ =>
            {
                Interlocked.Increment(ref calls);
                return new HttpResponseMessage(HttpStatusCode.TooManyRequests)
                {
                    Content = new StringContent("{\"error\":\"rate limited\"}", Encoding.UTF8, "application/json")
                };
            });
            using var client = new HttpClient(handler);
            var profile = new ProviderProfile("ollama", "ollama", new Uri("http://localhost:11434"), "qwen2.5-coder:3b", null, false, "test", MaxInputTokens: 2000);
            var provider = new OllamaProvider(profile, client);
            var runtime = new ProviderRuntime(provider, new ProviderStatus(ProcessingMode.LocalOnly, DataClassification.Synthetic, "ollama", "qwen2.5-coder:3b", 2000));

            var claims = await ChunkedContextSummarizer.SummarizeOverflowAsync(
                facts, primaryBundle, runtime, "proj-1", "qwen2.5-coder:3b", Path.Combine(root, "cache"), false, null, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(calls, Is.LessThanOrEqualTo(2), "One failed map call must stop the calls for the remaining chunks");
                Assert.That(claims.Any(c => c.Status == "Summarized"), Is.True, "The remaining chunks keep their deterministic digest");
                Assert.That(claims.Any(c => c.ClaimId == "system-overflow-synthesis"), Is.True);
            });
        }
        finally
        {
            try
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
            catch (IOException)
            {
                // SQLite file handle release can be deferred on Windows.
            }
        }
    }

    [Test]
    public void DocumentQualityGateEvaluator_DetectsUnsupportedClaims_MissingInfo_AndCrossDocConsistency()
    {
        var doc1 = new DocumentModel(
            new DocumentMetadata("SRS", "ProjectAlpha", "D03", "1.0", DateTimeOffset.UtcNow),
            new[]
            {
                new DocumentSection("System context", new DocumentElement[]
                {
                    new ClassifiedParagraphElement("Claims without facts.", "EvidenceBased")
                }, FactIds: Array.Empty<string>()),
                new DocumentSection("Assumptions", new DocumentElement[]
                {
                    new ClassifiedParagraphElement("Not found in analysed inputs.", "Unknown")
                }, FactIds: SingleFactId)
            });

        var doc2 = new DocumentModel(
            new DocumentMetadata("HLD", "ProjectBeta", "D04", "1.0", DateTimeOffset.UtcNow),
            new[]
            {
                new DocumentSection("Architecture", new DocumentElement[]
                {
                    new ClassifiedParagraphElement("Valid cited statement.", "EvidenceBased")
                }, FactIds: SingleFactId)
            });

        var report = DocumentQualityGateEvaluator.Evaluate(doc1);
        var consistency = DocumentQualityGateEvaluator.EvaluateCrossDocumentConsistency(new[] { doc1, doc2 });

        Assert.Multiple(() =>
        {
            Assert.That(report.UnsupportedClaimCount, Is.EqualTo(1));
            Assert.That(report.MissingInformationCount, Is.EqualTo(1));
            Assert.That(report.CompletenessScore, Is.EqualTo(100.0));
            Assert.That(report.PassesGate(), Is.False);
            Assert.That(consistency.IsConsistent, Is.False);
            Assert.That(consistency.Warnings.Any(w => w.Contains("Inconsistent project names", StringComparison.Ordinal)), Is.True);
        });
    }

    [Test]
    public async Task GoldenWebFormsBenchmark_SmallMediumCloudAndRecovery()
    {
        var repoRoot = FindRepositoryRoot();
        var sourceRoot = Path.Combine(repoRoot, "tests", "fixtures", "golden-webforms");
        Assert.That(Directory.Exists(sourceRoot), Is.True, "golden-webforms fixture must exist");

        var profiles = new[]
        {
            (Label: "SmallOffline(4k)", ProviderId: "ollama", Model: "qwen2.5-coder:3b", MaxTokens: 4000, SimulateTruncationOnce: true),
            (Label: "MediumOffline(8k)", ProviderId: "ollama", Model: "qwen2.5-coder:14b", MaxTokens: 8192, SimulateTruncationOnce: false),
            (Label: "FreeCloud(8k)", ProviderId: "gemini", Model: "gemini-2.5-flash", MaxTokens: 8000, SimulateTruncationOnce: false)
        };

        var root = Path.Combine(Path.GetTempPath(), "AppBrief-Benchmark-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var factDb = Path.Combine(root, "facts.db");
            var covDb = Path.Combine(root, "coverage.db");
            await using (var factStore = new SqliteFactStore(factDb))
            {
                await factStore.InitializeAsync();
                await using (var ledger = new SqliteCoverageLedger(covDb))
                {
                    await ledger.InitializeAsync();

                    var progress = new NullProgress();
                    await new CodeInventoryStage(factStore, ledger, sourceRoot).ExecuteAsync(progress, CancellationToken.None);
                    await new CSharpExtractorStage(factStore, ledger, sourceRoot).ExecuteAsync(progress, CancellationToken.None);
                    await new WebFormsMarkupStage(factStore, ledger, sourceRoot).ExecuteAsync(progress, CancellationToken.None);

                    // Seed representative SQL Server schema & stored procedure facts for WebForms+SQL benchmark.
                    await factStore.SaveBatchAsync(new (Fact, IEnumerable<Relationship>?)[]
                    {
                        (new Fact(EntityIdGenerator.Compute(EntityType.Table, "dbo.Orders"), EntityType.Table, "dbo.Orders", "Orders", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(DatabaseObject: "dbo.Orders"), "SqlCatalog", "1.0", "h1"), null),
                        (new Fact(EntityIdGenerator.Compute(EntityType.Procedure, "dbo.usp_CreateOrder"), EntityType.Procedure, "dbo.usp_CreateOrder", "usp_CreateOrder", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(DatabaseObject: "dbo.usp_CreateOrder"), "ScriptDom", "1.0", "h2"), null)
                    }, CancellationToken.None);
                }

                foreach (var p in profiles)
                {
                    var profileRoot = Path.Combine(root, p.ProviderId + "-" + p.MaxTokens);
                    var outDir = Path.Combine(profileRoot, "out");
                    Directory.CreateDirectory(outDir);

                    var provider = new BenchmarkSectionProvider(p.ProviderId, p.Model, p.SimulateTruncationOnce);
                    var runtime = new ProviderRuntime(provider, new ProviderStatus(ProcessingMode.LocalOnly, DataClassification.Synthetic, p.ProviderId, p.Model, p.MaxTokens));

                    var sw = Stopwatch.StartNew();
                    var producedPaths = new List<string>();
                    foreach (var docNum in AiDocumentNumbers)
                    {
                        var producer = new MultiSectionAiDocumentProducer(docNum, factStore, "GoldenShop", "proj-goldenshop", profileRoot, runtime, p.Model);
                        var paths = await producer.ProduceAsync(outDir, CancellationToken.None);
                        producedPaths.AddRange(paths);
                    }
                    sw.Stop();

                    Assert.Multiple(() =>
                    {
                        Assert.That(producedPaths, Has.Count.EqualTo(3));
                        Assert.That(producedPaths.All(File.Exists), Is.True);
                        Assert.That(provider.TruncationsRecovered, Is.EqualTo(p.SimulateTruncationOnce ? 1 : 0));
                        Assert.That(provider.InputTokensTotal, Is.GreaterThan(0));
                        Assert.That(provider.OutputTokensTotal, Is.GreaterThan(0));
                    });

                    await TestContext.Out.WriteLineAsync(
                        $"BENCHMARK | {p.Label,-18} | Docs=3 | Calls={provider.Calls,2} | InTok={provider.InputTokensTotal,6} | OutTok={provider.OutputTokensTotal,5} | TruncRecovered={provider.TruncationsRecovered} | Time={sw.Elapsed.TotalSeconds:F2}s");
                }
            }
        }
        finally
        {
            try
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
            catch (IOException)
            {
                // SQLite file handle release can be deferred on Windows.
            }
        }
    }

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "AppBrief.slnx")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new DirectoryNotFoundException("Could not locate AppBrief.slnx");
    }

    private sealed class StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }

    private sealed class BenchmarkSectionProvider(string providerId, string modelTag, bool simulateTruncationOnce) : ITextGenerationProvider
    {
        private int _calls;
        private int _schemaCalls;
        private int _truncations;
        private int _inTokens;
        private int _outTokens;

        public int Calls => _calls;
        public int TruncationsRecovered => _truncations;
        public int InputTokensTotal => _inTokens;
        public int OutputTokensTotal => _outTokens;

        public ProviderCapabilities GetCapabilities() => new(false, true, true, 8192, 4096, providerId, modelTag);

        public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            if (request.JsonSchemaName is null)
            {
                Interlocked.Add(ref _inTokens, 300);
                Interlocked.Add(ref _outTokens, 45);
                return Task.FromResult(new GenerationResult(true, "{\"summary\":\"Summarized module overflow facts.\"}", null, null, 300, 45, TimeSpan.FromMilliseconds(5), providerId, modelTag, "stop"));
            }

            if (simulateTruncationOnce && Interlocked.Increment(ref _schemaCalls) == 1)
            {
                Interlocked.Increment(ref _truncations);
                return Task.FromResult(new GenerationResult(false, null, "RESPONSE_TRUNCATED", "Simulated length truncation.", 900, 2048, TimeSpan.FromMilliseconds(10), providerId, modelTag, "length"));
            }

            var marker = "Bundle: ";
            var idx = request.Prompt.IndexOf(marker, StringComparison.Ordinal);
            var bundle = ContractJsonSerializer.Deserialize<EvidenceBundle>(request.Prompt[(idx + marker.Length)..]);
            var fact = bundle.Facts[0];
            var output = new AISectionOutput(
                bundle.BundleId,
                request.SectionId,
                request.SectionId,
                new List<AISectionStatement>
                {
                    new(
                        "ST-1",
                        $"Evidence-backed analysis for {request.SectionId} referencing '{fact.Name}'.",
                        "EvidenceBased",
                        new[] { fact.FactId },
                        Array.Empty<string>(),
                        0.95,
                        false)
                },
                Array.Empty<string>(),
                Array.Empty<string>());

            var inTok = Math.Max(100, request.Prompt.Length / 4);
            var outTok = 85;
            Interlocked.Add(ref _inTokens, inTok);
            Interlocked.Add(ref _outTokens, outTok);
            return Task.FromResult(new GenerationResult(true, ContractJsonSerializer.Serialize(output), null, null, inTok, outTok, TimeSpan.FromMilliseconds(12), providerId, modelTag, "stop"));
        }
    }

    private sealed class NullProgress : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
        public void ReportLog(RunLogEntry entry) { }
    }
}
