using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Generators;
using AppBrief.Documents.Model;
using AppBrief.Documents.Writers;
using AppBrief.FactStore.Storage;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Microsoft.Data.Sqlite;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class GapsAndRisksGeneratorTests
{
    private string _tempDb = null!;
    private SqliteFactStore _factStore = null!;
    private SqliteCoverageLedger _coverageLedger = null!;

    [SetUp]
    public async Task SetUp()
    {
        _tempDb = Path.Combine(Path.GetTempPath(), $"AppBrief_Doc15Test_{Guid.NewGuid():N}.db");
        _factStore = new SqliteFactStore(_tempDb);
        await _factStore.InitializeAsync().ConfigureAwait(false);

        _coverageLedger = new SqliteCoverageLedger(_tempDb);
        await _coverageLedger.InitializeAsync().ConfigureAwait(false);

        // Seed Coverage Ledger entries
        await _coverageLedger.RecordEntryAsync(new CoverageEntry(
            "src/Contoso.Web/Controllers/HomeController.cs",
            "SourceFile",
            CoverageItemStatus.Analyzed)).ConfigureAwait(false);

        await _coverageLedger.RecordEntryAsync(new CoverageEntry(
            "src/Contoso.Legacy/VendorSdk.dll",
            "AssemblyReference",
            CoverageItemStatus.Unresolved,
            "Missing external vendor binary")).ConfigureAwait(false);

        await _coverageLedger.RecordEntryAsync(new CoverageEntry(
            "src/Contoso.Web/Factories/PluginFactory.cs:42",
            "ReflectionPattern",
            CoverageItemStatus.Unsupported,
            "Activator.CreateInstance dynamic creation")).ConfigureAwait(false);

        await _coverageLedger.RecordEntryAsync(new CoverageEntry(
            "src/Contoso.Web/bin",
            "DirectoryExclusion",
            CoverageItemStatus.Skipped,
            "Default build artifact exclusion")).ConfigureAwait(false);

        // Seed UnresolvedReference Fact
        var unresolvedFact = new Fact(
            EntityIdGenerator.Compute(EntityType.UnresolvedReference, "Contoso.Vendor.IExternalGateway"),
            EntityType.UnresolvedReference,
            "Contoso.Vendor.IExternalGateway",
            "IExternalGateway",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "src/Contoso.Web/Controllers/PaymentController.cs", LineNumber: 15),
            "Roslyn",
            "1.0",
            "",
            "Unresolved type reference: missing Contoso.Vendor assembly");

        await _factStore.SaveBatchAsync(new (Fact, IEnumerable<Relationship>?)[]
        {
            (unresolvedFact, null)
        }).ConfigureAwait(false);
    }

    [TearDown]
    public async Task TearDown()
    {
        if (_coverageLedger != null)
        {
            await _coverageLedger.DisposeAsync().ConfigureAwait(false);
        }

        if (_factStore != null)
        {
            await _factStore.DisposeAsync().ConfigureAwait(false);
        }

        if (File.Exists(_tempDb))
        {
            try
            {
                File.Delete(_tempDb);
            }
            catch (IOException)
            {
            }
        }
    }

    [Test]
    public async Task BuildDocumentAsync_ProducesCompleteModel_WithSixSections()
    {
        var generator = new GapsAndRisksGenerator(_factStore, _coverageLedger);
        var doc = await generator.BuildDocumentAsync("Contoso").ConfigureAwait(false);

        Assert.That(doc, Is.Not.Null);
        Assert.That(doc.Metadata.Title, Is.EqualTo("Gaps, Risks and Open Questions"));
        Assert.That(doc.Metadata.ProjectName, Is.EqualTo("Contoso"));
        Assert.That(doc.Metadata.DocumentId, Is.EqualTo("DOC-15"));

        Assert.That(doc.Sections.Count, Is.EqualTo(6));
        Assert.That(doc.Sections[0].Title, Does.Contain("Executive Ledger and Coverage Summary"));
        Assert.That(doc.Sections[1].Title, Does.Contain("Unresolved References and Missing Dependencies"));
        Assert.That(doc.Sections[2].Title, Does.Contain("Unsupported and Dynamic Code Patterns"));
        Assert.That(doc.Sections[3].Title, Does.Contain("Excluded Directories and Skipped Items"));
        Assert.That(doc.Sections[4].Title, Does.Contain("Targeted Questions for SMEs"));
        Assert.That(doc.Sections[5].Title, Does.Contain("Method and Limitations"));

        // Provenance fact assertions
        Assert.That(doc.Sections[0].FactIds, Has.Count.GreaterThan(0));
        Assert.That(doc.Sections[1].FactIds, Has.Count.GreaterThan(0));
    }

    [Test]
    public async Task BuildDocumentAsync_ExportsValidDocxAndMarkdown()
    {
        var generator = new GapsAndRisksGenerator(_factStore, _coverageLedger);
        var doc = await generator.BuildDocumentAsync("Contoso").ConfigureAwait(false);

        var tempDir = Path.Combine(Path.GetTempPath(), $"Doc15Export_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var docxPath = Path.Combine(tempDir, "15_Gaps.docx");
            var mdPath = Path.Combine(tempDir, "15_Gaps.md");

            using (var docxStream = File.Create(docxPath))
            {
                DocxDocumentWriter.Write(doc, docxStream);
            }
            Assert.That(File.Exists(docxPath), Is.True);

            // Validate OpenXML schema compliance
            using (var wordDoc = WordprocessingDocument.Open(docxPath, false))
            {
                var validator = new OpenXmlValidator();
                var errors = validator.Validate(wordDoc).ToList();
                Assert.That(errors, Is.Empty, $"DOCX validation errors: {string.Join("; ", errors.Select(e => e.Description))}");
            }

            using (var mdStream = File.Create(mdPath))
            {
                await MarkdownDocumentWriter.WriteAsync(doc, mdStream).ConfigureAwait(false);
            }
            Assert.That(File.Exists(mdPath), Is.True);

            var mdContent = await File.ReadAllTextAsync(mdPath).ConfigureAwait(false);
            Assert.That(mdContent, Does.Contain("# Gaps, Risks and Open Questions"));
            Assert.That(mdContent, Does.Contain("VendorSdk.dll"));
            Assert.That(mdContent, Does.Contain("IExternalGateway"));
            Assert.That(mdContent, Does.Contain("Activator.CreateInstance"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try
                {
                    Directory.Delete(tempDir, true);
                }
                catch (IOException)
                {
                }
            }
        }
    }
}
