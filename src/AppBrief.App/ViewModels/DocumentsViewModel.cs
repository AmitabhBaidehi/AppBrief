using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.IO.Compression;
using System.Diagnostics;
using System.Xml.Linq;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.Contracts.Documents;
using AppBrief.Core.Review;
using AppBrief.Documents.Catalog;
using AppBrief.Documents.Exporters;
using AppBrief.Documents.Model;
using AppBrief.Documents.Naming;
using AppBrief.Documents.Preview;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Traceability;
using AppBrief.FactStore.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

/// <summary>
/// One document in the pack tree (FR-GEN-02, FR-UI-02).
/// </summary>
public sealed partial class DocumentRow : ObservableObject
{
    [ObservableProperty]
    private bool _isNew;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isActive;

    /// <summary>
    /// Initializes a row.
    /// </summary>
    /// <param name="number">Catalog number.</param>
    /// <param name="title">Document title.</param>
    /// <param name="content">What the document contains.</param>
    /// <param name="phase">Delivery phase.</param>
    public DocumentRow(int number, string title, string content, string phase)
    {
        Number = number;
        Title = title;
        Content = content;
        Phase = phase;
    }

    /// <summary>Gets the catalog number.</summary>
    public int Number { get; }

    /// <summary>Gets the document title.</summary>
    public string Title { get; }

    /// <summary>Gets what the document contains.</summary>
    public string Content { get; }

    /// <summary>Gets the delivery phase.</summary>
    public string Phase { get; }

    /// <summary>Gets or sets a value indicating whether this build can generate the document.</summary>
    public bool IsReady { get; set; }

    /// <summary>Whether current inputs can produce this document.</summary>
    public bool IsSelectable { get; set; }

    /// <summary>Accessible name for the production-selection checkbox.</summary>
    public string SelectionLabel => $"Include {Number} - {Title} in this run";

    /// <summary>Gets or sets a value indicating whether the document exists in the outputs folder.</summary>
    public bool Exists { get; set; }

    /// <summary>Gets a value indicating whether this deliverable has been generated.</summary>
    public bool IsGenerated => Exists;

    public string? FilePath { get; set; }

    /// <summary>Gets the optional recovery deliverable ID (e.g. D01, G01).</summary>
    public string? DisplayId { get; init; }

    /// <summary>Gets or sets the explicit status label derived from the deliverable plan.</summary>
    public string? LiveStatusText { get; set; }

    /// <summary>Gets the row label shown in the tree.</summary>
    public string Label => $"{DisplayId ?? Number.ToString(System.Globalization.CultureInfo.InvariantCulture)} - {Title}";

    /// <summary>Gets the status label; never colour alone (UI-02).</summary>
    public string StatusText => LiveStatusText ?? (Exists ? "Generated" : IsReady ? "Not produced yet" : "Not available");

    /// <summary>Gets the delivery-stage label.</summary>
    public string StageText => $"Stage {Phase}";
}

/// <summary>
/// One pack group of the tree.
/// </summary>
/// <param name="Title">Pack name.</param>
/// <param name="Rows">Documents in pack order.</param>
public sealed record DocumentGroupNode(string Title, IReadOnlyList<DocumentRow> Rows);

/// <summary>One deliverable shown in the project plan.</summary>
public sealed record DeliverablePlanRow(
    string DeliverableId,
    string Name,
    string Status,
    string Origin,
    int? CatalogDocumentNumber = null,
    string? Reason = null)
{
    /// <summary>Gets the badge shown on the deliverable card.</summary>
    public string DisplayStatus => Status == "Generated" ? "Generated" : $"Planned · {Origin}";

    /// <summary>Gets a value indicating whether the deliverable already exists.</summary>
    public bool IsGenerated => Status == "Generated";
}

/// <summary>
/// Loads the document model a row points at. The default implementation rebuilds it from the project's Fact Store,
/// so the preview shows what the exporter writes and still works after the project is reopened (FR-UI-03).
/// </summary>
public interface IDocumentPreviewSource
{
    /// <summary>
    /// Loads a document model.
    /// </summary>
    /// <param name="documentNumber">Catalog number.</param>
    /// <param name="workspaceFolder">Project folder.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The document, or null when it cannot be produced from the stored facts.</returns>
    Task<DocumentModel?> LoadAsync(int documentNumber, string? workspaceFolder, CancellationToken cancellationToken);
}

/// <summary>
/// Documents screen: the pack tree, the document viewer and the quality panel (FR-UI-02, FR-UI-03, FR-UI-07).
/// </summary>
public sealed partial class DocumentsViewModel : ObservableObject
{
    private static readonly string[] D01ReasonBreakMarkers = { "[Extracted]", "[Unknown]", "Validation summary", "Bundle hash", "Prompt template", "Facts omitted" };
    private readonly InputsViewModel _inputs;
    private readonly IDocumentPreviewSource _previewSource;
    private readonly IDocumentExportService? _exportService;
    private readonly HashSet<int> _seenPreviously = new();
    private readonly HashSet<int> _excludedDocumentIds = new();
    private CancellationTokenSource? _exportCancellation;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportDocxCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportPdfCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportMarkdownCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportSelectedPackCommand))]
    private DocumentRow? _selectedDocument;

    [ObservableProperty]
    private string _catalogSummary = string.Empty;

    [ObservableProperty]
    private string _deliverablePlanSummary = string.Empty;

    [ObservableProperty]
    private string _projectOverviewResult = "Choose Generate AI documents to create D01, D03, D04, and D05.";

    [ObservableProperty]
    private int _selectedTabIndex;

    [ObservableProperty]
    private string _documentSearch = string.Empty;

    [ObservableProperty]
    private string _scoutNote = "Ask me to summarize this document or highlight its top risks.";

    /// <summary>Gets the six document packs with their deliverables.</summary>
    public ObservableCollection<DocumentGroupNode> PackGroups { get; } = new();

    /// <summary>Gets the packs after applying the search filter.</summary>
    public ObservableCollection<DocumentGroupNode> VisibleTree { get; } = new();

    /// <summary>Gets the catalog summary line shown under the search box.</summary>
    public string PackSummary => $"{PackGroups.Sum(group => group.Rows.Count)} documents in {PackGroups.Count} packs";

    /// <summary>Gets a value indicating whether a document is open in the viewer.</summary>
    public bool HasOpenDocument => SelectedDocument is not null;

    /// <summary>Gets a value indicating whether the Preview tab is active.</summary>
    public bool IsPreviewTab
    {
        get => SelectedTabIndex == 0;
        set { if (value) { SelectedTabIndex = 0; } }
    }

    /// <summary>Gets a value indicating whether the Sources tab is active.</summary>
    public bool IsSourcesTab
    {
        get => SelectedTabIndex == 1;
        set { if (value) { SelectedTabIndex = 1; } }
    }

    /// <summary>Gets a value indicating whether the Revision history tab is active.</summary>
    public bool IsRevisionTab
    {
        get => SelectedTabIndex == 2;
        set { if (value) { SelectedTabIndex = 2; } }
    }

    [ObservableProperty]
    private string _viewerTitle = string.Empty;

    [ObservableProperty]
    private string _viewerMeta = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenFileCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenFolderCommand))]
    private string? _selectedFilePath;

    public bool HasSelectedFile => !string.IsNullOrWhiteSpace(SelectedFilePath);

    [ObservableProperty]
    private string _filePreviewMessage = string.Empty;

    [ObservableProperty]
    private bool _hasPreview;

    [ObservableProperty]
    private int _confirmedCount;

    [ObservableProperty]
    private int _inferredCount;

    [ObservableProperty]
    private int _needsReviewCount;

    [ObservableProperty]
    private string _exportStatus = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportDocxCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportPdfCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportMarkdownCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportSelectedPackCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportAllCommand))]
    private bool _isExporting;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPreviewImage))]
    private string? _previewImagePath;

    [ObservableProperty]
    private System.Windows.Media.ImageSource? _previewImageSource;

    /// <summary>Gets a value indicating whether a diagram image is loaded in the preview pane.</summary>
    public bool HasPreviewImage => !string.IsNullOrEmpty(PreviewImagePath);

    partial void OnPreviewImagePathChanged(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !File.Exists(value))
        {
            PreviewImageSource = null;
            return;
        }

        try
        {
            var bytes = File.ReadAllBytes(value);
            using var stream = new MemoryStream(bytes);
            var bitmap = new System.Windows.Media.Imaging.BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            PreviewImageSource = bitmap;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or InvalidOperationException)
        {
            PreviewImageSource = null;
        }
    }

    /// <summary>
    /// Initializes the Documents screen.
    /// </summary>
    /// <param name="inputs">Inputs view model, used for the current project folder.</param>
    /// <param name="previewSource">Preview loader; the default rebuilds the model from the project Fact Store.</param>
    public DocumentsViewModel(InputsViewModel inputs, IDocumentPreviewSource? previewSource = null, IDocumentExportService? exportService = null)
    {
        _inputs = inputs ?? throw new ArgumentNullException(nameof(inputs));
        _previewSource = previewSource ?? new WorkspaceDocumentPreviewSource();
        _exportService = exportService;
        // HLD (DOC-11) and LLD (DOC-12) are the default deliverable; other documents are opt-in.
        foreach (var entry in DeliverableCatalog.Documents)
        {
            if (entry.Id is not (11 or 12))
            {
                _excludedDocumentIds.Add(entry.Id);
            }
        }
        Refresh();
    }

    /// <summary>Gets the pack tree.</summary>
    public ObservableCollection<DocumentGroupNode> Tree { get; } = new();

    /// <summary>All document and diagram deliverables in fixed order.</summary>
    public ObservableCollection<DeliverablePlanRow> DeliverablePlanRows { get; } = new();

    /// <summary>Selected supported document IDs, in catalog order.</summary>
    public IReadOnlySet<int> SelectedDocumentIds => Documents.Where(row => row.IsSelected).Select(row => row.Number).ToHashSet();

    /// <summary>Raised when a document's production selection changes.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Raised when the user asks to go to the Analysis Plan screen.</summary>
    public event EventHandler? AnalysisPlanRequested;

    public event EventHandler<RunRequestedEventArgs>? ProjectOverviewRequested;

    /// <summary>Navigates to the Analysis Plan screen.</summary>
    [RelayCommand]
    public void GoToAnalysisPlan() => AnalysisPlanRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Produces a deterministic summary of the open document.</summary>
    [RelayCommand]
    public void SummarizeDocument()
    {
        var paragraphs = PreviewBlocks
            .Where(block => !string.IsNullOrWhiteSpace(block.Text))
            .Select(block => block.Text)
            .Take(2)
            .ToList();
        ScoutNote = paragraphs.Count == 0
            ? (HasOpenDocument ? "This document has no readable text yet. Run the analysis to produce it." : "Open a document and I can summarize it.")
            : string.Join(" ", paragraphs);
    }

    /// <summary>Highlights the open questions and risks recorded for the open document.</summary>
    [RelayCommand]
    public void HighlightDocumentRisks()
    {
        var risks = CouldNotDetermine.Take(3).ToList();
        ScoutNote = risks.Count == 0
            ? "No open questions were recorded for this document."
            : "Top risks: " + string.Join(" ", risks);
    }

    /// <summary>Gets the open document as plain text for copying.</summary>
    public string BuildViewerText()
    {
        return string.Join(
            Environment.NewLine + Environment.NewLine,
            PreviewBlocks.Select(block => !string.IsNullOrWhiteSpace(block.Text)
                ? block.Text
                : string.Join(Environment.NewLine, block.RowTexts.Prepend(block.HeaderText).Where(line => !string.IsNullOrWhiteSpace(line)))));
    }

    /// <summary>Reads the selected state for a catalog document.</summary>
    public bool IsDocumentSelected(int id) => Documents.FirstOrDefault(row => row.Number == id)?.IsSelected
        ?? (DocumentGeneratorRegistry.IsRegistered(id) && IsSupportedByInputs(id) && !_excludedDocumentIds.Contains(id));

    /// <summary>Updates a document selection from another screen.</summary>
    public void SetDocumentSelected(int id, bool selected)
    {
        var row = Documents.FirstOrDefault(item => item.Number == id);
        if (row is not null && row.IsSelectable)
        {
            row.IsSelected = selected;
        }
        else if (row is null && DocumentGeneratorRegistry.IsRegistered(id) && IsSupportedByInputs(id))
        {
            if (selected) _excludedDocumentIds.Remove(id); else _excludedDocumentIds.Add(id);
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [RelayCommand(CanExecute = nameof(CanGenerateProjectOverview))]
    public void GenerateAiDocuments()
    {
        var request = _inputs.BuildRunRequest();
        if (request is null)
        {
            ProjectOverviewResult = "Create or open a project first.";
            return;
        }
        ProjectOverviewResult = "Generating AI documents…";
        ProjectOverviewRequested?.Invoke(this, new RunRequestedEventArgs(request with
        {
            SelectedDocumentIds = new HashSet<int> { 11, 12 },
            SkipExtractionIfFactsExist = true
        }));
    }

    public void CompleteProjectOverview(bool runSucceeded)
    {
        if (!runSucceeded)
        {
            ProjectOverviewResult = "Project overview was not generated. Review the run details and try again.";
            return;
        }
        var produced = ReadProducedFiles(_inputs.WorkspaceFolder);
        var outcomes = new List<string>();
        foreach (var entry in new[] { (11, "D04"), (12, "D05") })
        {
            var path = produced.GetValueOrDefault(entry.Item1)?.FirstOrDefault(File.Exists);
            if (path is null) { outcomes.Add(entry.Item2 + ": not generated"); continue; }
            try
            {
                var visibleText = ReadDocxVisibleText(path);
                var marker = "AI section unavailable:";
                var markerIndex = visibleText.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                if (markerIndex >= 0)
                {
                    var reason = visibleText[(markerIndex + marker.Length)..].Split(D01ReasonBreakMarkers, StringSplitOptions.None)[0].Trim(' ', '.', ';', '\r', '\n');
                    outcomes.Add(entry.Item2 + ": " + FormatProjectOverviewResult(false, false, string.IsNullOrWhiteSpace(reason) ? "provider unavailable" : reason));
                    foreach (var ext in new[] { path, Path.ChangeExtension(path, ".md"), Path.ChangeExtension(path, ".pdf") })
                    {
                        try { if (File.Exists(ext)) File.Delete(ext); } catch (IOException) { }
                    }
                }
                else outcomes.Add(entry.Item2 + ": " + FormatProjectOverviewResult(true, visibleText.Contains("Cached", StringComparison.Ordinal), null));
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or System.Xml.XmlException)
            {
                outcomes.Add(entry.Item2 + ": saved; open the document to review it");
            }
        }
        ProjectOverviewResult = string.Join(" · ", outcomes);
        Refresh();
    }

    public static string FormatProjectOverviewResult(bool usedAi, bool cached, string? reason) =>
        usedAi ? cached ? "Generated (AI, Cached)" : "Generated (AI, Live)"
        : reason?.Contains("replay cache", StringComparison.OrdinalIgnoreCase) == true
            ? "No AI was called. Turn off 'Use saved results only' in Settings to call the AI provider."
            : $"Generated (no AI - {reason ?? "provider unavailable"})";

    [ObservableProperty]
    private string _workspaceSearchQuery = string.Empty;

    [ObservableProperty]
    private string _reviewCommentDraft = string.Empty;

    public ObservableCollection<FactInspectionResult> FactSearchResults { get; } = new();
    public ObservableCollection<SectionReviewComment> ReviewComments { get; } = new();
    public ObservableCollection<RunHistoryEntry> RunHistoryEntries { get; } = new();
    public ObservableCollection<AppBrief.App.Services.AuditTrailEntry> AuditTrailEntries { get; } = new();

    [RelayCommand]
    private async Task LoadWorkspaceHistoryAsync(CancellationToken cancellationToken)
    {
        RunHistoryEntries.Clear();
        AuditTrailEntries.Clear();
        if (string.IsNullOrWhiteSpace(_inputs.WorkspaceFolder)) return;

        var tools = new DocumentWorkspaceTools(_inputs.WorkspaceFolder, TimeProvider.System);
        foreach (var run in await tools.LoadRunHistoryAsync(cancellationToken).ConfigureAwait(false))
        {
            RunHistoryEntries.Add(run);
        }
        foreach (var audit in await tools.LoadAuditTrailAsync(cancellationToken).ConfigureAwait(false))
        {
            AuditTrailEntries.Add(audit);
        }
    }

    [RelayCommand]
    private async Task SearchWorkspaceAsync(CancellationToken cancellationToken)
    {
        FactSearchResults.Clear();
        if (string.IsNullOrWhiteSpace(WorkspaceSearchQuery) || string.IsNullOrWhiteSpace(_inputs.WorkspaceFolder))
        {
            return;
        }

        var factStorePath = Path.Combine(_inputs.WorkspaceFolder, "facts.db");
        if (!File.Exists(factStorePath))
        {
            return;
        }

        await using var store = new AppBrief.FactStore.Storage.SqliteFactStore(factStorePath);
        await store.InitializeAsync(cancellationToken).ConfigureAwait(false);
        var matches = await DocumentWorkspaceTools.SearchFactsAsync(store, WorkspaceSearchQuery, cancellationToken).ConfigureAwait(false);
        foreach (var match in matches)
        {
            FactSearchResults.Add(match);
        }
    }

    [RelayCommand]
    private async Task AddReviewCommentAsync(CancellationToken cancellationToken)
    {
        if (SelectedDocument is null || string.IsNullOrWhiteSpace(ReviewCommentDraft) || string.IsNullOrWhiteSpace(_inputs.WorkspaceFolder))
        {
            return;
        }

        var tools = new DocumentWorkspaceTools(_inputs.WorkspaceFolder, TimeProvider.System);
        var docId = SelectedDocument.DisplayId ?? $"DOC-{SelectedDocument.Number:00}";
        var comment = await tools.AddReviewCommentAsync(docId, "Document", Environment.UserName, ReviewCommentDraft, cancellationToken);
        ReviewComments.Add(comment);
        ReviewCommentDraft = string.Empty;
        FilePreviewMessage = $"Added review comment to '{SelectedDocument.Title}'.";
    }

    [RelayCommand]
    private async Task LockSelectedDocumentAsync(CancellationToken cancellationToken)
    {
        if (SelectedDocument is null || string.IsNullOrWhiteSpace(_inputs.WorkspaceFolder)) return;
        var tools = new DocumentWorkspaceTools(_inputs.WorkspaceFolder, TimeProvider.System);
        var text = string.Join("\n\n", PreviewBlocks.Select(b => b.Text).Where(t => !string.IsNullOrWhiteSpace(t)));
        await tools.LockSectionEditAsync(SelectedDocument.DisplayId ?? $"DOC-{SelectedDocument.Number:00}", "Document", text, cancellationToken);
        FilePreviewMessage = $"Locked '{SelectedDocument.Title}' against overwrite on regeneration.";
    }

    private bool CanGenerateProjectOverview() => _inputs.HasProject;

    /// <summary>Gets every document in catalog order, regardless of pack.</summary>
    public IReadOnlyList<DocumentRow> Documents => Tree.SelectMany(group => group.Rows)
        .OrderBy(row => row.Number)
        .ToList();

    /// <summary>Gets the preview blocks of the selected document.</summary>
    public ObservableCollection<PreviewBlock> PreviewBlocks { get; } = new();

    /// <summary>Gets the fact identifiers the selected document relies on.</summary>
    public ObservableCollection<SourceFactRow> Sources { get; } = new();

    /// <summary>Gets the revision table blocks of the selected document.</summary>
    public ObservableCollection<PreviewBlock> RevisionBlocks { get; } = new();

    /// <summary>Gets the items the method and limitations section says could not be determined.</summary>
    public ObservableCollection<string> CouldNotDetermine { get; } = new();

    /// <summary>Gets the requirements traceability matrix rows for the current workspace.</summary>
    public ObservableCollection<TraceabilityRow> TraceabilityRows { get; } = new();

    [ObservableProperty]
    private string _traceabilitySummary = "No traceability data yet.";

    [ObservableProperty]
    private string _reviewComment = string.Empty;

    [ObservableProperty]
    private string _reviewStatus = string.Empty;

    /// <summary>Gets the line shown while no document has been written yet.</summary>
    public string EmptyStateText => "No documents yet. Run the analysis to produce them.";

    /// <summary>
    /// Gets a value indicating whether the project has no written document and nothing is open in the viewer.
    /// </summary>
    public bool ShowEmptyState => !HasPreview && SelectedDocument is null && !Tree.SelectMany(group => group.Rows).Any(row => row.Exists);

    /// <summary>
    /// Rebuilds the tree and marks which documents already exist in the outputs folder.
    /// </summary>
    public void Refresh()
    {
        var produced = ReadProducedFiles(_inputs.WorkspaceFolder);
        var revisionFolder = string.IsNullOrWhiteSpace(_inputs.WorkspaceFolder)
            ? string.Empty
            : Path.Combine(_inputs.WorkspaceFolder, "outputs", ExporterDocumentProducer.Revision);
        var hasCompletedOutputIndex = !string.IsNullOrEmpty(revisionFolder)
            && File.Exists(Path.Combine(revisionFolder, DocumentOutputIndex.FileName));
        var documentStatuses = new Dictionary<string, string>(StringComparer.Ordinal);
        var diagramStatuses = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var mapping in RecoveryDeliverableMapping.Documents)
        {
            if (mapping.LegacyGeneratorId is { } id && produced.ContainsKey(id))
            {
                documentStatuses[mapping.DeliverableId] = "Generated";
            }
            else if (hasCompletedOutputIndex && mapping.LegacyGeneratorId is { } missingId
                && DocumentGeneratorRegistry.IsRegistered(missingId))
            {
                documentStatuses[mapping.DeliverableId] = "Skipped";
            }
        }
        if (documentStatuses.GetValueOrDefault("D06") == "Generated")
        {
            diagramStatuses["G01"] = "Generated";
        }
        else if (hasCompletedOutputIndex)
        {
            diagramStatuses["G01"] = "Skipped";
        }
        if (hasCompletedOutputIndex)
        {
            diagramStatuses["G02"] = "Skipped";
            diagramStatuses["G03"] = "Skipped";
        }
        var plan = DeliverablePlanDefaults.Create(
            string.IsNullOrWhiteSpace(_inputs.ProjectName) ? "current-project" : _inputs.ProjectName);
        DeliverablePlanRows.Clear();
        var docRows = new List<DocumentRow>();
        foreach (var item in plan.PlannedDocuments)
        {
            var mapping = RecoveryDeliverableMapping.Documents.Single(row => row.DeliverableId == item.DeliverableId);
            var legacyId = mapping.LegacyGeneratorId;
            var registered = legacyId is int id && DocumentGeneratorRegistry.IsRegistered(id);
            var status = hasCompletedOutputIndex
                ? documentStatuses.GetValueOrDefault(item.DeliverableId, registered ? "Skipped" : "Not available")
                : !registered || legacyId is null
                    ? "Not available"
                    : IsSupportedByInputs(legacyId.Value)
                        ? "Ready"
                        : DocumentGeneratorRegistry.RequirementFor(legacyId.Value) == DocumentInputRequirement.Database
                            ? "Needs database"
                            : "Needs source code";

            DeliverablePlanRows.Add(new(item.DeliverableId, item.Name, status,
                mapping.LegacyGeneratorId is null || mapping.LegacyGeneratorId == 16 ? "New" : "Existing",
                mapping.LegacyGeneratorId,
                status == "Skipped" ? SkipReason(mapping.LegacyGeneratorId) : null));

            var catalogEntry = legacyId is int catId ? DeliverableCatalog.Documents.FirstOrDefault(d => d.Id == catId) : null;
            var row = new DocumentRow(legacyId ?? 0, item.Name, catalogEntry?.Content ?? item.Name, "P0")
            {
                DisplayId = item.DeliverableId,
                LiveStatusText = status,
                IsReady = registered,
                Exists = legacyId is int docNum && produced.ContainsKey(docNum),
                FilePath = legacyId is int docNum2 && produced.TryGetValue(docNum2, out var availableFiles) && availableFiles.Count > 0 ? availableFiles[0] : null,
                IsSelectable = registered && legacyId is int docNum3 && IsSupportedByInputs(docNum3),
                IsSelected = registered && legacyId is int docNum4 && IsSupportedByInputs(docNum4) && !_excludedDocumentIds.Contains(docNum4)
            };
            row.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(DocumentRow.IsSelected) && row.Number > 0)
                {
                    if (row.IsSelected) _excludedDocumentIds.Remove(row.Number);
                    else _excludedDocumentIds.Add(row.Number);
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                }
            };
            row.IsNew = row.Exists && legacyId is int docNum5 && !_seenPreviously.Contains(docNum5);
            docRows.Add(row);
        }

        foreach (var catalogEntry in DeliverableCatalog.Documents.Where(d => d.Id is 6 or 7 or 8 or 9 or 13 or 14))
        {
            var id = catalogEntry.Id;
            var registered = DocumentGeneratorRegistry.IsRegistered(id);
            var supported = IsSupportedByInputs(id);
            var status = hasCompletedOutputIndex
                ? (produced.ContainsKey(id) ? "Generated" : "Skipped")
                : !registered
                    ? "Not available"
                    : supported
                        ? "Ready"
                        : "Needs source code";
            var extraRow = new DocumentRow(id, catalogEntry.Title, catalogEntry.Content, "P1")
            {
                DisplayId = $"DOC-{id:00}",
                LiveStatusText = status,
                IsReady = registered,
                Exists = produced.ContainsKey(id),
                FilePath = produced.TryGetValue(id, out var availableFiles) && availableFiles.Count > 0 ? availableFiles[0] : null,
                IsSelectable = registered && supported,
                IsSelected = registered && supported && !_excludedDocumentIds.Contains(id)
            };
            extraRow.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(DocumentRow.IsSelected))
                {
                    if (extraRow.IsSelected) _excludedDocumentIds.Remove(id);
                    else _excludedDocumentIds.Add(id);
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                }
            };
            extraRow.IsNew = extraRow.Exists && !_seenPreviously.Contains(id);
            docRows.Add(extraRow);
        }

        var diagramRows = new List<DocumentRow>();
        foreach (var item in plan.PlannedDiagrams)
        {
            var mapping = RecoveryDeliverableMapping.Diagrams.Single(row => row.DeliverableId == item.DeliverableId);
            var diagramFile = !string.IsNullOrEmpty(revisionFolder) && Directory.Exists(revisionFolder)
                ? Directory.EnumerateFiles(revisionFolder, $"{item.DeliverableId}-*.svg", SearchOption.TopDirectoryOnly).FirstOrDefault()
                : null;
            var exists = diagramFile is not null || (item.DeliverableId == "G01" && produced.ContainsKey(2));
            var status = exists
                ? "Generated"
                : hasCompletedOutputIndex
                    ? diagramStatuses.GetValueOrDefault(item.DeliverableId, "Skipped")
                    : item.DeliverableId == "G01"
                        ? (_inputs.HasValidDatabaseInput ? "Ready" : "Needs database")
                        : ((_inputs.HasValidCodeInput || _inputs.HasValidDatabaseInput) ? "Ready" : "Needs source code");

            DeliverablePlanRows.Add(new(item.DeliverableId, item.Name, status,
                mapping.ExistingOutputReference is null ? "New" : "Existing",
                diagramFile is null && mapping.DeliverableId == "G01" ? 2 : null,
                status == "Skipped" ? "No diagram file was written in the completed run." : null));

            var gRow = new DocumentRow(diagramFile is null && mapping.DeliverableId == "G01" ? 2 : 0, item.Name, item.Name, "P0")
            {
                DisplayId = item.DeliverableId,
                LiveStatusText = status,
                IsReady = true,
                Exists = exists,
                FilePath = diagramFile ?? (item.DeliverableId == "G01" && produced.TryGetValue(2, out var gFiles) && gFiles.Count > 0 ? gFiles[0] : null),
                IsSelectable = false,
                IsSelected = false
            };
            diagramRows.Add(gRow);
        }

        foreach (var extraDiagram in new[] { ("G04", "Application Flow"), ("G05", "Data Flow (DFD)") })
        {
            var extraFile = !string.IsNullOrEmpty(revisionFolder) && Directory.Exists(revisionFolder)
                ? Directory.EnumerateFiles(revisionFolder, $"{extraDiagram.Item1}-*.svg", SearchOption.TopDirectoryOnly).FirstOrDefault()
                : null;
            if (extraFile is not null || _inputs.HasValidCodeInput || _inputs.HasValidDatabaseInput)
            {
                var extraExists = extraFile is not null;
                var extraStatus = extraExists ? "Generated" : "Ready";
                DeliverablePlanRows.Add(new(extraDiagram.Item1, extraDiagram.Item2, extraStatus, "New", null, null));
                diagramRows.Add(new DocumentRow(0, extraDiagram.Item2, extraDiagram.Item2, "P0")
                {
                    DisplayId = extraDiagram.Item1,
                    LiveStatusText = extraStatus,
                    IsReady = true,
                    Exists = extraExists,
                    FilePath = extraFile,
                    IsSelectable = false,
                    IsSelected = false
                });
            }
        }

        DeliverablePlanSummary = string.Join(" · ", DeliverablePlanRows
            .GroupBy(row => row.Status, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => $"{group.Key}: {group.Count()}"));

        Tree.Clear();
        Tree.Add(new DocumentGroupNode("Documents (D01–D10)", docRows));
        Tree.Add(new DocumentGroupNode("Diagrams (G01–G03)", diagramRows));

        RebuildPackGroups(docRows.Concat(diagramRows).ToList());

        CatalogSummary =
            $"{docRows.Count} documents + {diagramRows.Count} diagrams ({docRows.Count + diagramRows.Count} deliverables). "
            + $"{docRows.Count(row => row.IsSelectable)} ready with current inputs.";

        RefreshTraceability(_inputs.WorkspaceFolder);
        OnPropertyChanged(nameof(ShowEmptyState));
        ExportAllCommand.NotifyCanExecuteChanged();

    }

    private static readonly string[] PackOrder =
    {
        "Overview", "Foundation", "Data", "Requirements", "Architecture and Design", "Quality and Traceability"
    };

    private static string PackFor(string deliverableId) => deliverableId switch
    {
        "D01" => "Overview",
        "D02" or "D07" or "D09" => "Foundation",
        "D06" or "G01" => "Data",
        "D03" or "D08" => "Requirements",
        "D04" or "D05" or "G02" or "G03" => "Architecture and Design",
        _ => "Quality and Traceability"
    };

    private void RebuildPackGroups(IReadOnlyList<DocumentRow> rows)
    {
        PackGroups.Clear();
        foreach (var pack in PackOrder)
        {
            var packRows = rows
                .Where(row => string.Equals(PackFor(row.DisplayId ?? string.Empty), pack, StringComparison.Ordinal))
                .ToList();
            if (packRows.Count > 0)
            {
                PackGroups.Add(new DocumentGroupNode(pack, packRows));
            }
        }

        OnPropertyChanged(nameof(PackSummary));
        RebuildVisibleTree();
    }

    private void RebuildVisibleTree()
    {
        var query = DocumentSearch.Trim();
        VisibleTree.Clear();
        foreach (var group in PackGroups)
        {
            var rows = query.Length == 0
                ? group.Rows
                : group.Rows.Where(row => row.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || (row.DisplayId ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
            if (rows.Count > 0)
            {
                VisibleTree.Add(new DocumentGroupNode(group.Title, rows));
            }
        }
    }

    partial void OnDocumentSearchChanged(string value) => RebuildVisibleTree();

    partial void OnSelectedTabIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsPreviewTab));
        OnPropertyChanged(nameof(IsSourcesTab));
        OnPropertyChanged(nameof(IsRevisionTab));
    }

    partial void OnSelectedDocumentChanged(DocumentRow? oldValue, DocumentRow? newValue)
    {
        if (oldValue is not null) oldValue.IsActive = false;
        if (newValue is not null) newValue.IsActive = true;
        OnPropertyChanged(nameof(HasOpenDocument));
    }

    private bool IsSupportedByInputs(int id) => DocumentGeneratorRegistry.RequirementFor(id) switch
    {
        DocumentInputRequirement.SourceCode => _inputs.HasValidCodeInput,
        DocumentInputRequirement.Database => _inputs.HasValidDatabaseInput,
        _ => _inputs.CanRun
    };

    /// <summary>
    /// Opens a document in the viewer and clears its New marker.
    /// </summary>
    /// <param name="row">Row chosen in the tree.</param>
    [RelayCommand]
    public async Task OpenAsync(DocumentRow? row)
    {
        if (row is null)
        {
            return;
        }

        SelectedDocument = row;
        SelectedFilePath = row.FilePath is { } savedPath && File.Exists(savedPath) ? savedPath : null;
        FilePreviewMessage = string.Empty;
        row.IsNew = false;
        _seenPreviously.Add(row.Number);

        PreviewBlocks.Clear();
        PreviewImagePath = null;
        Sources.Clear();
        RevisionBlocks.Clear();
        CouldNotDetermine.Clear();
        HasPreview = false;
        ConfirmedCount = 0;
        InferredCount = 0;
        NeedsReviewCount = 0;

        if ((row.Number == 0 || (row.FilePath?.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) == true))
            && row.FilePath is { } diagramPath)
        {
            var pngPath = Path.ChangeExtension(diagramPath, ".png");
            ViewerTitle = row.Label;
            if (File.Exists(pngPath))
            {
                PreviewImagePath = pngPath;
                HasPreview = true;
                ViewerMeta = "Diagram preview (SVG + 300 DPI PNG).";
            }
            else
            {
                FilePreviewMessage = "Diagram image is not available yet. Run the analysis to generate it.";
                ViewerMeta = FilePreviewMessage;
            }
            OnPropertyChanged(nameof(SelectedDocument));
            OnPropertyChanged(nameof(ShowEmptyState));
            return;
        }

        var document = await _previewSource.LoadAsync(row.Number, _inputs.WorkspaceFolder, CancellationToken.None)
            .ConfigureAwait(true);

        if (document is null)
        {
            ViewerTitle = row.Label;
            if (SelectedFilePath is { } path)
            {
                try
                {
                    var mdPath = Path.ChangeExtension(path, ".md");
                    if (File.Exists(mdPath))
                    {
                        var md = await File.ReadAllTextAsync(mdPath).ConfigureAwait(true);
                        md = MapLegacyVisibleId(md, row.Number);
                        var blocks = ParseMarkdownPreviewBlocks(md);
                        if (blocks.Count > 0)
                        {
                            foreach (var block in blocks)
                            {
                                PreviewBlocks.Add(block);
                            }
                            HasPreview = true;
                            ViewerMeta = "Preview of the generated Markdown document.";
                        }
                    }

                    if (!HasPreview)
                    {
                        var text = Path.GetExtension(path).ToUpperInvariant() switch
                        {
                            ".DOCX" => ReadDocxVisibleText(path),
                            ".MD" => await File.ReadAllTextAsync(path).ConfigureAwait(true),
                            _ => string.Empty
                        };
                        text = MapLegacyVisibleId(text, row.Number);
                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            foreach (var para in text.Split(ParagraphSeparators, StringSplitOptions.RemoveEmptyEntries))
                            {
                                var trimmed = para.Trim();
                                if (trimmed.Length > 0)
                                {
                                    var kind = trimmed.StartsWith('#') ? "heading" : "paragraph";
                                    PreviewBlocks.Add(new PreviewBlock(kind, trimmed.TrimStart('#', ' ')));
                                }
                            }
                            HasPreview = true;
                            ViewerMeta = "Preview of the saved file. Source and revision details are shown when available.";
                        }
                        else
                        {
                            FilePreviewMessage = "This file cannot be previewed here. Open it with the default app or open its folder.";
                            ViewerMeta = FilePreviewMessage;
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or System.Xml.XmlException)
                {
                    FilePreviewMessage = "This file could not be previewed. Open it with the default app or open its folder.";
                    ViewerMeta = FilePreviewMessage;
                }
            }
            else
            {
                ViewerMeta = row.IsReady
                    ? "This document has not been written yet. Run the analysis to produce it."
                    : "This document is planned for a later release.";
            }
            OnPropertyChanged(nameof(SelectedDocument));
            OnPropertyChanged(nameof(ShowEmptyState));
            return;
        }

        ViewerTitle = document.Metadata.Title;
        ViewerMeta = $"{document.Metadata.ProjectName}  ·  Revision {document.Metadata.Revision}  ·  {document.Sections.Count} sections";
        HasPreview = true;

        foreach (var block in DocumentPreviewFactory.ToBlocks(document))
        {
            PreviewBlocks.Add(block);
        }

        foreach (var section in document.Sections)
        {
            foreach (var factId in section.FactIds ?? Array.Empty<string>())
            {
                Sources.Add(new SourceFactRow(section.Title, factId));
            }
        }

        CountConfidence(document);
        CollectCouldNotDetermine(document);
        CollectRevision(document);

        OnPropertyChanged(nameof(SelectedDocument));
        OnPropertyChanged(nameof(ShowEmptyState));
    }

    partial void OnHasPreviewChanged(bool value) => OnPropertyChanged(nameof(ShowEmptyState));

    [RelayCommand]
    private async Task OpenDeliverableAsync(DeliverablePlanRow? deliverable)
    {
        if (deliverable is null)
        {
            return;
        }

        var row = Tree.SelectMany(group => group.Rows)
            .FirstOrDefault(item => string.Equals(item.DisplayId, deliverable.DeliverableId, StringComparison.Ordinal))
            ?? (deliverable.CatalogDocumentNumber is { } number
                ? Documents.FirstOrDefault(item => item.Number == number)
                : null);
        if (row is not null)
        {
            await OpenAsync(row).ConfigureAwait(true);
        }
    }

    [RelayCommand(CanExecute = nameof(CanOpenFile))]
    private void OpenFile()
    {
        if (SelectedFilePath is not { } path || !File.Exists(path))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            ViewerMeta = "The file could not be opened. Check that an app is installed for this file type.";
        }
    }

    [RelayCommand(CanExecute = nameof(CanOpenFolder))]
    private void OpenFolder()
    {
        if (SelectedFilePath is not { } path || !File.Exists(path))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(Path.GetDirectoryName(path)!) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            ViewerMeta = "The output folder could not be opened.";
        }
    }

    private bool CanOpenFile() => SelectedFilePath is { } path && File.Exists(path);
    private bool CanOpenFolder() => CanOpenFile();

    partial void OnSelectedFilePathChanged(string? value)
    {
        _ = value;
        OnPropertyChanged(nameof(HasSelectedFile));
    }

    private string SkipReason(int? documentNumber)
    {
        if (documentNumber is null) return "Not written in the completed run.";
        var requirement = DocumentGeneratorRegistry.RequirementFor(documentNumber.Value);
        return requirement switch
        {
            DocumentInputRequirement.Database when !_inputs.HasValidDatabaseInput => "Needs a database input.",
            DocumentInputRequirement.SourceCode when !_inputs.HasValidCodeInput => "Needs a source folder.",
            _ => "Not written in the completed run."
        };
    }

    /// <summary>Exports the selected document as DOCX.</summary>
    [RelayCommand(CanExecute = nameof(CanExportSelectedDocument))]
    private Task ExportDocxAsync(CancellationToken cancellationToken) => ExportSelectedAsync(ExportFormat.Docx, cancellationToken);

    /// <summary>Exports the selected document as PDF.</summary>
    [RelayCommand(CanExecute = nameof(CanExportSelectedDocument))]
    private Task ExportPdfAsync(CancellationToken cancellationToken) => ExportSelectedAsync(ExportFormat.Pdf, cancellationToken);

    /// <summary>Exports the selected document as Markdown.</summary>
    [RelayCommand(CanExecute = nameof(CanExportSelectedDocument))]
    private Task ExportMarkdownAsync(CancellationToken cancellationToken) => ExportSelectedAsync(ExportFormat.Markdown, cancellationToken);

    /// <summary>Exports the generated files for the selected pack as a ZIP archive.</summary>
    [RelayCommand(CanExecute = nameof(CanExportSelectedPack))]
    private Task ExportSelectedPackAsync(CancellationToken cancellationToken) => ExportPackAsync(false, cancellationToken);

    /// <summary>Exports all generated documents as a ZIP archive.</summary>
    [RelayCommand(CanExecute = nameof(CanExportAll))]
    private Task ExportAllAsync(CancellationToken cancellationToken) => ExportPackAsync(true, cancellationToken);

    [RelayCommand(CanExecute = nameof(CanCancelExport))]
    private void CancelExport() => _exportCancellation?.Cancel();

    private bool CanExportSelectedDocument() => _exportService is not null && SelectedDocument is not null && !IsExporting;

    private bool CanExportSelectedPack() => _exportService is not null && SelectedDocument is not null && !IsExporting;

    private bool CanExportAll() => _exportService is not null && !IsExporting && Documents.Any(row => row.Exists);

    private void RefreshTraceability(string? workspaceFolder)
    {
        TraceabilityRows.Clear();
        if (string.IsNullOrWhiteSpace(workspaceFolder))
        {
            TraceabilitySummary = "No traceability data yet.";
            return;
        }

        var factsPath = Path.Combine(workspaceFolder, "facts.db");
        if (!File.Exists(factsPath))
        {
            TraceabilitySummary = "Run the analysis to populate traceability.";
            return;
        }

        try
        {
            var matrix = Task.Run(async () =>
            {
                using var store = new SqliteFactStore(factsPath);
                await store.InitializeAsync().ConfigureAwait(false);
                return await TraceabilityMatrixBuilder.BuildAsync(store).ConfigureAwait(false);
            }).GetAwaiter().GetResult();
            foreach (var row in matrix.Rows)
            {
                TraceabilityRows.Add(row);
            }
            TraceabilitySummary = $"Linked: {matrix.LinkedCount} · Orphan reqs: {matrix.OrphanRequirementsCount} · Undocumented entry points: {matrix.UndocumentedEntryPointsCount} · Orphan tests: {matrix.OrphanTestsCount}";
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException)
        {
            TraceabilitySummary = "Traceability could not be loaded.";
        }
    }

    [RelayCommand]
    private async Task ExportRtmCsvAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_inputs.WorkspaceFolder))
        {
            ExportStatus = "Open a project first.";
            return;
        }

        var factsPath = Path.Combine(_inputs.WorkspaceFolder, "facts.db");
        if (!File.Exists(factsPath))
        {
            ExportStatus = "Run the analysis before exporting the Traceability Matrix.";
            return;
        }

        using var store = new SqliteFactStore(factsPath);
        await store.InitializeAsync(cancellationToken).ConfigureAwait(true);
        var matrix = await TraceabilityMatrixBuilder.BuildAsync(store, cancellationToken).ConfigureAwait(true);
        var csv = TraceabilityMatrixBuilder.ToCsv(matrix);
        var outDir = Path.Combine(_inputs.WorkspaceFolder, "outputs", ExporterDocumentProducer.Revision);
        Directory.CreateDirectory(outDir);
        var outPath = Path.Combine(outDir, "traceability-matrix.csv");
        await File.WriteAllTextAsync(outPath, csv, cancellationToken).ConfigureAwait(true);
        ExportStatus = $"Saved Traceability Matrix (CSV): {outPath}";
    }

    [RelayCommand]
    private async Task ExportRtmExcelAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_inputs.WorkspaceFolder))
        {
            ExportStatus = "Open a project first.";
            return;
        }

        var factsPath = Path.Combine(_inputs.WorkspaceFolder, "facts.db");
        if (!File.Exists(factsPath))
        {
            ExportStatus = "Run the analysis before exporting the Traceability Matrix.";
            return;
        }

        using var store = new SqliteFactStore(factsPath);
        await store.InitializeAsync(cancellationToken).ConfigureAwait(true);
        var matrix = await TraceabilityMatrixBuilder.BuildAsync(store, cancellationToken).ConfigureAwait(true);
        var outDir = Path.Combine(_inputs.WorkspaceFolder, "outputs", ExporterDocumentProducer.Revision);
        var outPath = Path.Combine(outDir, "traceability-matrix.xlsx");
        ExcelWorkbookExporter.ExportTraceabilityMatrix(matrix, outPath);
        ExportStatus = $"Saved Traceability Matrix (Excel): {outPath}";
    }

    [RelayCommand]
    private async Task ExportCatalogExcelAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_inputs.WorkspaceFolder) || SelectedDocument is null)
        {
            ExportStatus = "Open a project and select a document first.";
            return;
        }

        await ExportRtmExcelAsync(cancellationToken).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task ApproveSelectedAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_inputs.WorkspaceFolder) || SelectedDocument is null)
        {
            ReviewStatus = "Open a document before approving.";
            return;
        }

        var svc = new HumanCorrectionService(_inputs.WorkspaceFolder);
        await svc.RecordAsync(
            SelectedDocument.Label,
            SelectedDocument.Label,
            SelectedDocument.FilePath ?? string.Empty,
            ReviewAction.Approved,
            Environment.UserName,
            SelectedDocument.StatusText,
            "HumanApproved",
            string.IsNullOrWhiteSpace(ReviewComment) ? null : ReviewComment,
            cancellationToken).ConfigureAwait(true);
        ReviewStatus = $"Approved {SelectedDocument.Label}.";
        ReviewComment = string.Empty;
    }

    private bool CanCancelExport() => _exportCancellation is not null && !_exportCancellation.IsCancellationRequested;

    private async Task ExportSelectedAsync(ExportFormat format, CancellationToken cancellationToken)
    {
        if (_exportService is null || SelectedDocument is null)
        {
            ExportStatus = "Choose a document and open a project before exporting.";
            return;
        }

        IsExporting = true;
        using var exportCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _exportCancellation = exportCancellation;
        CancelExportCommand.NotifyCanExecuteChanged();
        try
        {
            ExportStatus = "Preparing the document export.";
            var document = await _previewSource.LoadAsync(SelectedDocument.Number, _inputs.WorkspaceFolder, exportCancellation.Token)
                .ConfigureAwait(true);
            if (document is null)
            {
                ExportStatus = "The document could not be built from this project. Run analysis and check its inputs.";
                return;
            }

            var extension = format switch
            {
                ExportFormat.Docx => "docx",
                ExportFormat.Pdf => "pdf",
                ExportFormat.Markdown => "md",
                _ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
            };
            var fileName = DocumentFileNaming.GenerateFileName(
                document.Metadata.ProjectName,
                document.Metadata.Title,
                document.Metadata.CreatedAtUtc,
                document.Metadata.Revision,
                extension);
            ExportStatus = "Choose where to save the document.";
            var path = await _exportService.ExportDocumentAsync(document, format, fileName, exportCancellation.Token)
                .ConfigureAwait(true);
            ExportStatus = path is null ? "Export cancelled." : $"Exported to {path}.";
        }
        catch (OperationCanceledException)
        {
            ExportStatus = "Export cancelled. No partial document was saved.";
        }
        catch (IOException)
        {
            ExportStatus = "The document could not be saved. Check the destination folder and available disk space, then try again.";
        }
        catch (UnauthorizedAccessException)
        {
            ExportStatus = "The document could not be saved because access was denied. Choose a folder you can write to.";
        }
        finally
        {
            _exportCancellation = null;
            CancelExportCommand.NotifyCanExecuteChanged();
            IsExporting = false;
        }
    }

    private async Task ExportPackAsync(bool includeAllDocuments, CancellationToken cancellationToken)
    {
        if (_exportService is null || string.IsNullOrWhiteSpace(_inputs.WorkspaceFolder))
        {
            ExportStatus = "Open a project before exporting a ZIP pack.";
            return;
        }

        var revisionFolder = Path.Combine(_inputs.WorkspaceFolder, "outputs", ExporterDocumentProducer.Revision);
        var indexPath = Path.Combine(revisionFolder, DocumentOutputIndex.FileName);
        if (!File.Exists(indexPath))
        {
            ExportStatus = "No generated documents are available yet. Run analysis first.";
            return;
        }

        IsExporting = true;
        using var exportCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _exportCancellation = exportCancellation;
        CancelExportCommand.NotifyCanExecuteChanged();
        try
        {
            ExportStatus = "Preparing the ZIP pack.";
            var indexJson = await File.ReadAllTextAsync(indexPath, exportCancellation.Token).ConfigureAwait(true);
            var index = JsonSerializer.Deserialize<List<DocumentOutputIndexEntry>>(indexJson) ?? new List<DocumentOutputIndexEntry>();
            var documentNumbers = includeAllDocuments
                ? Documents.Select(row => row.Number).ToHashSet()
                : GetSelectedPackDocumentNumbers();
            var paths = index
                .Where(entry => documentNumbers.Contains(entry.DocumentNumber))
                .SelectMany(entry => entry.Files)
                .Where(File.Exists)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (paths.Count == 0)
            {
                ExportStatus = "The selected pack has no generated files yet. Run analysis for those inputs first.";
                return;
            }

            ExportStatus = "Choose where to save the ZIP pack.";
            var path = await _exportService.ExportPackAsync(paths, _inputs.ProjectName, exportCancellation.Token).ConfigureAwait(true);
            ExportStatus = path is null ? "ZIP export cancelled." : $"ZIP pack exported to {path}.";
        }
        catch (OperationCanceledException)
        {
            ExportStatus = "ZIP export cancelled. No partial pack was saved.";
        }
        catch (JsonException)
        {
            ExportStatus = "The document index is damaged. Run analysis again to rebuild the output list.";
        }
        catch (IOException)
        {
            ExportStatus = "The ZIP pack could not be saved. Check the destination folder and available disk space, then try again.";
        }
        catch (UnauthorizedAccessException)
        {
            ExportStatus = "The ZIP pack could not be saved because access was denied. Choose a folder you can write to.";
        }
        finally
        {
            _exportCancellation = null;
            CancelExportCommand.NotifyCanExecuteChanged();
            IsExporting = false;
        }
    }

    private HashSet<int> GetSelectedPackDocumentNumbers()
    {
        if (SelectedDocument is null)
        {
            return new HashSet<int>();
        }

        return Tree.FirstOrDefault(group => group.Rows.Contains(SelectedDocument))?.Rows.Select(row => row.Number).ToHashSet()
            ?? new HashSet<int>();
    }

    private void CountConfidence(DocumentModel document)
    {
        foreach (var element in document.Sections.SelectMany(section => section.Elements))
        {
            var confidence = element switch
            {
                ParagraphElement paragraph => paragraph.Confidence,
                TableElement table => table.Confidence,
                _ => DocumentElementConfidence.None
            };

            switch (confidence)
            {
                case DocumentElementConfidence.Confirmed:
                    ConfirmedCount++;
                    break;
                case DocumentElementConfidence.Inferred:
                    InferredCount++;
                    break;
                default:
                    NeedsReviewCount++;
                    break;
            }
        }
    }

    private void CollectCouldNotDetermine(DocumentModel document)
    {
        var method = document.Sections.FirstOrDefault(section =>
            section.Title.Contains("Method and limitations", StringComparison.OrdinalIgnoreCase));

        if (method is null)
        {
            return;
        }

        foreach (var paragraph in method.Elements.OfType<ParagraphElement>())
        {
            CouldNotDetermine.Add(paragraph.Text);
        }
    }

    private void CollectRevision(DocumentModel document)
    {
        var revision = document.Sections.FirstOrDefault(section =>
            section.Title.Contains("Revision", StringComparison.OrdinalIgnoreCase));

        if (revision is null)
        {
            return;
        }

        foreach (var table in revision.Elements.OfType<TableElement>())
        {
            var headers = new List<string>(table.Headers) { "Confidence" };
            var rows = table.Rows
                .Select(row => (IReadOnlyList<string>)row.Cells.Select(cell => cell.Text).Append(LabelFor(table.Confidence)).ToList())
                .ToList();
            RevisionBlocks.Add(new PreviewBlock("table", table.Caption ?? "Revision", 0, LabelFor(table.Confidence), headers, rows));
        }
    }

    private static string LabelFor(DocumentElementConfidence confidence) => confidence switch
    {
        DocumentElementConfidence.Confirmed => "Confirmed",
        DocumentElementConfidence.Inferred => "Inferred",
        DocumentElementConfidence.Skipped => "Needs review",
        _ => "—"
    };

    private static HashSet<int> ReadProducedNumbers(string? workspaceFolder)
        => ReadProducedFiles(workspaceFolder).Keys.ToHashSet();

    private static Dictionary<int, IReadOnlyList<string>> ReadProducedFiles(string? workspaceFolder)
    {
        var produced = new Dictionary<int, IReadOnlyList<string>>();
        if (string.IsNullOrWhiteSpace(workspaceFolder))
        {
            return produced;
        }

        var revisionFolder = Path.Combine(workspaceFolder, "outputs", "1.0");
        if (!Directory.Exists(revisionFolder))
        {
            return produced;
        }
        var indexPath = Path.Combine(revisionFolder, DocumentOutputIndex.FileName);
        if (File.Exists(indexPath))
        {
            try
            {
                var entries = JsonSerializer.Deserialize<List<DocumentOutputIndexEntry>>(File.ReadAllText(indexPath));
                foreach (var entry in entries ?? new List<DocumentOutputIndexEntry>())
                {
                    var localFiles = entry.Files
                        .Select(file => ResolveOutputFile(revisionFolder, file))
                        .Where(path => path is not null)
                        .Select(path => path!)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    if (localFiles.Count > 0)
                    {
                        produced[entry.DocumentNumber] = localFiles;
                    }
                }
            }
            catch (JsonException)
            {
                // Recover the visible file list from the known document names below.
            }
            catch (IOException)
            {
                // Recover the visible file list from the known document names below.
            }
        }

        foreach (var mapping in RecoveryDeliverableMapping.Documents.Where(item => item.LegacyGeneratorId is not null))
        {
            var titleKey = NormalizeOutputName(mapping.LegacyName);
            var files = Directory.EnumerateFiles(revisionFolder, "*", SearchOption.TopDirectoryOnly)
                .Where(path => Path.GetExtension(path).ToUpperInvariant() is ".DOCX" or ".MD" or ".PDF")
                .Where(path => NormalizeOutputName(Path.GetFileNameWithoutExtension(path)).Contains(titleKey, StringComparison.Ordinal))
                .OrderBy(path => Path.GetExtension(path).ToUpperInvariant() switch { ".DOCX" => 0, ".MD" => 1, _ => 2 })
                .ToList();
            if (files.Count > 0)
            {
                produced[mapping.LegacyGeneratorId!.Value] = files;
            }
        }

        return produced;
    }

    private static string? ResolveOutputFile(string revisionFolder, string indexedPath)
    {
        var localFile = Path.Combine(revisionFolder, Path.GetFileName(indexedPath));
        if (File.Exists(localFile))
        {
            return localFile;
        }

        if (!Path.IsPathRooted(indexedPath))
        {
            var relativeFile = Path.GetFullPath(Path.Combine(revisionFolder, indexedPath));
            var root = Path.GetFullPath(revisionFolder) + Path.DirectorySeparatorChar;
            return relativeFile.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(relativeFile)
                ? relativeFile
                : null;
        }

        var fullPath = Path.GetFullPath(indexedPath);
        var outputRoot = Path.GetFullPath(revisionFolder) + Path.DirectorySeparatorChar;
        return fullPath.StartsWith(outputRoot, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath)
            ? fullPath
            : null;
    }

    private static string NormalizeOutputName(string value) => new(value
        .Where(char.IsLetterOrDigit)
        .Select(char.ToUpperInvariant)
        .ToArray());

    private static string MapLegacyVisibleId(string text, int documentNumber)
    {
        var legacyId = $"DOC-{documentNumber:00}";
        var visibleId = RecoveryDeliverableMapping.UserVisibleDocumentId(legacyId);
        return string.Equals(legacyId, visibleId, StringComparison.Ordinal) ? text : text.Replace(legacyId, visibleId, StringComparison.OrdinalIgnoreCase);
    }

    private static readonly string[] ParagraphSeparators = ["\r\n\r\n", "\n\n"];

    private static List<PreviewBlock> ParseMarkdownPreviewBlocks(string markdown)
    {
        var blocks = new List<PreviewBlock>();
        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var paragraphLines = new List<string>();
        var tableLines = new List<string>();

        void FlushParagraph()
        {
            if (paragraphLines.Count == 0) return;
            var text = string.Join(" ", paragraphLines).Replace("**", string.Empty, StringComparison.Ordinal).Trim();
            if (text.Length > 0)
            {
                blocks.Add(new PreviewBlock("paragraph", text));
            }
            paragraphLines.Clear();
        }

        void FlushTable()
        {
            if (tableLines.Count == 0) return;
            var parsedRows = new List<IReadOnlyList<string>>();
            foreach (var rawLine in tableLines)
            {
                var trimmed = rawLine.Trim().Trim('|');
                var cells = trimmed.Split('|').Select(c => c.Replace("**", string.Empty, StringComparison.Ordinal).Trim()).ToList();
                if (cells.All(c => c.Length == 0 || c.All(ch => ch == '-' || ch == ':' || ch == ' ')))
                {
                    continue;
                }
                parsedRows.Add(cells);
            }
            if (parsedRows.Count >= 1)
            {
                var headers = parsedRows[0];
                var rows = parsedRows.Skip(1).ToList();
                blocks.Add(new PreviewBlock("table", string.Empty, Headers: headers, Rows: rows));
            }
            tableLines.Clear();
        }

        foreach (var rawLine in lines)
        {
            var trimmed = rawLine.Trim();
            if (trimmed.Length == 0)
            {
                FlushParagraph();
                FlushTable();
                continue;
            }

            if (trimmed.StartsWith('|') && trimmed.Contains('|', StringComparison.Ordinal))
            {
                FlushParagraph();
                tableLines.Add(trimmed);
                continue;
            }

            FlushTable();

            if (trimmed.StartsWith('#'))
            {
                FlushParagraph();
                var level = trimmed.TakeWhile(c => c == '#').Count();
                var heading = trimmed[level..].Replace("**", string.Empty, StringComparison.Ordinal).Trim();
                if (heading.Length > 0)
                {
                    blocks.Add(new PreviewBlock("heading", heading, Level: level));
                }
                continue;
            }

            if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal))
            {
                FlushParagraph();
                blocks.Add(new PreviewBlock("paragraph", "• " + trimmed[2..].Replace("**", string.Empty, StringComparison.Ordinal).Trim()));
                continue;
            }

            paragraphLines.Add(trimmed);
        }

        FlushParagraph();
        FlushTable();
        return blocks;
    }

    private static string ReadDocxVisibleText(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        var document = archive.GetEntry("word/document.xml") ?? throw new InvalidDataException("The generated document is missing its content.");
        using var stream = document.Open();
        var xml = XDocument.Load(stream);
        var paragraphs = xml.Descendants()
            .Where(element => element.Name.LocalName == "p")
            .Select(p => string.Concat(p.Descendants().Where(t => t.Name.LocalName == "t").Select(t => t.Value)).Trim())
            .Where(p => p.Length > 0);
        return string.Join("\n\n", paragraphs);
    }
}

/// <summary>
/// Default preview source: rebuilds the document from the project's own Fact Store through the same generators the
/// exporter uses (FR-UI-03).
/// </summary>
public sealed class WorkspaceDocumentPreviewSource : IDocumentPreviewSource
{
    private readonly Core.Workspace.WorkspaceService _workspace = new();
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes the source.
    /// </summary>
    /// <param name="timeProvider">Time provider used by the generators.</param>
    public WorkspaceDocumentPreviewSource(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public async Task<DocumentModel?> LoadAsync(int documentNumber, string? workspaceFolder, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(workspaceFolder) || !Directory.Exists(workspaceFolder))
        {
            return null;
        }

        var layout = _workspace.OpenWorkspace(workspaceFolder);
        if (!File.Exists(layout.FactStorePath))
        {
            return null;
        }

        var project = _workspace.ReadProjectFile(layout.RootDirectory);

        await using var factStore = new FactStore.Storage.SqliteFactStore(layout.FactStorePath);
        await factStore.InitializeAsync(cancellationToken).ConfigureAwait(false);
        await using var coverage = new FactStore.Storage.SqliteCoverageLedger(Path.Combine(layout.RootDirectory, "coverage.db"));
        await coverage.InitializeAsync(cancellationToken).ConfigureAwait(false);

        return await DocumentPreviewFactory.BuildAsync(
            documentNumber,
            factStore,
            coverage,
            project.ProjectName,
            null,
            _timeProvider,
            cancellationToken).ConfigureAwait(false);
    }
}
