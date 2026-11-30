using System.IO.Compression;
using System.Text;
using System.Xml;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Security;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using PdfSharp.Pdf.Content;
using PdfSharp.Pdf.Content.Objects;
using PdfSharp.Pdf.IO;

namespace AppBrief.Documents.Ingestion;

/// <summary>Result of defensively parsing one supplied document (FR-DOC-01..05, NFR-SEC-03).</summary>
public sealed record ParsedSuppliedDocument(
    string FileName,
    string Extension,
    bool IsParsed,
    string Summary,
    IReadOnlyList<string> Sections,
    string? UnsupportedReason = null);

/// <summary>
/// Reads supplied documents read-only without executing macros or external XML entities (NFR-SEC-03).
/// </summary>
public static class SuppliedDocumentParser
{
    private const long MaxFileBytes = 25 * 1024 * 1024;
    private const int MaxSections = 200;
    private static readonly string[] LineSeparators = { "\r\n", "\n" };

    public static async Task<ParsedSuppliedDocument> ParseAsync(
        string filePath,
        SuppliedDocumentEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(entry);
        cancellationToken.ThrowIfCancellationRequested();

        var info = new FileInfo(filePath);
        if (!info.Exists)
        {
            return new ParsedSuppliedDocument(entry.OriginalFileName, Path.GetExtension(entry.OriginalFileName), false, string.Empty, Array.Empty<string>(), "File not found in workspace inputs.");
        }

        if (info.Length > MaxFileBytes)
        {
            return new ParsedSuppliedDocument(entry.OriginalFileName, info.Extension, false, string.Empty, Array.Empty<string>(), $"File exceeds {MaxFileBytes / (1024 * 1024)} MB safety limit.");
        }

        var ext = info.Extension.ToUpperInvariant();
        try
        {
            return ext switch
            {
                ".MD" or ".TXT" => await ParseTextAsync(filePath, entry.OriginalFileName, ext, cancellationToken).ConfigureAwait(false),
                ".DOCX" => ParseDocx(filePath, entry.OriginalFileName, ext),
                ".XLSX" => ParseXlsx(filePath, entry.OriginalFileName, ext),
                ".PPTX" => ParsePptx(filePath, entry.OriginalFileName, ext),
                ".VSDX" => ParseVsdx(filePath, entry.OriginalFileName, ext),
                ".DRAWIO" => ParseDrawIo(filePath, entry.OriginalFileName, ext),
                ".PDF" => ParsePdfMetadata(filePath, entry.OriginalFileName, ext),
                ".DOC" or ".VSD" => new ParsedSuppliedDocument(entry.OriginalFileName, ext, false, string.Empty, Array.Empty<string>(), $"Legacy binary {ext} format is not supported directly; convert to {(ext == ".DOC" ? ".docx" : ".vsdx")} first."),
                _ => new ParsedSuppliedDocument(entry.OriginalFileName, ext, false, $"Binary/image asset ({info.Length:N0} bytes).", Array.Empty<string>(), "Text extraction is not supported for this binary/image format.")
            };
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or OpenXmlPackageException or XmlException or UnauthorizedAccessException)
        {
            return new ParsedSuppliedDocument(entry.OriginalFileName, ext, false, string.Empty, Array.Empty<string>(), $"Could not parse file safely: {SecretMasker.Mask(ex.Message)}");
        }
    }

    private static async Task<ParsedSuppliedDocument> ParseTextAsync(string path, string name, string ext, CancellationToken ct)
    {
        var raw = await File.ReadAllTextAsync(path, Encoding.UTF8, ct).ConfigureAwait(false);
        var sections = raw.Split(LineSeparators, StringSplitOptions.RemoveEmptyEntries)
            .Select(l => SecretMasker.Mask(l.Trim()))
            .Where(l => l.Length > 0)
            .Take(MaxSections)
            .ToList();
        var summary = sections.Count > 0 ? string.Join(" ", sections.Take(5)) : "Empty text document.";
        return new ParsedSuppliedDocument(name, ext, true, summary, sections);
    }

    private static ParsedSuppliedDocument ParseDocx(string path, string name, string ext)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var doc = WordprocessingDocument.Open(stream, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        var sections = new List<string>();
        if (body is not null)
        {
            foreach (var p in body.Descendants<Paragraph>())
            {
                var text = SecretMasker.Mask(p.InnerText.Trim());
                if (text.Length > 0)
                {
                    sections.Add(text);
                    if (sections.Count >= MaxSections) break;
                }
            }
        }
        var summary = sections.Count > 0 ? string.Join(" ", sections.Take(5)) : "DOCX document with no text paragraphs.";
        return new ParsedSuppliedDocument(name, ext, true, summary, sections);
    }

    private static ParsedSuppliedDocument ParseXlsx(string path, string name, string ext)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var doc = SpreadsheetDocument.Open(stream, false);
        var wb = doc.WorkbookPart;
        var sst = wb?.SharedStringTablePart?.SharedStringTable;
        var sections = new List<string>();
        if (wb?.Workbook?.Sheets is not null)
        {
            foreach (var sheet in wb.Workbook.Sheets.Elements<Sheet>())
            {
                var sheetName = sheet.Name?.Value ?? "Sheet";
                sections.Add($"Sheet: {SecretMasker.Mask(sheetName)}");
                if (sheet.Id?.Value is { } relId && wb.GetPartById(relId) is WorksheetPart wsp && wsp.Worksheet is not null)
                {
                    foreach (var row in wsp.Worksheet.Descendants<Row>().Take(20))
                    {
                        var cells = row.Elements<Cell>().Select(c => ReadCellValue(c, sst)).Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
                        if (cells.Count > 0)
                        {
                            sections.Add(SecretMasker.Mask(string.Join(" | ", cells)));
                            if (sections.Count >= MaxSections) break;
                        }
                    }
                }
                if (sections.Count >= MaxSections) break;
            }
        }
        var summary = sections.Count > 0 ? string.Join("; ", sections.Take(5)) : "Empty workbook.";
        return new ParsedSuppliedDocument(name, ext, true, summary, sections);
    }

    private static string ReadCellValue(Cell cell, SharedStringTable? sst)
    {
        var value = cell.CellValue?.InnerText ?? string.Empty;
        if (cell.DataType?.Value == CellValues.SharedString && int.TryParse(value, out var idx) && sst is not null)
        {
            return sst.ElementAtOrDefault(idx)?.InnerText ?? value;
        }
        return value;
    }

    private static ParsedSuppliedDocument ParsePptx(string path, string name, string ext)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var doc = PresentationDocument.Open(stream, false);
        var sections = new List<string>();
        var pres = doc.PresentationPart;
        if (pres is not null)
        {
            foreach (var slidePart in pres.SlideParts)
            {
                var text = SecretMasker.Mask(slidePart.Slide?.InnerText?.Trim() ?? string.Empty);
                if (text.Length > 0)
                {
                    sections.Add(text);
                    if (sections.Count >= MaxSections) break;
                }
            }
        }
        var summary = sections.Count > 0 ? string.Join(" | ", sections.Take(5)) : "Presentation with no text.";
        return new ParsedSuppliedDocument(name, ext, true, summary, sections);
    }

    private static ParsedSuppliedDocument ParseVsdx(string path, string name, string ext)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        var sections = new List<string>();
        foreach (var zipEntry in zip.Entries.Where(e => e.FullName.StartsWith("visio/pages/page", StringComparison.OrdinalIgnoreCase) && e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)).OrderBy(e => e.FullName, StringComparer.Ordinal))
        {
            using var entryStream = zipEntry.Open();
            using var reader = XmlReader.Create(entryStream, settings);
            var doc = new XmlDocument { XmlResolver = null };
            doc.Load(reader);
            var textNodes = doc.SelectNodes("//*[local-name()='Text']");
            if (textNodes is null) continue;
            foreach (XmlNode node in textNodes)
            {
                var text = SecretMasker.Mask(node.InnerText.Trim());
                if (text.Length > 0)
                {
                    sections.Add(text);
                    if (sections.Count >= MaxSections) break;
                }
            }
            if (sections.Count >= MaxSections) break;
        }
        var summary = sections.Count > 0 ? string.Join(" | ", sections.Take(5)) : "Visio diagram with no shape text.";
        return new ParsedSuppliedDocument(name, ext, true, summary, sections);
    }

    private static ParsedSuppliedDocument ParseDrawIo(string path, string name, string ext)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        using var reader = XmlReader.Create(stream, settings);
        var doc = new XmlDocument { XmlResolver = null };
        doc.Load(reader);
        var sections = new List<string>();
        var cells = doc.SelectNodes("//mxCell[@value]");
        if (cells is not null)
        {
            foreach (XmlNode cell in cells)
            {
                var raw = cell.Attributes?["value"]?.Value?.Trim();
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var masked = SecretMasker.Mask(raw);
                sections.Add(masked);
                if (sections.Count >= MaxSections) break;
            }
        }
        var summary = sections.Count > 0 ? string.Join(" | ", sections.Take(5)) : "draw.io diagram with no cell labels.";
        return new ParsedSuppliedDocument(name, ext, true, summary, sections);
    }

    private static ParsedSuppliedDocument ParsePdfMetadata(string path, string name, string ext)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        var sections = new List<string>();
        int scannedPages = 0;

        foreach (var page in pdf.Pages)
        {
            var pageText = new StringBuilder();
            var content = ContentReader.ReadContent(page);
            ExtractPdfText(content, pageText);
            var cleaned = SecretMasker.Mask(pageText.ToString().Trim());
            if (cleaned.Length > 0)
            {
                sections.Add(cleaned);
            }
            else
            {
                scannedPages++;
            }
            if (sections.Count >= MaxSections) break;
        }

        var title = SecretMasker.Mask(pdf.Info.Title ?? string.Empty);
        var summary = $"PDF document ({pdf.PageCount} pages)" + (string.IsNullOrWhiteSpace(title) ? "." : $": {title}");
        if (scannedPages > 0)
        {
            summary += $" ({scannedPages} scanned/image page(s) require OCR review — Low confidence).";
        }
        if (sections.Count == 0)
        {
            sections.Add(summary);
        }
        return new ParsedSuppliedDocument(name, ext, true, summary, sections);
    }

    private static void ExtractPdfText(CObject obj, StringBuilder sb)
    {
        switch (obj)
        {
            case CSequence seq:
                foreach (var item in seq) ExtractPdfText(item, sb);
                break;
            case COperator op when op.OpCode.Name is "Tj" or "TJ" or "'" or "\"":
                foreach (var operand in op.Operands) ExtractPdfText(operand, sb);
                sb.Append(' ');
                break;
            case CString str:
                sb.Append(str.Value);
                break;
        }
    }
}
