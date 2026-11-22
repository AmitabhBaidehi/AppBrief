# Generates docs/progress/p1-traceability.csv from SRS v2 docx
import docx, csv, re, os

doc_path = os.path.join(os.path.dirname(__file__), '..', 'docs', 'AppBrief_Software_Requirements_Specification_v2.docx')
doc = docx.Document(doc_path)
extracted = []
seen = set()

for t_idx, table in enumerate(doc.tables):
    if len(table.rows) < 2:
        continue
    headers = [c.text.strip().replace('\n', ' ') for c in table.rows[0].cells]
    
    id_col = -1
    phase_col = -1
    pri_col = -1
    desc_col = -1
    
    for c_idx, h in enumerate(headers):
        hl = h.lower()
        if 'id' in hl or 'req' in hl:
            id_col = c_idx
        elif 'phase' in hl:
            phase_col = c_idx
        elif 'pri' in hl:
            pri_col = c_idx
        elif any(k in hl for k in ['requirement', 'description', 'text', 'title', 'feature']):
            desc_col = c_idx

    for r_idx, row in enumerate(table.rows[1:], start=1):
        cells = [c.text.strip().replace('\n', ' ') for c in row.cells]
        req_match = None
        for c_idx, cell in enumerate(cells):
            m = re.match(r'^(FR-[A-Z]+-\d+|NFR-[A-Z]+-\d+|UI-\d+|AT-\d+)', cell)
            if m:
                req_match = (c_idx, m.group(1), cell)
                break
        if not req_match:
            continue
        
        c_id_idx, req_id, full_id_cell = req_match
        
        phase_val = cells[phase_col] if phase_col != -1 and phase_col < len(cells) else ''
        pri_val = cells[pri_col] if pri_col != -1 and pri_col < len(cells) else ''
        desc_val = cells[desc_col] if desc_col != -1 and desc_col < len(cells) else ''
        
        if not phase_val:
            for cell in cells:
                if cell in ['P1', 'P2', 'P3', 'P1, P2', 'P1/P2']:
                    phase_val = cell
                    break
        if not pri_val:
            for cell in cells:
                if cell in ['Must', 'Should', 'Could', 'M', 'S', 'C']:
                    pri_val = cell
                    break
                    
        if not desc_val or desc_val == req_id:
            cand = [c for i, c in enumerate(cells) if i != c_id_idx and c not in ['P1', 'P2', 'P3', 'Must', 'Should', 'Could']]
            if cand:
                desc_val = max(cand, key=len)
        
        if 'P1' in phase_val and req_id not in seen:
            seen.add(req_id)
            extracted.append((req_id, pri_val, desc_val))

rows = []
for req_id, pri, desc in extracted:
    status = 'Not started'
    evidence = 'None'
    
    if req_id.startswith('FR-DGM') or req_id in ['NFR-PRF-06', 'AT-04']:
        status = 'Parked'
        evidence = 'Parked in M1e; docs/progress/LAYOUT-DEBT.md'
    elif req_id in ['FR-FACT-01', 'FR-FACT-02', 'FR-FACT-04', 'FR-FAC-10', 'NFR-REL-01', 'NFR-REL-04', 'FR-REC-03']:
        status = 'Done'
        if req_id == 'FR-FACT-01': evidence = 'SqliteFactStore.cs schema v2'
        elif req_id == 'FR-FACT-02': evidence = 'EntityIdGeneratorTests, FactRepositoryTests'
        elif req_id == 'FR-FACT-04': evidence = 'SqliteFactStore explicit ORDER BY'
        elif req_id == 'FR-FAC-10': evidence = 'FactRepositoryTests.PrecedenceResolver_HigherLayerWins'
        elif req_id == 'NFR-REL-01': evidence = 'WorkspaceService.SaveProjectAsync atomic swap'
        elif req_id == 'NFR-REL-04': evidence = 'SqliteFactStoreTests.ReRunIdempotency'
        elif req_id == 'FR-REC-03': evidence = 'MigrationRunner corruption detection'
    elif req_id in ['FR-QG-05', 'FR-SEC-01', 'NFR-SEC-01', 'NFR-SEC-04', 'NFR-LIC-01', 'AT-06']:
        if req_id in ['FR-QG-05', 'FR-SEC-01', 'NFR-SEC-01']:
            status = 'Done'
            evidence = 'SecretMasker.cs, BrandLiteral architecture tests'
        elif req_id == 'NFR-LIC-01':
            status = 'Done'
            evidence = 'tools/licence-report.ps1, licence-allowlist.json'
        elif req_id == 'AT-06':
            status = 'Done'
            evidence = 'BrandLiteral_DoesNotAppearInSourceFiles, CloudGuardTests'
    elif req_id in ['FR-INP-01', 'FR-INP-02', 'FR-SET-01']:
        status = 'Partial'
        evidence = 'WorkspaceService.cs, WorkspaceContracts.cs'
    elif req_id in ['FR-GEN-01', 'FR-GEN-02', 'NFR-PRF-03', 'FR-SEC-05']:
        status = 'Partial'
        if req_id == 'FR-GEN-01': evidence = 'PipelineEngine & Layer enum exist; L0-L4 stages pending'
        elif req_id == 'FR-GEN-02': evidence = 'Subset closure & dependency resolution exist; catalog pending in M5'
        elif req_id == 'NFR-PRF-03': evidence = 'PipelineProgressReporter throttled snapshotting verified via fake clock; UI pending'
        elif req_id == 'FR-SEC-05': evidence = 'RunLogger masks secrets on write; prompts/exports/crash reports pending'
    elif req_id in ['FR-GEN-07', 'FR-PRG-01', 'FR-PRG-02', 'FR-PRG-03', 'FR-PRG-04', 'FR-PRG-05', 'NFR-REL-02', 'NFR-REL-03']:
        status = 'Done'
        if req_id == 'FR-GEN-07': evidence = 'RunPlanBuilderTests'
        elif req_id == 'FR-PRG-01': evidence = 'PipelineProgressReporterTests'
        elif req_id == 'FR-PRG-02': evidence = 'ProgressReporterAndLogTests'
        elif req_id == 'FR-PRG-03': evidence = 'ProgressReporterAndLogTests'
        elif req_id == 'FR-PRG-04': evidence = 'ProgressReporterAndLogTests'
        elif req_id == 'FR-PRG-05': evidence = 'ProgressReporterAndLogTests'
        elif req_id == 'NFR-REL-02': evidence = 'PipelineEngineTests.UnitFailureIsolation'
        elif req_id == 'NFR-REL-03': evidence = 'PipelineEngineTests.RepeatedRuns_AreDeterministic'
    elif req_id in ['FR-GEN-08', 'FR-PRG-06', 'NFR-REL-01', 'NFR-REL-04', 'FR-REC-03']:
        status = 'Done'
        if req_id == 'FR-GEN-08': evidence = 'PipelineRecoveryAndPauseTests.ReRunStep, Pause/Resume'
        elif req_id == 'FR-PRG-06': evidence = 'PipelineRecoveryAndPauseTests.Pause_StopsAtUnitBoundary'
        elif req_id == 'NFR-REL-01': evidence = 'SqliteRunStateStore, PipelineCrashAndDiagnosticsTests.AT_05'
        elif req_id == 'NFR-REL-04': evidence = 'SqliteRunStateStore, SqliteFactStoreTests.ReRunIdempotency'
        elif req_id == 'FR-REC-03': evidence = 'PipelineDiagnosticClassifierTests, MigrationRunner'
    elif req_id in ['FR-REC-02']:
        status = 'Partial'
        evidence = 'Startup crash recovery detects interrupted runs; full UI presentation in M6'
    elif req_id in ['AT-05']:
        status = 'Partial'
        evidence = 'Engine-level simulated crash points verified (SimulatedCrashPoints_EngineRecoversAndFinalFactsEqualUninterruptedRun_AT_05); real process kill Not verified'
    elif req_id.startswith('FR-MAS') or req_id.startswith('NFR-MAS'):
        status = 'Not started'
        evidence = 'Mascot contracts present, 0 implementations'
        
    rows.append((req_id, pri, desc, status, evidence))

out_path = os.path.join(os.path.dirname(__file__), '..', 'docs', 'progress', 'p1-traceability.csv')
with open(out_path, 'w', newline='', encoding='utf-8') as f:
    w = csv.writer(f)
    w.writerow(['id', 'priority', 'short text', 'status', 'evidence'])
    for r in rows:
        w.writerow(r)

print('Generated p1-traceability.csv successfully.')
