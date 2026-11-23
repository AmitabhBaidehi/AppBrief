using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

/// <summary>
/// One planned pipeline stage and whether it can run (FR-GEN-07 style plan preview).
/// </summary>
/// <param name="Name">Stage name.</param>
/// <param name="Layer">Pipeline layer.</param>
/// <param name="Detail">What the stage does.</param>
/// <param name="IsAvailable">Whether the stage will run.</param>
/// <param name="Reason">Why the stage will not run.</param>
public sealed record PlanStageItem(string Name, string Layer, string Detail, bool IsAvailable, string? Reason)
{
    /// <summary>Gets the status label shown before the stage name (never colour alone, UI-02).</summary>
    public string StatusLabel => IsAvailable ? "✔ Will run" : "— Skipped";
}

/// <summary>
/// Analysis plan screen: what the run will do with the current inputs.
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

    /// <summary>Gets the validation findings carried over from the Inputs screen.</summary>
    public ObservableCollection<ValidationIssue> Issues => _inputs.Issues;

    /// <summary>Gets a value indicating whether a run could start.</summary>
    public bool CanRun => _inputs.CanRun;

    /// <summary>
    /// Recomputes the plan from the current inputs.
    /// </summary>
    public void Refresh()
    {
        Stages.Clear();

        var codeReason = _inputs.HasValidCodeInput ? null : "Choose a readable source code folder on the Inputs screen.";
        var databaseReason = _inputs.HasValidDatabaseInput ? null : "Test the connection and choose a database on the Inputs screen.";

        Stages.Add(new PlanStageItem("Source inventory", "L0", "Lists solutions, projects, files, lines of code and target frameworks.", codeReason is null, codeReason));
        Stages.Add(new PlanStageItem("Code extraction", "L1", "Reads C#, WebForms, MVC, services and SharePoint markup; syntax only, no build.", codeReason is null, codeReason));
        Stages.Add(new PlanStageItem("Database inventory", "L0", "Reads schema objects through the read-only query gateway.", databaseReason is null, databaseReason));
        Stages.Add(new PlanStageItem("Database analysis", "L2", "Keys, indexes, dependencies and subject areas.", databaseReason is null, databaseReason));
        Stages.Add(new PlanStageItem("Documents", "L4", "Writes the documentation pack. Document export arrives in a later milestone.", false, "Not built yet."));

        Summary = DescribeSummary();
        OnPropertyChanged(nameof(CanRun));
        OnPropertyChanged(nameof(Issues));
        RunCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Explains that the live run screen is the next step.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanRun))]
    public void Run()
    {
        RunMessage = "Live run arrives in the next step. Nothing has started.";
    }

    private string DescribeSummary()
    {
        var code = _inputs.HasValidCodeInput;
        var database = _inputs.HasValidDatabaseInput;

        if (code && database)
        {
            return "Code and database inputs are both valid: the run will cover source code and the SQL Server database.";
        }

        if (code)
        {
            return "Only the source code input is valid, so the run will cover code only.";
        }

        if (database)
        {
            return "Only the database input is valid, so the run will cover the database only.";
        }

        return "No input is usable yet, so the run cannot start. Fix the findings below and try again.";
    }

    private void OnInputsChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = sender;
        Refresh();
    }
}
