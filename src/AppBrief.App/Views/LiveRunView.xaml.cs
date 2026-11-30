using System.Collections.Specialized;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using AppBrief.App.ViewModels;

namespace AppBrief.App.Views;

/// <summary>
/// Live run screen view: responsive split workspace and log helpers.
/// </summary>
public partial class LiveRunView : UserControl
{
    private INotifyCollectionChanged? _observedLog;
    private bool _autoScrollQueued;

    /// <summary>
    /// Initializes the view.
    /// </summary>
    public LiveRunView()
    {
        InitializeComponent();
    }

    private void OnPageDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UnhookLog();
        HookLog();
        UpdateLayoutMode();
    }

    private void OnPageSizeChanged(object sender, SizeChangedEventArgs e) => UpdateLayoutMode();

    private void OnCopyLogs(object sender, RoutedEventArgs e)
    {
        if (DataContext is LiveRunViewModel viewModel)
        {
            var text = viewModel.BuildLogText();
            if (!string.IsNullOrEmpty(text))
            {
                Clipboard.SetText(text);
            }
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

    private void HookLog()
    {
        if (DataContext is not LiveRunViewModel viewModel)
        {
            return;
        }

        _observedLog = viewModel.VisibleLog;
        _observedLog.CollectionChanged += OnLogChanged;
    }

    private void UnhookLog()
    {
        _autoScrollQueued = false;
        if (_observedLog is not null)
        {
            _observedLog.CollectionChanged -= OnLogChanged;
            _observedLog = null;
        }
    }

    private void OnLogChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action != NotifyCollectionChangedAction.Add)
        {
            return;
        }

        if (DataContext is not LiveRunViewModel { IsAutoScrollEnabled: true }
            || LogScroll is not { IsVisible: true }
            || _autoScrollQueued)
        {
            return;
        }

        _autoScrollQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            _autoScrollQueued = false;
            if (DataContext is LiveRunViewModel { IsAutoScrollEnabled: true }
                && LogScroll is { IsVisible: true, Items.Count: > 0 })
            {
                LogScroll.ScrollIntoView(LogScroll.Items[^1]);
            }
        });
    }

    private void UpdateLayoutMode()
    {
        if (RunSplitGrid is null || QueueCard is null || LogCard is null)
        {
            return;
        }

        var narrow = ActualWidth > 0 && ActualWidth < 1024;
        if (narrow)
        {
            QueueColumn.Width = new GridLength(1, GridUnitType.Star);
            LogColumn.Width = new GridLength(0);
            Grid.SetRow(QueueCard, 0);
            Grid.SetColumn(QueueCard, 0);
            Grid.SetColumnSpan(QueueCard, 2);
            Grid.SetRow(LogCard, 1);
            Grid.SetColumn(LogCard, 0);
            Grid.SetColumnSpan(LogCard, 2);
            QueueCard.Margin = new Thickness(0, 0, 0, 12);
            LogCard.Margin = new Thickness(0, 0, 0, 0);
        }
        else
        {
            QueueColumn.Width = new GridLength(65, GridUnitType.Star);
            LogColumn.Width = new GridLength(35, GridUnitType.Star);
            Grid.SetRow(QueueCard, 0);
            Grid.SetColumn(QueueCard, 0);
            Grid.SetColumnSpan(QueueCard, 1);
            Grid.SetRow(LogCard, 0);
            Grid.SetColumn(LogCard, 1);
            Grid.SetColumnSpan(LogCard, 1);
            QueueCard.Margin = new Thickness(0, 0, 6, 0);
            LogCard.Margin = new Thickness(6, 0, 0, 0);
        }
    }
}
