using System.Collections.ObjectModel;
using System.IO;
using AppBrief.App.Services;
using AppBrief.Contracts.Documents;
using AppBrief.Core.Workspace;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

/// <summary>
/// One row of the document list (FR-GEN-02).
/// </summary>
/// <param name="Number">Catalog number.</param>
/// <param name="Title">Document title.</param>
/// <param name="Content">What the document contains.</param>
/// <param name="Phase">Delivery phase.</param>
/// <param name="Status">Ready when this build can generate it, otherwise Planned.</param>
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
/// One stored supplied document (FR-INP-06).
/// </summary>
/// <param name="FileName">Stored file name.</param>
/// <param name="KindLabel">Detected class.</param>
/// <param name="SizeText">Human-readable size.</param>
public sealed record SuppliedDocumentRow(string FileName, string KindLabel, string SizeText);

/// <summary>
/// Documents screen: the full deliverable catalog and the supplied documents that feed it (FR-GEN-02,
/// FR-INP-06, FR-INP-07). The catalog is shown in full so the user always sees what the pack will contain.
/// </summary>
public sealed partial class DocumentsViewModel : ObservableObject
{
    private readonly InputsViewModel _inputs;
    private readonly SuppliedDocumentLibrary _library;
    private readonly IFilePicker _filePicker;

    [ObservableProperty]
    private string _catalogSummary = string.Empty;

    [ObservableProperty]
    private string _diagramSummary = string.Empty;

    [ObservableProperty]
    private string _suppliedStatus = "Create a project first to keep supplied documents with it.";

    [ObservableProperty]
    private string _suppliedCountText = $"0 of {SuppliedDocumentLibrary.MaxDocuments}";

    [ObservableProperty]
    private bool _hasWorkspace;

    [ObservableProperty]
    private bool _hasSuppliedDocuments;

    /// <summary>
    /// Initializes the Documents screen.
    /// </summary>
    /// <param name="inputs">Inputs view model, used for the current project folder.</param>
    /// <param name="library">Supplied-document library.</param>
    /// <param name="filePicker">File picker.</param>
    public DocumentsViewModel(InputsViewModel inputs, SuppliedDocumentLibrary library, IFilePicker filePicker)
    {
        _inputs = inputs ?? throw new ArgumentNullException(nameof(inputs));
        _library = library ?? throw new ArgumentNullException(nameof(library));
        _filePicker = filePicker ?? throw new ArgumentNullException(nameof(filePicker));

        foreach (var entry in DeliverableCatalog.Documents)
        {
            Documents.Add(new DocumentRow(
                entry.Id,
                entry.Title,
                entry.Content,
                entry.Phase,
                DeliverableCatalog.IsAvailable(entry.Id) ? "Ready" : "Planned"));
        }

        foreach (var entry in DeliverableCatalog.Diagrams)
        {
            Diagrams.Add(new DiagramRow(entry.Name, entry.Shows, entry.Phase, "Planned"));
        }

        Refresh();
    }

    /// <summary>Gets the document catalog.</summary>
    public ObservableCollection<DocumentRow> Documents { get; } = new();

    /// <summary>Gets the diagram catalog.</summary>
    public ObservableCollection<DiagramRow> Diagrams { get; } = new();

    /// <summary>Gets the supplied documents stored for the current project.</summary>
    public ObservableCollection<SuppliedDocumentRow> SuppliedDocuments { get; } = new();

    /// <summary>
    /// Reloads the catalog counts and the supplied-document list for the current project.
    /// </summary>
    public void Refresh()
    {
        var ready = DeliverableCatalog.Documents.Count(d => DeliverableCatalog.IsAvailable(d.Id));
        CatalogSummary = $"{ready} of {DeliverableCatalog.Documents.Count} documents can be generated now. Every document is listed so the full pack is always visible.";

        DiagramSummary = $"0 of {DeliverableCatalog.Diagrams.Count} diagrams can be drawn in this build. Every diagram type is listed so the full pack is always visible.";

        SuppliedDocuments.Clear();
        HasWorkspace = !string.IsNullOrWhiteSpace(_inputs.WorkspaceFolder) && Directory.Exists(_inputs.WorkspaceFolder);

        if (!HasWorkspace)
        {
            SuppliedStatus = "Create a project first to keep supplied documents with it.";
            SuppliedCountText = $"0 of {SuppliedDocumentLibrary.MaxDocuments}";
            HasSuppliedDocuments = false;
            return;
        }

        foreach (var document in _library.List(_inputs.WorkspaceFolder))
        {
            SuppliedDocuments.Add(new SuppliedDocumentRow(
                document.FileName,
                document.KindLabel,
                FormatSize(document.SizeBytes)));
        }

        HasSuppliedDocuments = SuppliedDocuments.Count > 0;
        SuppliedCountText = $"{SuppliedDocuments.Count} of {SuppliedDocumentLibrary.MaxDocuments}";
        SuppliedStatus = SuppliedDocuments.Count == 0
            ? "Optional. Add up to 15 requirement documents, test-case sheets, flow diagrams or design notes; they are copied into the project, never changed."
            : "Files are copied into the project, never changed. The documents you supply are compared with the code in a later release.";
    }

    /// <summary>
    /// Adds one or more supplied documents to the current project.
    /// </summary>
    [RelayCommand]
    public async Task AddSuppliedDocumentsAsync()
    {
        if (!HasWorkspace)
        {
            SuppliedStatus = "Create a project first to keep supplied documents with it.";
            return;
        }

        var files = _filePicker.PickFiles("Choose supplied documents");
        if (files.Count == 0)
        {
            return;
        }

        var added = 0;
        var problems = new List<string>();

        foreach (var file in files)
        {
            try
            {
                await _library.AddAsync(_inputs.WorkspaceFolder, file).ConfigureAwait(true);
                added++;
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
            {
                problems.Add($"{Path.GetFileName(file)}: {ex.Message}");
            }
        }

        Refresh();

        SuppliedStatus = problems.Count == 0
            ? $"Added {added} supplied document(s). Files are copied into the project."
            : $"Added {added}. {string.Join(" ", problems)}";
    }

    /// <summary>
    /// Removes a supplied document from the current project.
    /// </summary>
    /// <param name="row">Row chosen by the user.</param>
    [RelayCommand]
    public void RemoveSuppliedDocument(SuppliedDocumentRow? row)
    {
        if (row is null || !HasWorkspace)
        {
            return;
        }

        try
        {
            _library.Remove(_inputs.WorkspaceFolder, row.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SuppliedStatus = $"The file could not be removed: {ex.Message}";
            return;
        }

        Refresh();
        SuppliedStatus = $"Removed {row.FileName}.";
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024} KB";
        }

        return $"{bytes / (1024 * 1024)} MB";
    }
}
