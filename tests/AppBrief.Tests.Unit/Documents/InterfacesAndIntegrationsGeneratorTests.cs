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
public sealed class InterfacesAndIntegrationsGeneratorTests
{
    private static readonly string[] TestParamTypes = { "int", "string" };

    private string _tempDb = null!;
    private SqliteFactStore _factStore = null!;

    [SetUp]
    public async Task SetUp()
    {
        _tempDb = Path.Combine(Path.GetTempPath(), $"AppBrief_Doc4Test_{Guid.NewGuid():N}.db");
        _factStore = new SqliteFactStore(_tempDb);
        await _factStore.InitializeAsync().ConfigureAwait(false);

        // 1. Service Contract Fact
        var serviceFact = new Fact(
            EntityIdGenerator.Compute(EntityType.Type, "Contoso.Services.ICustomerService"),
            EntityType.Type,
            "Contoso.Services:ICustomerService",
            "ICustomerService",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "src/Contoso.Services/ICustomerService.cs", LineNumber: 12),
            "WebServicesExtractor",
            "1.0",
            "",
            JsonSerializer.Serialize(new
            {
                Name = "ICustomerService",
                ContractType = "WCF_ServiceContract",
                Namespace = "Contoso.Services",
                TargetNamespace = "http://tempuri.org/customer",
                RelativePath = "src/Contoso.Services/ICustomerService.cs",
                LineNumber = 12
            }));

        // 2. Service Operation Fact
        var operationFact = new Fact(
            EntityIdGenerator.Compute(EntityType.ServiceOperation, "ICustomerService:GetCustomerById"),
            EntityType.ServiceOperation,
            "ICustomerService:GetCustomerById",
            "GetCustomerById",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "src/Contoso.Services/ICustomerService.cs", LineNumber: 18),
            "WebServicesExtractor",
            "1.0",
            "",
            JsonSerializer.Serialize(new
            {
                ServiceName = "ICustomerService",
                OperationName = "GetCustomerById",
                Verb = "POST",
                ReturnType = "CustomerDto",
                ParameterTypes = TestParamTypes,
                RelativePath = "src/Contoso.Services/ICustomerService.cs",
                LineNumber = 18
            }));

        // 3. Endpoint Config Fact
        var endpointFact = new Fact(
            EntityIdGenerator.Compute(EntityType.ConfigurationSetting, "CustomerService:ICustomerService:basicHttpBinding:/Customer"),
            EntityType.ConfigurationSetting,
            "CustomerService:ICustomerService:basicHttpBinding:/Customer",
            "ICustomerService",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "src/Contoso.Services/web.config", LineNumber: 42),
            "WcfConfigParser",
            "1.0",
            "",
            JsonSerializer.Serialize(new
            {
                Service = "CustomerService",
                Contract = "ICustomerService",
                Binding = "basicHttpBinding",
                Address = "/Customer",
                Line = 42
            }));

        // 4. Data Contract Fact
        var dcFact = new Fact(
            EntityIdGenerator.Compute(EntityType.Type, "Contoso.Services:CustomerDto"),
            EntityType.Type,
            "Contoso.Services:CustomerDto",
            "CustomerDto",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "src/Contoso.Services/CustomerDto.cs", LineNumber: 8),
            "WebServicesExtractor",
            "1.0",
            "",
            JsonSerializer.Serialize(new
            {
                Name = "CustomerDto",
                Namespace = "Contoso.Services.DataContracts",
                RelativePath = "src/Contoso.Services/CustomerDto.cs",
                LineNumber = 8
            }));

        await _factStore.SaveBatchAsync(new (Fact, IEnumerable<Relationship>?)[]
        {
            (serviceFact, null),
            (operationFact, null),
            (endpointFact, null),
            (dcFact, null)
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
        var generator = new InterfacesAndIntegrationsGenerator(_factStore);
        var doc = await generator.BuildDocumentAsync("Contoso").ConfigureAwait(false);

        Assert.That(doc, Is.Not.Null);
        Assert.That(doc.Metadata.Title, Is.EqualTo("Interfaces, APIs and Integrations"));
        Assert.That(doc.Metadata.ProjectName, Is.EqualTo("Contoso"));
        Assert.That(doc.Metadata.DocumentId, Is.EqualTo("DOC-04"));

        Assert.That(doc.Sections.Count, Is.EqualTo(6));
        Assert.That(doc.Sections[0].Title, Does.Contain("Executive Integration Summary"));
        Assert.That(doc.Sections[1].Title, Does.Contain("Service Contracts and Controllers"));
        Assert.That(doc.Sections[2].Title, Does.Contain("Operations and API Endpoints Catalog"));
        Assert.That(doc.Sections[3].Title, Does.Contain("Configuration and Binding Endpoints"));
        Assert.That(doc.Sections[4].Title, Does.Contain("Data Contracts and Schemas"));
        Assert.That(doc.Sections[5].Title, Does.Contain("Method and Limitations"));

        // Provenance fact assertions
        Assert.That(doc.Sections[0].FactIds, Has.Count.GreaterThan(0));
        Assert.That(doc.Sections[2].FactIds, Has.Count.GreaterThan(0));
    }

    [Test]
    public async Task BuildDocumentAsync_ExportsValidDocxAndMarkdown()
    {
        var generator = new InterfacesAndIntegrationsGenerator(_factStore);
        var doc = await generator.BuildDocumentAsync("Contoso").ConfigureAwait(false);

        var tempDir = Path.Combine(Path.GetTempPath(), $"Doc4Export_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var docxPath = Path.Combine(tempDir, "04_Interfaces.docx");
            var mdPath = Path.Combine(tempDir, "04_Interfaces.md");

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
            Assert.That(mdContent, Does.Contain("# Interfaces, APIs and Integrations"));
            Assert.That(mdContent, Does.Contain("ICustomerService"));
            Assert.That(mdContent, Does.Contain("GetCustomerById"));
            Assert.That(mdContent, Does.Contain("CustomerDto"));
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
