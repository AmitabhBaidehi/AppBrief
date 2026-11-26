using System;
using System.Collections.Immutable;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppBrief.App.Run;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Pipeline;
using AppBrief.Contracts.Serialization;
using AppBrief.Core.Providers;
using AppBrief.Core.Workspace;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Validation;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class D01ThinSliceEndToEndTests
{
    private static readonly ImmutableHashSet<int> SelectedD01 = ImmutableHashSet.Create(16);
    [Test]
    public async Task GoldenWebFormsAnalysisThenD01_WritesValidatedDocxWithoutNetworkCalls()
    {
        var repoRoot = FindRepositoryRoot();
        var fixture = Path.Combine(repoRoot, "tests", "fixtures", "golden-webforms");
        var workspaceRoot = Path.Combine(repoRoot, "artifacts", "D01-E2E-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspaceRoot);
        var workspace = new WorkspaceService();
        var layout = workspace.CreateWorkspace(workspaceRoot, "GoldenWebForms", inputPaths: new[] { fixture });
        workspace.SaveProjectFile(workspaceRoot, workspace.ReadProjectFile(workspaceRoot) with { ProviderProfileId = "ollama", ProviderModelTag = "mock-dynamic" });
        var provider = new DynamicEvidenceProvider();
        var host = new PipelineRunHost(workspace, providerRuntimeFactory: (profile, policy) => new ProviderRuntime(
            provider,
            new ProviderStatus(policy?.Mode ?? ProcessingMode.LocalOnly, policy?.Classification ?? DataClassification.Confidential, profile.Id, "mock-dynamic", profile.MaxInputTokens)));
        using var live = new LiveRunViewModel(host, new RecordingDispatcher(), new FakeConfirmation(), TimeProvider.System);
        host.AttachArtifactSink(live);
        try
        {
            var request = new RunRequest(workspaceRoot, "GoldenWebForms", fixture, null, null, SelectedD01);
            await live.StartAsync(request).ConfigureAwait(false);
            var outcome = host.LastDocumentOutcome;
            Assert.That(outcome, Is.Not.Null);
            Assert.That(outcome!.Produced, Has.Count.EqualTo(1));
            Assert.That(outcome.Produced.Single().DocumentNumber, Is.EqualTo(16));
            Assert.That(outcome.Failed, Is.Empty);
            Assert.That(provider.Calls, Is.EqualTo(1));
            Assert.That(provider.EstimatedPromptTokens, Is.LessThanOrEqualTo(4000));
            var path = outcome.Produced.Single().Paths.Single(file => file.EndsWith(".docx", StringComparison.OrdinalIgnoreCase));
            await using var stream = File.OpenRead(path);
            Assert.That(DocxValidator.Validate(stream).SchemaErrorCount, Is.Zero);
            var firstLines = ReadFirstLines(path, 200);
            Assert.That(string.Join("\n", firstLines), Does.Contain("Project Overview"));
            Assert.That(string.Join("\n", firstLines), Does.Contain("Facts omitted by input budget"));
            await TestContext.Out.WriteLineAsync("D01 DOCX: " + path).ConfigureAwait(false);
            await TestContext.Out.WriteLineAsync($"D01 fixture evidence facts: {provider.FactCount}; prompt estimate: {provider.EstimatedPromptTokens} tokens").ConfigureAwait(false);
            await TestContext.Out.WriteLineAsync(string.Join(Environment.NewLine, firstLines)).ConfigureAwait(false);
        }
        finally
        {
            host.Dispose();
        }
    }

    private static string[] ReadFirstLines(string path, int count)
    {
        using var stream = File.OpenRead(path);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        using var reader = new StreamReader(archive.GetEntry("word/document.xml")!.Open());
        var xml = System.Xml.Linq.XDocument.Load(reader);
        var ns = System.Xml.Linq.XNamespace.Get("http://schemas.openxmlformats.org/wordprocessingml/2006/main");
        return xml.Descendants(ns + "p").Select(paragraph => string.Concat(paragraph.Descendants(ns + "t").Select(text => text.Value)))
            .Where(line => !string.IsNullOrWhiteSpace(line)).Take(count).ToArray();
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Directory.Build.props"))) return directory.FullName;
            directory = directory.Parent;
        }
        throw new DirectoryNotFoundException("Repository root could not be found.");
    }

    private sealed class DynamicEvidenceProvider : ITextGenerationProvider
    {
        public int Calls { get; private set; }
        public int FactCount { get; private set; }
        public int EstimatedPromptTokens { get; private set; }
        public ProviderCapabilities GetCapabilities() => new(false, true, true, 8000, 1400, "mock", "mock-dynamic");
        public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Calls++;
            var marker = "Bundle: ";
            var bundleStart = request.Prompt.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
            using var parsed = System.Text.Json.JsonDocument.Parse(request.Prompt[bundleStart..]);
            FactCount = parsed.RootElement.GetProperty("facts").GetArrayLength();
            EstimatedPromptTokens = (request.Prompt.Length + 3) / 4;
            var bundleId = parsed.RootElement.GetProperty("bundleId").GetString()!;
            var factId = parsed.RootElement.GetProperty("allowedFactIds")[0].GetString()!;
            var output = new AISectionOutput(bundleId, request.SectionId, "Project Overview",
                new List<AISectionStatement> { new("D01-ST-1", "The analysed source contains a project fact.", "EvidenceBased", new[] { factId }, Array.Empty<string>(), 0.9, false) },
                Array.Empty<string>(), Array.Empty<string>());
            return Task.FromResult(new GenerationResult(true, ContractJsonSerializer.Serialize(output), null, null, 80, 20, TimeSpan.Zero, "mock", "mock-dynamic"));
        }
    }
}
