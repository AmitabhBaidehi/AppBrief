using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Coverage;
using AppBrief.Documents.Generators;
using AppBrief.Documents.Model;
using AppBrief.Documents.Naming;
using AppBrief.Documents.Writers;

namespace AppBrief.Documents.Exporters;

/// <summary>
/// Core document exporter implementation delivering DOCX and Markdown formats (FR-EXP-01, FR-EXP-03, FR-EXP-05, FR-EXP-07, FR-EXP-08).
/// Document 1 (Inventory and Technology Stack) and Document 2 (Database Documentation) are supported.
/// Project and database identity come from project metadata: the supplied options first, then Fact Store facts.
/// </summary>
public sealed class StandardDocumentExporter : IDocumentExporter
{
    private readonly IFactStore _factStore;
    private readonly ICoverageLedger? _coverageLedger;
    private readonly IEntityCoverageLedger? _entityCoverage;
    private readonly TimeProvider _timeProvider;

    public ExportFormat Format { get; }

    public StandardDocumentExporter(
        ExportFormat format,
        IFactStore factStore,
        ICoverageLedger? coverageLedger = null,
        TimeProvider? timeProvider = null,
        IEntityCoverageLedger? entityCoverageLedger = null)
    {
        Format = format;
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _entityCoverage = entityCoverageLedger;
    }

    public async ValueTask ExportAsync(int documentCatalogId, ExportOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        DocumentModel doc;
        switch (documentCatalogId)
        {
            case 1:
            {
                var projectName = await ResolveProjectNameAsync(options.ProjectName, cancellationToken).ConfigureAwait(false);
                doc = await new InventoryAndTechnologyStackGenerator(_factStore, _timeProvider)
                    .BuildDocumentAsync(projectName, "1.0", cancellationToken)
                    .ConfigureAwait(false);
                break;
            }

            case 2:
            {
                var projectName = await ResolveProjectNameAsync(options.ProjectName, cancellationToken).ConfigureAwait(false);
                var databaseName = await ResolveDatabaseNameAsync(options.DatabaseName, cancellationToken).ConfigureAwait(false);
                doc = await new DatabaseDocumentationGenerator(_factStore, _coverageLedger, _timeProvider)
                    .BuildDocumentAsync(projectName, databaseName, "1.0", cancellationToken)
                    .ConfigureAwait(false);
                break;
            }

            default:
                throw new NotSupportedException(
                    $"Document catalog item {documentCatalogId} is not supported in milestone M7 (documents 1: Inventory and Technology Stack, 2: Database Documentation).");
        }

        if (_entityCoverage is not null)
        {
            await DocumentMentionRecorder.RecordAsync(documentCatalogId, doc, _entityCoverage, cancellationToken).ConfigureAwait(false);
        }

        var destination = options.OutputPath;
        if (Directory.Exists(destination) || !Path.HasExtension(destination))
        {
            Directory.CreateDirectory(destination);
            var ext = Format == ExportFormat.Docx ? "docx" : "md";
            var fileName = DocumentFileNaming.GenerateFileName(
                doc.Metadata.ProjectName,
                doc.Metadata.Title,
                doc.Metadata.CreatedAtUtc,
                doc.Metadata.Revision,
                ext);
            destination = Path.Combine(destination, fileName);
        }
        else
        {
            var dir = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        // OpenXml packages require a readable stream; Markdown only needs write access.
        await using var fileStream = new FileStream(destination, FileMode.Create, FileAccess.ReadWrite, FileShare.None);

        if (Format == ExportFormat.Docx)
        {
            DocxDocumentWriter.Write(doc, fileStream);
        }
        else if (Format == ExportFormat.Markdown)
        {
            await MarkdownDocumentWriter.WriteAsync(doc, fileStream, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            throw new NotSupportedException($"Export format {Format} is not supported.");
        }
    }

    /// <summary>
    /// Project identity: the caller-supplied option, otherwise the ordinal-first project fact in the Fact Store.
    /// </summary>
    private async Task<string> ResolveProjectNameAsync(string? supplied, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(supplied))
        {
            return supplied;
        }

        var names = new List<string>();
        await foreach (var project in _factStore.QueryByTypeAsync(EntityType.Project, cancellationToken).ConfigureAwait(false))
        {
            names.Add(project.Name);
        }

        names.Sort(StringComparer.Ordinal);
        if (names.Count == 0)
        {
            throw new InvalidOperationException(
                "Project metadata is not available in the Fact Store. Run the inventory stage or pass ExportOptions.ProjectName.");
        }

        return names[0];
    }

    /// <summary>
    /// Database identity: the caller-supplied option, otherwise a database name found deterministically in
    /// configuration facts (first ordered match of a "Database=" token in a connection string).
    /// </summary>
    private async Task<string> ResolveDatabaseNameAsync(string? supplied, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(supplied))
        {
            return supplied;
        }

        var configFacts = new List<Fact>();
        await foreach (var fact in _factStore.QueryByTypeAsync(EntityType.ConfigurationSetting, cancellationToken).ConfigureAwait(false))
        {
            configFacts.Add(fact);
        }

        configFacts.Sort((a, b) => string.CompareOrdinal(a.NaturalKey, b.NaturalKey));

        foreach (var fact in configFacts)
        {
            var database = ExtractDatabaseName(fact.DisplayDataJson);
            if (!string.IsNullOrWhiteSpace(database))
            {
                return database;
            }
        }

        throw new InvalidOperationException(
            "Database identity is not available in the Fact Store configuration facts. Pass ExportOptions.DatabaseName.");
    }

    private static string? ExtractDatabaseName(string? displayDataJson)
    {
        if (string.IsNullOrWhiteSpace(displayDataJson))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(displayDataJson);
            foreach (var property in doc.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind != JsonValueKind.String)
                {
                    continue;
                }

                var value = property.Value.GetString();
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                var index = value.IndexOf("Database=", StringComparison.OrdinalIgnoreCase);
                if (index < 0)
                {
                    continue;
                }

                var start = index + "Database=".Length;
                var end = value.IndexOf(';', start);
                var name = end < 0 ? value[start..] : value[start..end];
                name = name.Trim();
                if (name.Length > 0)
                {
                    return name;
                }
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }
}
