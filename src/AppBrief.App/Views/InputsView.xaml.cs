using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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

    private void OnSuppliedDragEnter(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return;
        }

        SuppliedDropOutline.Stroke = (Brush)FindResource("AccentBrush");
        SuppliedDropOutline.Fill = (Brush)FindResource("AccentTintBrush");
        e.Handled = true;
    }

    private void OnSuppliedDragLeave(object sender, DragEventArgs e)
    {
        ResetSuppliedDropZone();
        e.Handled = true;
    }

    private void OnSuppliedDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnSuppliedDrop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        ResetSuppliedDropZone();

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

    private void ResetSuppliedDropZone()
    {
        SuppliedDropOutline.Stroke = (Brush)FindResource("ControlBorderBrush");
        SuppliedDropOutline.Fill = (Brush)FindResource("AppBackgroundBrush");
    }
}
