using System.Windows;
using System.Windows.Controls;
using AppBrief.App.ViewModels;

namespace AppBrief.App.Views;

/// <summary>
/// Documents screen view: pack tree, document viewer and deliverables rail (FR-GEN-02, FR-UI-02, FR-UI-03).
/// </summary>
public partial class DocumentsView : UserControl
{
    private bool _packsOpen;
    private bool _deliverablesOpen;
    private bool _fullscreen;

    /// <summary>
    /// Initializes the view.
    /// </summary>
    public DocumentsView()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateChrome();
    }

    private void OnPageSizeChanged(object sender, SizeChangedEventArgs e) => UpdateChrome();

    private void OnTogglePacks(object sender, RoutedEventArgs e)
    {
        _packsOpen = !_packsOpen;
        if (_packsOpen)
        {
            _deliverablesOpen = false;
        }

        UpdateChrome();
    }

    private void OnToggleDeliverables(object sender, RoutedEventArgs e)
    {
        _deliverablesOpen = !_deliverablesOpen;
        if (_deliverablesOpen)
        {
            _packsOpen = false;
        }

        UpdateChrome();
    }

    private void OnCloseDrawers(object sender, RoutedEventArgs e)
    {
        _packsOpen = false;
        _deliverablesOpen = false;
        UpdateChrome();
    }

    private void OnScrimClicked(object sender, System.Windows.Input.MouseButtonEventArgs e) => OnCloseDrawers(sender, e);

    private void OnToggleFullscreen(object sender, RoutedEventArgs e)
    {
        _fullscreen = !_fullscreen;
        FullscreenButton.Content = _fullscreen ? "Restore" : "Expand";
        FullscreenButton.ToolTip = _fullscreen ? "Restore the three-pane layout" : "Expand the viewer";
        UpdateChrome();
    }

    private void OnDocumentChosen(object sender, RoutedEventArgs e)
    {
        if (ActualWidth < 1024 && _packsOpen)
        {
            _packsOpen = false;
            UpdateChrome();
        }
    }

    private void OnDeliverableChosen(object sender, RoutedEventArgs e)
    {
        if (ActualWidth < 1280 && _deliverablesOpen)
        {
            _deliverablesOpen = false;
            UpdateChrome();
        }
    }

    private void OnCopyMarkdown(object sender, RoutedEventArgs e)
    {
        if (DataContext is DocumentsViewModel viewModel)
        {
            var text = viewModel.BuildViewerText();
            if (!string.IsNullOrWhiteSpace(text))
            {
                Clipboard.SetText(text);
            }
        }
    }

    private void OnCopyFact(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string factId } && !string.IsNullOrWhiteSpace(factId))
        {
            Clipboard.SetText(factId);
        }
    }

    private void UpdateChrome()
    {
        if (PacksPane is null || DeliverablesPane is null)
        {
            return;
        }

        var width = ActualWidth;
        var narrow = width < 1024;

        if (!narrow)
        {
            _packsOpen = false;
        }

        if (width >= 1280)
        {
            _deliverablesOpen = false;
        }

        if (_fullscreen)
        {
            PacksColumn.Width = new GridLength(0);
            PacksGap.Width = new GridLength(0);
            DeliverablesColumn.Width = new GridLength(0);
            DeliverablesGap.Width = new GridLength(0);
            PacksPane.Visibility = Visibility.Collapsed;
            DeliverablesPane.Visibility = Visibility.Collapsed;
            DrawerScrim.Visibility = Visibility.Collapsed;
            PacksButton.Visibility = Visibility.Collapsed;
            DeliverablesButton.Visibility = Visibility.Collapsed;
            ClosePacksButton.Visibility = Visibility.Collapsed;
            return;
        }

        var packsDrawer = narrow && _packsOpen;
        var deliverablesDrawer = width < 1280 && _deliverablesOpen;

        PacksColumn.Width = new GridLength(narrow ? 0 : 280);
        PacksGap.Width = new GridLength(narrow ? 0 : 16);
        DeliverablesColumn.Width = new GridLength(width >= 1280 ? 300 : 0);
        DeliverablesGap.Width = new GridLength(width >= 1280 ? 16 : 0);

        PacksPane.Visibility = narrow && !packsDrawer ? Visibility.Collapsed : Visibility.Visible;
        DeliverablesPane.Visibility = width < 1280 && !deliverablesDrawer ? Visibility.Collapsed : Visibility.Visible;

        PacksButton.Visibility = narrow ? Visibility.Visible : Visibility.Collapsed;
        DeliverablesButton.Visibility = width < 1280 ? Visibility.Visible : Visibility.Collapsed;
        ClosePacksButton.Visibility = packsDrawer ? Visibility.Visible : Visibility.Collapsed;

        ConfigureDrawer(PacksPane, packsDrawer, HorizontalAlignment.Left, 300);
        ConfigureDrawer(DeliverablesPane, deliverablesDrawer, HorizontalAlignment.Right, 320);

        DrawerScrim.Visibility = packsDrawer || deliverablesDrawer ? Visibility.Visible : Visibility.Collapsed;
    }

    private static void ConfigureDrawer(FrameworkElement pane, bool open, HorizontalAlignment side, double width)
    {
        if (open)
        {
            Grid.SetColumn(pane, 0);
            Grid.SetColumnSpan(pane, 5);
            pane.HorizontalAlignment = side;
            pane.Width = width;
            Panel.SetZIndex(pane, 20);
        }
        else
        {
            Grid.SetColumn(pane, side == HorizontalAlignment.Left ? 0 : 4);
            Grid.SetColumnSpan(pane, 1);
            pane.HorizontalAlignment = HorizontalAlignment.Stretch;
            pane.Width = double.NaN;
            Panel.SetZIndex(pane, 0);
        }
    }
}
