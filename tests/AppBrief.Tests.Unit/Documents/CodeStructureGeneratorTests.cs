using System.Text.Json;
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
public sealed class CodeStructureGeneratorTests
{
    private static readonly string[] TestFrameworks = { "net8.0" };
    private static readonly string[] TestReferences = { "Contoso.Core" };
    private static readonly string[] TestBaseTypes = { "Controller" };
    private static readonly string[] TestInterfaces = { "IHomeController" };

    private string _tempDb = null!;
    private SqliteFactStore _factStore = null!;

    [SetUp]
    public async Task SetUp()
    {
        _tempDb = Path.Combine(Path.GetTempPath(), $"AppBrief_Doc3Test_{Guid.NewGuid():N}.db");
        _factStore = new SqliteFactStore(_tempDb);
        await _factStore.InitializeAsync().ConfigureAwait(false);

        // Seed test facts
        var projFact = new Fact(
            EntityIdGenerator.Compute(EntityType.Project, "Contoso.Web"),
            EntityType.Project,
            "Contoso.Web",
            "Contoso.Web",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "src/Contoso.Web/Contoso.Web.csproj"),
            "Roslyn",
            "1.0",
            "",
            JsonSerializer.Serialize(new
            {
                ProjectName = "Contoso.Web",
                RelativePath = "src/Contoso.Web/Contoso.Web.csproj",
                ProjectStyle = "sdk",
                TargetFrameworks = TestFrameworks,
                ProjectReferences = TestReferences
            }));

        var typeFact1 = new Fact(
            EntityIdGenerator.Compute(EntityType.Type, "Contoso.Web.Controllers.HomeController"),
            EntityType.Type,
            "Contoso.Web.Controllers.HomeController",
            "HomeController",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "src/Contoso.Web/Controllers/HomeController.cs", LineNumber: 15),
            "Roslyn",
            "1.0",
            "",
            JsonSerializer.Serialize(new
            {
                TypeFqn = "Contoso.Web.Controllers.HomeController",
                Name = "HomeController",
                Namespace = "Contoso.Web.Controllers",
                Kind = "class",
                Modifiers = "public",
                RelativeFilePath = "src/Contoso.Web/Controllers/HomeController.cs",
                LineNumber = 15,
                BaseTypes = TestBaseTypes,
                Interfaces = TestInterfaces
            }));

        var typeFact2 = new Fact(
            EntityIdGenerator.Compute(EntityType.Type, "Contoso.Web.Controllers.IHomeController"),
            EntityType.Type,
            "Contoso.Web.Controllers.IHomeController",
            "IHomeController",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "src/Contoso.Web/Controllers/IHomeController.cs", LineNumber: 5),
            "Roslyn",
            "1.0",
            "",
            JsonSerializer.Serialize(new
            {
                TypeFqn = "Contoso.Web.Controllers.IHomeController",
                Name = "IHomeController",
                Namespace = "Contoso.Web.Controllers",
                Kind = "interface",
                Modifiers = "public",
                RelativeFilePath = "src/Contoso.Web/Controllers/IHomeController.cs",
                LineNumber = 5,
                BaseTypes = Array.Empty<string>(),
                Interfaces = Array.Empty<string>()
            }));

        await _factStore.SaveBatchAsync(new (Fact, IEnumerable<Relationship>?)[]
        {
            (projFact, null),
            (typeFact1, null),
            (typeFact2, null)
        }).ConfigureAwait(false);
    }

    [TearDown]
    public void TearDown()
    {
        _factStore?.Dispose();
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
        var generator = new CodeStructureGenerator(_factStore);
        var doc = await generator.BuildDocumentAsync("Contoso").ConfigureAwait(false);

        Assert.That(doc, Is.Not.Null);
        Assert.That(doc.Metadata.Title, Is.EqualTo("Code Structure and Architecture"));
        Assert.That(doc.Metadata.ProjectName, Is.EqualTo("Contoso"));
        Assert.That(doc.Metadata.DocumentId, Is.EqualTo("DOC-03"));

        Assert.That(doc.Sections.Count, Is.EqualTo(6));
        Assert.That(doc.Sections[0].Title, Does.Contain("Architecture Overview"));
        Assert.That(doc.Sections[1].Title, Does.Contain("Project Structure"));
        Assert.That(doc.Sections[2].Title, Does.Contain("Namespace Breakdown"));
        Assert.That(doc.Sections[3].Title, Does.Contain("Type and Class Catalog"));
        Assert.That(doc.Sections[4].Title, Does.Contain("Interfaces and Contracts"));
        Assert.That(doc.Sections[5].Title, Does.Contain("Method and Limitations"));

        // All sections have confirmed fact IDs or empty for method
        Assert.That(doc.Sections[0].FactIds, Has.Count.GreaterThan(0));
        Assert.That(doc.Sections[2].FactIds, Has.Count.GreaterThan(0));
    }

    [Test]
    public async Task BuildDocumentAsync_ExportsValidDocxAndMarkdown()
    {
        var generator = new CodeStructureGenerator(_factStore);
        var doc = await generator.BuildDocumentAsync("Contoso").ConfigureAwait(false);

        var tempDir = Path.Combine(Path.GetTempPath(), $"Doc3Export_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var docxPath = Path.Combine(tempDir, "03_Code_Structure.docx");
            var mdPath = Path.Combine(tempDir, "03_Code_Structure.md");

            using (var docxStream = File.Create(docxPath))
            {
                DocxDocumentWriter.Write(doc, docxStream);
            }
            Assert.That(File.Exists(docxPath), Is.True);

            // Validate OpenXML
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
            Assert.That(mdContent, Does.Contain("# Code Structure and Architecture"));
            Assert.That(mdContent, Does.Contain("HomeController"));
            Assert.That(mdContent, Does.Contain("Contoso.Web.Controllers"));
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
