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
