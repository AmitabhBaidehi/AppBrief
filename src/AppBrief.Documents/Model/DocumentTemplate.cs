using AppBrief.Contracts.Facts;

namespace AppBrief.Documents.Model;

/// <summary>
/// Output shape declared by a document section (FR-GEN-03).
/// </summary>
public enum SectionOutputSchema
{
    /// <summary>
    /// Narrative paragraphs only.
    /// </summary>
    Narrative,

    /// <summary>
    /// A single table of key/value or per-entity rows.
    /// </summary>
    Table,

    /// <summary>
    /// A revision history table (FR-GEN-10).
    /// </summary>
    RevisionTable
}

/// <summary>
/// A fact query declared by a section template (FR-GEN-03).
/// </summary>
/// <param name="EntityType">Fact Store entity type the query reads.</param>
/// <param name="Purpose">What the query supplies to the section.</param>
public sealed record FactQuery(EntityType EntityType, string Purpose);

/// <summary>
/// Template definition of one document section: its fact queries, whether it is deterministic or AI-written,
/// and its output schema (FR-GEN-03).
/// </summary>
public sealed record SectionTemplate(
    string SectionId,
    string Title,
    IReadOnlyList<FactQuery> Queries,
    bool IsDeterministic,
    SectionOutputSchema OutputSchema);

/// <summary>
/// Section template for Document 1: Inventory and Technology Stack (deterministic, Phase 1).
/// Every section is deterministic: no model is involved (FR-GEN-04).
/// </summary>
public static class InventoryDocumentTemplate
{
    public const string DocumentId = "DOC-01";
    public const string DocumentTitle = "Inventory and Technology Stack";

    public static IReadOnlyList<SectionTemplate> Sections { get; } = new[]
    {
        new SectionTemplate(
            "projects",
            "1. Projects",
            new[] { new FactQuery(EntityType.Project, "Solution and project inventory") },
            true,
            SectionOutputSchema.Table),
        new SectionTemplate(
            "files",
            "2. Files and lines of code by project",
            new[]
            {
                new FactQuery(EntityType.Document, "Included source files and their line counts"),
                new FactQuery(EntityType.Project, "Project ownership of each file")
            },
            true,
            SectionOutputSchema.Table),
        new SectionTemplate(
            "target-frameworks",
            "3. Target frameworks",
            new[] { new FactQuery(EntityType.Project, "Declared target frameworks per project") },
            true,
            SectionOutputSchema.Table),
        new SectionTemplate(
            "packages",
            "4. Packages and versions",
            new[] { new FactQuery(EntityType.Project, "Package references with versions per project") },
            true,
            SectionOutputSchema.Table),
        new SectionTemplate(
            "third-party-libraries",
            "5. Third-party libraries",
            new[]
            {
                new FactQuery(EntityType.Project, "Package references aggregated into distinct libraries"),
                new FactQuery(EntityType.Module, "NuGet package facts (module facts keyed nuget:*)")
            },
            true,
            SectionOutputSchema.Table),
        new SectionTemplate(
            "build-deployment",
            "6. Build and deployment artefacts",
            new[] { new FactQuery(EntityType.ConfigurationSetting, "Configuration artefacts and their settings") },
            true,
            SectionOutputSchema.Table),
        new SectionTemplate(
            "revision",
            "7. Revision table",
            new[]
            {
                new FactQuery(EntityType.Project, "Inputs used by this export"),
                new FactQuery(EntityType.Document, "Inputs used by this export"),
                new FactQuery(EntityType.Module, "Inputs used by this export"),
                new FactQuery(EntityType.ConfigurationSetting, "Inputs used by this export")
            },
            true,
            SectionOutputSchema.RevisionTable),
        new SectionTemplate(
            "method",
            "8. Method and limitations",
            new[] { new FactQuery(EntityType.Project, "Coverage summary of the fact inputs used") },
            true,
            SectionOutputSchema.Narrative)
    };
}
