using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Generation;
using AppBrief.Core.Contracts;
using System.Globalization;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Contracts;

[TestFixture]
public sealed class CitationValidatorTests
{
    [Test]
    public void ValidFactCitation_PassesStructuralAndAnchorStages()
    {
        var fixture = CreateFixture("The Orders table stores OrderId column.");

        var result = fixture.Validator.Validate(fixture.Output, fixture.Bundle, fixture.Facts, fixture.Claims);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.CheckedStatementCount, Is.EqualTo(1));
            Assert.That(result.StructurallyValidStatementCount, Is.EqualTo(1));
            Assert.That(result.AnchorValidStatementCount, Is.EqualTo(1));
            Assert.That(result.AcceptedStatementCount, Is.EqualTo(1));
            Assert.That(fixture.Output.Statements[0].Classification, Is.EqualTo("EvidenceBased"));
        });
    }

    [Test]
    public void FakeFactId_IsRejectedAndStatementDowngraded()
    {
        var fixture = CreateFixture("The Orders table stores OrderId column.");
        fixture.Output.Statements[0] = fixture.Output.Statements[0] with { FactIds = new List<string> { "FAKE-ID" } };

        var result = fixture.Validator.Validate(fixture.Output, fixture.Bundle, fixture.Facts, fixture.Claims);

        AssertRejectedAndDowngraded(result, fixture.Output, CitationIssueCodes.UnknownId);
    }

    [Test]
    public void ExistingFactOutsideBundle_IsRejectedAndStatementDowngraded()
    {
        var fixture = CreateFixture("The Orders table stores OrderId column.");
        fixture.Output.Statements[0] = fixture.Output.Statements[0] with { FactIds = new List<string> { "FACT-OUTSIDE" } };
        var factStore = new Dictionary<string, FactRecord>(fixture.Facts, StringComparer.Ordinal)
        {
            ["FACT-OUTSIDE"] = new("FACT-OUTSIDE", "Table", "Orders", "Orders table OrderId column")
        };

        var result = fixture.Validator.Validate(fixture.Output, fixture.Bundle, factStore, fixture.Claims);

        AssertRejectedAndDowngraded(result, fixture.Output, CitationIssueCodes.OutOfBundle);
    }

    [Test]
    public void FactIdOnUnrelatedEntity_IsFlaggedAsAnchorMismatch()
    {
        var fixture = CreateFixture("The Customers table stores CustomerId column.");
        var factStore = new Dictionary<string, FactRecord>(fixture.Facts, StringComparer.Ordinal)
        {
            ["FACT-1"] = new("FACT-1", "Table", "Invoices", "Invoices table InvoiceId column")
        };

        var result = fixture.Validator.Validate(fixture.Output, fixture.Bundle, factStore, fixture.Claims);

        AssertRejectedAndDowngraded(result, fixture.Output, CitationIssueCodes.AnchorMismatch);
        Assert.That(result.StructurallyValidStatementCount, Is.EqualTo(1));
        Assert.That(result.AnchorValidStatementCount, Is.Zero);
    }

    [Test]
    public void EvidenceBasedStatementWithoutCitations_IsFlaggedAndDowngraded()
    {
        var fixture = CreateFixture("The service returns a response.");
        fixture.Output.Statements[0] = fixture.Output.Statements[0] with
        {
            FactIds = Array.Empty<string>(),
            ClaimIds = Array.Empty<string>()
        };

        var result = fixture.Validator.Validate(fixture.Output, fixture.Bundle, fixture.Facts, fixture.Claims);

        AssertRejectedAndDowngraded(result, fixture.Output, CitationIssueCodes.EmptyCitation);
        Assert.That(result.StructurallyValidStatementCount, Is.Zero);
    }

    [Test]
    public void RealClaimInStoreAndBundle_IsStructurallyAccepted()
    {
        var fixture = CreateFixture("This feature supports a documented business process.");
        fixture.Output.Statements[0] = fixture.Output.Statements[0] with
        {
            FactIds = Array.Empty<string>(),
            ClaimIds = new List<string> { "CLAIM-1" }
        };

        var result = fixture.Validator.Validate(fixture.Output, fixture.Bundle, fixture.Facts, fixture.Claims);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.StructurallyValidStatementCount, Is.EqualTo(1));
            Assert.That(result.AnchorValidStatementCount, Is.EqualTo(1));
            Assert.That(result.AcceptedStatementCount, Is.EqualTo(1));
        });
    }

    [Test]
    public void AnchorMatching_UsesTokenBoundaries()
    {
        var fixture = CreateFixture("The Order table stores an identifier.");
        var factStore = new Dictionary<string, FactRecord>(fixture.Facts, StringComparer.Ordinal)
        {
            ["FACT-1"] = new("FACT-1", "Table", "OrderHeader", "OrderHeader table")
        };

        var result = fixture.Validator.Validate(fixture.Output, fixture.Bundle, factStore, fixture.Claims);

        Assert.That(result.Issues.Any(issue => issue.Code == CitationIssueCodes.AnchorMismatch), Is.True);
    }

    private static void AssertRejectedAndDowngraded(
        CitationValidationResult result,
        AISectionOutput output,
        string expectedCode)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Issues.Any(issue => issue.Code == expectedCode), Is.True);
            Assert.That(result.AcceptedStatementCount, Is.Zero);
            Assert.That(output.Statements[0].Classification, Is.EqualTo("Unknown"));
            Assert.That(output.Statements[0].ReviewRequired, Is.True);
        });
    }

    private static ValidationFixture CreateFixture(string statementText)
    {
        var bundle = new EvidenceBundle(
            "B1",
            "PROJECT-1",
            "ProjectSummary",
            new EvidenceFact[]
            {
                new("FACT-1", "Table", "Orders", "Orders table with OrderId column", new EvidenceSourceReference[]
                {
                    new("ASSET-1", new EvidenceSourceLocation(FilePath: "schema.sql", StartOffset: 100, EndOffset: 120))
                })
            },
            new EvidenceClaim[] { new("CLAIM-1", "The business process retrieves orders", "Extracted", "ASSET-1") },
            new List<string> { "FACT-1" },
            new List<string> { "CLAIM-1" },
            2048,
            "1.0",
            DateTimeOffset.Parse("2026-11-26T10:00:00Z", CultureInfo.InvariantCulture));

        var output = new AISectionOutput(
            "B1",
            "S1",
            "Summary",
            new List<AISectionStatement>
            {
                new("ST1", statementText, "EvidenceBased", new List<string> { "FACT-1" }, Array.Empty<string>(), 0.9, false)
            },
            Array.Empty<string>(),
            Array.Empty<string>());

        return new ValidationFixture(
            new CitationValidator(new ContractSchemaValidator()),
            output,
            bundle,
            new Dictionary<string, FactRecord>(StringComparer.Ordinal)
            {
                ["FACT-1"] = new("FACT-1", "Table", "Orders", "dbo.Orders table Orders OrderId column")
            },
            new Dictionary<string, ClaimRecord>(StringComparer.Ordinal)
            {
                ["CLAIM-1"] = new("CLAIM-1", "The business process retrieves orders")
            });
    }

    private sealed record ValidationFixture(
        CitationValidator Validator,
        AISectionOutput Output,
        EvidenceBundle Bundle,
        IReadOnlyDictionary<string, FactRecord> Facts,
        IReadOnlyDictionary<string, ClaimRecord> Claims);
}
