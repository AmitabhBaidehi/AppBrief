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
public sealed class RolesAndSecurityGeneratorTests
{
    private string _tempDb = null!;
    private SqliteFactStore _factStore = null!;

    [SetUp]
    public async Task SetUp()
    {
        _tempDb = Path.Combine(Path.GetTempPath(), $"AppBrief_Doc5Test_{Guid.NewGuid():N}.db");
        _factStore = new SqliteFactStore(_tempDb);
        await _factStore.InitializeAsync().ConfigureAwait(false);

        // 1. Auth Mode Fact
        var authModeFact = new Fact(
            EntityIdGenerator.Compute(EntityType.ConfigurationSetting, "Contoso.Web:authentication:mode"),
            EntityType.ConfigurationSetting,
            "Contoso.Web:authentication:mode",
            "mode",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "src/Contoso.Web/web.config", LineNumber: 24),
            "ConfigFileParser",
            "1.0",
            "",
            JsonSerializer.Serialize(new
            {
                OwningProject = "Contoso.Web",
                Section = "authentication",
                Key = "mode",
                Value = "Forms",
                IsSecret = false
            }));

        // 2. Auth Rule Fact
        var authRuleFact = new Fact(
            EntityIdGenerator.Compute(EntityType.ConfigurationSetting, "Contoso.Web:authorization:allow_roles"),
            EntityType.ConfigurationSetting,
            "Contoso.Web:authorization:allow_roles",
            "allow_roles",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "src/Contoso.Web/web.config", LineNumber: 28),
            "ConfigFileParser",
            "1.0",
            "",
            JsonSerializer.Serialize(new
            {
                OwningProject = "Contoso.Web",
                Section = "authorization",
                Key = "allow",
                Value = "Administrators, Managers",
                IsSecret = false
            }));

        // 3. Code-level Authorize Attribute Fact
        var codeRoleFact = new Fact(
            EntityIdGenerator.Compute(EntityType.Type, "Contoso.Web.Controllers.AdminController"),
            EntityType.Type,
            "Contoso.Web.Controllers.AdminController",
            "AdminController",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "src/Contoso.Web/Controllers/AdminController.cs", LineNumber: 10),
            "Roslyn",
            "1.0",
            "",
            JsonSerializer.Serialize(new
            {
                TypeFqn = "Contoso.Web.Controllers.AdminController",
                Name = "AdminController",
                Namespace = "Contoso.Web.Controllers",
                Kind = "class",
                RelativeFilePath = "src/Contoso.Web/Controllers/AdminController.cs",
                LineNumber = 10,
                Attributes = new[]
                {
                    new { Name = "Authorize", Arguments = "Roles = \"Administrators\"" }
                }
            }));

        // 4. Database Role Fact
        var dbRoleFact = new Fact(
            EntityIdGenerator.Compute(EntityType.Role, "db_datawriter:app_user"),
            EntityType.Role,
            "db_datawriter:app_user",
            "db_datawriter",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(DatabaseObject: "db_datawriter"),
            "DatabaseCatalogExtractor",
            "1.0",
            "",
            JsonSerializer.Serialize(new
            {
                RoleName = "db_datawriter",
                MemberName = "app_user"
            }));

        await _factStore.SaveBatchAsync(new (Fact, IEnumerable<Relationship>?)[]
        {
            (authModeFact, null),
            (authRuleFact, null),
            (codeRoleFact, null),
            (dbRoleFact, null)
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
        var generator = new RolesAndSecurityGenerator(_factStore);
        var doc = await generator.BuildDocumentAsync("Contoso").ConfigureAwait(false);

        Assert.That(doc, Is.Not.Null);
        Assert.That(doc.Metadata.Title, Is.EqualTo("Roles and Security"));
        Assert.That(doc.Metadata.ProjectName, Is.EqualTo("Contoso"));
        Assert.That(doc.Metadata.DocumentId, Is.EqualTo("DOC-05"));

        Assert.That(doc.Sections.Count, Is.EqualTo(6));
        Assert.That(doc.Sections[0].Title, Does.Contain("Security and Access Control Overview"));
        Assert.That(doc.Sections[1].Title, Does.Contain("Authentication Model and Configuration"));
        Assert.That(doc.Sections[2].Title, Does.Contain("Configuration Authorization Rules"));
        Assert.That(doc.Sections[3].Title, Does.Contain("Code-Level Role Enforcements"));
        Assert.That(doc.Sections[4].Title, Does.Contain("Database Security Roles and Permissions"));
        Assert.That(doc.Sections[5].Title, Does.Contain("Method and Limitations"));

        // Provenance fact assertions
        Assert.That(doc.Sections[0].FactIds, Has.Count.GreaterThan(0));
        Assert.That(doc.Sections[1].FactIds, Has.Count.GreaterThan(0));
    }

    [Test]
    public async Task BuildDocumentAsync_ExportsValidDocxAndMarkdown()
    {
        var generator = new RolesAndSecurityGenerator(_factStore);
        var doc = await generator.BuildDocumentAsync("Contoso").ConfigureAwait(false);

        var tempDir = Path.Combine(Path.GetTempPath(), $"Doc5Export_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var docxPath = Path.Combine(tempDir, "05_Security.docx");
            var mdPath = Path.Combine(tempDir, "05_Security.md");

            using (var docxStream = File.Create(docxPath))
            {
                DocxDocumentWriter.Write(doc, docxStream);
            }
            Assert.That(File.Exists(docxPath), Is.True);

            // Validate OpenXML format conforms to ECMA-376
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
            Assert.That(mdContent, Does.Contain("# Roles and Security"));
            Assert.That(mdContent, Does.Contain("Forms"));
            Assert.That(mdContent, Does.Contain("Administrators"));
            Assert.That(mdContent, Does.Contain("db_datawriter"));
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
