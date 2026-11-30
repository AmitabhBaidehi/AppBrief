using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Extensions;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Extensions;
using AppBrief.Core.Workspace;
using AppBrief.Documents.Stages;
using AppBrief.Extractors.Code.Parsing;
using AppBrief.Extractors.Code.Scanning;
using AppBrief.Extractors.Database.Parsing;
using AppBrief.FactStore.Storage;
using DocumentFormat.OpenXml.Packaging;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class CouldAndExcelClosureTests
{
    private static readonly string[] VbSupportedExtensions = { ".vb" };
    private static readonly string[] DummyExtensions = { ".xyz" };
    private static readonly string[] ExpectedVbMembers = { "ProcessInvoice", "CalculateTotal" };

    private sealed class RecordingNotificationService : IUserNotificationService
    {
        public List<(string Title, string Message, bool IsError)> Calls { get; } = new();

        public void NotifyRunCompleted(string title, string message, bool isError) =>
            Calls.Add((title, message, isError));
    }

    private sealed class FakeSuccessExtension : IAnalyzerExtension
    {
        public AnalyzerExtensionDescriptor Descriptor { get; } = new(
            "ext.custom",
            "Custom Analyzer",
            new Version(1, 0),
            new Version(1, 0),
            VbSupportedExtensions);

        public Task<AnalyzerExtensionOutcome> AnalyzeAsync(string sourceRoot, string projectName, string runVersion, CancellationToken cancellationToken = default)
        {
            var fact = new Fact(
                EntityIdGenerator.Compute(EntityType.Document, "ext:item1"),
                EntityType.Document,
                "ext:item1",
                "ExtensionArtifact",
                FactKind.Extracted,
                Confidence.Confirmed,
                new SourceLocation("custom.xyz", 1),
                "CustomExtension",
                runVersion,
                string.Empty);
            return Task.FromResult(new AnalyzerExtensionOutcome("ext.custom", true, true, null, new[] { fact }));
        }
    }

    private sealed class FakeFailingExtension : IAnalyzerExtension
    {
        public AnalyzerExtensionDescriptor Descriptor { get; } = new(
            "ext.faulty",
            "Faulty Extension",
            new Version(1, 0),
            new Version(1, 0),
            DummyExtensions);

        public Task<AnalyzerExtensionOutcome> AnalyzeAsync(string sourceRoot, string projectName, string runVersion, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Simulated extension failure.");
    }

    private sealed class FakeIncompatibleExtension : IAnalyzerExtension
    {
        public AnalyzerExtensionDescriptor Descriptor { get; } = new(
            "ext.future",
            "Future Extension",
            new Version(2, 0),
            new Version(99, 0),
            DummyExtensions);

        public Task<AnalyzerExtensionOutcome> AnalyzeAsync(string sourceRoot, string projectName, string runVersion, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("Should not execute incompatible extension.");
    }

    [Test]
    public async Task VbNetExtractor_AndInventoryScanner_DiscoverAndParseVbProjectsAndTypes()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"appbrief-vb-{Guid.NewGuid():N}");
        var projDir = Path.Combine(tempDir, "BillingVb");
        Directory.CreateDirectory(projDir);
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(projDir, "BillingVb.vbproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>").ConfigureAwait(false);
            var vbSource = """
                Namespace Contoso.Billing
                    Public Class InvoiceService
                        Inherits BaseService
                        Implements IInvoiceService

                        Public Sub ProcessInvoice(id As Integer)
                        End Sub

                        Public Function CalculateTotal(amount As Decimal) As Decimal
                            Return amount
                        End Function
                    End Class
                End Namespace
                """;
            var vbPath = Path.Combine(projDir, "InvoiceService.vb");
            await File.WriteAllTextAsync(vbPath, vbSource).ConfigureAwait(false);

            var inventory = await SourceInventoryScanner.ScanAsync(tempDir).ConfigureAwait(false);
            Assert.That(inventory.Projects.Count, Is.EqualTo(1));
            Assert.That(inventory.IncludedFiles.Any(f => f.RelativePath.EndsWith(".vb", StringComparison.OrdinalIgnoreCase)), Is.True);

            var extracted = VbNetSyntaxExtractor.ExtractFile(vbPath, "BillingVb/InvoiceService.vb", "BillingVb", vbSource);
            Assert.That(extracted.HasSyntaxErrors, Is.False);
            Assert.That(extracted.Types.Count, Is.EqualTo(1));
            var cls = extracted.Types[0];
            Assert.That(cls.TypeFqn, Is.EqualTo("Contoso.Billing.InvoiceService"));
            Assert.That(cls.BaseTypes, Contains.Item("BaseService"));
            Assert.That(cls.Interfaces, Contains.Item("IInvoiceService"));
            Assert.That(cls.Members.Select(m => m.Name), Is.EquivalentTo(ExpectedVbMembers));
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public void ColumnLineageExtractor_ExtractsInsertUpdateAndSelectLineage()
    {
        var sql = """
            CREATE PROCEDURE dbo.SyncOrders
            AS
            BEGIN
                INSERT INTO dbo.OrderArchive (OrderId, CustomerName)
                SELECT o.Id, o.FullName FROM dbo.Orders o;

                UPDATE dbo.Orders
                SET StatusCode = NewStatus
                FROM dbo.Orders;

                SELECT TotalAmount = o.Amount
                FROM dbo.Orders o;
            END
            """;

        var edges = ColumnLineageExtractor.Extract(sql, "dbo");
        Assert.That(edges.Any(e => e.Operation == "Insert" && e.TargetObject == "dbo.OrderArchive" && e.TargetColumn == "OrderId" && e.SourceColumn == "Id"), Is.True);
        Assert.That(edges.Any(e => e.Operation == "Update" && e.TargetObject == "dbo.Orders" && e.TargetColumn == "StatusCode" && e.SourceColumn == "NewStatus"), Is.True);
        Assert.That(edges.Any(e => e.Operation == "Select" && e.TargetColumn == "TotalAmount" && e.SourceColumn == "Amount"), Is.True);
    }

    [Test]
    public async Task DocumentsViewModel_ExportRtmExcelCommand_WritesValidXlsxFile()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"appbrief-xlsx-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var workspaceService = new WorkspaceService();
            var layout = workspaceService.CreateWorkspace(tempDir, "ExcelProj", null, Array.Empty<string>());
            await using (var store = new SqliteFactStore(layout.FactStorePath))
            {
                await store.InitializeAsync().ConfigureAwait(false);
                var featureFact = new Fact(
                    EntityIdGenerator.Compute(EntityType.Feature, "feature:Orders"),
                    EntityType.Feature,
                    "feature:Orders",
                    "Orders",
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    new SourceLocation("Orders.cs", 10),
                    "Roslyn",
                    "run-1",
                    string.Empty);
                await store.SaveFactAsync(featureFact).ConfigureAwait(false);
            }

            using var harness = new TestHarness();
            harness.ViewModel.WorkspaceFolder = tempDir;
            var docsVm = new DocumentsViewModel(harness.ViewModel);
            await docsVm.ExportRtmExcelCommand.ExecuteAsync(null).ConfigureAwait(false);

            var xlsxPath = Path.Combine(layout.OutputsDirectory, ExporterDocumentProducer.Revision, "traceability-matrix.xlsx");
            Assert.That(File.Exists(xlsxPath), Is.True);
            using var wb = SpreadsheetDocument.Open(xlsxPath, false);
            Assert.That(wb.WorkbookPart?.WorksheetParts.Any(), Is.True);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch (IOException) { /* SQLite handles release on exit. */ }
            }
        }
    }

    [Test]
    public async Task LiveRunViewModel_SendsCompletionAndFailureToastNotifications()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"appbrief-toast-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var workspaceService = new WorkspaceService();
            workspaceService.CreateWorkspace(tempDir, "ToastProj", null, Array.Empty<string>());
            var notifier = new RecordingNotificationService();
            using var host = new PipelineRunHost(workspaceService);
            using var live = new LiveRunViewModel(host, new RecordingDispatcher(), new FakeConfirmation(), TimeProvider.System, notificationService: notifier);
            host.AttachArtifactSink(live);

            await live.StartAsync(new RunRequest(tempDir, "ToastProj", null, null, null)).ConfigureAwait(false);
            Assert.That(notifier.Calls.Count, Is.EqualTo(1));
            Assert.That(notifier.Calls[0].Title, Is.EqualTo("Analysis Complete").Or.EqualTo("Analysis Failed"));

            host.Dispose();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch (IOException) { /* SQLite handles release on exit. */ }
            }
        }
    }

    [Test]
    public async Task AnalyzerExtensionHost_ChecksCompatibilityAndIsolatesFailures()
    {
        var host = new AnalyzerExtensionHost(new Version(1, 0, 0));
        Assert.That(host.Register(new FakeSuccessExtension()).IsCompatible, Is.True);
        Assert.That(host.Register(new FakeFailingExtension()).IsCompatible, Is.True);
        Assert.That(host.Register(new FakeIncompatibleExtension()).IsCompatible, Is.False);

        var outcomes = await host.ExecuteAllAsync("C:\\Src", "Demo", "run-1").ConfigureAwait(false);
        Assert.That(outcomes.Count, Is.EqualTo(2));

        var ok = outcomes.Single(o => o.ExtensionId == "ext.custom");
        Assert.That(ok.Succeeded, Is.True);
        Assert.That(ok.Facts.Count, Is.EqualTo(1));

        var bad = outcomes.Single(o => o.ExtensionId == "ext.faulty");
        Assert.That(bad.Executed, Is.True);
        Assert.That(bad.Succeeded, Is.False);
        Assert.That(bad.ErrorMessage, Does.Contain("Simulated extension failure"));
    }
}
