using System.Collections.ObjectModel;
using System.ComponentModel;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.Contracts.Configuration;
using AppBrief.Contracts.Mascot;
using AppBrief.Core.Workspace;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

/// <summary>
/// The four steps of the flow (FR-UI-01).
/// </summary>
public enum AppScreen
{
    Inputs,
    AnalysisPlan,
    LiveRun,
    Documents,
    Settings
}

/// <summary>
/// A numbered sidebar step. Unavailable steps carry one short reason (UI-05).
/// </summary>
public sealed partial class NavigationItem : ObservableObject
{
    [ObservableProperty]
    private bool _isComplete;

    /// <summary>
    /// Initializes a navigation item.
    /// </summary>
    /// <param name="number">Step number shown in the sidebar badge.</param>
    /// <param name="screen">Target screen.</param>
    /// <param name="title">Sidebar label.</param>
    /// <param name="reason">One short sentence explaining why the step is unavailable, or null.</param>
    public NavigationItem(int number, AppScreen screen, string title, string? reason = null)
    {
        Number = number;
        Screen = screen;
        Title = title;
        Reason = reason;
    }

    /// <summary>Gets the step number.</summary>
    public int Number { get; }

    /// <summary>Gets the target screen.</summary>
    public AppScreen Screen { get; }

    /// <summary>Gets the sidebar label.</summary>
    public string Title { get; }

    /// <summary>Gets the short reason the step is unavailable, or null.</summary>
    [ObservableProperty]
    private string? _reason;

    /// <summary>Gets a value indicating whether the step can be opened.</summary>
    public bool IsEnabled => Reason is null;

    /// <summary>
    /// Makes the step available.
    /// </summary>
    public void Unlock()
    {
        Reason = null;
        OnPropertyChanged(nameof(IsEnabled));
        OnPropertyChanged(nameof(AccessibleName));
    }

    /// <summary>Gets the accessibility name combining label, step number and state.</summary>
    public string AccessibleName => IsEnabled
        ? $"Step {Number}, {Title}"
        : $"Step {Number}, {Title}. Unavailable. {Reason}";
}

/// <summary>
/// Root shell view model: central branding, numbered steps and screen hosting (FR-UI-01, UI-05).
/// </summary>
public sealed partial class MainShellViewModel : ObservableObject
{
    [ObservableProperty]
    private object? _currentContent;

    [ObservableProperty]
    private string _screenTitle = string.Empty;

    [ObservableProperty]
    private string _screenSubtitle = string.Empty;


    [ObservableProperty]
    private NavigationItem? _selectedItem;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasToast))]
    private string _toastMessage = string.Empty;

    public bool HasToast => !string.IsNullOrWhiteSpace(ToastMessage);

    [RelayCommand]
    private void DismissToast() => ToastMessage = string.Empty;

    [ObservableProperty]
    private bool _isMascotExpanded;

    /// <summary>Window width used to pick the wide, medium or compact chrome.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCompactLayout))]
    [NotifyPropertyChangedFor(nameof(IsWideChrome))]
    private double _layoutWidth = 1440d;

    /// <summary>Gets a value indicating whether the window is in the compact layout (below 960 px).</summary>
    public bool IsCompactLayout => LayoutWidth < 960d;

    /// <summary>Gets a value indicating whether the top bar can show every status pill (1280 px and wider).</summary>
    public bool IsWideChrome => LayoutWidth >= 1280d;

    /// <summary>Gets a value indicating whether the Inputs step is showing; its read-only badge sits in the page header.</summary>
    public bool IsInputsScreen => SelectedItem?.Screen == AppScreen.Inputs;

    /// <summary>Gets a value indicating whether the Documents screen is showing.</summary>
    public bool IsDocumentsScreen => SelectedItem?.Screen == AppScreen.Documents;

    /// <summary>
    /// Records the current window width so the shell can adapt between wide, medium and compact.
    /// </summary>
    /// <param name="width">Window width in device-independent pixels.</param>
    public void UpdateLayoutWidth(double width)
    {
        if (double.IsNaN(width) || width <= 0)
        {
            return;
        }

        LayoutWidth = width;
    }

    /// <summary>Gets a value indicating whether the Scout dock is shown.</summary>
    public bool IsMascotVisible
    {
        get => Mascot.IsVisible;
        set
        {
            if (Mascot.IsVisible == value)
            {
                return;
            }

            Mascot.IsVisible = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsMascotHidden));
            if (!value)
            {
                IsMascotExpanded = false;
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether Scout is hidden; setting it to true hides the dock.</summary>
    public bool IsMascotHidden
    {
        get => !IsMascotVisible;
        set
        {
            if (value)
            {
                IsMascotVisible = false;
            }
        }
    }

    /// <summary>Gets the compact two-word status shown in the floating dock.</summary>
    public string MascotStatusShort => Mascot.CurrentState switch
    {
        MascotState.Scanning => "Scanning...",
        MascotState.Generating => "Generating...",
        MascotState.Success => "All ready",
        MascotState.Warning => "Needs attention",
        _ => Inputs.CanRun ? "Ready to scan" : "Needs input"
    };

    /// <summary>Gets the contextual tip for the current step, unless the mascot has its own message.</summary>
    public string MascotTip => Mascot.CurrentTooltip ?? SelectedItem?.Screen switch
    {
        AppScreen.AnalysisPlan => AnalysisPlan.MascotSummary,
        AppScreen.LiveRun => "Stages update here as each one finishes. You can pause at any time.",
        AppScreen.Documents => "Open a document to preview it, or export the pack when it looks right.",
        AppScreen.Settings => "Choose a provider and where results are saved. Nothing is sent without consent.",
        _ => Inputs.CanRun
            ? "Inputs are valid. Continue to the analysis plan when you are ready."
            : "Connect a database or scan a source folder to unlock the run."
    };

    /// <summary>Gets the label of the single contextual quick action in the Scout popover.</summary>
    public string MascotActionText => Inputs.CanRun ? "Review analysis plan" : "Fix missing input";

    /// <summary>Gets the project switcher label, falling back to "Projects" when none is open.</summary>
    public string ProjectSwitcherLabel => string.IsNullOrWhiteSpace(Inputs.ProjectName)
        ? "Projects"
        : Inputs.ProjectName.Trim();

    [RelayCommand]
    private void ShowMascot() => IsMascotVisible = true;

    [RelayCommand]
    private void RunMascotAction()
    {
        if (Inputs.CanRun)
        {
            ShowAnalysisPlan();
        }
        else
        {
            GoToInputs();
        }
    }

    [RelayCommand]
    private void ToggleMascotExpanded()
    {
        IsMascotExpanded = !IsMascotExpanded;
        if (IsMascotExpanded)
        {
            Mascot.PerformGreeting();
        }
    }

    [RelayCommand]
    private void OpenSettings() => SelectedItem = NavItems[^1];

    [RelayCommand]
    private void GoToInputs()
    {
        SelectedItem = NavItems[0];
        IsMascotExpanded = false;
    }

    [RelayCommand]
    private void HideMascot()
    {
        Mascot.IsVisible = false;
        IsMascotExpanded = false;
    }

    /// <summary>
    /// Initializes the shell.
    /// </summary>
    /// <param name="identity">Central product identity (the only source of brand strings).</param>
    /// <param name="inputs">Inputs screen view model.</param>
    /// <param name="analysisPlan">Analysis plan screen view model.</param>
    /// <param name="liveRun">Live run screen view model.</param>
    /// <param name="documents">Documents screen view model.</param>
    public MainShellViewModel(
        IProductIdentity identity,
        InputsViewModel inputs,
        AnalysisPlanViewModel analysisPlan,
        LiveRunViewModel liveRun,
        DocumentsViewModel documents,
        IMascotService mascot)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(analysisPlan);
        ArgumentNullException.ThrowIfNull(liveRun);
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentNullException.ThrowIfNull(mascot);

        Inputs = inputs;
        AnalysisPlan = analysisPlan;

        ProductName = identity.Name;
        Tagline = identity.Tagline;
        WindowTitle = identity.Name;

        LiveRun = liveRun;
        Documents = documents;
        Mascot = mascot;
        if (mascot is INotifyPropertyChanged notifier)
        {
            notifier.PropertyChanged += OnMascotChanged;
        }
        NavItems = new ObservableCollection<NavigationItem>
        {
            new(1, AppScreen.Inputs, "Inputs"),
            new(2, AppScreen.AnalysisPlan, "Analysis plan"),
            new(3, AppScreen.LiveRun, "Live run", "Available after a run starts"),
            new(4, AppScreen.Documents, "Documents"),
            new(5, AppScreen.Settings, "Settings")
        };

        Inputs.PropertyChanged += OnInputsChanged;
        Inputs.ContinueRequested += (_, _) => ShowAnalysisPlan();
        AnalysisPlan.RunRequested += (_, e) => _ = StartRunAsync(e.Request);
        Documents.ProjectOverviewRequested += (_, e) => _ = StartProjectOverviewAsync(e.Request);
        Documents.AnalysisPlanRequested += (_, _) => SelectedItem = NavItems[1];
        AnalysisPlan.BackToInputsRequested += (_, _) => SelectedItem = NavItems[0];
        liveRun.BackToInputsRequested += (_, _) => SelectedItem = NavItems[0];
        liveRun.DocumentsRequested += (_, _) => SelectedItem = NavItems[3];

        SelectedItem = NavItems[0];
        UpdateStepStates();
    }

    /// <summary>
    /// Initializes the shell with an explicit mascot service.
    /// </summary>
    public MainShellViewModel(
        IProductIdentity identity,
        InputsViewModel inputs,
        AnalysisPlanViewModel analysisPlan,
        LiveRunViewModel liveRun,
        DocumentsViewModel documents)
        : this(identity, inputs, analysisPlan, liveRun, documents, new PassiveMascotService())
    {
    }

    /// <summary>
    /// Initializes the shell without a Documents screen dependency (test and design-time hosting).
    /// The Documents step uses a picker that reports no files.
    /// </summary>
    /// <param name="identity">Central product identity.</param>
    /// <param name="inputs">Inputs screen view model.</param>
    /// <param name="analysisPlan">Analysis plan screen view model.</param>
    /// <param name="liveRun">Live run screen view model.</param>
    public MainShellViewModel(IProductIdentity identity, InputsViewModel inputs, AnalysisPlanViewModel analysisPlan, LiveRunViewModel liveRun)
        : this(identity, inputs, analysisPlan, liveRun, new DocumentsViewModel(inputs), new PassiveMascotService())
    {
    }

    /// <summary>Gets the product name from the central identity.</summary>
    public string ProductName { get; }

    /// <summary>Gets the product tagline from the central identity.</summary>
    public string Tagline { get; }

    /// <summary>Gets the window title.</summary>
    public string WindowTitle { get; }

    /// <summary>Gets the top-bar breadcrumb: the screen group and the current project.</summary>
    public string Breadcrumb => string.IsNullOrWhiteSpace(Inputs.ProjectName)
        ? "Projects"
        : $"Projects / {Inputs.ProjectName.Trim()}";

    /// <summary>Gets the Inputs screen view model.</summary>
    public InputsViewModel Inputs { get; }

    /// <summary>Gets the Analysis plan screen view model.</summary>
    public AnalysisPlanViewModel AnalysisPlan { get; }

    /// <summary>Gets the Live run screen view model.</summary>
    public LiveRunViewModel LiveRun { get; }

    /// <summary>Gets the Documents screen view model.</summary>
    public DocumentsViewModel Documents { get; }

    /// <summary>Gets the shared mascot state service.</summary>
    public IMascotService Mascot { get; }

    /// <summary>Gets the sidebar steps.</summary>
    public ObservableCollection<NavigationItem> NavItems { get; }

    /// <summary>
    /// Opens the Analysis plan step (used by the Continue action on the Inputs screen).
    /// </summary>
    [RelayCommand]
    public void ShowAnalysisPlan()
    {
        SelectedItem = NavItems[1];
    }

    /// <summary>
    /// Navigates to a step when it is available.
    /// </summary>
    /// <param name="item">Sidebar entry chosen by the user.</param>
    [RelayCommand]
    public void Navigate(NavigationItem? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedItem = item;
    }

    private async Task StartRunAsync(RunRequest request)
    {
        NavItems[2].Unlock();
        SelectedItem = NavItems[2];
        Mascot.SetState(MascotState.Scanning, "Scanning the selected application inputs.");
        await LiveRun.StartAsync(request).ConfigureAwait(true);
        if (request.SelectedDocumentIds is { } selectedIds
            && (selectedIds.Contains(10) || selectedIds.Contains(11) || selectedIds.Contains(12) || selectedIds.Contains(16)))
        {
            Documents.CompleteProjectOverview(LiveRun.RunState is AppRunState.Success or AppRunState.Warning);
        }

        switch (LiveRun.RunState)
        {
            case AppRunState.Success:
                Mascot.SetState(MascotState.Success, "Documentation is ready.");
                break;
            case AppRunState.Warning:
                Mascot.SetState(MascotState.Warning, "The run finished with items that need review.");
                break;
            case AppRunState.Failed:
                Mascot.SetState(MascotState.Warning, "The run could not complete. Review the run details.");
                break;
            default:
                Mascot.SetState(MascotState.Idle);
                break;
        }
    }

    private async Task StartProjectOverviewAsync(RunRequest request)
    {
        await StartRunAsync(request with
        {
            SelectedDocumentIds = new HashSet<int> { 16, 10, 11, 12 },
            SkipExtractionIfFactsExist = true
        }).ConfigureAwait(true);
        SelectedItem = NavItems[3];
    }

    private sealed class PassiveMascotService : IMascotService
    {
        public MascotState CurrentState => MascotState.Idle;

        public string? CurrentTooltip => null;

        public MascotIdleGesture CurrentIdleGesture => MascotIdleGesture.HeadTilt;

        public bool IsAnimationEnabled => false;

        public bool IsVisible { get; set; } = true;

        public bool IsMinimized { get; set; }

        public void SetState(MascotState state, string? tooltip = null)
        {
            _ = state;
            _ = tooltip;
        }

        public void NotifyUserActivity()
        {
        }

        public void PerformGreeting()
        {
        }
    }

    partial void OnSelectedItemChanged(NavigationItem? value)
    {
        if (value is null || !value.IsEnabled)
        {
            return;
        }

        switch (value.Screen)
        {
            case AppScreen.Inputs:
                ScreenTitle = "Inputs";
                ScreenSubtitle = "Point the analysis at your code and database. Both stay read-only.";
                CurrentContent = Inputs;
                break;
            case AppScreen.AnalysisPlan:
                AnalysisPlan.Refresh();
                ScreenTitle = "Analysis plan";
                ScreenSubtitle = "What the run will cover, based on the inputs that are valid now.";
                CurrentContent = AnalysisPlan;
                Mascot.SetState(
                    AnalysisPlan.HasUsableInput ? MascotState.Idle : MascotState.Warning,
                    AnalysisPlan.MascotSummary);
                break;
            case AppScreen.LiveRun:
                ScreenTitle = "Live run";
                ScreenSubtitle = "Progress, stages and the log for the analysis that is running.";
                CurrentContent = LiveRun;
                break;
            case AppScreen.Documents:
                Documents.Refresh();
                ScreenTitle = "Documents";
                ScreenSubtitle = "Every document and diagram the pack can contain, and the deliverables generated for this project.";
                CurrentContent = Documents;
                break;
            case AppScreen.Settings:
                Inputs.LoadProviderModels();
                ScreenTitle = "Settings";
                ScreenSubtitle = "Choose how AppBrief uses AI providers and handles project data.";
                CurrentContent = new SettingsPageViewModel(Inputs, Mascot);
                break;
            default:
                break;
        }

        OnPropertyChanged(nameof(IsInputsScreen));
        OnPropertyChanged(nameof(IsDocumentsScreen));
        OnPropertyChanged(nameof(MascotTip));
        if (value.Screen == AppScreen.Inputs)
        {
            UpdateScoutForInputs();
        }

        if (value.Screen != AppScreen.Inputs && Mascot.CurrentState == MascotState.Success)
        {
            Mascot.SetState(MascotState.Idle);
        }
    }

    private void UpdateScoutForInputs()
    {
        if (LiveRun.RunState == AppRunState.Scanning)
        {
            return;
        }

        if (Inputs.IsScanning)
        {
            Mascot.SetState(MascotState.Scanning, "Scanning the source folder. Results appear as soon as it finishes.");
            return;
        }

        if (Inputs.IsTestingConnection)
        {
            Mascot.SetState(MascotState.Scanning, "Testing the database connection.");
            return;
        }

        if (Inputs.ConnectionFailed)
        {
            Mascot.SetState(MascotState.Warning, "The database connection failed. Check the server and sign-in details.");
            OnPropertyChanged(nameof(MascotStatusShort));
            OnPropertyChanged(nameof(MascotTip));
            return;
        }

        if (Inputs.CanRun)
        {
            Mascot.SetState(MascotState.Success, "Inputs are valid. Ready for the analysis plan.");
        }
        else if (Mascot.CurrentState is MascotState.Success or MascotState.Warning)
        {
            Mascot.SetState(MascotState.Idle);
        }

        OnPropertyChanged(nameof(MascotStatusShort));
        OnPropertyChanged(nameof(MascotTip));
    }

    private void OnMascotChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = sender;

        if (e.PropertyName is nameof(IMascotService.CurrentState) or nameof(IMascotService.CurrentTooltip))
        {
            OnPropertyChanged(nameof(MascotStatusShort));
            OnPropertyChanged(nameof(MascotTip));
        }

        if (e.PropertyName is nameof(IMascotService.IsVisible))
        {
            OnPropertyChanged(nameof(IsMascotVisible));
            OnPropertyChanged(nameof(IsMascotHidden));
        }
    }

    private void OnInputsChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = sender;

        if (e.PropertyName is nameof(InputsViewModel.CanRun) or nameof(InputsViewModel.HasScanResults))
        {
            UpdateStepStates();
            OnPropertyChanged(nameof(MascotStatusShort));
            OnPropertyChanged(nameof(MascotTip));
            OnPropertyChanged(nameof(MascotActionText));
        }

        if (IsInputsScreen && e.PropertyName is nameof(InputsViewModel.IsScanning)
            or nameof(InputsViewModel.IsTestingConnection)
            or nameof(InputsViewModel.CanRun)
            or nameof(InputsViewModel.ConnectionSucceeded)
            or nameof(InputsViewModel.ConnectionFailed))
        {
            UpdateScoutForInputs();
        }

        if (e.PropertyName is nameof(InputsViewModel.ProjectName))
        {
            OnPropertyChanged(nameof(Breadcrumb));
            OnPropertyChanged(nameof(ProjectSwitcherLabel));
        }

        if (e.PropertyName is nameof(InputsViewModel.AiSettingsMessage) &&
            Inputs.AiSettingsMessage == "Settings saved")
        {
            ToastMessage = "Settings saved.";
        }
    }

    private void UpdateStepStates()
    {
        NavItems[0].IsComplete = Inputs.HasScanResults || Inputs.HasValidDatabaseInput;
        NavItems[1].IsComplete = Inputs.CanRun && Inputs.HasScanResults;
    }

}
