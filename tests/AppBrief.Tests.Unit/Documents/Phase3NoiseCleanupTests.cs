using System.IO;
using System.Text;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Serialization;
using AppBrief.Core.Providers;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Validation;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class Phase3NoiseCleanupTests
{
    [Test]
    public void SecurityErrorRules_ExcludeDtosEnums_IgnoreDesignerAndNonServiceAsmx()
    {
        var dto = new Fact(EntityIdGenerator.Compute(EntityType.Type, "App.LoggerDto"), EntityType.Type, "App.LoggerDto", "LoggerDto", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("src/LoggerDto.cs", 5), "Roslyn", "1.0", "h");
        var enm = new Fact(EntityIdGenerator.Compute(EntityType.Type, "App.PermissionEnum"), EntityType.Type, "App.PermissionEnum", "PermissionEnum", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("src/PermissionEnum.cs", 3), "Roslyn", "1.0", "h");
        var validLogger = new Fact(EntityIdGenerator.Compute(EntityType.Type, "App.AppLogger"), EntityType.Type, "App.AppLogger", "AppLogger", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("src/AppLogger.cs", 12), "Roslyn", "1.0", "h");

        var designerUpload = new Fact(EntityIdGenerator.Compute(EntityType.Member, "Web:Page.aspx.designer.cs:FileUpload"), EntityType.Member, "Web:FileUpload", "FileUpload", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Web/Page.aspx.designer.cs", 14), "Roslyn", "1.0", "h");
        var typeUpload = new Fact(EntityIdGenerator.Compute(EntityType.Type, "Web.FileUploadHelper"), EntityType.Type, "Web.FileUploadHelper", "FileUploadHelper", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Web/FileUploadHelper.cs", 5), "Roslyn", "1.0", "h");

        var propAsmx = new Fact(EntityIdGenerator.Compute(EntityType.Member, "Dto:Endpoint.asmx"), EntityType.Member, "Dto:Endpoint.asmx", "Endpoint.asmx", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Web/Dto.cs", 9), "Roslyn", "1.0", "h");
        var guardAsmx = new Fact(EntityIdGenerator.Compute(EntityType.Rule, "Guard:WebService"), EntityType.Rule, "Guard:WebService", "WebService != null", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Web/Page.cs", 20), "Roslyn", "1.0", "h");

        var secFindings = DeterministicRiskSecurityRules.Evaluate("error-security", new[] { dto, enm, validLogger });
        Assert.That(secFindings.Count, Is.EqualTo(1));
        Assert.That(secFindings[0].Text, Does.Contain("AppLogger"));

        var riskFindings = DeterministicRiskSecurityRules.Evaluate("risks-decisions", new[] { designerUpload, typeUpload, propAsmx, guardAsmx });
        Assert.That(riskFindings, Is.Empty);
    }

    [Test]
    public async Task KeyFlows_WithoutFlowFacts_WritesNoFlowFactsMessage_AndMovesUnknownToOpenQuestions()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-Phase3-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var dbPath = Path.Combine(root, "facts.db");
            await using var store = new SqliteFactStore(dbPath);
            await store.InitializeAsync();
            var sqlFact = new Fact(
                EntityIdGenerator.Compute(EntityType.Integration, "ITM.Data:data:SqlCommand"),
                EntityType.Integration,
                "ITM.Data:data:SqlCommand",
                "SELECT * FROM Items",
                FactKind.Extracted,
                Confidence.Confirmed,
                new SourceLocation("ITM.Data/Repo.cs", 22),
                "Roslyn",
                "1.0",
                "h");
            var loggerType = new Fact(
                EntityIdGenerator.Compute(EntityType.Type, "ITM.Core.AppLogger"),
                EntityType.Type,
                "ITM.Core.AppLogger",
                "AppLogger",
                FactKind.Extracted,
                Confidence.Confirmed,
                new SourceLocation("ITM.Core/AppLogger.cs", 8),
                "Roslyn",
                "1.0",
                "h");
            await store.SaveFactAsync(sqlFact);
            await store.SaveFactAsync(loggerType);

            var runtime = new ProviderRuntime(
                new UnavailableTestProvider(),
                new ProviderStatus(ProcessingMode.LocalOnly, DataClassification.Synthetic, "none", "deterministic-only", 4000));
            var outDir = Path.Combine(root, "out");
            var producer = new MultiSectionAiDocumentProducer(12, store, "ITM", "proj-1", root, runtime, deterministicSections: true);
            var paths = await producer.ProduceAsync(outDir, CancellationToken.None);
            var md = await File.ReadAllTextAsync(Path.ChangeExtension(paths[0], ".md"), Encoding.UTF8);

            Assert.That(md, Does.Contain("No flow facts found in analysed inputs"));
            Assert.That(md, Does.Not.Contain("Removed by relevance gate"));
            Assert.That(md, Does.Not.Contain("**[Unknown]**"));
            Assert.That(md, Does.Contain("## Appendix B: Traceability"));
            Assert.That(md, Does.Contain("| Type | Role | Location |"));
            Assert.That(md, Does.Contain("AppLogger"));
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    private sealed class UnavailableTestProvider : ITextGenerationProvider
    {
        public ProviderCapabilities GetCapabilities() => new(false, false, false, 4000, 1000, "none", "none");
        public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new GenerationResult(false, null, "UNAVAILABLE", "offline", null, null, null, "none", "none", null));
    }
}
