using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AppBrief.App.ViewModels;

/// <summary>Settings screen wrapper for the shared project AI settings and cleanup tools (FR-SET-07, UI-06).</summary>
public sealed partial class SettingsPageViewModel(InputsViewModel inputs) : ObservableObject
{
    public InputsViewModel Inputs { get; } = inputs ?? throw new ArgumentNullException(nameof(inputs));

    [ObservableProperty]
    private string _cleanupStatus = string.Empty;

    /// <summary>Optional confirmation hook for testing destructive actions (UI-06).</summary>
    public Func<string, string, bool>? ConfirmAction { get; set; }

    [RelayCommand]
    private void ClearCache()
    {
        if (string.IsNullOrWhiteSpace(Inputs.WorkspaceFolder))
        {
            CleanupStatus = "Open a project first.";
            return;
        }

        const string title = "Clear cached files";
        const string message = "This will permanently delete cached AI responses and diagram cache files in the results folder. Continue?";
        if (!ConfirmDestructiveAction(title, message))
        {
            CleanupStatus = "Cache cleanup cancelled.";
            return;
        }

        var deleted = 0;
        foreach (var sub in new[] { "ai-cache", "cache", "diagrams" })
        {
            var path = Path.Combine(Inputs.WorkspaceFolder, sub);
            if (!Directory.Exists(path))
            {
                continue;
            }

            Directory.Delete(path, recursive: true);
            deleted++;
        }

        CleanupStatus = deleted == 0
            ? "No cache folders found to remove."
            : $"Removed {deleted} cache folder(s).";
    }

    [RelayCommand]
    private void ClearOutputs()
    {
        if (string.IsNullOrWhiteSpace(Inputs.WorkspaceFolder))
        {
            CleanupStatus = "Open a project first.";
            return;
        }

        const string title = "Clear generated outputs";
        const string message = "This will permanently delete all generated documents and exports in the outputs folder. Continue?";
        if (!ConfirmDestructiveAction(title, message))
        {
            CleanupStatus = "Output cleanup cancelled.";
            return;
        }

        var outputs = Path.Combine(Inputs.WorkspaceFolder, "outputs");
        if (!Directory.Exists(outputs))
        {
            CleanupStatus = "No outputs folder found to remove.";
            return;
        }

        Directory.Delete(outputs, recursive: true);
        CleanupStatus = "Removed generated outputs folder.";
    }

    private bool ConfirmDestructiveAction(string title, string message)
    {
        if (ConfirmAction is not null)
        {
            return ConfirmAction(title, message);
        }

        return Application.Current is not null
            && MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }
}
