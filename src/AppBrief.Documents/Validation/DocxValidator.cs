using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;

namespace AppBrief.Documents.Validation;

public sealed record DocxValidationResult(
    bool IsValid,
    int SchemaErrorCount,
    IReadOnlyList<string> SchemaErrors,
    bool HasMainDocumentPart,
    bool HasHeaderPart,
    bool HasFooterPart,
    bool HasTocField,
    bool HasPageNumberField);

/// <summary>
/// Validates OpenXml DOCX files structurally and against the OpenXML schemas (FR-EXP-08).
/// Note: Real Word rendering is not tested in headless CI/environments; OpenXmlValidator is structural evidence.
/// </summary>
public static class DocxValidator
{
    public static DocxValidationResult Validate(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        using var wordDoc = WordprocessingDocument.Open(stream, isEditable: false);
        var validator = new OpenXmlValidator();
        var errors = validator.Validate(wordDoc).ToList();

        var schemaErrors = errors.Select(e => $"{e.Path?.XPath}: {e.Description}").ToList();

        var mainPart = wordDoc.MainDocumentPart;
        var hasMain = mainPart != null;
        var hasHeader = mainPart?.HeaderParts.Any() == true;
        var hasFooter = mainPart?.FooterParts.Any() == true;

        bool hasToc = false;
        bool hasPageNo = false;

        if (mainPart?.Document?.Body != null)
        {
            var fieldCodes = mainPart.Document.Body.Descendants<FieldCode>().Select(f => f.Text).ToList();
            hasToc = fieldCodes.Any(t => t != null && t.Contains("TOC", StringComparison.OrdinalIgnoreCase));
        }

        if (hasFooter)
        {
            foreach (var fp in mainPart!.FooterParts)
            {
                var simpleFields = fp.Footer.Descendants<SimpleField>().Select(f => f.Instruction?.Value).ToList();
                if (simpleFields.Any(i => i != null && (i.Contains("PAGE", StringComparison.OrdinalIgnoreCase) || i.Contains("NUMPAGES", StringComparison.OrdinalIgnoreCase))))
                {
                    hasPageNo = true;
                    break;
                }
            }
        }

        return new DocxValidationResult(
            IsValid: errors.Count == 0 && hasMain && hasHeader && hasFooter && hasToc && hasPageNo,
            SchemaErrorCount: errors.Count,
            SchemaErrors: schemaErrors,
            HasMainDocumentPart: hasMain,
            HasHeaderPart: hasHeader,
            HasFooterPart: hasFooter,
            HasTocField: hasToc,
            HasPageNumberField: hasPageNo);
    }
}
