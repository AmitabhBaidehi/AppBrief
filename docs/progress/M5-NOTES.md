# Milestone M5 Part 1 Progress Notes

## Scope
- Document engine foundation (document model, DOCX and Markdown writers, configurable file naming, validation).
- Document 2 (Database Documentation) in DOCX and Markdown from Fact Store facts only (no live SQL queries).
- Verification on the 500-table enterprise database fixture (`db500`).

## What Was Built
1. **Document Model (`AppBrief.Documents.Model`):**
   - Headings (levels 1..6), Paragraphs with confidence labels (`Confirmed`, `Inferred`, `Skipped`), Tables with captions and header rows, Page breaks.
   - Shared between DOCX and Markdown to ensure identical structure and semantic content.

2. **Markdown Writer (`MarkdownDocumentWriter`):**
   - Produces CommonMark-compliant UTF-8 output without BOM (`FR-EXP-05`).
   - Escapes pipes and special table delimiters cleanly.
   - Deterministic: byte-identical outputs given identical inputs and fixed timestamp.

3. **DOCX Writer (`DocxDocumentWriter`):**
   - Built on `DocumentFormat.OpenXml` (3.2.0, MIT).
   - Generates cover page (title, project, timestamp from `TimeProvider`, revision, author, status), Document Control table, Table of Contents field, headers/footers with dynamic `PAGE` / `NUMPAGES` fields, banded zebra tables, and captions.
   - Strict ECMA-376 schema conformance: 0 schema validation errors reported by `OpenXmlValidator` (`FR-EXP-08`).

4. **File Naming (`DocumentFileNaming`):**
   - Implements configurable pattern `{project}-{document}-{date}-{rev}` (`FR-EXP-09`).
   - Sanitizes invalid filesystem characters deterministically.

5. **Document 2: Database Documentation Generator (`DatabaseDocumentationGenerator`):**
   - Standard section framing: Purpose, Inputs and Scope, Data Dictionary (every table, every column with datatype, nullability, identity, default, extended property description or "No description recorded"), Object Catalog (tables, views, procedures, functions, triggers), Keys and Indexes, Dependencies, Subject Areas, ERD placeholder, Design Observations, Method and Limitations, Revision Table.
   - Coverage honesty: Reports coverage ledger statistics; explicit "Not complete" status whenever skipped or unsupported items are recorded.
   - Skipped ERD section: Explicitly states "ERD diagrams not yet available (diagram engine pending)".

6. **Contract Implementation (`StandardDocumentExporter`):**
   - Implements `IDocumentExporter` for `ExportFormat.Docx` and `ExportFormat.Markdown`.

## Verification Metrics (db500 Fixture)
- **Object Inventory Expected vs Actual:**
  - Tables: Expected 500 | Actual in Doc: 500 (100% coverage, AT-02)
  - Columns: Expected 5,217 | Actual in Doc: 5,217
  - Views: Expected 60 | Actual in Doc: 60
  - Stored Procedures: Expected 120 | Actual in Doc: 120
  - Functions: Expected 30 | Actual in Doc: 30
  - Triggers: Expected 40 | Actual in Doc: 40
- **Planted Fake Secrets (AT-07):**
  - Total planted secrets in db500: 6
  - Planted secrets found in DOCX text: 0
  - Planted secrets found in Markdown text: 0
- **Performance & Sizing (db500):**
  - Document Model Build Time: 179 ms
  - Markdown Generation Time: 37 ms | File Size: 571,969 bytes (558.6 KB)
  - DOCX Generation Time: 1,453 ms | File Size: 237,486 bytes (231.9 KB)
  - Page count measured: Not measured (page layout and pagination are computed by the Word rendering engine at display time; no headless Word instance available in environment).
- **Validation:**
  - `OpenXmlValidator`: 0 errors.
  - Package structure verified: MainDocumentPart, HeaderPart, FooterPart, Table of Contents field, Page Number fields.
  - Real Word verification: Not verified (headless environment without Microsoft Word installed).

## Requirements Status Proposal
- **FR-EXP-01 (Export any document as DOCX, PDF or Markdown):** Partial (DOCX and Markdown implemented for Document 2; PDF not implemented in M5 Part 1).
- **FR-EXP-03 (DOCX without Word, cover, control table, TOC, headers, footers, banded tables):** Partial (All DOCX elements implemented and schema-valid; embedded diagrams parked per scope).
- **FR-EXP-05 (Markdown UTF-8, tables, assets convention):** Done (UTF-8 without BOM, tables render on common platforms, relative assets convention supported).
- **FR-EXP-07 (No browser control or visible window):** Done (Pure in-memory/stream OpenXML and text processing).
- **FR-EXP-08 (Export validation: DOCX opens without repair):** Partial (Verified 0 errors with OpenXmlValidator and valid package structure; opening in real Word not tested).
- **FR-EXP-09 (Configurable file naming):** Done (Pattern `{project}-{document}-{date}-{rev}` with deterministic sanitization).
- **FR-DB-07 (Data dictionary covering every table and column, extended properties first):** Done (All 500 tables and 5,217 columns listed, extended properties prioritized).
- **AT-02 (500-table database dictionary and subject areas):** Partial (Dictionary covers every object; subject areas rendered as tables; ERD diagrams pending diagram engine).
- **AT-03 (PDF deliverables):** Not started (PDF deferred).
- **AT-07 (Secret masking on export):** Done (0 planted secrets leaked in DOCX or Markdown).
- **AT-20 (Coverage honesty):** Done (Coverage ledger summary included, "Not complete" declared when items are skipped/unsupported).

## Licence Audit
- Package added: `DocumentFormat.OpenXml` 3.2.0 (MIT).
- Dependency: `DocumentFormat.OpenXml.Framework` 3.2.0 (MIT).
- `tools/licence-report.ps1` result: All packages comply with licensing rules.
