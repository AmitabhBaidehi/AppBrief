using AppBrief.Documents.Model;
using AppBrief.Documents.Traceability;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace AppBrief.Documents.Exporters;

/// <summary>
/// Exports deterministic catalogs and the Requirements Traceability Matrix to Excel (.xlsx) (FR-EXP-06).
/// </summary>
public static class ExcelWorkbookExporter
{
    private static readonly string[] RtmHeaders = { "ItemId", "ItemKind", "Name", "SourceLocation", "LinkedTargets", "Status" };

    public static void ExportTraceabilityMatrix(TraceabilityMatrix matrix, string outputPath)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);

        using var doc = SpreadsheetDocument.Create(outputPath, SpreadsheetDocumentType.Workbook);
        var wbPart = doc.AddWorkbookPart();
        wbPart.Workbook = new Workbook();
        var sheets = wbPart.Workbook.AppendChild(new Sheets());

        var wsPart = wbPart.AddNewPart<WorksheetPart>();
        var sheetData = new SheetData();
        wsPart.Worksheet = new Worksheet(sheetData);
        sheets.Append(new Sheet { Id = wbPart.GetIdOfPart(wsPart), SheetId = 1, Name = "Traceability" });

        AppendRow(sheetData, RtmHeaders);
        foreach (var row in matrix.Rows)
        {
            AppendRow(sheetData, new[]
            {
                row.ItemId,
                row.ItemKind,
                row.Name,
                row.SourceLocation,
                string.Join(";", row.LinkedTargets),
                row.Status
            });
        }
    }

    public static void ExportDocumentTables(DocumentModel document, string outputPath)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);

        using var doc = SpreadsheetDocument.Create(outputPath, SpreadsheetDocumentType.Workbook);
        var wbPart = doc.AddWorkbookPart();
        wbPart.Workbook = new Workbook();
        var sheets = wbPart.Workbook.AppendChild(new Sheets());

        uint sheetId = 1;
        foreach (var section in document.Sections)
        {
            foreach (var table in section.Elements.OfType<TableElement>())
            {
                var wsPart = wbPart.AddNewPart<WorksheetPart>();
                var sheetData = new SheetData();
                wsPart.Worksheet = new Worksheet(sheetData);
                var rawName = string.IsNullOrWhiteSpace(table.Caption) ? $"Table{sheetId}" : table.Caption;
                var safeName = new string(rawName.Where(c => !"[]:*?/\\".Contains(c, StringComparison.Ordinal)).Take(31).ToArray());
                if (string.IsNullOrWhiteSpace(safeName)) safeName = $"Sheet{sheetId}";
                sheets.Append(new Sheet { Id = wbPart.GetIdOfPart(wsPart), SheetId = sheetId++, Name = safeName });

                AppendRow(sheetData, table.Headers);
                foreach (var r in table.Rows)
                {
                    AppendRow(sheetData, r.Cells.Select(c => c.Text).ToList());
                }
            }
        }

        if (sheetId == 1)
        {
            var wsPart = wbPart.AddNewPart<WorksheetPart>();
            wsPart.Worksheet = new Worksheet(new SheetData());
            sheets.Append(new Sheet { Id = wbPart.GetIdOfPart(wsPart), SheetId = 1, Name = "Summary" });
        }
    }

    private static void AppendRow(SheetData sheetData, IReadOnlyList<string> values)
    {
        var row = new Row();
        foreach (var val in values)
        {
            row.Append(new Cell
            {
                DataType = CellValues.InlineString,
                InlineString = new InlineString(new Text(val ?? string.Empty))
            });
        }
        sheetData.Append(row);
    }
}
