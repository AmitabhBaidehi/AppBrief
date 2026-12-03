<!--
TEMPLATE: lld  |  version: 3  |  output format: Markdown (diagrams as monospace text, no images)

FILL RULES (for the generator / AI section writer):
1. Replace every {{PLACEHOLDER}} with evidence-backed content. Never leave a placeholder in the output.
2. Every factual statement carries a citation in the form [F:FactId] or [file.cs:line] or [dbo.Object].
   A statement without a citation is deleted, not softened.
3. No evidence -> write exactly: Not found in analysed inputs (Unknown).
4. Banned (filler / marketing): "in today's fast-paced", "it is important to note", "it is worth noting",
   "comprehensive", "robust", "seamless", "leverage", "cutting-edge", "aims to", "we", "our",
   "this document describes", "overall". Plain declarative sentences, max 35 words.
5. Signatures, parameter names and SQL object names are copied verbatim from facts. Never paraphrase a
   signature and never invent an overload.
6. Diagrams are drawn with ASCII box characters inside fenced code blocks; keep labels short
   (<= 28 characters). Never replace a text diagram with an image reference.
7. Sections marked TABLE are produced deterministically. Sections marked NARRATIVE are the only ones
   written by AI, with the stated word budget.
-->

# {{PROJECT_NAME}} — Low-Level Design

| Document Property | Value |
| :--- | :--- |
| **Project** | {{PROJECT_NAME}} |
| **Document ID** | {{DOC_ID}} |
| **Revision** | {{REVISION}} |
| **Date** | {{YYYY-MM-DD}} |
| **Status** | {{Draft / Review}} |
| **Source baseline** | {{COMMIT_OR_BUILD_ID}} |
| **Related documents** | {{HLD_DOC_ID}} |

---

## 1. Purpose and scope

<!-- NARRATIVE — AI, max 80 words. State which modules are covered and the level of detail
     (class, member, SQL object). No repetition of the HLD. -->

{{Modules covered and the detail level of this document.}}

---

## 2. Module catalogue

<!-- TABLE — deterministic. One row per Project / Module / namespace grouping. -->

| Module | Namespace / Path | Types | Responsibility | Depends on | Evidence |
| :--- | :--- | ---: | :--- | :--- | :--- |
| {{MODULE}} | {{Namespace}} | {{N}} | {{...}} | {{...}} | {{[F:...]}} |

Dependency direction:

```text
{{MODULE_A}}  -->  {{MODULE_B}}  -->  {{MODULE_C}}
                                        |
                                        v
                                  {{MODULE_D}}
```

{{One sentence, max 30 words, on whether any dependency violates the intended layer direction.}}

---

## 3. Key classes and services

<!-- TABLE — deterministic. One block per class that has a public surface. Public members are copied
     verbatim (name, parameters, return type). Limit to the classes that carry behaviour, not DTOs. -->

### 3.1 {{CLASS_NAME}}

| Property | Value |
| :--- | :--- |
| Kind | {{Class / Service / Controller / ViewModel / Repository}} |
| File | {{path:line}} |
| Base / interfaces | {{...}} |
| Lifetime | {{Singleton / Scoped / Transient / static}} |
| Evidence | {{[F:...]}} |

Public surface:

| Member | Signature | Behaviour | Evidence |
| :--- | :--- | :--- | :--- |
| {{MEMBER}} | {{ReturnType Name(params)}} | {{...}} | {{[F:...]}} |

Class relationships:

```text
+------------------+        uses        +----------------------+
|  {{CLASS_NAME}}  | ----------------->  |  {{DEPENDENCY}}      |
+------------------+                     +----------------------+
        |  implements
        v
+------------------+
|  {{INTERFACE}}   |
+------------------+
```

---

## 4. Data access and database interactions

<!-- TABLE — deterministic. Sources: Table, View, Procedure, Column facts and the call sites found in code.
     Every SQL object name must exist in the fact store. -->

| Object | Operation | Called from | SQL / Procedure | Transaction boundary | Evidence |
| :--- | :--- | :--- | :--- | :--- | :--- |
| {{dbo.Object}} | {{SELECT / INSERT / EXEC}} | {{Class.Method}} | {{verbatim statement or SP name}} | {{Explicit / Implicit / None}} | {{[dbo.Object]}} |

Entity relationships:

```text
+-------------------+          +---------------------+          +------------------+
|  {{TABLE_1}}      | 1      n |  {{TABLE_2}}        | n      1 |  {{TABLE_3}}     |
|  {{PK}}           |----------|  {{FK_TO_1}}        |----------|  {{PK}}          |
+-------------------+          +---------------------+          +------------------+
```

{{One sentence, max 40 words: access mechanism (ORM / ADO.NET / raw SQL), connection ownership,
and whether transaction boundaries are explicit. Only if evidence exists.}}

---

## 5. Key flows

<!-- NARRATIVE — AI for the captions (max 30 words each) and step tables; the step sequence itself is
     reconstructed from Member and ServiceOperation facts. Draw 3-5 flows: the primary write path,
     one read path, one error/retry path, plus a background or scheduled path if it exists. -->

### 5.1 {{FLOW_NAME}} — primary write path

{{Trigger, owner of the transaction, and end state.}}

```text
 {{CALLER}}          {{SERVICE}}          {{REPOSITORY}}         {{SQL_OBJECT}}
    |                    |                     |                      |
    |-- {{METHOD}}() --> |                     |                      |
    |                    |-- {{OP}}() -------> |                      |
    |                    |                     |-- {{EXEC}}() ------> |
    |                    |                     |<-- {{ROWS}} -------- |
    |                    |<-- {{ENTITY}} ------|                      |
    |                    |-- {{VALIDATE}}()    |                      |
    |<-- {{RESULT}} -----|                     |                      |
```

| # | Step | Owner | Failure behaviour | Evidence |
| ---: | :--- | :--- | :--- | :--- |
| 1 | {{...}} | {{...}} | {{...}} | {{[F:...]}} |

### 5.2 {{FLOW_NAME}} — read path

{{Same shape as 5.1.}}

### 5.3 {{FLOW_NAME}} — error / retry path

{{Same shape as 5.1.}}

---

## 6. Business rules

<!-- TABLE — deterministic where a Rule fact exists; AI may only restate the rule, never add one. -->

| ID | Rule | Condition | Outcome | Implemented in | Evidence |
| :--- | :--- | :--- | :--- | :--- | :--- |
| BR-01 | {{...}} | {{...}} | {{...}} | {{Class.Method}} | {{[F:...]}} |

---

## 7. Error handling and validation

<!-- NARRATIVE — AI, max 120 words, plus the table. Describe the actual mechanism: exception types,
     try/catch placement, central handler, validation entry points, logging call sites. -->

{{How errors are raised, caught, translated and logged.}}

| Area | Mechanism | Location | Evidence |
| :--- | :--- | :--- | :--- |
| Exception strategy | {{...}} | {{...}} | {{[F:...]}} |
| Input validation | {{...}} | {{...}} | {{[F:...]}} |
| Logging | {{...}} | {{...}} | {{[F:...]}} |
| User-facing error surface | {{...}} | {{...}} | {{[F:...]}} |

Swallowed or unhandled paths:

```text
{{CALL_SITE}}
      |
      +-- throws {{EXCEPTION}}  -->  {{HANDLER or "unhandled"}}
      |
      +-- returns {{ERROR_RESULT}}  -->  {{CONSUMER}}
```

---

## 8. Security enforcement (low level)

<!-- TABLE — deterministic. Where a check is absent, write "None found" with the searched scope. -->

| Control | Implementation | Applied to | Evidence |
| :--- | :--- | :--- | :--- |
| Authentication | {{...}} | {{...}} | {{[F:...]}} |
| Authorisation check | {{...}} | {{...}} | {{[F:...]}} |
| Parameterised SQL | {{...}} | {{...}} | {{[F:...]}} |
| Secret / connection strings | {{...}} | {{...}} | {{[F:...]}} |
| Output encoding | {{...}} | {{...}} | {{[F:...]}} |

---

## 9. Concurrency, performance and limits

<!-- NARRATIVE — AI, max 80 words, plus the table. Only observed mechanisms: locks, semaphores,
     async/await usage, batching, paging, timeouts, unbounded queries. -->

{{Observed concurrency and performance mechanisms.}}

| Concern | Mechanism | Value / limit | Location | Evidence |
| :--- | :--- | :--- | :--- | :--- |
| Threading model | {{...}} | {{...}} | {{...}} | {{[F:...]}} |
| Paging / batching | {{...}} | {{...}} | {{...}} | {{[F:...]}} |
| Timeouts | {{...}} | {{...}} | {{...}} | {{[F:...]}} |
| Unbounded operations | {{...}} | {{...}} | {{...}} | {{[F:...]}} |

---

## 10. Configuration and constants

<!-- TABLE — deterministic. Sources: ConfigurationSetting facts plus literal constants found in code. -->

| Key | Value / default | Where defined | Consumed by | Evidence |
| :--- | :--- | :--- | :--- | :--- |
| {{KEY}} | {{...}} | {{file:line}} | {{Class}} | {{[F:...]}} |

---

## 11. Traceability and open questions

<!-- DETERMINISTIC — generated, never written by AI. -->
<!-- Open questions: AI, max 5 items, only where evidence is genuinely missing. -->

| Section | Facts used | Statements accepted | Statements downgraded |
| :--- | ---: | ---: | ---: |
| {{SECTION}} | {{N}} | {{N}} | {{N}} |

- Open question: {{...}}
- Not found in analysed inputs (Unknown): {{...}}

---

## 12. Revision history

| Revision | Date | Change | Author |
| :--- | :--- | :--- | :--- |
| {{1.0}} | {{YYYY-MM-DD}} | Initial reverse-engineered baseline | {{AUTHOR}} |
