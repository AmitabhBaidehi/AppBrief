using AppBrief.Contracts.Workspace;
using AppBrief.Documents.Ingestion;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class SuppliedIngestionPhase3Tests
{
    private static readonly string[] ReqSections =
    [
        "REQ-001 The system shall validate order quantity before saving.",
        "FR-02 Users with Admin role can approve orders."
    ];
    private static readonly string[] TcSections = ["TC-101 Verify negative quantity. Expected Result: Validation error shown."];
    private static readonly string[] DgmSections = ["Start"];
    private static readonly string[] ExpectedIds = ["REQ-001", "FR-02"];

    [Test]
    public async Task ParseDrawIo_ExtractsLabelsSafely_AndRejectsDtdXxe()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"appbrief_drawio_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var drawIoPath = Path.Combine(tempDir, "flow.drawio");
            await File.WriteAllTextAsync(drawIoPath,
                "<mxfile><diagram><mxGraphModel><root><mxCell id=\"0\"/><mxCell id=\"2\" value=\"Submit Order\"/><mxCell id=\"3\" value=\"Validate Payment\"/></root></mxGraphModel></diagram></mxfile>");

            var entry = new SuppliedDocumentEntry(Guid.NewGuid(), "flow.drawio", "inputs/flow.drawio", 100, SuppliedDocumentType.FlowDiagram);
            var parsed = await SuppliedDocumentParser.ParseAsync(drawIoPath, entry);

            Assert.Multiple(() =>
            {
                Assert.That(parsed.IsParsed, Is.True);
                Assert.That(parsed.Sections, Does.Contain("Submit Order"));
                Assert.That(parsed.Sections, Does.Contain("Validate Payment"));
            });

            var xxePath = Path.Combine(tempDir, "xxe.drawio");
            await File.WriteAllTextAsync(xxePath, "<!DOCTYPE foo [<!ENTITY xxe SYSTEM \"file:///etc/passwd\">]><mxfile/>");
            var xxeParsed = await SuppliedDocumentParser.ParseAsync(xxePath, entry with { OriginalFileName = "xxe.drawio" });
            Assert.That(xxeParsed.IsParsed, Is.False);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Test]
    public async Task LegacyDocAndVsd_ReturnExplicitConversionPolicyMessage()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"appbrief_legacy_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var docPath = Path.Combine(tempDir, "old.doc");
            await File.WriteAllBytesAsync(docPath, new byte[] { 0xD0, 0xCF, 0x11, 0xE0 });
            var entry = new SuppliedDocumentEntry(Guid.NewGuid(), "old.doc", "inputs/old.doc", 4, SuppliedDocumentType.Other);
            var parsed = await SuppliedDocumentParser.ParseAsync(docPath, entry);

            Assert.Multiple(() =>
            {
                Assert.That(parsed.IsParsed, Is.False);
                Assert.That(parsed.UnsupportedReason, Does.Contain(".docx"));
            });
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Test]
    public void SuppliedDocumentClassifier_ExtractsNumberedIds_AndClassifiesDocumentKinds()
    {
        var items = SuppliedDocumentClassifier.ExtractNumberedItems("srs.md", ReqSections);
        var reqClass = SuppliedDocumentClassifier.Classify(".MD", "srs.md", ReqSections);
        var tcClass = SuppliedDocumentClassifier.Classify(".XLSX", "tests.xlsx", TcSections);
        var dgmClass = SuppliedDocumentClassifier.Classify(".DRAWIO", "checkout.drawio", DgmSections);

        Assert.Multiple(() =>
        {
            Assert.That(items.Select(i => i.ItemId), Is.EqualTo(ExpectedIds));
            Assert.That(reqClass.Kind, Is.EqualTo(SuppliedDocumentType.RequirementDocument));
            Assert.That(tcClass.Kind, Is.EqualTo(SuppliedDocumentType.TestCases));
            Assert.That(dgmClass.Kind, Is.EqualTo(SuppliedDocumentType.FlowDiagram));
        });
    }
}
