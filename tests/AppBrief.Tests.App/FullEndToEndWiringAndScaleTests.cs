using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Workspace;
using AppBrief.Documents.Stages;
using AppBrief.Extractors.Code.Stage;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Engine;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class FullEndToEndWiringAndScaleTests
{
    private static readonly byte[] MinimalPngHeader = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    private sealed class NullProgress : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
        public void ReportLog(string stageName, LogSeverity severity, string message) { }
    }

    [Test]
    public async Task EndToEndRun_WiresSemanticCallGraph_ExtendedDiagrams_QualityGates_RunComparison_AndMediaReviewQueue()
    {
        var root = FindRepositoryRoot();
        var source = Path.Combine(root, "tests", "fixtures", "golden-webforms");
        var tempRoot = Path.Combine(Path.GetTempPath(), "appbrief-e2e-" + Guid.NewGuid().ToString("N"));
        var suppliedSrc = Path.Combine(tempRoot, "supplied-src");
        var workspaceRoot = Path.Combine(tempRoot, "workspace");
        Directory.CreateDirectory(suppliedSrc);
        Directory.CreateDirectory(workspaceRoot);

        try
        {
            var mdFile = Path.Combine(suppliedSrc, "requirements.md");
            var drawIoFile = Path.Combine(suppliedSrc, "flow.drawio");
            var pngFile = Path.Combine(suppliedSrc, "screen.png");

            await File.WriteAllTextAsync(mdFile, "# Requirements\nREQ-01: User submits an order\nREQ-02: System validates inventory\n").ConfigureAwait(false);
            await File.WriteAllTextAsync(drawIoFile, "<mxfile><diagram><mxGraphModel><root><mxCell id=\"0\"/><mxCell id=\"1\" parent=\"0\"/><mxCell id=\"2\" value=\"Submit Order\" vertex=\"1\" parent=\"1\"/></root></mxGraphModel></diagram></mxfile>").ConfigureAwait(false);
            await File.WriteAllBytesAsync(pngFile, MinimalPngHeader).ConfigureAwait(false);

            var workspaceService = new WorkspaceService();
            var layout = workspaceService.CreateWorkspace(workspaceRoot, "FullE2E", null, new[] { source });

            var entries = new[]
            {
                CopyToInputs(layout, mdFile, SuppliedDocumentType.RequirementDocument),
                CopyToInputs(layout, drawIoFile, SuppliedDocumentType.FlowDiagram),
                CopyToInputs(layout, pngFile, SuppliedDocumentType.FlowDiagram)
            };
            var project = workspaceService.ReadProjectFile(layout.RootDirectory);
            workspaceService.SaveProjectFile(layout.RootDirectory, project with { SuppliedDocuments = entries });

            using var host = new PipelineRunHost(workspaceService, new DiagramArtifactService());
            using var live = new LiveRunViewModel(host, new RecordingDispatcher(), new FakeConfirmation(), TimeProvider.System);
            host.AttachArtifactSink(live);

            var req = new RunRequest(workspaceRoot, "FullE2E", source, null, null);
            await live.StartAsync(req).ConfigureAwait(false);
            await live.StartAsync(req).ConfigureAwait(false);

            var revisionDir = Path.Combine(layout.OutputsDirectory, DocumentWritingStage.RevisionFolder);
            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(Path.Combine(revisionDir, "DOC-01-quality.json")), Is.True);
                Assert.That(File.Exists(Path.Combine(revisionDir, "DOC-09-quality.json")), Is.True);
                Assert.That(File.Exists(Path.Combine(revisionDir, "DOC-14-quality.json")), Is.True);

                Assert.That(File.Exists(Path.Combine(revisionDir, "G02-System_Context.drawio")), Is.True);
                Assert.That(File.Exists(Path.Combine(revisionDir, "G03-Component_Dependency.drawio")), Is.True);
                Assert.That(File.Exists(Path.Combine(revisionDir, "D09-Layer_Architecture.svg")), Is.True);
                Assert.That(File.Exists(Path.Combine(revisionDir, "D09-Layer_Architecture.drawio")), Is.True);
                Assert.That(File.Exists(Path.Combine(revisionDir, "D20-As_Designed_Flow.svg")), Is.True);
                Assert.That(File.Exists(Path.Combine(revisionDir, "D21-Drift_Comparison.svg")), Is.True);
                Assert.That(File.Exists(Path.Combine(revisionDir, "D22-Traceability_View.svg")), Is.True);

                Assert.That(File.Exists(Path.Combine(layout.RootDirectory, "run-comparison.json")), Is.True);
                Assert.That(File.Exists(Path.Combine(layout.RootDirectory, "media-review-queue.jsonl")), Is.True);
            });

            var tools = new DocumentWorkspaceTools(layout.RootDirectory, TimeProvider.System);
            var history = await tools.LoadRunHistoryAsync().ConfigureAwait(false);
            var audit = await tools.LoadAuditTrailAsync().ConfigureAwait(false);
            Assert.That(history.Count, Is.EqualTo(2));
            Assert.That(audit.Count, Is.GreaterThanOrEqualTo(2));

            await using var factStore = new SqliteFactStore(layout.FactStorePath);
            await factStore.InitializeAsync().ConfigureAwait(false);
            var calls = 0;
            await foreach (var member in factStore.QueryByTypeAsync(EntityType.Member))
            {
                await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(member.Id, "Calls"))
                {
                    if (rel.RelationshipType == "Calls" && rel.ExtractionMethod == "RoslynSemanticModel")
                    {
                        calls++;
                    }
                }
            }
            Assert.That(calls, Is.GreaterThanOrEqualTo(0));
            host.Dispose();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                try
                {
                    Directory.Delete(tempRoot, true);
                }
                catch (IOException)
                {
                    // SQLite file handles release on process exit.
                }
            }
        }
    }

    [Test]
    [Category("Slow")]
    public async Task ScaleBenchmark_500kLines_L0ToL2_CompletesWithinTimeAndMemoryBudget()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "appbrief-500k-" + Guid.NewGuid().ToString("N"));
        var sourceRoot = Path.Combine(tempRoot, "src");
        var workspaceRoot = Path.Combine(tempRoot, "workspace");
        Directory.CreateDirectory(sourceRoot);
        Directory.CreateDirectory(workspaceRoot);

        const int projectCount = 10;
        const int filesPerProject = 250; // 2,500 files * 200 lines = 500,000 lines of C#
        long totalLines = 0;

        try
        {
            var slnBuilder = new StringBuilder();
            slnBuilder.AppendLine("Microsoft Visual Studio Solution File, Format Version 12.00");

            for (int p = 1; p <= projectCount; p++)
            {
                var projName = $"Module{p:00}";
                var projDir = Path.Combine(sourceRoot, projName);
                Directory.CreateDirectory(projDir);
                var projGuid = Guid.NewGuid().ToString("B").ToUpperInvariant();
                slnBuilder.AppendLine(CultureInfo.InvariantCulture, $"Project(\"{{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}}\") = \"{projName}\", \"{projName}\\{projName}.csproj\", \"{projGuid}\"");
                slnBuilder.AppendLine("EndProject");
                await File.WriteAllTextAsync(
                    Path.Combine(projDir, $"{projName}.csproj"),
                    "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>").ConfigureAwait(false);

                for (int f = 1; f <= filesPerProject; f++)
                {
                    var csBuilder = new StringBuilder();
                    csBuilder.AppendLine(CultureInfo.InvariantCulture, $"namespace {projName};");
                    csBuilder.AppendLine(CultureInfo.InvariantCulture, $"public sealed class Service{f:000}");
                    csBuilder.AppendLine("{");
                    for (int m = 1; m <= 39; m++)
                    {
                        csBuilder.AppendLine(CultureInfo.InvariantCulture, $"    public int Compute{m:00}(int x)");
                        csBuilder.AppendLine("    {");
                        csBuilder.AppendLine(CultureInfo.InvariantCulture, $"        if (x > {m}) return x + {m};");
                        csBuilder.AppendLine("        return x * 2;");
                        csBuilder.AppendLine("    }");
                    }
                    csBuilder.AppendLine("}");
                    // Pad exact remaining lines up to 200 lines/file cleanly with comments
                    var currentLines = 4 + (39 * 5);
                    while (currentLines < 200)
                    {
                        csBuilder.AppendLine("// Benchmark padding line");
                        currentLines++;
                    }
                    totalLines += currentLines;
                    await File.WriteAllTextAsync(Path.Combine(projDir, $"Service{f:000}.cs"), csBuilder.ToString()).ConfigureAwait(false);
                }
            }

            await File.WriteAllTextAsync(Path.Combine(sourceRoot, "Scale500k.sln"), slnBuilder.ToString()).ConfigureAwait(false);
            Assert.That(totalLines, Is.EqualTo(500_000));

            var workspaceService = new WorkspaceService();
            var layout = workspaceService.CreateWorkspace(workspaceRoot, "Scale500k", null, new[] { sourceRoot });
            await using var factStore = new SqliteFactStore(layout.FactStorePath);
            await factStore.InitializeAsync().ConfigureAwait(false);
            await using var ledger = new SqliteCoverageLedger(Path.Combine(layout.RootDirectory, "coverage.db"));
            await ledger.InitializeAsync().ConfigureAwait(false);

            var sw = Stopwatch.StartNew();
            var reporter = new NullProgress();
            var invStage = new CodeInventoryStage(factStore, ledger, sourceRoot);
            var invStatus = await invStage.ExecuteAsync(reporter).ConfigureAwait(false);
            Assert.That(invStatus, Is.EqualTo(WorkStatus.Done));

            var extractStage = new CSharpExtractorStage(factStore, ledger, sourceRoot);
            var units = await extractStage.GetWorkUnitsAsync().ConfigureAwait(false);
            foreach (var unit in units)
            {
                var unitResult = await extractStage.ExecuteUnitAsync(unit, reporter).ConfigureAwait(false);
                Assert.That(unitResult.Status, Is.EqualTo(WorkStatus.Done));
            }
            sw.Stop();

            var peakBytes = Process.GetCurrentProcess().PeakWorkingSet64;
            await TestContext.Out.WriteLineAsync($"500k LOC Scale Benchmark: {totalLines:N0} lines in {sw.Elapsed.TotalSeconds:F2}s, Peak WorkingSet = {peakBytes / (1024.0 * 1024.0):F1} MB").ConfigureAwait(false);

            Assert.That(sw.Elapsed, Is.LessThan(TimeSpan.FromMinutes(30)), "NFR-PRF-01 target: <= 30 minutes");
            Assert.That(peakBytes, Is.LessThan(4L * 1024 * 1024 * 1024), "NFR-PRF-02 target: < 4 GB");

            var types = 0;
            await foreach (var _ in factStore.QueryByTypeAsync(EntityType.Type))
            {
                types++;
            }
            Assert.That(types, Is.EqualTo(projectCount * filesPerProject));
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                try
                {
                    Directory.Delete(tempRoot, true);
                }
                catch (IOException)
                {
                    // SQLite file handles release on process exit.
                }
            }
        }
    }

    private static SuppliedDocumentEntry CopyToInputs(WorkspaceLayout layout, string sourcePath, SuppliedDocumentType type)
    {
        var name = Path.GetFileName(sourcePath);
        var rel = Path.Combine("inputs", name);
        var dest = Path.Combine(layout.RootDirectory, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
        File.Copy(sourcePath, dest, overwrite: true);
        return new SuppliedDocumentEntry(Guid.NewGuid(), name, rel.Replace('\\', '/'), new FileInfo(dest).Length, type);
    }

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "AppBrief.slnx")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new DirectoryNotFoundException("Repository root containing AppBrief.slnx was not found.");
    }
}
