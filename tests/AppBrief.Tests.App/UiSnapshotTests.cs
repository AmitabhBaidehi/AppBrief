using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AppBrief.App.ViewModels;
using AppBrief.App.Views;
using NUnit.Framework;

namespace AppBrief.Tests.App;

/// <summary>
/// Renders the key screen states to PNG for design review. Excluded from the fast filter.
/// </summary>
[TestFixture]
[Apartment(ApartmentState.STA)]
[Category("Snapshot")]
[Category("Slow")]
public class UiSnapshotTests
{
    private const int Width = 1280;
    private const int Height = 720;

    private static readonly double[] Scales = { 1.0, 1.5 };

    private static readonly AppBrief.Extractors.Code.Models.SourceInventory SampleInventory = new(
        new[] { "Shop.sln" },
        new[]
        {
            new AppBrief.Extractors.Code.Models.DiscoveredProject(
                "Shop.Web", "Shop.Web/Shop.Web.csproj", "old", new[] { "net472" },
                Array.Empty<string>(),
                Array.Empty<AppBrief.Extractors.Code.Models.DiscoveredPackageRef>(),
                Array.Empty<AppBrief.Extractors.Code.Models.DiscoveredAssemblyRef>())
        },
        Array.Empty<AppBrief.Extractors.Code.Models.DiscoveredFile>(),
        Array.Empty<AppBrief.Extractors.Code.Models.DiscoveredExclusion>(),
        68,
        4410);

    [Test]
    public void RenderScreenStates()
    {
        EnsureApplication();

        var outputDirectory = Path.Combine(FindRepositoryRoot(), "artifacts", "ui-snapshots");
        Directory.CreateDirectory(outputDirectory);

        var written = new List<string>();

        using (var empty = new TestHarness())
        {
            foreach (var scale in Scales)
            {
                written.Add(RenderView(new InputsView { DataContext = empty.ViewModel }, scale, outputDirectory, "inputs-empty"));
            }
        }

        using (var filled = new TestHarness())
        {
            var viewModel = filled.ViewModel;
            viewModel.ProjectName = "Contoso portal";
            viewModel.ClientLabel = "Contoso";
            viewModel.WorkspaceFolder = Path.Combine(filled.Root, "results");
            viewModel.CreateProjectCommand.Execute(null);
            filled.Inventory.Result = SampleInventory;
            viewModel.SourceRoot = filled.CreateFolder("source");
            viewModel.Databases.Add("ContosoShop");
            viewModel.SelectedDatabase = "ContosoShop";
            viewModel.ConnectionStatusText = "✔ Connected. 1 databases found.";
            viewModel.ConnectionSucceeded = true;

            foreach (var scale in Scales)
            {
                written.Add(RenderView(new InputsView { DataContext = viewModel }, scale, outputDirectory, "inputs-filled"));
            }

            var plan = new AnalysisPlanViewModel(viewModel);
            foreach (var scale in Scales)
            {
                written.Add(RenderView(new AnalysisPlanView { DataContext = plan }, scale, outputDirectory, "plan-one-input"));
            }
        }

        using (var failing = new TestHarness())
        {
            var viewModel = failing.ViewModel;
            viewModel.Server = "sql01";
            viewModel.ConnectionFailed = true;
            viewModel.ConnectionStatusText = "✖ Login failed for user 'reader'. What to do: check the user name and password.";

            foreach (var scale in Scales)
            {
                written.Add(RenderView(new InputsView { DataContext = viewModel }, scale, outputDirectory, "inputs-connection-error"));
            }
        }

        TestContext.Out.WriteLine("UI snapshots written to: " + outputDirectory);
        foreach (var file in written)
        {
            TestContext.Out.WriteLine(file);
            Assert.That(File.Exists(file), Is.True, file);
        }
    }

    private static string RenderView(FrameworkElement view, double scale, string outputDirectory, string name)
    {
        var host = new Border
        {
            Background = (Brush)Application.Current.Resources["CreamBrush"],
            Child = view,
            Width = Width,
            Height = Height
        };

        host.Measure(new Size(Width, Height));
        host.Arrange(new Rect(0, 0, Width, Height));
        host.UpdateLayout();

        var bitmap = new RenderTargetBitmap(
            (int)Math.Round(Width * scale),
            (int)Math.Round(Height * scale),
            96 * scale,
            96 * scale,
            PixelFormats.Pbgra32);

        bitmap.Render(host);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        var path = Path.Combine(outputDirectory, $"{name}-{(int)(scale * 100)}.png");
        using var stream = File.Create(path);
        encoder.Save(stream);
        return path;
    }

    private static void EnsureApplication()
    {
        if (Application.Current is not null)
        {
            return;
        }

        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        application.Resources.MergedDictionaries.Add(new Wpf.Ui.Markup.ThemesDictionary { Theme = Wpf.Ui.Appearance.ApplicationTheme.Light });
        application.Resources.MergedDictionaries.Add(new Wpf.Ui.Markup.ControlsDictionary());
        application.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/AppBrief.App;component/Themes/ForestCream.xaml", UriKind.Absolute)
        });
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Directory.Build.props")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Repository root not found from the test directory.");
    }
}
