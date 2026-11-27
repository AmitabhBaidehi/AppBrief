using AppBrief.Contracts.Documents;
using AppBrief.Core.Contracts;
using AppBrief.Documents.Catalog;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class RecoveryDeliverablePlanTests
{
    [Test]
    public void UserVisibleDocumentId_MapsLegacyIdsToRecoveryIds()
    {
        Assert.Multiple(() =>
        {
            Assert.That(RecoveryDeliverableMapping.UserVisibleDocumentId("DOC-01"), Is.EqualTo("D02"));
            Assert.That(RecoveryDeliverableMapping.UserVisibleDocumentId("DOC-03"), Is.EqualTo("D07"));
            Assert.That(RecoveryDeliverableMapping.UserVisibleDocumentId("D03"), Is.EqualTo("D03"));
        });
    }

    [Test]
    public void MappingAndRegistry_BuildExactSchemaValidTenPlusThreePlan()
    {
        var plan = RecoveryDeliverablePlanBuilder.Build("PROJECT-1");
        var schema = new ContractSchemaValidator().Validate(ContractSchema.DeliverablePlan, plan);
        var counts = RecoveryDeliverablePlanBuilder.CountRows(plan);

        Assert.Multiple(() =>
        {
            Assert.That(RecoveryDeliverableMapping.Documents.Where(item => item.LegacyGeneratorId.HasValue)
                .Select(item => (item.LegacyGeneratorId, item.DeliverableId)), Is.EqualTo(new List<(int?, string)>
                {
                    ((int?)16, "D01"), ((int?)1, "D02"), ((int?)10, "D03"), ((int?)11, "D04"), ((int?)12, "D05"),
                    ((int?)2, "D06"), ((int?)3, "D07"), ((int?)4, "D08"), ((int?)5, "D09"), ((int?)15, "D10")
                }));
            Assert.That(RecoveryDeliverableMapping.Documents.Where(item => item.LegacyGeneratorId is null)
                .Select(item => item.DeliverableId), Is.Empty);
            Assert.That(plan.PlannedDocuments.Select(item => item.DeliverableId),
                Is.EqualTo(Enumerable.Range(1, 10).Select(index => $"D{index:00}")));
            Assert.That(plan.PlannedDiagrams.Select(item => item.DeliverableId), Is.EqualTo(new List<string> { "G01", "G02", "G03" }));
            Assert.That(plan.PlannedDocuments.Where(item => item.DeliverableId is "D03" or "D04" or "D05")
                .All(item => item.Status == "Planned"), Is.True);
            Assert.That(plan.PlannedDocuments.Single(item => item.DeliverableId == "D01").Status, Is.EqualTo("Planned"));
            Assert.That(RecoveryDeliverableMapping.Diagrams.Single(item => item.DeliverableId == "G01").ExistingOutputReference,
                Is.EqualTo("D06 / Database Documentation / Section 8: Entity-Relationship Diagrams"));
            Assert.That(schema.IsValid, Is.True, string.Join("; ", schema.Errors));
            Assert.That(counts.DocumentRows, Is.EqualTo(10));
            Assert.That(counts.DiagramRows, Is.EqualTo(3));
            Assert.That(counts.DocumentStatusRows, Is.EqualTo(counts.DocumentRows));
            Assert.That(counts.DiagramStatusRows, Is.EqualTo(counts.DiagramRows));
        });
    }

    [Test]
    public void StatusOverrides_ApplyOnlyToKnownRowsAndRemainSchemaValid()
    {
        var plan = RecoveryDeliverablePlanBuilder.Build(
            "PROJECT-1",
            new Dictionary<string, string>(StringComparer.Ordinal) { ["D01"] = "Generated", ["D06"] = "NeedsReview" },
            new Dictionary<string, string>(StringComparer.Ordinal) { ["G01"] = "Skipped" });
        var schema = new ContractSchemaValidator().Validate(ContractSchema.DeliverablePlan, plan);
        var counts = RecoveryDeliverablePlanBuilder.CountRows(plan);

        Assert.Multiple(() =>
        {
            Assert.That(schema.IsValid, Is.True, string.Join("; ", schema.Errors));
            Assert.That(plan.PlannedDocuments.Single(item => item.DeliverableId == "D01").Status, Is.EqualTo("Generated"));
            Assert.That(plan.PlannedDocuments.Single(item => item.DeliverableId == "D06").Status, Is.EqualTo("NeedsReview"));
            Assert.That(plan.PlannedDiagrams.Single(item => item.DeliverableId == "G01").Status, Is.EqualTo("Skipped"));
            Assert.That(counts.DocumentStatusRows + counts.DiagramStatusRows, Is.EqualTo(13));
        });
    }

    [Test]
    public void UnknownStatusOrDeliverableOverride_IsRejected()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => RecoveryDeliverablePlanBuilder.Build(
                "PROJECT-1",
                new Dictionary<string, string>(StringComparer.Ordinal) { ["D02"] = "Accepted" }));
            Assert.Throws<ArgumentException>(() => RecoveryDeliverablePlanBuilder.Build(
                "PROJECT-1",
                diagramStatuses: new Dictionary<string, string>(StringComparer.Ordinal) { ["G99"] = "Planned" }));
        });
    }
}
