using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AppBrief.App.ViewModels;

namespace AppBrief.App.Views;

/// <summary>
/// Analysis plan screen view (FR-PRG-01, FR-GEN-02).
/// </summary>
public partial class AnalysisPlanView : UserControl
{
    /// <summary>
    /// Initializes the view.
    /// </summary>
    public AnalysisPlanView()
    {
        InitializeComponent();
    }

    private void OnDocumentRowClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PlanDocumentRow row } && row.IsSelectable)
        {
            row.IsSelected = !row.IsSelected;
            e.Handled = true;
        }
    }

    private void OnStatusBadgeClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PlanDocumentRow row }
            && (row.IsMissingCode || row.IsMissingDatabase)
            && DataContext is AnalysisPlanViewModel viewModel)
        {
            viewModel.OpenInputsCommand.Execute(null);
            e.Handled = true;
        }
    }
}
