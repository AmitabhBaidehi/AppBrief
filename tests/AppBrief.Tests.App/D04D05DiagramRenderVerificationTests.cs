using System.IO;
using AppBrief.App.Services;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Generation;
using AppBrief.Core.Providers;
using AppBrief.Documents.Stages;
using AppBrief.FactStore.Storage;
using DocumentFormat.OpenXml.Packaging;
using NUnit.Framework;
using PdfSharp.Pdf.IO;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class D04D05DiagramRenderVerificationTests
{
    [Test]
    public async Task GenerateD04AndD05_WithRenderedDiagrams_AllDiagramsFitPageBoxAndReportSizes()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-D04D05-Verify-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            await using var store = new SqliteFactStore(Path.Combine(root, "facts.db"));
            await store.InitializeAsync();

            var web = MakeFact(EntityType.Project, "ITM.Web", "ITM.Web", "ITM.Web/ITM.Web.csproj");
            var biz = MakeFact(EntityType.Project, "ITM.Business", "ITM.Business", "ITM.Business/ITM.Business.csproj");
            await store.SaveFactAsync(biz);
            await store.SaveFactAsync(web, new[] { new Relationship(web.Id, biz.Id, "References") });

            await store.SaveFactAsync(MakeFact(EntityType.Role, "Admin", "Admin", "ITM.Web/Web.config"));
            await store.SaveFactAsync(MakeFact(EntityType.Table, "dbo.Orders", "Orders", "db"));
            await store.SaveFactAsync(MakeFact(EntityType.Integration, "ITM.Web:data:Default.aspx.cs:12:Orders", "SqlCommand:SELECT", "ITM.Web/Default.aspx.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.Integration, "ITM.Web:ext:Mail.cs:10:Mail:SmtpClient", "Mail:SmtpClient", "ITM.Web/Mail.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.Integration, "ITM.Web:ext:Notify.cs:20:Mail:SmtpClient", "Mail:SmtpClient", "ITM.Web/Notify.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.ServiceOperation, "ChatBotService.asmx:Ask", "ChatBotService.Ask", "ITM.Web/ChatBotService.asmx.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.Type, "ITM.Web.CsrfGuard", "CsrfGuard", "ITM.Web/CsrfGuard.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.Type, "ITM.Business.AuthorizationService", "AuthorizationService", "ITM.Business/AuthorizationService.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.Rule, "ITM:rule:Order.cs:10:SubmitOrder", "If: amount > 0 -> AcceptOrder", "ITM.Business/Order.cs"));

            var runtime = new ProviderRuntime(
                new NullProvider(),
                new ProviderStatus(ProcessingMode.LocalOnly, DataClassification.Synthetic, "none", "deterministic-only", 4000));
            var artifacts = new DiagramArtifactService();
            var outDir = Path.Combine(root, "out");

            foreach (var docNum in new[] { 11, 12 })
            {
                var producer = new MultiSectionAiDocumentProducer(docNum, store, "SampleReview", "proj-1", root, runtime, diagramArtifacts: artifacts);
                var paths = await producer.ProduceAsync(outDir, CancellationToken.None);
                var docxPath = paths[0];
                var pdfPath = Path.ChangeExtension(docxPath, ".pdf");

                using var pdf = PdfReader.Open(pdfPath, PdfDocumentOpenMode.Import);
                await TestContext.Out.WriteLineAsync($"D{(docNum == 11 ? "04" : "05")} PDF pages: {pdf.PageCount}").ConfigureAwait(false);

                using var docx = WordprocessingDocument.Open(docxPath, false);
                var extents = docx.MainDocumentPart!.Document.Body!.Descendants<DW.Extent>().ToArray();
                Assert.That(extents, Is.Not.Empty);
                foreach (var ext in extents)
                {
                    var wIn = (ext.Cx?.Value ?? 0) / 914400.0;
                    var hIn = (ext.Cy?.Value ?? 0) / 914400.0;
                    var props = ext.Parent?.Descendants<DW.DocProperties>().FirstOrDefault();
                    await TestContext.Out.WriteLineAsync($"  Diagram '{props?.Description ?? props?.Name}': {wIn:F2}in x {hIn:F2}in").ConfigureAwait(false);
                    Assert.That(wIn, Is.LessThanOrEqualTo(6.46));
                    Assert.That(hIn, Is.LessThanOrEqualTo(8.51));
                }
            }
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    private static Fact MakeFact(EntityType type, string key, string name, string filePath) =>
        new(
            EntityIdGenerator.Compute(type, key),
            type,
            key,
            name,
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: filePath, LineNumber: 10),
            "TestExtractor",
            "1.0",
            "h");

    private sealed class NullProvider : ITextGenerationProvider
    {
        public ProviderCapabilities GetCapabilities() => new(false, true, true, 4000, 1000, "none", "deterministic-only");
        public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new GenerationResult(false, null, "NO_PROVIDER_AVAILABLE", "No AI provider in deterministic verification.", null, null, null, "none", "deterministic-only"));
    }
}
