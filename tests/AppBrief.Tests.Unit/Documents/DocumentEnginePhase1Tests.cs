using System.Text;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Generators;
using AppBrief.Documents.Model;
using AppBrief.Documents.Naming;
using AppBrief.Documents.Validation;
using AppBrief.Documents.Writers;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public class DocumentEnginePhase1Tests
{
    private static readonly string[] SampleHeaders = ["Input Metric", "Observed Count"];

    private static DocumentModel CreateSampleDocument(DateTimeOffset date)
    {
        var meta = new DocumentMetadata(
            Title: "Database Documentation",
            ProjectName: "AppBrief Test Suite",
            DocumentId: "DOC-02",
            Revision: "1.0",
            CreatedAtUtc: date);

        var sections = new List<DocumentSection>
        {
            new("1. Purpose", new List<DocumentElement>
            {
                new ParagraphElement("This deliverable documents the schema, objects, relationships, and design observations."),
                new ParagraphElement("Observed facts are verified directly against schema definitions.", DocumentElementConfidence.Confirmed)
            }),
            new("2. Inputs and scope", new List<DocumentElement>
            {
                new TableElement(
                    Headers: SampleHeaders,
                    Rows: new List<TableRow>
                    {
                        new([new TableCell("Target Database"), new TableCell("EnterpriseDb")]),
                        new([new TableCell("Table Count"), new TableCell("500")]),
                        new([new TableCell("Column Count"), new TableCell("5217")])
                    },
                    Caption: "Input Scope Inventory",
                    Confidence: DocumentElementConfidence.Confirmed)
            }),
            new("3. Method and limitations", new List<DocumentElement>
            {
                new ParagraphElement("Diagram engine is parked. ERD diagrams not yet available.", DocumentElementConfidence.Skipped)
            })
        };

        return new DocumentModel(meta, sections);
    }

    [Test]
    public void DocumentFileNaming_GeneratesConfigurablePattern_AndSanitizesDeterministically()
    {
        var date = new DateTimeOffset(2026, 11, 23, 0, 0, 0, TimeSpan.Zero);
        var fileName = DocumentFileNaming.GenerateFileName(
            projectName: "Enterprise App / Services: Core",
            documentName: "Database Documentation (P1)",
            date: date,
            revision: "v1.0",
            extension: "docx");

        Assert.That(fileName, Is.EqualTo("Enterprise_App_Services_Core-Database_Documentation_P1-20261123-v1.0.docx"));
    }

    [Test]
    public async Task MarkdownWriter_ProducesExpectedStructure_AndUtf8NoBom()
    {
        var date = new DateTimeOffset(2026, 11, 23, 10, 0, 0, TimeSpan.Zero);
        var doc = CreateSampleDocument(date);

        using var ms = new MemoryStream();
        await MarkdownDocumentWriter.WriteAsync(doc, ms);

        var bytes = ms.ToArray();
        // Check no BOM: UTF-8 BOM is 0xEF, 0xBB, 0xBF
        Assert.That(bytes.Length, Is.GreaterThan(10));
        Assert.That(bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, Is.False, "Markdown must not emit UTF-8 BOM");

        var md = Encoding.UTF8.GetString(bytes);
        Assert.That(md, Does.Contain("# Database Documentation"));
        Assert.That(md, Does.Contain("## 1. Purpose"));
        Assert.That(md, Does.Contain("| Input Metric | Observed Count |"));
        Assert.That(md, Does.Contain("[Confirmed]"));
        Assert.That(md, Does.Contain("[Skipped]"));
    }

    [Test]
    public async Task MarkdownWriter_KeepsClassifiedStatements()
    {
        var date = new DateTimeOffset(2026, 11, 23, 10, 0, 0, TimeSpan.Zero);
        var meta = new DocumentMetadata("High-Level Design", "AppBrief Test Suite", "DOC-11", "1.0", date);
        var doc = new DocumentModel(meta, new List<DocumentSection>
        {
            new("Architecture overview", new List<DocumentElement>
            {
                new ClassifiedParagraphElement("The web project targets .NET Framework 4.8.", "EvidenceBased")
            })
        });

        using var ms = new MemoryStream();
        await MarkdownDocumentWriter.WriteAsync(doc, ms);

        var md = Encoding.UTF8.GetString(ms.ToArray());
        Assert.That(md, Does.Contain("The web project targets .NET Framework 4.8."),
            "AI-written statements must survive the Markdown export, not only the DOCX export");
        Assert.That(md, Does.Contain("EvidenceBased"));
    }

    [Test]
    public async Task MarkdownWriter_Is100PercentDeterministic()
    {
        var date = new DateTimeOffset(2026, 11, 23, 10, 0, 0, TimeSpan.Zero);
        var doc = CreateSampleDocument(date);

        using var ms1 = new MemoryStream();
        await MarkdownDocumentWriter.WriteAsync(doc, ms1);

        using var ms2 = new MemoryStream();
        await MarkdownDocumentWriter.WriteAsync(doc, ms2);

        Assert.That(ms1.ToArray(), Is.EqualTo(ms2.ToArray()));
    }

    [Test]
    public void DocxWriter_ValidatesSuccessfullyWithOpenXmlValidator_FR_EXP_08()
    {
        var date = new DateTimeOffset(2026, 11, 23, 10, 0, 0, TimeSpan.Zero);
        var doc = CreateSampleDocument(date);

        using var ms = new MemoryStream();
        DocxDocumentWriter.Write(doc, ms);

        ms.Position = 0;
        var result = DocxValidator.Validate(ms);

        Assert.That(result.SchemaErrorCount, Is.EqualTo(0), $"OpenXmlValidator found errors: {string.Join("; ", result.SchemaErrors)}");
        Assert.That(result.HasMainDocumentPart, Is.True);
        Assert.That(result.HasHeaderPart, Is.True);
        Assert.That(result.HasFooterPart, Is.True);
        Assert.That(result.HasTocField, Is.True);
        Assert.That(result.HasPageNumberField, Is.True);
        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public async Task DatabaseDocumentationGenerator_DataDictionary_ExtendedPropertyPriorityAndFallback_FR_DB_07()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"test_facts_{Guid.NewGuid():N}.db");
        var covPath = Path.Combine(Path.GetTempPath(), $"test_cov_{Guid.NewGuid():N}.db");
        await using var store = new SqliteFactStore(dbPath);
        await using var ledger = new SqliteCoverageLedger(covPath);
        try
        {
            // 1. Table with extended property on column and 2. Column without extended property
            var col1 = new { ColumnName = "Id", DataTypeName = "int", IsNullable = false, IsIdentity = true, DefaultDefinition = (string?)null, Description = (string?)"Primary record identifier" };
            var col2 = new { ColumnName = "Notes", DataTypeName = "nvarchar", IsNullable = true, IsIdentity = false, DefaultDefinition = (string?)null, Description = (string?)null };
            var tableJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                Columns = new[] { col1, col2 },
                HasPk = true,
                Indexes = Array.Empty<object>(),
                ForeignKeys = Array.Empty<object>(),
                CheckConstraints = Array.Empty<object>()
            });

            var tableFact = new Fact(
                Id: new EntityId("Table:SqlServer:dbo.Customers"),
                Type: EntityType.Table,
                NaturalKey: "SqlServer:dbo.Customers",
                Name: "dbo.Customers",
                Kind: FactKind.Extracted,
                Confidence: Confidence.Confirmed,
                Location: new SourceLocation(DatabaseObject: "dbo.Customers"),
                ExtractionMethod: "Catalog",
                RunVersion: "1.0",
                SourceHash: "abc",
                DisplayDataJson: tableJson);

            await store.SaveFactAsync(tableFact);

            var generator = new DatabaseDocumentationGenerator(store, ledger);
            var doc = await generator.BuildDocumentAsync("TestApp", "TestDb", "v1.0");

            var dictSection = doc.Sections.FirstOrDefault(s => s.Title == "3. Data Dictionary");
            Assert.That(dictSection, Is.Not.Null);

            var tblElement = dictSection!.Elements.OfType<TableElement>().FirstOrDefault(t => t.Caption == "Columns for dbo.Customers");
            Assert.That(tblElement, Is.Not.Null);
            Assert.That(tblElement!.Rows.Count, Is.EqualTo(2));

            // Row 1: Extended property present
            Assert.That(tblElement.Rows[0].Cells[5].Text, Is.EqualTo("Primary record identifier"), "Extended property description must be prioritized.");

            // Row 2: No extended property, fallback applied
            Assert.That(tblElement.Rows[1].Cells[5].Text, Is.EqualTo("No description recorded"), "Columns without descriptions must fall back to 'No description recorded'.");
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                try { File.Delete(dbPath); } catch (IOException) { }
            }
            if (File.Exists(covPath))
            {
                try { File.Delete(covPath); } catch (IOException) { }
            }
        }
    }
}
