using System.Windows;
using System.Windows.Input;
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
        viewModel.UpdateLayoutWidth(Width);
    }

    private void OnTitleBarMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && e.ChangedButton == MouseButton.Left)
        {
            ToggleMaximizeRestore();
            return;
        }

        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        WindowState = WindowState.Minimized;
    }

    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        ToggleMaximizeRestore();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        Close();
    }

    private void ToggleMaximizeRestore()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _ = sender;
        if (DataContext is MainShellViewModel viewModel)
        {
            viewModel.UpdateLayoutWidth(e.NewSize.Width);
        }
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
        _ = sender;
        _ = e;
        if (DataContext is MainShellViewModel viewModel)
        {
            viewModel.SelectedItem = viewModel.NavItems[^1];
        }
    }

    private bool _mascotDragging;
    private bool _mascotMoved;
    private Point _mascotDragOrigin;
    private double _mascotStartX;
    private double _mascotStartY;

    private void OnMascotDragStart(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement grip)
        {
            return;
        }

        _mascotDragging = true;
        _mascotMoved = false;
        _mascotDragOrigin = e.GetPosition(this);
        _mascotStartX = MascotOffset.X;
        _mascotStartY = MascotOffset.Y;
        grip.CaptureMouse();
        e.Handled = true;
    }

    private void OnMascotDragMove(object sender, MouseEventArgs e)
    {
        if (!_mascotDragging || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var point = e.GetPosition(this);
        var deltaX = point.X - _mascotDragOrigin.X;
        var deltaY = point.Y - _mascotDragOrigin.Y;
        if (Math.Abs(deltaX) > 3 || Math.Abs(deltaY) > 3)
        {
            _mascotMoved = true;
        }

        if (MascotHost.Parent is not FrameworkElement bounds)
        {
            return;
        }

        var maxLeft = Math.Max(0, bounds.ActualWidth - MascotHost.ActualWidth);
        var maxUp = Math.Max(0, bounds.ActualHeight - MascotHost.ActualHeight);
        MascotOffset.X = Math.Clamp(_mascotStartX + deltaX, -maxLeft, 0);
        MascotOffset.Y = Math.Clamp(_mascotStartY + deltaY, -maxUp, 0);
    }

    private void OnMascotDragEnd(object sender, MouseButtonEventArgs e)
    {
        if (!_mascotDragging)
        {
            return;
        }

        _mascotDragging = false;
        if (sender is FrameworkElement grip)
        {
            grip.ReleaseMouseCapture();
        }

        if (!_mascotMoved && DataContext is MainShellViewModel viewModel)
        {
            viewModel.ToggleMascotExpandedCommand.Execute(null);
        }

        _ = e;
    }
}
