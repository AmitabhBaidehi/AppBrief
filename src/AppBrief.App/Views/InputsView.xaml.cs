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
}
