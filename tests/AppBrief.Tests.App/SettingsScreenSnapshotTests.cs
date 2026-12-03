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
/// Rendered snapshots of the Settings screen for design review. Excluded from the fast filter.
/// </summary>
[TestFixture]
[Apartment(ApartmentState.STA)]
[Category("Snapshot")]
[Category("Slow")]
public sealed class SettingsScreenSnapshotTests
{
    private const int Height = 720;

    [Test]
    public void RenderSettingsScreen_DesktopAndNarrow()
    {
        EnsureApplication();

        using var harness = new TestHarness();
        var inputs = harness.ViewModel;
        inputs.DataClassification = AppBrief.Contracts.Generation.DataClassification.Synthetic;
        inputs.CloudConsentAccepted = true;
        inputs.ProcessingMode = AppBrief.Contracts.Generation.ProcessingMode.CloudAllowed;
        var cloud = inputs.ConnectableProviderProfiles.FirstOrDefault(profile => profile.IsCloud);
        if (cloud is not null)
        {
            inputs.ProviderProfileId = cloud.Id;
        }

        var settings = new SettingsPageViewModel(inputs);
        settings.MarkDirty();
        settings.IsToastVisible = true;

        var outputDirectory = Path.Combine(FindRepositoryRoot(), "artifacts", "ui-snapshots");
        Directory.CreateDirectory(outputDirectory);

        foreach (var (width, name) in new[] { (1280, "settings-100"), (700, "settings-narrow-100") })
        {
            var host = new Border
            {
                Background = (Brush)Application.Current.Resources["CreamBrush"],
                Child = new SettingsView { DataContext = settings },
                Width = width,
                Height = Height
            };

            host.Measure(new Size(width, Height));
            host.Arrange(new Rect(0, 0, width, Height));
            host.UpdateLayout();
            Thread.Sleep(350);
            host.UpdateLayout();

            var bitmap = new RenderTargetBitmap(width, Height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(host);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            var path = Path.Combine(outputDirectory, name + ".png");
            using (var stream = File.Create(path))
            {
                encoder.Save(stream);
            }

            Assert.That(File.Exists(path), Is.True, path);
        }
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
