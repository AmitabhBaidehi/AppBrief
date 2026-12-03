# D04 (HLD / SAD) Golden Checklist & Hard Budgets

## Hard Budgets
- **PDF Page Budget**: `D04MaxPdfPages = 12` (`DocumentPageBudgets.D04MaxPdfPages`)
- **Markdown Size Budget**: `D04MaxMarkdownBytes = 307_200` (300 KB, `DocumentPageBudgets.D04MaxMarkdownBytes`)
- **Body Table Row Cap**: `<= 25` rows per body table (`HldBuildContext.DefaultMaxBodyRows`), max 4 columns
- **Table Fit**: Fixed layout, `<= 6.45in` portrait / `<= 9.40in` landscape, cells `<= 120` chars, long paths shortened to project-relative `file:line`

## Golden Checklist (`E:\Projects\ITM_Tracker`)
1. **All 15 Sections Present**:
   - `1. Executive Summary`
   - `2. Scope and Evidence`
   - `3. Business Capabilities` (`>= 6` capability rows)
   - `4. System Context`
   - `5. Architecture Style and Project Responsibilities`
   - `6. Technology Stack`
   - `7. Logical Component Architecture`
   - `8. Key Runtime Flows`
   - `9. Data Architecture` (`>= 6` domain rows)
   - `10. Integration and Scheduled Processing`
   - `11. Security Architecture - Observed Controls`
   - `12. Deployment View`
   - `13. Architecture Risks`
   - `14. Assumptions and Open Validation Items`
   - `15. Source References`
2. **Risk Catalogue (R1–R8)**:
   - `R1`: Secret-bearing keys in `Web.config` (key names only)
   - `R2`: Windows auth in `Web.config` with custom Login page and no `SetAuthCookie`
   - `R3`: In-process timers/schedulers in `Global.asax` / `*Scheduler`
   - `R4`: `sessionState` `InProc` (explicit or implicit)
   - `R5`: Procedures called in code missing from SQL scripts (+ Database README)
   - `R6`: CSP header with `unsafe-inline` or `unsafe-eval`
   - `R7`: `WebMethod`/ASMX returning `ex.Message` (report if absent in fixture)
   - `R8`: No test project and no `[Test]`/`[TestMethod]`/`[Fact]` attributes
3. **Hygiene**:
   - No `data:image` or `<img` in Markdown
   - No `\obj\`, `\bin\`, or `PackageTmp` paths in Markdown
   - No `"Removed by relevance gate"` or Fact-ID columns in body tables
