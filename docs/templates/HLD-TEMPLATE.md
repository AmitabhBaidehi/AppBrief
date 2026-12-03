<!--
TEMPLATE: hld  |  version: 3  |  output format: Markdown (diagrams as monospace text, no images)

FILL RULES (for the generator / AI section writer):
1. Replace every {{PLACEHOLDER}} with evidence-backed content. Never leave a placeholder in the output.
2. Every factual statement carries a citation in the form [F:FactId] or [file.cs:line] or [dbo.Object].
   A statement without a citation is deleted, not softened.
3. No evidence -> write exactly: Not found in analysed inputs (Unknown).
4. Banned (filler / marketing): "in today's fast-paced", "it is important to note", "it is worth noting",
   "comprehensive", "robust", "seamless", "leverage", "cutting-edge", "state of the art", "aims to",
   "we", "our", "this document describes", "overall". Use plain declarative sentences, max 35 words.
5. Tables are filled row by row from facts. Do not summarise a table as prose. Do not add rows without evidence.
6. Diagrams are drawn with ASCII box characters inside fenced code blocks. Keep the node labels short
   (<= 28 characters). Never replace a text diagram with an image reference.
7. Sections marked TABLE are produced deterministically. Sections marked NARRATIVE are the only ones
   written by AI, with the stated word budget.
-->

# {{PROJECT_NAME}} — High-Level Design

| Document Property | Value |
| :--- | :--- |
| **Project** | {{PROJECT_NAME}} |
| **Document ID** | {{DOC_ID}} |
| **Revision** | {{REVISION}} |
| **Date** | {{YYYY-MM-DD}} |
| **Status** | {{Draft / Review}} |
| **Source baseline** | {{COMMIT_OR_BUILD_ID}} |
| **Stack** | {{LANGUAGES_AND_FRAMEWORKS}} |

---

## 1. Purpose and scope

<!-- NARRATIVE — AI, max 120 words. State what the system does, which boundaries are documented,
     and what is explicitly out of scope. No history, no motivation, no adjectives. -->

{{What the system does, for whom, and which parts this document covers.}}

---

## 2. System context

<!-- NARRATIVE — AI, max 60 words for the paragraph, plus the diagram.
     Diagram nodes come from Role, Integration and Route facts; keep it to <= 10 nodes. -->

{{One paragraph: who or what interacts with the system and through which channel.}}

```text
+------------------------+              +---------------------------+
|  {{ACTOR_1}}           |              |  {{EXTERNAL_SYSTEM_1}}    |
|  ({{ACTOR_KIND}})      |              |  ({{CHANNEL}})            |
+-----------+------------+              +-------------+-------------+
            |                                         ^
            | {{PROTOCOL_1}}                          | {{PROTOCOL_2}}
            v                                         |
+-----------------------------------------------------------+-------+
|                     {{PROJECT_NAME}}                              |
|  {{MAIN_ENTRY_POINT_1}}   |   {{MAIN_ENTRY_POINT_2}}             |
+-----------------------------------+-------------------------------+
                                    |
                                    v
                        +---------------------------+
                        |  {{DATA_STORE_1}}         |
                        |  ({{STORE_KIND}})         |
                        +---------------------------+
```

| Node | Kind | Evidence |
| :--- | :--- | :--- |
| {{ACTOR_1}} | {{Actor / System / Store}} | {{[F:...]}} |
| {{EXTERNAL_SYSTEM_1}} | {{...}} | {{[F:...]}} |
| {{DATA_STORE_1}} | {{...}} | {{[F:...]}} |

---

## 3. Architecture overview

<!-- NARRATIVE — AI, max 250 words. Describe the architectural style actually visible in the code
     (layered, MVVM, pipeline, etc.), the runtime boundaries, the request path end to end, and the
     dependency direction between layers. Cite a fact for each claim. No recommendations here;
     recommendations belong in section 9. -->

{{Architectural style and runtime boundary paragraph.}}

```text
Presentation layer      {{PROJECT_PRESENTATION}}      ({{COUNT}} types)
        |
        | direct calls only downwards
        v
Application layer       {{PROJECT_APPLICATION}}       ({{COUNT}} types)
        |
        v
Domain / core layer     {{PROJECT_CORE}}              ({{COUNT}} types)
        |
        v
Data access layer       {{PROJECT_DATA}}              ({{COUNT}} types)
        |
        v
External stores         {{STORE_LIST}}
```

| Layer | Projects | Types | Responsibility | Evidence |
| :--- | :--- | ---: | :--- | :--- |
| Presentation | {{...}} | {{N}} | {{...}} | {{[F:...]}} |
| Application | {{...}} | {{N}} | {{...}} | {{[F:...]}} |
| Domain / core | {{...}} | {{N}} | {{...}} | {{[F:...]}} |
| Data access | {{...}} | {{N}} | {{...}} | {{[F:...]}} |

---

## 4. Components

<!-- TABLE — deterministic. One row per Project and per top-level Module fact. No prose.
     "Depends on" lists only dependencies proven by reference facts. -->

| Component | Kind | Responsibility | Depends on | Evidence |
| :--- | :--- | :--- | :--- | :--- |
| {{COMPONENT}} | {{Project / Module / Package}} | {{...}} | {{...}} | {{[F:...]}} |

---

## 5. Data stores and persistence

<!-- TABLE — deterministic. Sources: Table, Column, View, Procedure facts.
     Do not describe a column that does not exist in the fact store. -->

| Store | Object | Type | Purpose | Written by | Evidence |
| :--- | :--- | :--- | :--- | :--- | :--- |
| {{DATABASE}} | {{dbo.Table}} | {{Table / View / Procedure}} | {{...}} | {{CLASS_OR_MODULE}} | {{[dbo.Object]}} |

Persistence notes: {{One short paragraph, max 60 words, on access mechanism (ORM, ADO.NET, raw SQL),
transaction boundaries and migration approach — only if evidence exists.}}

---

## 6. Integrations and interfaces

<!-- TABLE — deterministic. Sources: Integration, Route, ServiceOperation facts. -->

| Interface | Direction | Contract | Consumer / Provider | Failure handling | Evidence |
| :--- | :--- | :--- | :--- | :--- | :--- |
| {{INTERFACE}} | {{Inbound / Outbound}} | {{HTTP+JSON / SQL / File}} | {{...}} | {{...}} | {{[F:...]}} |

---

## 7. Key data flows

<!-- NARRATIVE — AI, max 40 words per flow (caption only). Draw 2-3 flows: the primary user action,
     one batch/scheduled path if it exists, and one read-only reporting path if it exists.
     Step boxes must come from Member/ServiceOperation facts, not from assumption. -->

### 7.1 {{FLOW_NAME_1}}

{{One sentence: trigger, end result, and the layer that owns the transaction.}}

```text
{{USER_TRIGGER}}
      |
      v
[ {{UI_ENTRY}} ] --calls--> [ {{SERVICE}} ] --calls--> [ {{REPOSITORY}} ]
                                                              |
                                                              v
                                                    [ {{STORE_OR_SP}} ]
      |
      v
{{OBSERVABLE_RESULT}}
```

| Step | Owner | Operation | Evidence |
| ---: | :--- | :--- | :--- |
| 1 | {{...}} | {{...}} | {{[F:...]}} |
| 2 | {{...}} | {{...}} | {{[F:...]}} |

### 7.2 {{FLOW_NAME_2}}

{{Same shape as 7.1.}}

---

## 8. Deployment and configuration

<!-- TABLE + one diagram. Sources: Project facts (target frameworks), ConfigurationSetting facts. -->

```text
+-------------------+        +--------------------------+        +---------------------+
|  {{CLIENT_HOST}}  |  --->  |  {{APP_HOST}}            |  --->  |  {{DB_HOST}}        |
|  {{OS/RUNTIME}}   |        |  {{RUNTIME_VERSION}}     |        |  {{DB_VERSION}}     |
+-------------------+        +--------------------------+        +---------------------+
                                       |
                                       v
                             +--------------------------+
                             |  {{EXTERNAL_DEP}}        |
                             +--------------------------+
```

| Setting | Kind | Where defined | Purpose | Evidence |
| :--- | :--- | :--- | :--- | :--- |
| {{SETTING}} | {{Connection / Feature flag / Path}} | {{file:line}} | {{...}} | {{[F:...]}} |

---

## 9. Security architecture

<!-- NARRATIVE — AI, max 80 words, plus the table. Describe authentication, authorisation model and
     secret handling as implemented. Do not describe policies that are absent from the code; absent
     controls go in section 10 as risks. -->

{{Authentication and authorisation model as implemented.}}

| Concern | Mechanism | Enforced at | Evidence |
| :--- | :--- | :--- | :--- |
| Authentication | {{...}} | {{...}} | {{[F:...]}} |
| Authorisation | {{...}} | {{...}} | {{[F:...]}} |
| Secret handling | {{...}} | {{...}} | {{[F:...]}} |
| Input validation | {{...}} | {{...}} | {{[F:...]}} |

---

## 10. Risks and decisions to confirm

<!-- NARRATIVE — AI. Max 8 rows, one sentence each, each cited. Only risks visible in the evidence:
     missing transaction boundaries, god classes, duplicated logic, missing validation, secrets in
     configuration, unbounded queries, missing indexes. No generic best-practice advice. -->

| ID | Risk or decision | Impact | Evidence |
| :--- | :--- | :--- | :--- |
| R-01 | {{...}} | {{High / Medium / Low}} | {{[F:...]}} |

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
