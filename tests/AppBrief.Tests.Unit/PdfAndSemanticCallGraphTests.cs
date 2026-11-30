using AppBrief.Contracts.Workspace;
using AppBrief.Documents.Ingestion;
using AppBrief.Extractors.Code.Parsing;
using NUnit.Framework;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class PdfAndSemanticCallGraphTests
{
    [Test]
    public async Task SuppliedDocumentParser_ExtractsTextFromTextPdf()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"appbrief-pdf-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var pdfPath = Path.Combine(tempDir, "spec.pdf");
            using (var doc = new PdfDocument())
            {
                var page = doc.AddPage();
                using var gfx = XGraphics.FromPdfPage(page);
                var font = new XFont("Arial", 12);
                gfx.DrawString("Quarterly Audit Report", font, XBrushes.Black, new XPoint(40, 60));
                doc.Save(pdfPath);
            }

            var entry = new SuppliedDocumentEntry(Guid.NewGuid(), "spec.pdf", "inputs/spec.pdf", new FileInfo(pdfPath).Length, SuppliedDocumentType.RequirementDocument);
            var parsed = await SuppliedDocumentParser.ParseAsync(pdfPath, entry);

            Assert.That(parsed.IsParsed, Is.True);
            Assert.That(parsed.Sections.Any(s => s.Contains("Quarterly Audit Report", StringComparison.Ordinal)), Is.True);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public async Task SuppliedDocumentParser_FlagsEmptyPdfAsScannedLowConfidence()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"appbrief-pdf-empty-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var pdfPath = Path.Combine(tempDir, "scan.pdf");
            using (var doc = new PdfDocument())
            {
                doc.AddPage();
                doc.Save(pdfPath);
            }

            var entry = new SuppliedDocumentEntry(Guid.NewGuid(), "scan.pdf", "inputs/scan.pdf", new FileInfo(pdfPath).Length, SuppliedDocumentType.RequirementDocument);
            var parsed = await SuppliedDocumentParser.ParseAsync(pdfPath, entry);

            Assert.That(parsed.IsParsed, Is.True);
            Assert.That(parsed.Summary, Does.Contain("Low confidence").Or.Contain("scanned"));
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public void SemanticCallGraphResolver_ResolvesInCompilationCallsAndFallsBackForMissingAssemblies()
    {
        var files = new List<(string RelativePath, string SourceText)>
        {
            ("Services/OrderService.cs", """
                namespace Demo;
                public class OrderService
                {
                    private readonly Helper _helper = new();
                    public string Process(string id)
                    {
                        var clean = id.Trim();
                        UnknownExternalSdk.Publish(clean);
                        return _helper.Format(clean);
                    }
                }
                """),
            ("Services/Helper.cs", """
                namespace Demo;
                public class Helper
                {
                    public string Format(string value) => value.ToUpperInvariant();
                }
                """)
        };

        var edges = SemanticCallGraphResolver.Resolve(files);

        Assert.That(edges.Any(e => e.IsSemanticallyResolved && e.TargetSymbol == "Helper.Format"), Is.True);
        Assert.That(edges.Any(e => !e.IsSemanticallyResolved && e.TargetSymbol.Contains("UnknownExternalSdk.Publish", StringComparison.Ordinal)), Is.True);
    }
}
