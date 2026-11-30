using System.Collections.ObjectModel;
using System.Globalization;
using AppBrief.App.Run;
using AppBrief.Contracts.Documents;
using AppBrief.Documents.Catalog;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

/// <summary>
/// One planned pipeline stage and whether it can run.
/// </summary>
/// <param name="Name">Stage name.</param>
/// <param name="Layer">Pipeline layer.</param>
/// <param name="Detail">What the stage does.</param>
/// <param name="IsAvailable">Whether the stage will run.</param>
/// <param name="Reason">Short reason when the stage will not run.</param>
public sealed record PlanStageItem(string Name, string Layer, string Detail, bool IsAvailable, string? Reason)
{
    /// <summary>Gets the status label shown with the chip (never colour alone, UI-02).</summary>
    public string StatusLabel => IsAvailable ? "Will run" : "Not available";

    /// <summary>Gets the chip style key for this row.</summary>
    public string ChipStyle => IsAvailable ? "ChipReady" : "ChipOptional";
}

/// <summary>
/// One summary tile showing what the current inputs contain.
/// </summary>
/// <param name="Label">Tile label.</param>
/// <param name="Value">Tile value.</param>
public sealed record PlanStatItem(string Label, string Value)
{
    /// <summary>Gets the Segoe MDL2 glyph shown on the tile.</summary>
    public string Icon { get; init; } = "\uE8A5";
}

/// <summary>
/// One document row on the plan screen, with a status derived from reality (FR-GEN-02).
/// </summary>
/// <param name="Number">Catalog number.</param>
/// <param name="Title">Document title.</param>
/// <param name="Pack">Download pack.</param>
/// <param name="BuiltFrom">Inputs the document is built from.</param>
/// <param name="Status">Truthful status text.</param>
/// <param name="IsLater">True when no generator exists in this release.</param>
/// <param name="UsesSupplied">True when the document reads supplied documents.</param>
public sealed partial class PlanDocumentRow : ObservableObject
{
    public PlanDocumentRow(int number, string title, string pack, string builtFrom, string status, bool isLater, bool usesSupplied, bool isSelectable, bool isSelected)
    {
        Number = number;
        Title = title;
        Pack = pack;
        BuiltFrom = builtFrom;
        Status = status;
        IsLater = isLater;
        UsesSupplied = usesSupplied;
        IsSelectable = isSelectable;
        IsSelected = isSelected;
    }

    public int Number { get; }
    public string Title { get; }
    public string Pack { get; }
    public string BuiltFrom { get; }
    public string Status { get; }
    public bool IsLater { get; }
    public bool UsesSupplied { get; }
    public bool IsSelectable { get; }
    [ObservableProperty] private bool _isSelected;
    public string SelectionLabel => $"Include {Number} - {Title} in this run";

    /// <summary>Gets a value indicating whether the document will be produced by this run.</summary>
    public bool WillBeProduced => Status == "Ready";

    /// <summary>Gets a value indicating whether a registered document is missing its input.</summary>
    public bool NeedsInput => Status.StartsWith("Needs", StringComparison.Ordinal);

    /// <summary>Gets a value indicating whether the row can be produced now.</summary>
    public bool IsReady => WillBeProduced;

    /// <summary>Gets a value indicating whether the row needs source code.</summary>
    public bool IsMissingCode => Status == "Needs source code";

    /// <summary>Gets a value indicating whether the row needs a database.</summary>
    public bool IsMissingDatabase => Status == "Needs database";

    /// <summary>Gets the display status, using "Later release" for unavailable generators.</summary>
    public string StatusLabel => IsLater ? "Later release" : Status;
}

/// <summary>
/// One diagram row on the plan screen (SRS section 9).
/// </summary>
/// <param name="Name">Diagram name.</param>
/// <param name="Status">Current status text.</param>
/// <param name="IsLater">True when this release cannot draw it.</param>
public sealed record PlanDiagramRow(string Name, string Status, bool IsLater);

/// <summary>
/// One readiness check on the plan screen.
/// </summary>
/// <param name="Label">What is checked.</param>
/// <param name="IsDone">Whether the check passes.</param>
/// <param name="Hint">What to do when it does not pass.</param>
public sealed record PlanChecklistItem(string Label, bool IsDone, string Hint);

/// <summary>
/// Analysis plan screen: what the run will cover with the current inputs.
/// </summary>
public sealed partial class AnalysisPlanViewModel : ObservableObject
{
    private readonly InputsViewModel _inputs;
    private readonly IUiDispatcher _dispatcher;
    private readonly DocumentsViewModel? _documentSelection;
    private readonly object _refreshSync = new();

    [ObservableProperty]
    private string _summary = string.Empty;

    [ObservableProperty]
    private string _runMessage = "Nothing has run yet.";

    [ObservableProperty]
    private string _documentSearch = string.Empty;

    [ObservableProperty]
    private string _documentFilter = "All";

    /// <summary>Gets the documents matching the current search and filter.</summary>
    public ObservableCollection<PlanDocumentRow> VisibleDocuments { get; } = new();

    /// <summary>Gets a value indicating whether any usable input exists.</summary>
    public bool HasUsableInput => _inputs.HasValidCodeInput || _inputs.HasValidDatabaseInput;

    /// <summary>Gets the readiness banner title.</summary>
    public string ReadinessTitle => HasUsableInput ? "Inputs verified" : "No input is usable yet";

    /// <summary>Gets the readiness banner detail.</summary>
    public string ReadinessMessage => HasUsableInput
        ? "Ready to generate selected documents."
        : "Add a readable source folder or test a database connection on the Inputs screen to unlock the plan.";

    /// <summary>Gets the live documents summary pill.</summary>
    public string DocumentSummary
    {
        get
        {
            var ready = Documents.Count(row => row.IsReady);
            var later = Documents.Count(row => row.IsLater);
            return $"{ready} ready now · {later} in later releases";
        }
    }

    /// <summary>Gets the number of documents selected for this run.</summary>
    public int SelectedDocumentCount => Documents.Count(row => row.IsSelected && row.IsSelectable);

    /// <summary>Gets the estimated run time for the current selection.</summary>
    public string EstimatedRunTimeText => SelectedDocumentCount == 0
        ? "No time estimate"
        : $"≈ {Math.Max(1, (int)Math.Ceiling(SelectedDocumentCount * 0.5))} min";

    /// <summary>Gets the Scout summary for the current plan.</summary>
    public string MascotSummary
    {
        get
        {
            var unlocked = Documents.Count(row => row.IsReady);
            if (!HasUsableInput)
            {
                return "No documents are unlocked yet. Add a source folder or a database on Inputs.";
            }

            if (_inputs.HasValidCodeInput && !_inputs.HasValidDatabaseInput)
            {
                return $"{unlocked} documents are unlocked from code. Add a database to unlock the data documents.";
            }

            return $"{unlocked} documents are unlocked with the current inputs.";
        }
    }

    /// <summary>Gets a value indicating whether the "All" filter is active.</summary>
    public bool IsAllFilter
    {
        get => DocumentFilter == "All";
        set { if (value) { DocumentFilter = "All"; } }
    }

    /// <summary>Gets a value indicating whether the "Ready" filter is active.</summary>
    public bool IsReadyFilter
    {
        get => DocumentFilter == "Ready";
        set { if (value) { DocumentFilter = "Ready"; } }
    }

    /// <summary>Gets a value indicating whether the "Needs Input" filter is active.</summary>
    public bool IsNeedsInputFilter
    {
        get => DocumentFilter == "Needs Input";
        set { if (value) { DocumentFilter = "Needs Input"; } }
    }

    /// <summary>Gets a value indicating whether the "Later Release" filter is active.</summary>
    public bool IsLaterFilter
    {
        get => DocumentFilter == "Later Release";
        set { if (value) { DocumentFilter = "Later Release"; } }
    }

    /// <summary>
    /// Initializes the plan view model.
    /// </summary>
    /// <param name="inputs">Inputs view model the plan is derived from.</param>
    public AnalysisPlanViewModel(InputsViewModel inputs, IUiDispatcher? dispatcher = null, DocumentsViewModel? documentSelection = null)
    {
        _inputs = inputs ?? throw new ArgumentNullException(nameof(inputs));
        _dispatcher = dispatcher ?? new WpfDispatcher();
        _documentSelection = documentSelection;
        if (_documentSelection is not null)
        {
            _documentSelection.SelectionChanged += (_, _) =>
            {
                foreach (var row in Documents)
                {
                    row.IsSelected = _documentSelection.IsDocumentSelected(row.Number);
                }
                OnPropertyChanged(nameof(CanRun));
                RunCommand.NotifyCanExecuteChanged();
            };
        }
        _inputs.PropertyChanged += OnInputsChanged;
        Refresh();
    }

    /// <summary>Gets the planned stages.</summary>
    public ObservableCollection<PlanStageItem> Stages { get; } = new();

    /// <summary>Gets the summary tiles.</summary>
    public ObservableCollection<PlanStatItem> Stats { get; } = new();

    /// <summary>Gets the validation findings carried over from the Inputs screen.</summary>
    public ObservableCollection<ValidationIssue> Issues => _inputs.Issues;

    /// <summary>Gets the document rows in catalog order.</summary>
    public ObservableCollection<PlanDocumentRow> Documents { get; } = new();

    /// <summary>Gets the diagram rows shown on this screen.</summary>
    public ObservableCollection<PlanDiagramRow> Diagrams { get; } = new();

    /// <summary>Gets the readiness checklist.</summary>
    public ObservableCollection<PlanChecklistItem> Checklist { get; } = new();

    /// <summary>Gets the documents card title with real counts from the 10-document deliverable plan.</summary>
    public string DocumentsTitle
    {
        get
        {
            var ready = Documents.Count(row => row.WillBeProduced);
            return $"Documents - {ready} ready of {Documents.Count}";
        }
    }

    /// <summary>Gets the muted line describing the 3 deliverable-plan diagrams.</summary>
    public string DiagramsNote => $"{Diagrams.Count} diagrams in deliverable plan (G01–G03).";

    /// <summary>Gets a value indicating whether the supplied-documents note is shown.</summary>
    public bool HasSuppliedNote => _inputs.SuppliedDocuments.Count > 0;

    /// <summary>Gets the note explaining that supplied documents are stored but not read.</summary>
    public string SuppliedNote =>
        $"{_inputs.SuppliedDocuments.Count} of your documents are saved. They are not read in this release.";

    /// <summary>Raised when the user asks to go back to the inputs screen.</summary>
    public event EventHandler? BackToInputsRequested;

    /// <summary>
    /// Returns to the inputs screen.
    /// </summary>
    [RelayCommand]
    public void BackToInputs() => BackToInputsRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Shortcut from a "Needs source code" / "Needs database" badge back to the Inputs page.
    /// </summary>
    [RelayCommand]
    public void OpenInputs() => BackToInputsRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Selects every document that is ready to produce.</summary>
    [RelayCommand]
    public void SelectAllReady()
    {
        foreach (var row in Documents.Where(row => row.IsSelectable))
        {
            row.IsSelected = true;
        }
    }

    /// <summary>Raised when the user starts an analysis.</summary>
    public event EventHandler<RunRequestedEventArgs>? RunRequested;

    /// <summary>Gets a value indicating whether a run could start.</summary>
    public bool CanRun
    {
        get
        {
            if (!_inputs.CanRun) return false;
            if (_documentSelection is not null) return _documentSelection.SelectedDocumentIds.Count > 0;
            lock (_refreshSync)
            {
                return Documents.Any(row => row.IsSelected);
            }
        }
    }

    /// <summary>Gets a value indicating whether the validation area should be shown.</summary>
    public bool HasIssues => _inputs.Issues.Count > 0;

    /// <summary>
    /// Recomputes the plan from the current inputs.
    /// </summary>
    public void Refresh()
    {
        _dispatcher.Invoke(() =>
        {
            lock (_refreshSync)
            {
                RefreshCore();
            }
        });
    }

    private void RefreshCore()
    {
        _documentSelection?.Refresh();
        Stages.Clear();

        var codeReason = _inputs.HasValidCodeInput ? null : "Add a readable source folder on the Inputs screen.";
        var databaseReason = _inputs.HasValidDatabaseInput ? null : "Test the connection and choose a database on the Inputs screen.";

        Stages.Add(new PlanStageItem("Source inventory", "L0", "Solutions, projects, files, lines of code and target frameworks.", codeReason is null, codeReason));
        Stages.Add(new PlanStageItem("Code extraction", "L1", "C#, WebForms, MVC, services and SharePoint markup, read without building.", codeReason is null, codeReason));
        Stages.Add(new PlanStageItem("Database inventory", "L0", "Schema objects, read through a read-only connection.", databaseReason is null, databaseReason));
        Stages.Add(new PlanStageItem("Database analysis", "L2", "Keys, indexes, dependencies and subject areas.", databaseReason is null, databaseReason));
        var documentReason = _inputs.HasValidCodeInput || _inputs.HasValidDatabaseInput
            ? null
            : "Add a source folder or a database on the Inputs screen.";
        Stages.Add(new PlanStageItem("Writing documents", "L3", "Writes every document whose inputs are valid.", documentReason is null, documentReason));

        Stats.Clear();
        Stats.Add(new PlanStatItem("Projects", _inputs.HasScanResults ? _inputs.ProjectsCount.ToString(CultureInfo.InvariantCulture) : "—") { Icon = "\uE8B7" });
        Stats.Add(new PlanStatItem("Files", _inputs.HasScanResults ? _inputs.FilesCount.ToString("N0", CultureInfo.InvariantCulture) : "—") { Icon = "\uE8A5" });
        Stats.Add(new PlanStatItem("Lines of code", _inputs.HasScanResults ? _inputs.LinesOfCode.ToString("N0", CultureInfo.InvariantCulture) : "—") { Icon = "\uE943" });
        Stats.Add(new PlanStatItem("Databases", _inputs.HasValidDatabaseInput ? "1" : "—") { Icon = "\uE8F1" });

        RefreshCatalog();

        Summary = DescribeSummary();
        OnPropertyChanged(nameof(CanRun));
        OnPropertyChanged(nameof(HasIssues));
        OnPropertyChanged(nameof(Issues));
        OnPropertyChanged(nameof(HasUsableInput));
        OnPropertyChanged(nameof(ReadinessTitle));
        OnPropertyChanged(nameof(ReadinessMessage));
        OnPropertyChanged(nameof(MascotSummary));
        RunCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Starts an analysis with the current inputs.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanRun))]
    public void Run()
    {
        var request = _inputs.BuildRunRequest();
        if (request is null)
        {
            RunMessage = "Choose a project folder on the Inputs screen first.";
            return;
        }

        var selected = _documentSelection?.SelectedDocumentIds.ToHashSet()
            ?? Documents.Where(row => row.IsSelected).Select(row => row.Number).ToHashSet();
        if (selected.Count == 0)
        {
            RunMessage = "Select at least one supported document to produce.";
            return;
        }
        RunMessage = "Starting the analysis…";
        RunRequested?.Invoke(this, new RunRequestedEventArgs(request with { SelectedDocumentIds = selected }));
    }

    private void RefreshCatalog()
    {
        Documents.Clear();
        var plan = DeliverablePlanDefaults.Create("plan");
        var mappingById = RecoveryDeliverableMapping.Documents.ToDictionary(item => item.DeliverableId, StringComparer.Ordinal);

        foreach (var item in plan.PlannedDocuments)
        {
            var mapping = mappingById[item.DeliverableId];
            var legacyId = mapping.LegacyGeneratorId;
            var registered = legacyId is int id && DocumentGeneratorRegistry.IsRegistered(id);
            var status = DescribeDeliverableStatus(legacyId, registered);
            var selectable = registered && status == "Ready";
            var selected = legacyId is int docId && (_documentSelection?.IsDocumentSelected(docId) ?? selectable);
            var catalogEntry = legacyId is int catId ? DeliverableCatalog.Documents.FirstOrDefault(d => d.Id == catId) : null;
            var row = new PlanDocumentRow(
                legacyId ?? 0,
                $"{item.Name} ({item.DeliverableId})",
                DescribePack(item.DeliverableId),
                catalogEntry?.BuiltFrom ?? "Code, database",
                status,
                !registered,
                false,
                selectable,
                selected);
            row.PropertyChanged += (_, _) =>
            {
                if (row.Number > 0)
                {
                    _documentSelection?.SetDocumentSelected(row.Number, row.IsSelected);
                }
                OnPropertyChanged(nameof(CanRun));
                OnPropertyChanged(nameof(SelectedDocumentCount));
                OnPropertyChanged(nameof(EstimatedRunTimeText));
                RunCommand.NotifyCanExecuteChanged();
            };
            Documents.Add(row);
        }

        foreach (var catalogEntry in DeliverableCatalog.Documents.Where(d => d.Id is 6 or 7 or 8 or 9 or 13 or 14))
        {
            var id = catalogEntry.Id;
            var registered = DocumentGeneratorRegistry.IsRegistered(id);
            var status = DescribeDeliverableStatus(id, registered);
            var selectable = registered && status == "Ready";
            var selected = _documentSelection?.IsDocumentSelected(id) ?? selectable;
            var row = new PlanDocumentRow(
                id,
                $"{catalogEntry.Title} (Document {id})",
                "Architecture & Design",
                catalogEntry.BuiltFrom,
                status,
                !registered,
                false,
                selectable,
                selected);
            row.PropertyChanged += (_, _) =>
            {
                _documentSelection?.SetDocumentSelected(row.Number, row.IsSelected);
                OnPropertyChanged(nameof(CanRun));
                OnPropertyChanged(nameof(SelectedDocumentCount));
                OnPropertyChanged(nameof(EstimatedRunTimeText));
                RunCommand.NotifyCanExecuteChanged();
            };
            Documents.Add(row);
        }

        RebuildVisibleDocuments();

        Diagrams.Clear();
        foreach (var diagram in plan.PlannedDiagrams)
        {
            string status;
            bool isLater;
            if (diagram.DeliverableId == "G01")
            {
                status = _inputs.HasValidDatabaseInput ? "Ready" : "Needs database";
                isLater = false;
            }
            else
            {
                status = (_inputs.HasValidCodeInput || _inputs.HasValidDatabaseInput) ? "Ready" : "Needs source code";
                isLater = false;
            }
            Diagrams.Add(new PlanDiagramRow($"{diagram.Name} (Diagram {diagram.DeliverableId})", status, isLater));
        }

        Checklist.Clear();
        Checklist.Add(new PlanChecklistItem("Project saved", _inputs.HasProject,
            "Create the project on the Inputs screen."));
        Checklist.Add(new PlanChecklistItem("Source code scanned", _inputs.HasScanResults,
            "Choose a source folder on the Inputs screen."));
        Checklist.Add(new PlanChecklistItem("Database connected", _inputs.HasValidDatabaseInput,
            "Test the connection and choose a database on the Inputs screen."));

        OnPropertyChanged(nameof(DocumentsTitle));
        OnPropertyChanged(nameof(DocumentSummary));
        OnPropertyChanged(nameof(SelectedDocumentCount));
        OnPropertyChanged(nameof(EstimatedRunTimeText));
        OnPropertyChanged(nameof(DiagramsNote));
        OnPropertyChanged(nameof(HasSuppliedNote));
        OnPropertyChanged(nameof(SuppliedNote));
    }

    partial void OnDocumentSearchChanged(string value) => RebuildVisibleDocuments();

    partial void OnDocumentFilterChanged(string value)
    {
        OnPropertyChanged(nameof(IsAllFilter));
        OnPropertyChanged(nameof(IsReadyFilter));
        OnPropertyChanged(nameof(IsNeedsInputFilter));
        OnPropertyChanged(nameof(IsLaterFilter));
        RebuildVisibleDocuments();
    }

    private void RebuildVisibleDocuments()
    {
        VisibleDocuments.Clear();
        var search = DocumentSearch.Trim();
        foreach (var row in Documents.Where(row => MatchesFilter(row) && MatchesSearch(row, search)))
        {
            VisibleDocuments.Add(row);
        }
    }

    private bool MatchesFilter(PlanDocumentRow row) => DocumentFilter switch
    {
        "Ready" => row.IsReady,
        "Needs Input" => row.NeedsInput,
        "Later Release" => row.IsLater,
        _ => true
    };

    private static bool MatchesSearch(PlanDocumentRow row, string search)
    {
        if (search.Length == 0)
        {
            return true;
        }

        return row.Title.Contains(search, StringComparison.OrdinalIgnoreCase)
            || row.Pack.Contains(search, StringComparison.OrdinalIgnoreCase)
            || row.BuiltFrom.Contains(search, StringComparison.OrdinalIgnoreCase)
            || row.StatusLabel.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    private static string DescribePack(string deliverableId) => deliverableId switch
    {
        "D01" or "D02" or "D03" => "Foundation",
        "D04" or "D05" or "D06" => "Data",
        "D07" or "D08" => "Requirements",
        "D10" => "Quality & Traceability",
        _ => "Architecture & Design"
    };

    private string DescribeDeliverableStatus(int? legacyId, bool registered)
    {
        if (!registered || legacyId is not int id)
        {
            return "Not available";
        }

        var requirement = DocumentGeneratorRegistry.RequirementFor(id);
        var satisfied = requirement switch
        {
            DocumentInputRequirement.SourceCode => _inputs.HasValidCodeInput,
            DocumentInputRequirement.Database => _inputs.HasValidDatabaseInput,
            _ => true
        };

        if (satisfied)
        {
            return "Ready";
        }

        return requirement == DocumentInputRequirement.Database
            ? "Needs database"
            : "Needs source code";
    }

    private string DescribeSummary()
    {
        var code = _inputs.HasValidCodeInput;
        var database = _inputs.HasValidDatabaseInput;

        if (code && database)
        {
            return "Both inputs are valid: the run will cover the source code and the database.";
        }

        if (code)
        {
            return "Only the source code input is valid, so the run will cover code only.";
        }

        if (database)
        {
            return "Only the database input is valid, so the run will cover the database only.";
        }

        return "No input is usable yet, so the run cannot start. Fix the items below and try again.";
    }

    private void OnInputsChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = sender;
        Refresh();
        OnPropertyChanged(nameof(MascotSummary));
    }
}
