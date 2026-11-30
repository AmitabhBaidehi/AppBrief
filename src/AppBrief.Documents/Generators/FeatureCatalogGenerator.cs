using System.Globalization;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 6: Feature Catalog and Navigation (SRS section 8, FR-FACT-06, FR-COD-12, FR-COD-17).
/// </summary>
public sealed class FeatureCatalogGenerator
{
    public const string DocumentTitle = "Feature Catalog and Navigation";
    public const string DocumentId = "DOC-06";

    private static readonly string[] FeatureHeaders = { "Feature / Entry Point", "Kind", "Source File", "Line", "Confidence" };
    private static readonly string[] PageHeaders = { "Page / Route", "Source File", "Line" };
    private static readonly string[] MvpHeaders = { "Presenter", "View Interface", "View Type", "Source File" };

    private readonly IFactStore _factStore;
    private readonly TimeProvider _timeProvider;

    public FeatureCatalogGenerator(IFactStore factStore, TimeProvider? timeProvider = null)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<DocumentModel> BuildDocumentAsync(
        string projectName,
        string revision = "1.0",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);

        var features = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Feature, cancellationToken).ConfigureAwait(false);
        var pages = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Page, cancellationToken).ConfigureAwait(false);
        var routes = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Route, cancellationToken).ConfigureAwait(false);
        var modules = await GeneratorHelpers.LoadFactsAsync(_factStore, EntityType.Module, cancellationToken).ConfigureAwait(false);

        var mvpFacts = modules.Where(m => m.Name.StartsWith("MVP:", StringComparison.Ordinal)).ToList();

        var featureRows = features.Select(f => GeneratorHelpers.Row(
            f.Name,
            f.ExtractionMethod,
            f.Location.FilePath ?? "-",
            f.Location.LineNumber?.ToString(CultureInfo.InvariantCulture) ?? "-",
            f.Confidence.ToString())).ToList();
        if (featureRows.Count == 0)
        {
            featureRows.Add(GeneratorHelpers.Row("None", "No entry-point features discovered", "-", "-", nameof(Confidence.NeedsReview)));
        }

        var navRows = pages.Concat(routes).Select(p => GeneratorHelpers.Row(
            p.Name,
            p.Location.FilePath ?? "-",
            p.Location.LineNumber?.ToString(CultureInfo.InvariantCulture) ?? "-")).ToList();
        if (navRows.Count == 0)
        {
            navRows.Add(GeneratorHelpers.Row("None", "-", "-"));
        }

        var mvpRows = mvpFacts.Select(m =>
        {
            var parts = m.Name["MVP:".Length..].Split("<->", StringSplitOptions.TrimEntries);
            return GeneratorHelpers.Row(
                parts.Length > 0 ? parts[0] : m.Name,
                parts.Length > 1 ? parts[1] : "-",
                "-",
                m.Location.FilePath ?? "-");
        }).ToList();

        var sections = new List<DocumentSection>
        {
            new("1. Derived Features and Entry Points", new DocumentElement[]
            {
                new ParagraphElement($"Catalogs {features.Count.ToString(CultureInfo.InvariantCulture)} entry-point features extracted deterministically for {projectName}.", DocumentElementConfidence.Confirmed),
                new TableElement(FeatureHeaders, featureRows, "Feature Catalog", DocumentElementConfidence.Inferred)
            }, features.Select(f => f.Id.Value).ToList()),
            new("2. Screens, Pages, and Routes", new DocumentElement[]
            {
                new ParagraphElement($"Lists {navRows.Count.ToString(CultureInfo.InvariantCulture)} discovered pages and routes.", DocumentElementConfidence.Confirmed),
                new TableElement(PageHeaders, navRows, "Pages and Routes", DocumentElementConfidence.Confirmed)
            }, pages.Concat(routes).Select(p => p.Id.Value).ToList())
        };

        if (mvpRows.Count > 0)
        {
            sections.Add(new DocumentSection("3. Model-View-Presenter Bindings", new DocumentElement[]
            {
                new TableElement(MvpHeaders, mvpRows, "MVP Presenter-View Bindings", DocumentElementConfidence.Confirmed)
            }, mvpFacts.Select(m => m.Id.Value).ToList()));
        }

        sections.Add(GeneratorHelpers.BuildMethodAndLimitationsSection(
            sections.Count + 1,
            "Features are grouped deterministically from entry points (controllers, WebForms events, service operations, background jobs) and page/route facts.",
            "Dynamic menu trees loaded from databases or external CMS configuration are not evaluated without runtime data."));

        var metadata = new DocumentMetadata(DocumentTitle, projectName, DocumentId, revision, _timeProvider.GetUtcNow());
        return new DocumentModel(metadata, sections);
    }
}
