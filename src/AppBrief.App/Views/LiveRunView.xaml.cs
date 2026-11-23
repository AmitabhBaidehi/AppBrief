using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using AppBrief.App.ViewModels;

namespace AppBrief.App.Views;

/// <summary>
/// Live run screen view.
/// </summary>
public partial class LiveRunView : UserControl
{
    /// <summary>
    /// Initializes the view.
    /// </summary>
    public LiveRunView()
    {
        InitializeComponent();
    }

    private void OnCopyLog(object sender, RoutedEventArgs e)
    {
        if (DataContext is LiveRunViewModel viewModel && !string.IsNullOrEmpty(viewModel.BuildLogText()))
        {
            Clipboard.SetText(viewModel.BuildLogText());
        }
    }

    private void OnOpenFullLog(object sender, RoutedEventArgs e)
    {
        if (DataContext is LiveRunViewModel viewModel && !string.IsNullOrWhiteSpace(viewModel.LogsPath))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = viewModel.LogsPath,
                UseShellExecute = true
            });
        }
    }
}
