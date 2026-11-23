using System.Collections.ObjectModel;
using AppBrief.App.Run;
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
public sealed record PlanStatItem(string Label, string Value);

/// <summary>
/// Analysis plan screen: what the run will cover with the current inputs.
/// </summary>
public sealed partial class AnalysisPlanViewModel : ObservableObject
{
    private readonly InputsViewModel _inputs;

    [ObservableProperty]
    private string _summary = string.Empty;

    [ObservableProperty]
    private string _runMessage = "Nothing has run yet.";

    /// <summary>
    /// Initializes the plan view model.
    /// </summary>
    /// <param name="inputs">Inputs view model the plan is derived from.</param>
    public AnalysisPlanViewModel(InputsViewModel inputs)
    {
        _inputs = inputs ?? throw new ArgumentNullException(nameof(inputs));
        _inputs.PropertyChanged += OnInputsChanged;
        Refresh();
    }

    /// <summary>Gets the planned stages.</summary>
    public ObservableCollection<PlanStageItem> Stages { get; } = new();

    /// <summary>Gets the summary tiles.</summary>
    public ObservableCollection<PlanStatItem> Stats { get; } = new();

    /// <summary>Gets the validation findings carried over from the Inputs screen.</summary>
    public ObservableCollection<ValidationIssue> Issues => _inputs.Issues;

    /// <summary>Raised when the user starts an analysis.</summary>
    public event EventHandler<RunRequestedEventArgs>? RunRequested;

    /// <summary>Gets a value indicating whether a run could start.</summary>
    public bool CanRun => _inputs.CanRun;

    /// <summary>Gets a value indicating whether the validation area should be shown.</summary>
    public bool HasIssues => _inputs.Issues.Count > 0;

    /// <summary>
    /// Recomputes the plan from the current inputs.
    /// </summary>
    public void Refresh()
    {
        Stages.Clear();

        var codeReason = _inputs.HasValidCodeInput ? null : "Add a readable source folder on the Inputs screen.";
        var databaseReason = _inputs.HasValidDatabaseInput ? null : "Test the connection and choose a database on the Inputs screen.";

        Stages.Add(new PlanStageItem("Source inventory", "L0", "Solutions, projects, files, lines of code and target frameworks.", codeReason is null, codeReason));
        Stages.Add(new PlanStageItem("Code extraction", "L1", "C#, WebForms, MVC, services and SharePoint markup, read without building.", codeReason is null, codeReason));
        Stages.Add(new PlanStageItem("Database inventory", "L0", "Schema objects, read through a read-only connection.", databaseReason is null, databaseReason));
        Stages.Add(new PlanStageItem("Database analysis", "L2", "Keys, indexes, dependencies and subject areas.", databaseReason is null, databaseReason));
        Stages.Add(new PlanStageItem("Documents", "L4", "The documentation pack.", false, "Available later."));

        Stats.Clear();
        Stats.Add(new PlanStatItem("Projects", _inputs.HasScanResults ? _inputs.ProjectsCount.ToString(System.Globalization.CultureInfo.InvariantCulture) : "—"));
        Stats.Add(new PlanStatItem("Files", _inputs.HasScanResults ? _inputs.FilesCount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : "—"));
        Stats.Add(new PlanStatItem("Lines of code", _inputs.HasScanResults ? _inputs.LinesOfCode.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : "—"));
        Stats.Add(new PlanStatItem("Databases", _inputs.HasValidDatabaseInput ? "1" : "—"));

        Summary = DescribeSummary();
        OnPropertyChanged(nameof(CanRun));
        OnPropertyChanged(nameof(HasIssues));
        OnPropertyChanged(nameof(Issues));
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

        RunMessage = "Starting the analysis…";
        RunRequested?.Invoke(this, new RunRequestedEventArgs(request));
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
    }
}
