namespace AppBrief.Contracts.Documents;

/// <summary>
/// One row of the document catalog (SRS section 8).
/// </summary>
/// <param name="Id">Catalog number, 1 to 16, also the generation dependency order.</param>
/// <param name="Title">Document title.</param>
/// <param name="Content">Main content of the document.</param>
/// <param name="BuiltFrom">Inputs the document is built from.</param>
/// <param name="Method">Deterministic, derived or AI-written.</param>
/// <param name="Phase">Delivery phase stated by the SRS.</param>
/// <param name="DependsOn">Documents that must exist first in the generation order.</param>
public sealed record DocumentCatalogEntry(
    int Id,
    string Title,
    string Content,
    string BuiltFrom,
    string Method,
    string Phase,
    IReadOnlyList<int> DependsOn);

/// <summary>
/// One row of the diagram catalog (SRS section 9).
/// </summary>
/// <param name="Id">Stable diagram identifier.</param>
/// <param name="Name">Diagram name.</param>
/// <param name="Shows">What the diagram shows.</param>
/// <param name="BuiltFrom">Facts the diagram is built from.</param>
/// <param name="Phase">Delivery phase stated by the SRS.</param>
public sealed record DiagramCatalogEntry(
    string Id,
    string Name,
    string Shows,
    string BuiltFrom,
    string Phase);

/// <summary>
/// A downloadable pack of documents (SRS section 8).
/// </summary>
/// <param name="Id">Pack identifier used in file names.</param>
/// <param name="Name">Pack name.</param>
/// <param name="DocumentIds">Documents contained in the pack.</param>
/// <param name="Overview">What the pack is for.</param>
public sealed record DeliverablePack(string Id, string Name, IReadOnlyList<int> DocumentIds, string Overview);

/// <summary>
/// The complete deliverable catalog: 16 documents, 22 diagram types and 6 packs (SRS sections 8 and 9).
/// This is the single list the application shows the user (FR-GEN-02).
/// </summary>
public static class DeliverableCatalog
{
    /// <summary>Gets the document catalog in generation order.</summary>
    public static IReadOnlyList<DocumentCatalogEntry> Documents { get; } = new[]
    {
        new DocumentCatalogEntry(1, "Inventory and Technology Stack",
            "Projects, files, lines of code, frameworks, packages, versions, third-party libraries, build and deployment artefacts",
            "Code, configuration", "Deterministic", "P1", Array.Empty<int>()),
        new DocumentCatalogEntry(2, "Database Documentation",
            "Data dictionary, object catalog, keys, indexes, ERD overview and subject-area ERDs, dependencies, design observations",
            "Database", "Deterministic, AI descriptions labelled Inferred", "P1", new[] { 1 }),
        new DocumentCatalogEntry(3, "Code Structure Catalog",
            "Modules, pages, controls, controllers, classes, layers and their dependencies",
            "Code", "Deterministic", "P1 catalog, P2 layers and modules", new[] { 1 }),
        new DocumentCatalogEntry(4, "Interfaces and Integrations",
            "Web services, operations, message types, external calls, mail, files, queues, system context",
            "Code, configuration", "Deterministic, AI narrative", "P1 service catalog, P2 integrations", new[] { 1, 3 }),
        new DocumentCatalogEntry(5, "Roles and Security",
            "Roles, permissions, authentication mode, authorization rules, SharePoint permission levels",
            "Code, configuration", "Deterministic", "P1 configuration, P2 code rules", new[] { 1, 3 }),
        new DocumentCatalogEntry(6, "Feature Catalog and Navigation",
            "Modules, features, screens and how users move between them",
            "Code, tests, documents", "Derived, AI naming", "P2", new[] { 3, 4, 5 }),
        new DocumentCatalogEntry(7, "Business Rules and Validation Catalog",
            "Each rule with its condition, outcome, location and confidence, plus status transitions",
            "Code", "Deterministic list, AI wording", "P2", new[] { 3, 6 }),
        new DocumentCatalogEntry(8, "Data Flow",
            "CRUD matrix per table, data flow diagrams level 0 to 2 per module",
            "Code, database", "Deterministic", "P2", new[] { 2, 6 }),
        new DocumentCatalogEntry(9, "Business Process Flows",
            "As-implemented flows from call graphs; as-designed flows and drift when a diagram is supplied",
            "Code, supplied diagrams", "Deterministic, AI labels", "P2 as-implemented, P3 as-designed", new[] { 6, 7 }),
        new DocumentCatalogEntry(10, "Requirement Specification",
            "Functional requirements, business rules, interface and non-functional candidates with ID, source and confidence",
            "Code, tests, supplied documents", "Derived, AI wording", "P2 inferred, P3 with supplied documents", new[] { 7, 9 }),
        new DocumentCatalogEntry(11, "Architecture, HLD and SAD",
            "Context, container and layered views, deployment view, data architecture, decisions as observed, risks",
            "All earlier documents", "AI narrative over facts", "P2", new[] { 2, 3, 8, 9 }),
        new DocumentCatalogEntry(12, "Low-Level Design by Module",
            "Per module: classes, key methods, sequences for main flows, logic flowcharts for complex methods",
            "Code, call graph", "Deterministic diagrams, AI labels", "P2", new[] { 3, 9 }),
        new DocumentCatalogEntry(13, "Test Documentation",
            "Test strategy as observed, derived test cases, coverage of features and rules, gap cases",
            "Tests, flows, rules", "Derived, AI wording", "P3", new[] { 7, 9, 10 }),
        new DocumentCatalogEntry(14, "Traceability Matrix and Drift Report",
            "Requirement to feature, code, database and test links, status, conflicts, orphans",
            "All sources", "Deterministic", "P2 inferred, P3 complete", new[] { 10, 13 }),
        new DocumentCatalogEntry(15, "Gaps, Risks and Open Questions",
            "Unresolved references, excluded items, low-confidence findings, conflicts, questions for subject-matter experts",
            "All stages", "Deterministic, AI wording", "P1 starts, grows each phase", new[] { 1 }),
        new DocumentCatalogEntry(16, "Executive Summary and Index",
            "One-page summary, pack index, reading order, quality scores",
            "All documents", "AI narrative over scores and counts", "P2", new[] { 11, 14, 15 })
    };

    /// <summary>Gets the diagram catalog (SRS section 9).</summary>
    public static IReadOnlyList<DiagramCatalogEntry> Diagrams { get; } = new[]
    {
        new DiagramCatalogEntry("project-dependency", "Project dependency", "Projects and references between them", "Project files", "P1"),
        new DiagramCatalogEntry("technology-stack-map", "Technology stack map", "Frameworks, libraries and platforms by layer", "Project files, configuration", "P1"),
        new DiagramCatalogEntry("erd-overview", "ERD overview", "Subject areas and links between them", "Database keys", "P1"),
        new DiagramCatalogEntry("erd-subject-area", "ERD by subject area", "Tables, columns, keys and relationships for one area", "Database keys", "P1"),
        new DiagramCatalogEntry("object-dependency", "Object dependency", "Procedures and views to the tables they use", "Parsed T-SQL, dependency views", "P1"),
        new DiagramCatalogEntry("layer-diagram", "Layer diagram", "Presentation, business, data access, integration and infrastructure layers", "Layer classification", "P2"),
        new DiagramCatalogEntry("module-map", "Module map", "Modules and how they depend on each other", "Dependency clusters", "P2"),
        new DiagramCatalogEntry("system-context", "System context", "The system, its users and external systems", "Integrations, roles", "P2"),
        new DiagramCatalogEntry("container-view", "Container view", "Applications, services, databases and how they communicate", "Projects, configuration, endpoints", "P2"),
        new DiagramCatalogEntry("deployment-view", "Deployment view", "Servers, sites and farms, only where configuration states them", "Configuration, SharePoint manifests", "P2"),
        new DiagramCatalogEntry("feature-tree", "Feature tree", "Modules, features and screens", "Derived features", "P2"),
        new DiagramCatalogEntry("screen-navigation", "Screen navigation", "How users move between pages", "Links, redirects, routes", "P2"),
        new DiagramCatalogEntry("use-case", "Use case diagram", "Actors and the use cases they can start", "Roles, entry points", "P2"),
        new DiagramCatalogEntry("state-diagram", "State diagram", "States and transitions of an entity with a status field", "Enumerations, status assignments", "P2"),
        new DiagramCatalogEntry("data-flow", "Data flow diagram, levels 0 to 2", "Data movement between actors, processes and stores", "Call graph, CRUD matrix", "P2"),
        new DiagramCatalogEntry("process-flow-implemented", "Business process flow, as implemented", "Steps and decisions as they occur in code", "Call graph", "P2"),
        new DiagramCatalogEntry("class-diagram", "Class diagram per module", "Classes, interfaces, inheritance, key members", "Type model", "P2"),
        new DiagramCatalogEntry("sequence-diagram", "Sequence diagram per key flow", "Calls between pages, services and data layer for one entry point", "Call graph", "P2"),
        new DiagramCatalogEntry("logic-flowchart", "Logic flowchart", "Decisions inside one complex method", "Syntax tree", "P2"),
        new DiagramCatalogEntry("process-flow-designed", "Business process flow, as designed", "The supplied flow diagram redrawn in the house style", "Supplied diagram", "P3"),
        new DiagramCatalogEntry("drift-comparison", "Drift comparison", "As-designed beside as-implemented with differences marked", "Both flows", "P3"),
        new DiagramCatalogEntry("traceability-view", "Traceability view", "One requirement with its features, code, tables and tests", "Traceability links", "P3")
    };

    /// <summary>Gets the bundled download packs (SRS section 8).</summary>
    public static IReadOnlyList<DeliverablePack> Packs { get; } = new[]
    {
        new DeliverablePack("overview", "Overview", new[] { 16, 15 }, "One-page summary and the open questions"),
        new DeliverablePack("foundation", "Foundation", new[] { 1, 3, 4, 5 }, "Inventory, code structure, interfaces and roles"),
        new DeliverablePack("data", "Data", new[] { 2, 8 }, "Database documentation and data flow"),
        new DeliverablePack("requirements", "Requirements", new[] { 6, 7, 9, 10 }, "Features, rules, flows and requirements"),
        new DeliverablePack("architecture", "Architecture and Design", new[] { 11, 12 }, "Architecture and low-level design"),
        new DeliverablePack("quality", "Quality and Traceability", new[] { 13, 14 }, "Tests and the traceability matrix")
    };

    /// <summary>
    /// Gets the document ids the product can generate today. Everything else is listed as planned so the
    /// user always sees the full catalog (FR-GEN-02).
    /// </summary>
    public static IReadOnlyList<int> AvailableDocumentIds { get; } = new[] { 1, 2, 3, 4, 5, 10, 11, 12, 15, 16 };

    /// <summary>
    /// Gets a value indicating whether a document can be generated today.
    /// </summary>
    /// <param name="documentId">Catalog number, 1 to 16.</param>
    /// <returns>True when a generator and exporter route exist for the document.</returns>
    public static bool IsAvailable(int documentId) => AvailableDocumentIds.Contains(documentId);
}
