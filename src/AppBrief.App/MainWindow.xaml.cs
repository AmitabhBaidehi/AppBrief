using AppBrief.App.ViewModels;

namespace AppBrief.App;

/// <summary>
/// Desktop shell window hosting the four screen flow (FR-UI-01).
/// </summary>
public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
{
    /// <summary>
    /// Initializes the shell window.
    /// </summary>
    /// <param name="viewModel">Root shell view model.</param>
    public MainWindow(MainShellViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        InitializeComponent();
        DataContext = viewModel;
    }
}
