using System.Windows;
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

    private void OnUserActivity(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (DataContext is MainShellViewModel viewModel)
        {
            viewModel.Mascot.NotifyUserActivity();
        }
    }

    private void OnSettingsBadgeClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _ = sender; _ = e;
        if (DataContext is MainShellViewModel viewModel) viewModel.SelectedItem = viewModel.NavItems[^1];
    }

    private void OnMascotClick(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (DataContext is MainShellViewModel viewModel)
        {
            viewModel.Mascot.PerformGreeting();
        }
    }

    private void OnMinimizeWindow(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        WindowState = WindowState.Minimized;
    }

    private void OnToggleMaximizeWindow(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        UpdateMaximizeButton();
    }

    private void OnCloseWindow(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        Close();
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        UpdateMaximizeButton();
    }

    private void UpdateMaximizeButton()
    {
        MaximizeWindowButton.Content = WindowState == WindowState.Maximized ? "❐" : "□";
        MaximizeWindowButton.ToolTip = WindowState == WindowState.Maximized ? "Restore window" : "Maximize window";
    }
}
