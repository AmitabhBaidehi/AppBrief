using AppBrief.Contracts.Facts;

namespace AppBrief.Documents.Stages;

/// <summary>How a planned section is produced.</summary>
public enum SectionRenderMode
{
    /// <summary>The section body is written by the AI section writer from cited evidence.</summary>
    Narrative,

    /// <summary>The section is generated deterministically from facts as a table; no AI call is made.</summary>
    Table
}

/// <summary>A deterministic section specification used by AI document producers.</summary>
public sealed record SectionPlan(
    string SectionId,
    string Title,
    string TaskType,
    Func<Fact, bool> SelectFact,
    string PromptTemplateId,
    string PromptTemplateVersion,
    string? SectionGuidance = null,
    SectionRenderMode Mode = SectionRenderMode.Narrative,
    IReadOnlyList<string>? TableColumns = null);

/// <summary>Ordered fact-only plans for the Recovery v1.2 / 2.0 AI deliverables.</summary>
public static class RecoveryAiDocumentPlans
{
    private static readonly Func<Fact, bool> AnyFact = _ => true;
    private static readonly Func<Fact, bool> CodeFact = fact => fact.Type is EntityType.Project or EntityType.Module or EntityType.Type or EntityType.Member or EntityType.Page or EntityType.ServiceOperation or EntityType.Rule;
    private static readonly Func<Fact, bool> DataFact = fact => fact.Type is EntityType.Table or EntityType.Column or EntityType.Procedure or EntityType.View;
    private static readonly Func<Fact, bool> ApiFact = fact => fact.Type is EntityType.Route or EntityType.ServiceOperation or EntityType.Integration or EntityType.Type or EntityType.Member;

    private static readonly IReadOnlyList<string> ComponentColumns = Array.AsReadOnly(new[] { "Component", "Kind", "Identifier", "Source" });
    private static readonly IReadOnlyList<string> ObjectColumns = Array.AsReadOnly(new[] { "Object", "Kind", "Identifier", "Source" });
    private static readonly IReadOnlyList<string> SettingColumns = Array.AsReadOnly(new[] { "Target or setting", "Kind", "Identifier", "Source" });
    private static readonly IReadOnlyList<string> MemberColumns = Array.AsReadOnly(new[] { "Type or member", "Kind", "Identifier", "Source" });
    private static readonly IReadOnlyList<string> NoColumns = Array.Empty<string>();

    public static IReadOnlyList<SectionPlan> ForDocument(int documentNumber) => documentNumber switch
    {
        16 => Array.AsReadOnly(new[] { Narrative("ProjectSummary", "project-overview", "Project Overview", "ProjectSummary", AnyFact,
            "Summarize system purpose, technology stack, major modules, data stores, external integrations, and key architectural risks.") }),
        10 => Array.AsReadOnly(new[]
        {
            Narrative("Srs", "system-context", "System context and actors", "Actors and application context", AnyFact,
                "Identify all system actors/roles, external systems, and primary user/system workflows with evidence."),
            Narrative("Srs", "ui-requirements", "Candidate functional requirements from UI pages/events", "UI pages and events", CodeFact,
                "Write numbered functional requirements (REQ-UI-01, ...) with Actor, Preconditions, Main Flow, Alternate Flows, Postconditions, Priority (High/Medium/Low), and Acceptance Criteria."),
            Narrative("Srs", "service-requirements", "Candidate functional requirements from endpoints/services", "Endpoints and services", ApiFact,
                "Write numbered functional requirements (REQ-API-01, ...) for each service/endpoint/integration with inputs, outputs, preconditions, error flows, Priority, and Acceptance Criteria."),
            Narrative("Srs", "data-requirements", "Candidate data requirements from tables/stored procedures", "Data tables and stored procedures", DataFact,
                "Write numbered data requirements (REQ-DATA-01, ...) covering entities, constraints, stored procedure operations, and data integrity rules."),
            Narrative("Srs", "roles-access", "Roles and access", "Roles and access evidence", AnyFact,
                "Document user roles, authentication/authorization rules, access boundaries (REQ-SEC-xx), and evidence-backed Non-Functional Requirements (REQ-NFR-xx: performance, reliability, auditability, security) with acceptance criteria."),
            Narrative("Srs", "assumptions", "Assumptions and open questions", "Assumptions and unknowns", AnyFact,
                "List verified constraints, engineering assumptions, and open questions where source evidence is incomplete.")
        }),
        11 => Array.AsReadOnly(new[]
        {
            Narrative("Hld", "architecture", "Architecture overview", "Architecture facts", AnyFact,
                "Describe the overall architectural style, layers, entry points, runtime boundaries, and end-to-end data flow."),
            Table("Hld", "components", "Components and project dependencies", "Projects and dependencies",
                fact => fact.Type is EntityType.Project or EntityType.Module or EntityType.Type, ComponentColumns,
                "Detail each major component/project, its core responsibilities, inter-component dependencies, and key data flows."),
            Table("Hld", "data-integrations", "Data stores and integrations", "Data stores and integrations",
                fact => DataFact(fact) || fact.Type == EntityType.Integration || fact.Type == EntityType.ServiceOperation, ObjectColumns,
                "Document databases, schemas, key tables/procedures, external service/API integrations, and data-in-motion flows."),
            Table("Hld", "deployment-config", "Deployment and configuration assumptions", "Deployment and configuration facts",
                fact => fact.Type is EntityType.Project or EntityType.ConfigurationSetting or EntityType.Integration or EntityType.Role, SettingColumns,
                "Document target frameworks, deployment architecture, configuration settings, and security architecture (auth, roles, secret handling)."),
            Narrative("Hld", "risks-decisions", "Risks and decisions to confirm", "Risks and decisions supported by evidence", AnyFact,
                "Summarize observed technology decisions, architectural assumptions, technical debt, and operational/security risks.")
        }),
        12 => Array.AsReadOnly(new[]
        {
            Table("Lld", "modules", "Module catalogue", "Modules",
                fact => fact.Type is EntityType.Project or EntityType.Module, ComponentColumns,
                "Catalogue projects, namespaces/modules, packages, and internal module dependencies."),
            Table("Lld", "classes-services", "Key classes/services", "Classes and services", CodeFact, MemberColumns,
                "Detail key classes, pages, services, public methods, parameters, responsibilities, and API/service contracts."),
            Table("Lld", "data-access", "Data access and database interactions", "Data access and database facts",
                fact => DataFact(fact) || fact.Type is EntityType.Member or EntityType.Type, ObjectColumns,
                "Detail repositories/DAOs, SQL queries, stored procedure calls, table CRUD mappings, and transaction boundaries."),
            Narrative("Lld", "flows", "Key flows", "Call evidence for key flows",
                fact => fact.Type is EntityType.Member or EntityType.Integration or EntityType.Rule or EntityType.Page,
                "Trace step-by-step sequence and implementation flows, call chains, and business rule branching."),
            Narrative("Lld", "error-security", "Error handling and security patterns", "Error and security evidence", AnyFact,
                "Document exception handling, input validation, logging, and low-level security enforcement mechanisms.")
        }),
        _ => Array.Empty<SectionPlan>()
    };

    private static SectionPlan Narrative(
        string documentPrefix,
        string sectionId,
        string title,
        string taskType,
        Func<Fact, bool> selectFact,
        string guidance) =>
        new(sectionId, title, taskType, selectFact, documentPrefix + "." + sectionId, "v2", guidance, SectionRenderMode.Narrative, NoColumns);

    private static SectionPlan Table(
        string documentPrefix,
        string sectionId,
        string title,
        string taskType,
        Func<Fact, bool> selectFact,
        IReadOnlyList<string> columns,
        string guidance) =>
        new(sectionId, title, taskType, selectFact, documentPrefix + "." + sectionId, "v2", guidance, SectionRenderMode.Table, columns);
}
