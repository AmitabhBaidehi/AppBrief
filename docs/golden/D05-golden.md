# D05 (LLD) Golden Checklist & Hard Budgets

## Hard Budgets
- **PDF Page Budget**: `D05MaxPdfPages = 18` (`DocumentPageBudgets.D05MaxPdfPages`)
- **Markdown Size Budget**: `D05MaxMarkdownBytes = 307_200` (300 KB, `DocumentPageBudgets.D05MaxMarkdownBytes`)
- **Body Table Row Cap**: `<= 25` rows per body table, max 4 columns
- **Empty Headings**: Zero empty headings anywhere in D05

## Golden Checklist (`E:\Projects\ITM_Tracker`)
1. **All 16 Sections Present**:
   - `1. Purpose and Reading Guide`
   - `2. Project Dependency Map`
   - `3. Web Layer Entry Points`
   - `4. Login and Session Flow`
   - `5. Authorization and Project Scope`
   - `6. Data Access Pattern`
   - `7. Business Services Responsibilities`
   - `8. Detailed Workflows` (`>= 3` workflows, `>= 6` steps each, including status-update/router flow)
   - `9. UI Module Inventory`
   - `10. Database Domain Map`
   - `11. Error Handling and Logging`
   - `12. Configuration`
   - `13. Known Gaps, Technical Debt, and Security Findings` (contains `ConsistencyChecker` findings)
   - `14. Developer Change Guide`
   - `15. Verification Checklist`
   - `16. Source References`
2. **Hygiene**:
   - Zero rows starting with `GuardCondition` in business rules tables
   - No `data:image` or `<img` in Markdown
   - No `\obj\`, `\bin\`, or `PackageTmp` in Markdown
