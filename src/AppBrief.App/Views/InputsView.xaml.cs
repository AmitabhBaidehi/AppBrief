using System.Windows;
using System.Windows.Controls;
using AppBrief.App.ViewModels;

namespace AppBrief.App.Views;

/// <summary>
/// Inputs screen view (FR-INP-01 to FR-INP-04).
/// </summary>
public partial class InputsView : UserControl
{
    /// <summary>
    /// Initializes the view.
    /// </summary>
    public InputsView()
    {
        InitializeComponent();
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox box && DataContext is InputsViewModel viewModel)
        {
            viewModel.Password = box.Password;
        }
    }

    private void OnAiApiKeyChanged(object sender, RoutedEventArgs e)
    {
        if (sender is not PasswordBox box || DataContext is not InputsViewModel viewModel) return;
        if (viewModel.ApiKeyInput.Length == 0 && box.Password.Length > 0) { box.Clear(); return; }
        viewModel.ApiKeyInput = box.Password;
    }

    private void OnSaveAiApiKey(object sender, RoutedEventArgs e)
    {
        if (DataContext is not InputsViewModel viewModel) return;
        viewModel.SaveApiKeyCommand.Execute(null);
        if (string.IsNullOrEmpty(viewModel.ApiKeyInput)) AiApiKeyBox.Clear();
    }

    private void OnShowRecentSourceFolders(object sender, RoutedEventArgs e)
    {
        RecentSourcePopup.IsOpen = true;
    }

    private void OnShowRecentServers(object sender, RoutedEventArgs e)
    {
        if (DataContext is InputsViewModel viewModel && viewModel.HasRecentServers)
        {
            viewModel.Server = viewModel.RecentServers[0];
        }
    }

    private void OnSuppliedDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnSuppliedDrop(object sender, DragEventArgs e)
    {
        e.Handled = true;

        if (DataContext is not InputsViewModel viewModel || !e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return;
        }

        var paths = e.Data.GetData(DataFormats.FileDrop) as string[] ?? Array.Empty<string>();
        await viewModel.AddSuppliedFilesAsync(paths);
    }

    private void OnSuppliedTypeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox box
            && box.DataContext is SuppliedDocumentItem row
            && box.SelectedItem is SuppliedDocumentTypeOption option
            && DataContext is InputsViewModel viewModel)
        {
            viewModel.ChangeSuppliedType(row, option.Value);
        }
    }

    private void OnRecentSourceSelected(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox list && list.SelectedItem is string path)
        {
            RecentSourcePopup.IsOpen = false;
            list.SelectedItem = null;

            if (DataContext is InputsViewModel viewModel)
            {
                viewModel.SourceRoot = path;
            }
        }
    }
}
