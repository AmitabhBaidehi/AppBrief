using System.Windows;
using AppBrief.Contracts.Configuration;

namespace AppBrief.App;

/// <summary>
/// Interaction logic for MainWindow.xaml.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>
    /// Initializes MainWindow binding to centralized product identity.
    /// </summary>
    /// <param name="identity">Centralized product identity instance.</param>
    public MainWindow(IProductIdentity identity)
    {
        InitializeComponent();

        ArgumentNullException.ThrowIfNull(identity);

        Title = $"{identity.Name} - {identity.Tagline}";
        ProductTitleBlock.Text = identity.Name;
        ProductTaglineBlock.Text = identity.Tagline;
    }
}
