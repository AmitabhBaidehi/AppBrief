using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Writers;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class Phase3DocumentControlMetadataTests
{
    [Test]
    public void DocxWriter_IncludesDocumentControlFields_RevisionHistory_Legend_AndUpdateFieldsOnOpen_SchemaValid()
    {
        var model = new DocumentModel(
            new DocumentMetadata("High-Level Design", "Project: Review; detected system: ITM", "D04", "1.0", DateTimeOffset.UtcNow, Status: "Draft"),
            new[]
            {
                new DocumentSection("Architecture overview", new DocumentElement[] { new ParagraphElement("Sample.") }),
                new DocumentSection("Appendix A: Generation information", new DocumentElement[] { new ParagraphElement("Meta.") })
            });

        using var ms = new MemoryStream();
        DocxDocumentWriter.Write(model, ms);
        ms.Position = 0;

        using var doc = WordprocessingDocument.Open(ms, false);
        var validator = new OpenXmlValidator();
        var errors = validator.Validate(doc).ToArray();
        var text = string.Join(" ", doc.MainDocumentPart!.Document.Body!.Descendants<Text>().Select(t => t.Text));
        var updateFields = doc.MainDocumentPart.DocumentSettingsPart?.Settings?.GetFirstChild<UpdateFieldsOnOpen>();

        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(updateFields?.Val?.Value, Is.True);
            Assert.That(text, Does.Contain("Reviewer"));
            Assert.That(text, Does.Contain("Approver"));
            Assert.That(text, Does.Contain("Classification"));
            Assert.That(text, Does.Contain("Distribution"));
            Assert.That(text, Does.Contain("Revision History"));
            Assert.That(text, Does.Contain("To be filled"));
            Assert.That(text, Does.Contain("[CONFIRMED]"));
            Assert.That(text, Does.Contain("[EvidenceBased]"));
            Assert.That(text, Does.Contain("[Unknown]"));
            Assert.That(text, Does.Contain("[INFERRED]"));
            Assert.That(text, Does.Contain("Project: Review; detected system: ITM"));
            Assert.That(text, Does.Not.Contain("Project: Project:"));
            Assert.That(text.IndexOf("Architecture overview", StringComparison.Ordinal), Is.LessThan(text.IndexOf("Appendix A: Generation information", StringComparison.Ordinal)));
        });
    }

    [Test]
    public void ResolveDisplayProjectName_ShowsBothWhenDifferent_AndSingleWhenSame()
    {
        var projects = new[]
        {
            MakeFact(EntityType.Project, "ITM.Web", "ITM.Web", "ITM.Web/ITM.Web.csproj"),
            MakeFact(EntityType.Project, "ITM.Business", "ITM.Business", "ITM.Business/ITM.Business.csproj")
        };

        var different = MultiSectionAiDocumentProducer.ResolveDisplayProjectName("ClientAudit", projects);
        var same = MultiSectionAiDocumentProducer.ResolveDisplayProjectName("ITM", projects);

        Assert.Multiple(() =>
        {
            Assert.That(different, Is.EqualTo("Project: ClientAudit; detected system: ITM"));
            Assert.That(same, Is.EqualTo("ITM"));
        });
    }

    [Test]
    public void HldDeterministicSections_BuildsModulesRolesActors_AndWritesMissingWhenEmpty()
    {
        var facts = new[]
        {
            MakeFact(EntityType.Module, "ITM.Business.Services", "Services", "ITM.Business/Services/OrderService.cs"),
            MakeFact(EntityType.Role, "Admin", "Admin", "ITM.Web/Web.config"),
            MakeFact(EntityType.Type, "ITM.Business.AuthorizationService", "AuthorizationService", "ITM.Business/AuthorizationService.cs"),
            MakeFact(EntityType.Type, "ITM.Web.PagePermissions", "PagePermissions", "ITM.Web/PagePermissions.cs")
        };

        var populated = HldDeterministicSectionsBuilder.Build(facts);
        var empty = HldDeterministicSectionsBuilder.Build(Array.Empty<Fact>());

        Assert.Multiple(() =>
        {
            Assert.That(populated, Has.Count.EqualTo(3));
            Assert.That(populated[0].Title, Is.EqualTo("Modules by namespace and folder"));
            Assert.That(populated[0].Elements.OfType<TableElement>().First().Rows, Is.Not.Empty);
            Assert.That(populated[1].Title, Is.EqualTo("Roles and permissions summary"));
            Assert.That(populated[1].Elements.OfType<TableElement>().First().Rows, Has.Count.EqualTo(3));
            Assert.That(populated[2].Title, Is.EqualTo("Actors"));
            Assert.That(populated[2].Elements.OfType<TableElement>().First().Rows, Has.Count.EqualTo(1));

            Assert.That(empty, Has.Count.EqualTo(3));
            Assert.That(empty.All(s => s.Elements.OfType<ClassifiedParagraphElement>().Any(p => p.Text == "Not found in analysed inputs.")), Is.True);
        });
    }

    private static Fact MakeFact(EntityType type, string key, string name, string filePath) =>
        new(
            EntityIdGenerator.Compute(type, key),
            type,
            key,
            name,
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: filePath, LineNumber: 1),
            "TestExtractor",
            "1.0",
            "h");
}
