using System;
using System.Collections.Immutable;
using System.Collections.Concurrent;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Text;
using AppBrief.App.Run;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Contracts.Serialization;
using AppBrief.Core.Providers;
using AppBrief.Core.Workspace;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Validation;
using AppBrief.Documents.Exporters;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Engine;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class D01ThinSliceEndToEndTests
{
    private static readonly ImmutableHashSet<int> SelectedD01 = ImmutableHashSet.Create(16);
    private static readonly ImmutableHashSet<int> SelectedD03D05 = ImmutableHashSet.Create(10, 11, 12);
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

    [Test]
    [TestCase("ollama", 4000)]
    [TestCase("gemini", 8000)]
    public async Task GoldenWebFormsAnalysisThenD03D04D05_WritesThreeValidatedDocxFilesWithoutNetworkCalls(string profileId, int tokenBudget)
    {
        var repoRoot = FindRepositoryRoot();
        var fixture = Path.Combine(repoRoot, "tests", "fixtures", "golden-webforms");
        var workspaceRoot = Path.Combine(repoRoot, "artifacts", $"D03-D05-{profileId}-E2E-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspaceRoot);
        var workspace = new WorkspaceService();
        workspace.CreateWorkspace(workspaceRoot, "GoldenWebForms", inputPaths: new[] { fixture });
        workspace.SaveProjectFile(workspaceRoot, workspace.ReadProjectFile(workspaceRoot) with { ProviderProfileId = profileId, ProviderModelTag = "mock-dynamic" });
        var provider = new DynamicEvidenceProvider();
        var host = new PipelineRunHost(workspace, providerRuntimeFactory: (profile, policy) => new ProviderRuntime(
            provider,
            new ProviderStatus(policy?.Mode ?? ProcessingMode.LocalOnly, policy?.Classification ?? DataClassification.Confidential, profile.Id, "mock-dynamic", profile.MaxInputTokens)));
        using var live = new LiveRunViewModel(host, new RecordingDispatcher(), new FakeConfirmation(), TimeProvider.System);
        host.AttachArtifactSink(live);
        try
        {
            var request = new RunRequest(workspaceRoot, "GoldenWebForms", fixture, null, null, SelectedD03D05);
            await live.StartAsync(request).ConfigureAwait(false);
            var outcome = host.LastDocumentOutcome;
            Assert.That(outcome, Is.Not.Null);
            Assert.That(outcome!.Produced.Select(item => item.DocumentNumber), Is.EqualTo(SelectedD03D05.OrderBy(item => item)));
            Assert.That(outcome.Failed, Is.Empty);
            var narrativeSectionCount = outcome.Produced.Sum(artifact =>
                RecoveryAiDocumentPlans.ForDocument(artifact.DocumentNumber).Count(plan => plan.Mode == SectionRenderMode.Narrative));
            Assert.That(provider.Calls, Is.EqualTo(narrativeSectionCount));
            Assert.That(narrativeSectionCount, Is.EqualTo(10));
            foreach (var item in provider.PromptTokenEstimates.OrderBy(item => item.SectionId, StringComparer.Ordinal))
                await TestContext.Out.WriteLineAsync($"{profileId} {item.SectionId}: {item.Tokens}/{tokenBudget} estimated tokens").ConfigureAwait(false);
            Assert.That(provider.PromptTokenEstimates.All(item => item.Tokens <= tokenBudget), Is.True);
            foreach (var artifact in outcome.Produced)
            {
                var path = artifact.Paths.Single(file => file.EndsWith(".docx", StringComparison.OrdinalIgnoreCase));
                using var stream = File.OpenRead(path);
                Assert.That(DocxValidator.Validate(stream).SchemaErrorCount, Is.Zero);
                var firstLines = ReadFirstLines(path, 12);
                await TestContext.Out.WriteLineAsync($"{artifact.Title} DOCX: {path}").ConfigureAwait(false);
                await TestContext.Out.WriteLineAsync(string.Join(Environment.NewLine, firstLines)).ConfigureAwait(false);
            }
        }
        finally
        {
            host.Dispose();
        }
    }

    [Test]
    public async Task SyntheticSource_IsAnalysedAsData_WithoutExecutingBuildEventsScriptsOrMacros()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief_nonexec_" + Guid.NewGuid().ToString("N"));
        var source = Path.Combine(root, "source");
        var workspaceRoot = Path.Combine(root, "workspace");
        CopyDirectory(Path.Combine(FindRepositoryRoot(), "tests", "fixtures", "golden-webforms"), source);
        var projectFile = Directory.EnumerateFiles(source, "*.csproj", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.Ordinal).First();
        var probe = Path.GetDirectoryName(projectFile)!;
        var projectXml = System.Xml.Linq.XDocument.Load(projectFile);
        projectXml.Root!.Add(new System.Xml.Linq.XElement("Target",
            new System.Xml.Linq.XAttribute("Name", "SyntheticSafetyPreBuild"),
            new System.Xml.Linq.XAttribute("BeforeTargets", "Build"),
            new System.Xml.Linq.XElement("WriteLinesToFile",
                new System.Xml.Linq.XAttribute("File", "$(MSBuildProjectDirectory)\\executed.marker"),
                new System.Xml.Linq.XAttribute("Lines", "executed"),
                new System.Xml.Linq.XAttribute("Overwrite", "true"))));
        projectXml.Save(projectFile);
        await File.WriteAllTextAsync(Path.Combine(probe, "SyntheticSafety.cs"), "namespace SyntheticSafety; public sealed class EntryPoint { public static void Run() { } }");
        await File.WriteAllTextAsync(Path.Combine(probe, "danger.ps1"), "Set-Content -Path executed.marker -Value executed");
        await File.WriteAllTextAsync(Path.Combine(probe, "macro.docm"), "Synthetic macro container placeholder");
        var marker = Path.Combine(probe, "executed.marker");

        var workspace = new WorkspaceService();
        workspace.CreateWorkspace(workspaceRoot, "SyntheticFixture", inputPaths: new[] { source });
        var host = new PipelineRunHost(workspace);
        var reporter = new NoopProgressReporter();
        var childrenBefore = ChildProcessIds(Environment.ProcessId);
        var loadedBefore = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.Location).Where(location => !string.IsNullOrWhiteSpace(location)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        try
        {
            var request = new RunRequest(workspaceRoot, "SyntheticFixture", source, null, null, ImmutableHashSet<int>.Empty);
            var plan = host.CreatePlan(request);
            var result = await host.ExecuteAsync(plan, reporter, new PipelinePauseTokenSource(), CancellationToken.None).ConfigureAwait(false);
            var stepErrors = string.Join("; ", result.StepResults.SelectMany(step => step.UnitResults)
                .Where(unit => !string.IsNullOrWhiteSpace(unit.ErrorMessage)).Select(unit => unit.UnitKey + ": " + unit.ErrorMessage));
            Assert.That(result.Status, Is.Not.EqualTo(AppBrief.Contracts.Pipeline.RunStatus.Failed), stepErrors);
            Assert.That(File.Exists(marker), Is.False);
            var loadedAfter = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.Location).Where(location => !string.IsNullOrWhiteSpace(location)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.That(loadedAfter.Except(loadedBefore).Any(location => location.StartsWith(source, StringComparison.OrdinalIgnoreCase)), Is.False);
            Assert.That(ChildProcessIds(Environment.ProcessId).Except(childrenBefore), Is.Empty);
        }
        finally
        {
            host.Dispose();
            try
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
            catch (IOException ex)
            {
                await TestContext.Out.WriteLineAsync("Synthetic fixture cleanup deferred because a store file remained open: " + ex.Message).ConfigureAwait(false);
            }
        }
    }

    [Test]
    public async Task ConfigCanary_IsMaskedFromFactStoreLogsPromptCacheAndAllExportFormats()
    {
        const string canary = "CANARY-SECRET-123";
        var repoRoot = FindRepositoryRoot();
        var fixture = Path.Combine(repoRoot, "tests", "fixtures", "golden-webforms");
        var testRoot = Path.Combine(Path.GetTempPath(), "AppBrief_secret-e2e_" + Guid.NewGuid().ToString("N"));
        var sourceRoot = Path.Combine(testRoot, "source");
        var workspaceRoot = Path.Combine(testRoot, "workspace");
        CopyDirectory(fixture, sourceRoot);
        Directory.CreateDirectory(workspaceRoot);
        var workspace = new WorkspaceService();
        workspace.CreateWorkspace(workspaceRoot, "GoldenWebForms", inputPaths: new[] { sourceRoot });
        var sourceProject = Directory.EnumerateFiles(sourceRoot, "*.csproj", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.Ordinal).First();
        var sourceProjectDirectory = Path.GetDirectoryName(sourceProject)!;
        await File.WriteAllTextAsync(Path.Combine(sourceProjectDirectory, "AppBrief.Safety.web.config"),
            "<configuration><appSettings><add key=\"billingGatewayCredential\" value=\"CANARY-SECRET-123\" /></appSettings><connectionStrings><add name=\"Primary\" connectionString=\"Server=localhost;Database=Synthetic;User Id=app;Password=CANARY-SECRET-123;\" /></connectionStrings></configuration>");
        workspace.SaveProjectFile(workspaceRoot, workspace.ReadProjectFile(workspaceRoot) with { ProviderProfileId = "ollama", ProviderModelTag = "mock-dynamic" });
        var provider = new DynamicEvidenceProvider();
        var host = new PipelineRunHost(workspace, providerRuntimeFactory: (profile, policy) => new ProviderRuntime(
            provider,
            new ProviderStatus(policy?.Mode ?? ProcessingMode.LocalOnly, policy?.Classification ?? DataClassification.Confidential, profile.Id, "mock-dynamic", profile.MaxInputTokens)));
        using var live = new LiveRunViewModel(host, new RecordingDispatcher(), new FakeConfirmation(), TimeProvider.System);
        host.AttachArtifactSink(live);
        try
        {
            await live.StartAsync(new RunRequest(workspaceRoot, "GoldenWebForms", sourceRoot, null, null, SelectedD01)).ConfigureAwait(false);
            Assert.That(provider.LastPrompt, Does.Not.Contain(canary));
            var docx = host.LastDocumentOutcome!.Produced.Single().Paths.Single(path => path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase));
            Assert.That(string.Join(Environment.NewLine, ReadFirstLines(docx, 500)), Does.Not.Contain(canary));
            var layout = workspace.OpenWorkspace(workspaceRoot);
            host.Dispose();
            await using (var storedFacts = new SqliteFactStore(layout.FactStorePath))
            {
                await storedFacts.InitializeAsync().ConfigureAwait(false);
                foreach (var type in Enum.GetValues<EntityType>())
                {
                    await foreach (var fact in storedFacts.QueryByTypeAsync(type).ConfigureAwait(false))
                    {
                        Assert.That(fact.NaturalKey + fact.Name + fact.DisplayDataJson, Does.Not.Contain(canary));
                    }
                }
            }
            var cacheFiles = Directory.EnumerateFiles(Path.Combine(layout.OutputsDirectory, "ai-cache"), "*.json", SearchOption.TopDirectoryOnly).ToArray();
            Assert.That(cacheFiles, Is.Not.Empty);
            foreach (var file in Directory.EnumerateFiles(workspaceRoot, "*", SearchOption.AllDirectories))
            {
                if (Path.GetExtension(file).Equals(".db", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".db-shm", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".db-wal", StringComparison.OrdinalIgnoreCase)) continue;
                Assert.That(Encoding.UTF8.GetString(await File.ReadAllBytesAsync(file)), Does.Not.Contain(canary), file);
            }

            await using var exportFacts = new SqliteFactStore(layout.FactStorePath);
            await exportFacts.InitializeAsync().ConfigureAwait(false);
            await using var coverage = new SqliteCoverageLedger(Path.Combine(layout.RootDirectory, "coverage.db"));
            await coverage.InitializeAsync().ConfigureAwait(false);
            var exportProducer = new ExporterDocumentProducer(1, exportFacts, coverage, "GoldenWebForms", null);
            var exportPaths = await exportProducer.ProduceAsync(Path.Combine(workspaceRoot, "format-exports"), CancellationToken.None).ConfigureAwait(false);
            var pdfPath = exportPaths.Single(path => path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase));
            var markdownPath = exportPaths.Single(path => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase));
            var zipPath = Path.Combine(workspaceRoot, "safety-export.zip");
            ZipPackExporter.CreatePack(exportPaths.Append(docx), zipPath, "Synthetic");
            foreach (var export in new[] { pdfPath, markdownPath })
                Assert.That(Encoding.UTF8.GetString(await File.ReadAllBytesAsync(export)), Does.Not.Contain(canary), export);
            await using (var archive = await System.IO.Compression.ZipFile.OpenReadAsync(zipPath, CancellationToken.None).ConfigureAwait(false))
            {
                foreach (var entry in archive.Entries)
                {
                    await using var entryStream = await entry.OpenAsync(CancellationToken.None).ConfigureAwait(false);
                    using var reader = new StreamReader(entryStream);
                    Assert.That(await reader.ReadToEndAsync(CancellationToken.None).ConfigureAwait(false), Does.Not.Contain(canary), entry.FullName);
                }
            }
            var logs = Directory.EnumerateFiles(layout.LogsDirectory, "*", SearchOption.AllDirectories).ToArray();
            foreach (var file in logs) Assert.That(await File.ReadAllTextAsync(file), Does.Not.Contain(canary), file);
        }
        finally
        {
            host.Dispose();
            try
            {
                if (Directory.Exists(testRoot)) Directory.Delete(testRoot, true);
            }
            catch (IOException ex)
            {
                await TestContext.Out.WriteLineAsync("Secret test workspace cleanup deferred: " + ex.Message).ConfigureAwait(false);
            }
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


    private static HashSet<int> ChildProcessIds(int parentProcessId)
    {
        const uint SnapshotProcesses = 0x00000002;
        var snapshot = NativeProcessMethods.CreateToolhelp32Snapshot(SnapshotProcesses, 0);
        if (snapshot == new IntPtr(-1)) throw new InvalidOperationException("Unable to inspect the synthetic test process tree.");
        try
        {
            var entry = new NativeProcessMethods.ProcessEntry { Size = (uint)Marshal.SizeOf<NativeProcessMethods.ProcessEntry>() };
            var result = new HashSet<int>();
            if (!NativeProcessMethods.Process32First(snapshot, ref entry)) return result;
            do
            {
                if (entry.ParentProcessId == parentProcessId) result.Add(entry.ProcessId);
            } while (NativeProcessMethods.Process32Next(snapshot, ref entry));
            return result;
        }
        finally
        {
            NativeProcessMethods.CloseHandle(snapshot);
        }
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
        foreach (var directory in Directory.EnumerateDirectories(source))
            CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
    }

    private static class NativeProcessMethods
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct ProcessEntry
        {
            public uint Size;
            public uint Usage;
            public int ProcessId;
            public IntPtr DefaultHeapId;
            public uint ModuleId;
            public uint Threads;
            public int ParentProcessId;
            public int Priority;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string? ExecutableName;
        }

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("kernel32.dll", EntryPoint = "Process32FirstW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool Process32First(IntPtr snapshot, ref ProcessEntry entry);

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("kernel32.dll", EntryPoint = "Process32NextW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool Process32Next(IntPtr snapshot, ref ProcessEntry entry);

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool CloseHandle(IntPtr handle);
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
        private int _calls;
        private readonly ConcurrentBag<(string SectionId, int Tokens)> _promptTokenEstimates = new();
        public int Calls => Volatile.Read(ref _calls);
        public IReadOnlyCollection<(string SectionId, int Tokens)> PromptTokenEstimates => _promptTokenEstimates.ToArray();
        public int FactCount { get; private set; }
        public int EstimatedPromptTokens { get; private set; }
        public string? LastPrompt { get; private set; }
        public ProviderCapabilities GetCapabilities() => new(false, true, true, 8000, 1400, "mock", "mock-dynamic");
        public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Interlocked.Increment(ref _calls);
            LastPrompt = request.Prompt;
            var marker = "Bundle: ";
            var bundleStart = request.Prompt.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
            using var parsed = System.Text.Json.JsonDocument.Parse(request.Prompt[bundleStart..]);
            FactCount = parsed.RootElement.GetProperty("facts").GetArrayLength();
            EstimatedPromptTokens = (Encoding.UTF8.GetByteCount(request.Prompt) + 3) / 4;
            _promptTokenEstimates.Add((request.SectionId, EstimatedPromptTokens));
            var bundleId = parsed.RootElement.GetProperty("bundleId").GetString()!;
            var factIds = parsed.RootElement.GetProperty("allowedFactIds").EnumerateArray().Select(item => item.GetString()!).ToArray();
            var classification = factIds.Length == 0 ? "Unknown" : "EvidenceBased";
            var output = new AISectionOutput(bundleId, request.SectionId, request.SectionId,
                new List<AISectionStatement> { new("ST-1", "The analysed source contains supporting evidence.", classification, factIds.Length == 0 ? Array.Empty<string>() : new[] { factIds[0] }, Array.Empty<string>(), 0.9, false) },
                Array.Empty<string>(), Array.Empty<string>());
            return Task.FromResult(new GenerationResult(true, ContractJsonSerializer.Serialize(output), null, null, 80, 20, TimeSpan.Zero, "mock", "mock-dynamic"));
        }
    }

    private sealed class NoopProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) => _ = snapshot;
    }
}
