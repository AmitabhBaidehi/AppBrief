using System.IO.Compression;
using System.Text;
using AppBrief.Documents.Exporters;
using AppBrief.Documents.Model;
using AppBrief.Documents.Writers;
using AppBrief.Diagrams.Rendering;
using AppBrief.Diagrams.Scene;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class PdfAndZipExportTests
{
    [Test]
    public void PdfDocumentWriter_WritesValidPdf_ForA4AndLetter()
    {
        var model = CreateSampleModel();

        foreach (var size in new[] { PdfPageSize.A4, PdfPageSize.Letter })
        {
            using var ms = new MemoryStream();
            PdfDocumentWriter.Write(model, ms, size);
            var bytes = ms.ToArray();
            Assert.That(bytes.Length, Is.GreaterThan(500));
            Assert.That(Encoding.ASCII.GetString(bytes, 0, 5), Is.EqualTo("%PDF-"));

            var pdfText = Encoding.Latin1.GetString(bytes);
            Assert.That(pdfText, Does.Contain("/FontFile2"), "Bundled fonts must be embedded");
            Assert.That(pdfText, Does.Contain("/ToUnicode"), "Unicode text must have mappings for searching and copying");
            Assert.That(pdfText, Does.Contain("/Annots"), "The contents list must contain working internal links");
            Assert.That(pdfText, Does.Contain(size == PdfPageSize.A4 ? "/MediaBox[0 0 595.276 841.89]" : "/MediaBox[0 0 612 792]"));
        }
    }

    [Test]
    public void ZipPackExporter_CreatesOrganisedZipWithIndex()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "appbrief-zip-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var docx = Path.Combine(tempDir, "doc1.docx");
            var pdf = Path.Combine(tempDir, "doc1.pdf");
            var md = Path.Combine(tempDir, "doc1.md");
            File.WriteAllText(docx, "docx-content");
            File.WriteAllText(pdf, "pdf-content");
            File.WriteAllText(md, "# md-content");

            var zipPath = Path.Combine(tempDir, "pack.zip");
            ZipPackExporter.CreatePack(new[] { docx, pdf, md }, zipPath, "SampleProject");

            Assert.That(File.Exists(zipPath), Is.True);
            using var archive = ZipFile.OpenRead(zipPath);
            var entryNames = archive.Entries.Select(e => e.FullName).ToList();
            Assert.That(entryNames, Does.Contain("DOCX/doc1.docx").IgnoreCase);
            Assert.That(entryNames, Does.Contain("PDF/doc1.pdf").IgnoreCase);
            Assert.That(entryNames, Does.Contain("MD/doc1.md").IgnoreCase);
            Assert.That(entryNames, Does.Contain("index.md"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Test]
    public async Task DiagramImage_IsIncludedInDocxPdfAndMarkdown()
    {
        var scene = new DiagramScene("Test ERD", "One node", "One table and one relationship", 200, 100,
            Array.Empty<SceneShape>(), Array.Empty<SceneConnector>(), Array.Empty<SceneShape>());
        var artifact = new AppBrief.Contracts.Diagrams.DiagramImageArtifact(
            new SvgRenderer().Render(scene), new PngRenderer().Render(scene, 1.0), scene.AltText, scene.TotalWidth, scene.TotalHeight);
        var model = CreateSampleModel();
        var sections = model.Sections.ToList();
        sections[0] = sections[0] with
        {
            Elements = sections[0].Elements.Append(new DiagramImageElement(artifact, "ERD overview")).ToList()
        };
        model = model with { Sections = sections };

        using var docx = new MemoryStream();
        DocxDocumentWriter.Write(model, docx);
        docx.Position = 0;
        Assert.That(AppBrief.Documents.Validation.DocxValidator.Validate(docx).SchemaErrorCount, Is.Zero);
        docx.Position = 0;
        using (var archive = new ZipArchive(docx, ZipArchiveMode.Read, leaveOpen: true))
        {
            Assert.That(archive.Entries.Any(entry => entry.FullName.EndsWith("media/image.png", StringComparison.OrdinalIgnoreCase)), Is.True);
        }

        using var pdf = new MemoryStream();
        PdfDocumentWriter.Write(model, pdf);
        var pdfText = Encoding.Latin1.GetString(pdf.ToArray());
        Assert.That(pdfText, Does.Contain("/XObject"), "PDF should embed a diagram image object.");
        Assert.That(pdfText, Does.Contain("/MediaBox[0 0 841.89 595.276]"), "Wide diagrams must use landscape pages.");

        using var markdown = new MemoryStream();
        await MarkdownDocumentWriter.WriteAsync(model, markdown);
        var markdownText = Encoding.UTF8.GetString(markdown.ToArray());
        Assert.That(markdownText, Does.Contain("ERD overview"));
        Assert.That(markdownText, Does.Not.Contain("data:image"));
        Assert.That(markdownText, Does.Not.Contain("<img"));
    }

    private static readonly string[] SampleHeaders = { "Column A", "Column B" };

    private static DocumentModel CreateSampleModel()
    {
        var meta = new DocumentMetadata(
            Title: "Sample Document",
            ProjectName: "SampleProject",
            DocumentId: "DOC-01",
            Revision: "1.0",
            CreatedAtUtc: new DateTimeOffset(2026, 11, 25, 10, 0, 0, TimeSpan.Zero));

        var table = new TableElement(
            Caption: "Sample Table",
            Headers: SampleHeaders,
            Rows: new[]
            {
                new TableRow(new[] { new TableCell("Value 1"), new TableCell("Value 2") }),
                new TableRow(new[] { new TableCell("Value 3"), new TableCell("Value 4") })
            });

        var section = new DocumentSection(
            Title: "1. Overview",
            Elements: new DocumentElement[]
            {
                new ParagraphElement("This is a sample paragraph with Unicode: Café — Ω."),
                table
            });

        return new DocumentModel(meta, new[] { section });
    }
}
