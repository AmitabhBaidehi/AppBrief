using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Serialization;
using AppBrief.Core.Contracts;
using AppBrief.Documents.Model;
using System.Globalization;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Contracts;

[TestFixture]
public sealed class ContractSchemaAndAdapterTests
{
    private readonly ContractSchemaValidator _validator = new();

    [TestCase("SourceCode", "Parsed", ".cs", null)]
    [TestCase("Document", "PartiallyParsed", ".docx", null)]
    [TestCase("Document", "NotSupportedYet", ".drawio", "asset-v1")]
    public void InputAsset_SupportedLifecycleValues_AreSchemaValid(
        string kind,
        string parseStatus,
        string extension,
        string? supersedes)
    {
        var asset = CreateAsset(kind, parseStatus, extension, supersedes);

        var result = _validator.Validate(ContractSchema.InputAsset, asset);

        Assert.That(result.IsValid, Is.True, string.Join("; ", result.Errors));
    }

    [Test]
    public void EvidenceBundle_WithFactAndClaimAllowLists_IsSchemaValid()
    {
        var bundle = CreateBundle();

        var result = _validator.Validate(ContractSchema.EvidenceBundle, bundle);

        Assert.That(result.IsValid, Is.True, string.Join("; ", result.Errors));
    }

    [Test]
    public void AISectionOutput_ValidClassification_IsSchemaValid()
    {
        var result = _validator.ValidateJson(ContractSchema.AISectionOutput, ValidAiJson());

        Assert.That(result.IsValid, Is.True, string.Join("; ", result.Errors));
    }

    [Test]
    public void DocumentModelAdapter_MapsExistingModelToSchemaValidJson()
    {
        var source = new DocumentModel(
            new DocumentMetadata("Inventory and Technology Stack", "GoldenShop", "DOC-01", "1.0", DateTimeOffset.Parse("2026-11-26T10:00:00Z", CultureInfo.InvariantCulture)),
            new DocumentSection[]
            {
                new("Project", new DocumentElement[]
                {
                    new HeadingElement("Project facts", 1),
                    new ParagraphElement("GoldenShop is a WebForms application.", DocumentElementConfidence.Confirmed),
                    new TableElement(new List<string> { "Name" }, new List<TableRow> { new(new List<TableCell> { new("GoldenShop") }) })
                }, new List<string> { "FACT-1" })
            });

        var mapped = DocumentModelContractAdapter.ToContract(source, "PROJECT-1");
        var json = ContractJsonSerializer.Serialize(mapped);
        var result = _validator.ValidateJson(ContractSchema.DocumentModel, json);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True, string.Join("; ", result.Errors));
            Assert.That(mapped.ProjectId, Is.EqualTo("PROJECT-1"));
            Assert.That(mapped.DocumentType, Is.EqualTo("InventoryTechnologyStack"));
            Assert.That(mapped.Sections[0].SectionId, Is.EqualTo("S001"));
            Assert.That(mapped.Sections[0].Blocks[1].FactIds, Is.EquivalentTo(new List<string> { "FACT-1" }));
        });
    }

    [Test]
    public void FactProjection_LeavesFactStoreModelUnchangedAndCreatesSearchProjection()
    {
        var fact = new Fact(
            new EntityId("FACT-1"),
            EntityType.Table,
            "dbo.Orders",
            "Orders",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(DatabaseObject: "dbo.Orders"),
            "DatabaseCatalogExtractor",
            "1.0",
            "abc123",
            "{\"columns\":[\"OrderId\"]}");

        var projection = FactRecordProjection.FromFact(fact);

        Assert.Multiple(() =>
        {
            Assert.That(projection.FactId, Is.EqualTo("FACT-1"));
            Assert.That(projection.EntityType, Is.EqualTo("Table"));
            Assert.That(projection.CanonicalName, Is.EqualTo("Orders"));
            Assert.That(projection.SearchText, Does.Contain("OrderId"));
            Assert.That(fact.Name, Is.EqualTo("Orders"));
        });
    }

    [Test]
    public void DeliverablePlan_DefaultPlanHasExactlyTheOrderedTenAndThreeItems()
    {
        var plan = DeliverablePlanDefaults.Create("PROJECT-1");

        var result = _validator.Validate(ContractSchema.DeliverablePlan, plan);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True, string.Join("; ", result.Errors));
            Assert.That(plan.PlannedDocuments.Select(item => item.DeliverableId),
                Is.EqualTo(Enumerable.Range(1, 10).Select(index => $"D{index:00}")));
            Assert.That(plan.PlannedDiagrams.Select(item => item.DeliverableId), Is.EqualTo(new List<string> { "G01", "G02", "G03" }));
        });
    }

    [Test]
    public void DeliverablePlan_RejectsMissingAndExtraItems()
    {
        var plan = DeliverablePlanDefaults.Create("PROJECT-1");

        var missingDocument = plan with { PlannedDocuments = plan.PlannedDocuments.Take(9).ToArray() };
        var extraDocument = plan with { PlannedDocuments = plan.PlannedDocuments.Append(plan.PlannedDocuments[^1]).ToArray() };
        var missingDiagram = plan with { PlannedDiagrams = plan.PlannedDiagrams.Take(2).ToArray() };
        var extraDiagram = plan with { PlannedDiagrams = plan.PlannedDiagrams.Append(plan.PlannedDiagrams[^1]).ToArray() };

        Assert.Multiple(() =>
        {
            AssertInvalid(missingDocument);
            AssertInvalid(extraDocument);
            AssertInvalid(missingDiagram);
            AssertInvalid(extraDiagram);
        });
    }

    [Test]
    public void DeliverablePlan_RejectsDuplicateSwappedAndWrongPriorityItems()
    {
        var plan = DeliverablePlanDefaults.Create("PROJECT-1");
        var duplicateItems = plan.PlannedDocuments.ToArray();
        duplicateItems[1] = duplicateItems[0];
        var swappedItems = plan.PlannedDocuments.ToArray();
        (swappedItems[0], swappedItems[1]) = (swappedItems[1], swappedItems[0]);
        var wrongPriority = plan.PlannedDocuments.ToArray();
        wrongPriority[0] = wrongPriority[0] with { Priority = "P1" };

        Assert.Multiple(() =>
        {
            AssertInvalid(plan with { PlannedDocuments = duplicateItems });
            AssertInvalid(plan with { PlannedDocuments = swappedItems });
            AssertInvalid(plan with { PlannedDocuments = wrongPriority });
        });
    }

    [Test]
    public void AISectionOutput_RejectsUnknownFieldsMissingFieldsAndInvalidClassification()
    {
        var extraField = ValidAiJson().Replace("\"title\":\"Summary\",", "\"title\":\"Summary\",\"extra\":true,", StringComparison.Ordinal);
        var missingField = ValidAiJson().Replace("\"bundleId\":\"B1\",", string.Empty, StringComparison.Ordinal);
        var invalidClassification = ValidAiJson().Replace("EvidenceBased", "MadeUp", StringComparison.Ordinal);

        Assert.Multiple(() =>
        {
            AssertInvalidJson(ContractSchema.AISectionOutput, extraField);
            AssertInvalidJson(ContractSchema.AISectionOutput, missingField);
            AssertInvalidJson(ContractSchema.AISectionOutput, invalidClassification);
        });
    }

    [Test]
    public void JsonSchemaValidator_ReportsMalformedJsonWithoutThrowing()
    {
        var result = _validator.ValidateJson(ContractSchema.AISectionOutput, "{bad json");

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Errors, Does.Contain("Malformed JSON."));
    }

    private void AssertInvalid(DeliverablePlan plan)
    {
        var result = _validator.Validate(ContractSchema.DeliverablePlan, plan);
        Assert.That(result.IsValid, Is.False);
    }

    private void AssertInvalidJson(ContractSchema schema, string json)
    {
        var result = _validator.ValidateJson(schema, json);
        Assert.That(result.IsValid, Is.False);
    }

    private static InputAsset CreateAsset(string kind, string parseStatus, string extension, string? supersedes) => new(
        "ASSET-1",
        "PROJECT-1",
        $"source{extension}",
        $"source{extension}",
        extension,
        "sha256:synthetic",
        "v2",
        supersedes,
        kind,
        parseStatus,
        DateTimeOffset.Parse("2026-11-26T10:00:00Z", CultureInfo.InvariantCulture),
        true);

    private static EvidenceBundle CreateBundle() => new(
        "B1",
        "PROJECT-1",
        "ProjectSummary",
        new EvidenceFact[]
        {
            new("FACT-1", "Table", "Orders", "dbo.Orders table with OrderId", new EvidenceSourceReference[]
            {
                new("ASSET-1", new EvidenceSourceLocation(FilePath: "schema.sql", StartOffset: 100, EndOffset: 120))
            })
        },
        new EvidenceClaim[] { new("CLAIM-1", "Orders are retrievable", "Extracted", "ASSET-1") },
        new List<string> { "FACT-1" },
        new List<string> { "CLAIM-1" },
        2048,
        "1.0",
        DateTimeOffset.Parse("2026-11-26T10:00:00Z", CultureInfo.InvariantCulture));

    private static string ValidAiJson() => """
        {"bundleId":"B1","sectionId":"S1","title":"Summary","statements":[{"statementId":"ST1","text":"The Orders table stores OrderId.","classification":"EvidenceBased","factIds":["FACT-1"],"claimIds":[],"confidence":0.9,"reviewRequired":false}],"openQuestions":[],"limitations":[]}
        """;
}
