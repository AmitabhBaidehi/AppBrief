using AppBrief.Contracts.Documents;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Model;

/// <summary>Maps the established writer-facing document model to the v1.2.1 wire contract.</summary>
public static class DocumentModelContractAdapter
{
    public static DocumentModelContract ToContract(DocumentModel source, string projectId)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectId);

        var sections = new List<ContractDocumentSection>(source.Sections.Count);
        for (var sectionIndex = 0; sectionIndex < source.Sections.Count; sectionIndex++)
        {
            var section = source.Sections[sectionIndex];
            var factIds = (section.FactIds ?? Array.Empty<string>()).ToArray();
            var blocks = new List<ContractDocumentBlock>();

            for (var blockIndex = 0; blockIndex < section.Elements.Count; blockIndex++)
            {
                blocks.Add(MapElement(
                    section.Elements[blockIndex],
                    sectionIndex,
                    blockIndex,
                    factIds));
            }

            if (blocks.Count == 0 && factIds.Length > 0)
            {
                blocks.Add(CreateBlock(
                    sectionIndex,
                    0,
                    "Callout",
                    new { kind = "EvidenceReferencesOnly" },
                    factIds,
                    "Unknown"));
            }

            sections.Add(new ContractDocumentSection(
                $"S{sectionIndex + 1:000}",
                section.Title,
                blocks));
        }

        return new DocumentModelContract(
            source.Metadata.DocumentId,
            projectId,
            MapDocumentType(source.Metadata.DocumentId),
            source.Metadata.Title,
            source.Metadata.Revision,
            MapReviewState(source.Metadata.Status),
            sections);
    }

    private static ContractDocumentBlock MapElement(
        DocumentElement element,
        int sectionIndex,
        int blockIndex,
        IReadOnlyList<string> factIds)
    {
        ArgumentNullException.ThrowIfNull(element);

        return element switch
        {
            HeadingElement heading => CreateBlock(
                sectionIndex,
                blockIndex,
                "Paragraph",
                new { text = heading.Text, headingLevel = heading.Level },
                factIds,
                "Extracted"),
            ParagraphElement paragraph => CreateBlock(
                sectionIndex,
                blockIndex,
                "Paragraph",
                new { text = paragraph.Text },
                factIds,
                MapClassification(paragraph.Confidence)),
            ClassifiedParagraphElement paragraph => CreateBlock(
                sectionIndex,
                blockIndex,
                "Paragraph",
                new { text = paragraph.Text },
                factIds,
                paragraph.ContractClassification ?? paragraph.Classification),
            TableElement table => CreateBlock(
                sectionIndex,
                blockIndex,
                "Table",
                new
                {
                    headers = table.Headers,
                    rows = table.Rows.Select(row => row.Cells.Select(cell => cell.Text).ToArray()).ToArray(),
                    caption = table.Caption
                },
                factIds,
                MapClassification(table.Confidence)),
            PageBreakElement => CreateBlock(
                sectionIndex,
                blockIndex,
                "Callout",
                new { kind = "PageBreak" },
                factIds,
                "Unknown"),
            DiagramImageElement diagram => CreateBlock(
                sectionIndex,
                blockIndex,
                "Diagram",
                new { artifact = diagram.Artifact, caption = diagram.Caption },
                factIds,
                "Extracted"),
            MermaidDiagramElement mermaid => CreateBlock(
                sectionIndex,
                blockIndex,
                "Diagram",
                new { mermaid = mermaid.MermaidCode, caption = mermaid.Caption },
                factIds,
                "Extracted"),
            _ => throw new NotSupportedException($"Document element type '{element.GetType().Name}' has no contract mapping.")
        };
    }

    private static ContractDocumentBlock CreateBlock(
        int sectionIndex,
        int blockIndex,
        string blockType,
        object content,
        IReadOnlyList<string> factIds,
        string classification) => new(
            $"S{sectionIndex + 1:000}-B{blockIndex + 1:000}",
            blockType,
            content,
            factIds,
            Array.Empty<string>(),
            classification);

    private static string MapDocumentType(string documentId) => documentId switch
    {
        "DOC-01" => "InventoryTechnologyStack",
        "DOC-02" => "DatabaseDocumentation",
        "DOC-03" => "CodeStructureArchitecture",
        "DOC-04" => "InterfacesIntegrations",
        "DOC-05" => "RolesSecurity",
        "DOC-15" => "GapsRisks",
        "D01" => "ProjectOverview",
        "D03" => "ReverseEngineeredSRS",
        "D04" => "HLD",
        "D05" => "LLD",
        _ => throw new NotSupportedException($"Document ID '{documentId}' has no DocumentModel contract type mapping.")
    };

    private static string MapReviewState(string status) => status switch
    {
        "Draft" => "Draft",
        "NeedsReview" => "NeedsReview",
        "Approved" or "HumanApproved" => "Approved",
        "Superseded" => "Superseded",
        _ => throw new NotSupportedException($"Document status '{status}' has no review-state contract mapping.")
    };

    private static string MapClassification(DocumentElementConfidence confidence) => confidence switch
    {
        DocumentElementConfidence.None => "Unknown",
        DocumentElementConfidence.Confirmed => "Extracted",
        DocumentElementConfidence.Inferred => "AIInference",
        DocumentElementConfidence.Skipped => "Rejected",
        _ => throw new ArgumentOutOfRangeException(nameof(confidence), confidence, null)
    };
}
