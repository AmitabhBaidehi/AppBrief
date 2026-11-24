using System.Collections.ObjectModel;
using System.IO;
using AppBrief.Contracts.Documents;
using AppBrief.Documents.Catalog;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AppBrief.App.ViewModels;

/// <summary>
/// One row of the document list (FR-GEN-02).
/// </summary>
/// <param name="Number">Catalog number.</param>
/// <param name="Title">Document title.</param>
/// <param name="Content">What the document contains.</param>
/// <param name="Phase">Delivery phase.</param>
/// <param name="Status">Ready when a generator is registered, otherwise Planned.</param>
public sealed record DocumentRow(int Number, string Title, string Content, string Phase, string Status)
{
    /// <summary>Gets a value indicating whether the document is ready.</summary>
    public bool IsReady => Status == "Ready";

    /// <summary>Gets the planned delivery stage shown in the list.</summary>
    public string StageText => $"Stage {Phase}";
}

/// <summary>
/// One row of the diagram list (SRS section 9).
/// </summary>
/// <param name="Name">Diagram name.</param>
/// <param name="Shows">What the diagram shows.</param>
/// <param name="Phase">Delivery phase.</param>
/// <param name="Status">Ready when this build can draw it, otherwise Planned.</param>
public sealed record DiagramRow(string Name, string Shows, string Phase, string Status)
{
    /// <summary>Gets the planned delivery stage shown in the list.</summary>
    public string StageText => $"Stage {Phase}";
}

/// <summary>
/// Documents screen: the full deliverable catalog (FR-GEN-02). Readiness comes from
/// <see cref="DocumentGeneratorRegistry"/>, the single list of documents this build can write; supplied documents
/// are kept and edited on the Inputs screen only.
/// </summary>
public sealed partial class DocumentsViewModel : ObservableObject
{
    private readonly InputsViewModel _inputs;

    [ObservableProperty]
    private string _catalogSummary = string.Empty;

    [ObservableProperty]
    private string _diagramSummary = string.Empty;

    [ObservableProperty]
    private bool _hasProducedDocuments;

    /// <summary>
    /// Initializes the Documents screen.
    /// </summary>
    /// <param name="inputs">Inputs view model, used for the current project folder.</param>
    public DocumentsViewModel(InputsViewModel inputs)
    {
        _inputs = inputs ?? throw new ArgumentNullException(nameof(inputs));
        Refresh();
    }

    /// <summary>Gets the document catalog.</summary>
    public ObservableCollection<DocumentRow> Documents { get; } = new();

    /// <summary>Gets the diagram catalog.</summary>
    public ObservableCollection<DiagramRow> Diagrams { get; } = new();

    /// <summary>Gets the line shown while no document has been written yet.</summary>
    public string EmptyStateText => "No documents yet. Run the analysis to produce them.";

    /// <summary>
    /// Rebuilds the catalog rows and their readiness from the generator registry.
    /// </summary>
    public void Refresh()
    {
        Documents.Clear();
        foreach (var entry in DeliverableCatalog.Documents)
        {
            Documents.Add(new DocumentRow(
                entry.Id,
                entry.Title,
                entry.Content,
                entry.Phase,
                DocumentGeneratorRegistry.IsRegistered(entry.Id) ? "Ready" : "Planned"));
        }

        Diagrams.Clear();
        foreach (var entry in DeliverableCatalog.Diagrams)
        {
            Diagrams.Add(new DiagramRow(entry.Name, entry.Shows, entry.Phase, "Planned"));
        }

        var ready = Documents.Count(row => row.IsReady);
        CatalogSummary =
            $"{ready} of {Documents.Count} documents can be generated now. Every document is listed so the full pack is always visible.";

        DiagramSummary =
            $"0 of {Diagrams.Count} diagrams can be drawn in this build. Every diagram type is listed so the full pack is always visible.";

        HasProducedDocuments = HasWrittenDocuments(_inputs.WorkspaceFolder);
    }

    private static class WorkspaceServiceStages
    {
        /// <summary>Revision folder written by the document stage.</summary>
        public const string RevisionFolder = "1.0";
    }

    private static bool HasWrittenDocuments(string? workspaceFolder)
    {
        if (string.IsNullOrWhiteSpace(workspaceFolder))
        {
            return false;
        }

        var outputs = Path.Combine(workspaceFolder, "outputs", WorkspaceServiceStages.RevisionFolder);
        return Directory.Exists(outputs) && Directory.EnumerateFiles(outputs).Any();
    }
}
