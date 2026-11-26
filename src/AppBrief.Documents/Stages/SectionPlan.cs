using AppBrief.Contracts.Facts;

namespace AppBrief.Documents.Stages;

/// <summary>A deterministic section specification used by AI document producers.</summary>
public sealed record SectionPlan(
    string SectionId,
    string Title,
    string TaskType,
    Func<Fact, bool> SelectFact,
    string PromptTemplateId,
    string PromptTemplateVersion);

/// <summary>Ordered fact-only plans for the Recovery v1.2 AI deliverables.</summary>
public static class RecoveryAiDocumentPlans
{
    private static readonly Func<Fact, bool> AnyFact = _ => true;
    private static readonly Func<Fact, bool> CodeFact = fact => fact.Type is EntityType.Project or EntityType.Module or EntityType.Type or EntityType.Member or EntityType.Page or EntityType.ServiceOperation;
    private static readonly Func<Fact, bool> DataFact = fact => fact.Type is EntityType.Table or EntityType.Column or EntityType.Procedure or EntityType.View;

    public static IReadOnlyList<SectionPlan> ForDocument(int documentNumber) => documentNumber switch
    {
        16 => Array.AsReadOnly(new[]
        {
            new SectionPlan("project-overview", "Project Overview", "ProjectSummary", AnyFact, "ProjectSummary", "v1")
        }),
        10 => Plan("Srs", new[]
        {
            ("system-context", "System context and actors", "Actors and application context", AnyFact),
            ("ui-requirements", "Candidate functional requirements from UI pages/events", "UI pages and events", CodeFact),
            ("service-requirements", "Candidate functional requirements from endpoints/services", "Endpoints and services", CodeFact),
            ("data-requirements", "Candidate data requirements from tables/stored procedures", "Data tables and stored procedures", DataFact),
            ("roles-access", "Roles and access", "Roles and access evidence", AnyFact),
            ("assumptions", "Assumptions and open questions", "Assumptions and unknowns", AnyFact)
        }),
        11 => Plan("Hld", new[]
        {
            ("architecture", "Architecture overview", "Architecture facts", AnyFact),
            ("components", "Components and project dependencies", "Projects and dependencies", fact => fact.Type is EntityType.Project or EntityType.Module),
            ("data-integrations", "Data stores and integrations", "Data stores and integrations", fact => DataFact(fact) || fact.Type == EntityType.Integration),
            ("deployment-config", "Deployment and configuration assumptions", "Deployment and configuration facts", fact => fact.Type is EntityType.Project or EntityType.ConfigurationSetting or EntityType.Integration),
            ("risks-decisions", "Risks and decisions to confirm", "Risks and decisions supported by evidence", AnyFact)
        }),
        12 => Plan("Lld", new[]
        {
            ("modules", "Module catalogue", "Modules", fact => fact.Type is EntityType.Project or EntityType.Module),
            ("classes-services", "Key classes/services", "Classes and services", CodeFact),
            ("data-access", "Data access and database interactions", "Data access and database facts", DataFact),
            ("flows", "Key flows", "Call evidence for key flows", fact => fact.Type is EntityType.Member or EntityType.Integration),
            ("error-security", "Error handling and security patterns", "Error and security evidence", AnyFact)
        }),
        _ => Array.Empty<SectionPlan>()
    };

    private static IReadOnlyList<SectionPlan> Plan(
        string documentPrefix,
        IReadOnlyList<(string Id, string Title, string Task, Func<Fact, bool> Select)> sections) =>
        Array.AsReadOnly(sections.Select(section => new SectionPlan(
            section.Id,
            section.Title,
            section.Task,
            section.Select,
            documentPrefix + "." + section.Id,
            "v1")).ToArray());
}
