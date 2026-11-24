using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AppBrief.App.ViewModels;
using AppBrief.App.Views;
using AppBrief.Documents.Model;
using AppBrief.Documents.Preview;
using NUnit.Framework;

namespace AppBrief.Tests.App;

/// <summary>
/// One rendered snapshot of the Documents screen at 150% scaling, for design review on a high-DPI display.
/// Excluded from the fast filter.
/// </summary>
[TestFixture]
[Apartment(ApartmentState.STA)]
[Category("Snapshot")]
[Category("Slow")]
public sealed class DocumentsScreenDpiSnapshotTests
{
    private const int Width = 1280;
    private const int Height = 720;
    private const double Dpi = 144;

    [Test]
    public void RenderDocumentsScreen_At150Percent()
    {
        EnsureApplication();

        using var harness = new TestHarness();
        var screen = new DocumentsViewModel(harness.ViewModel, new FakePreviewSource(BuildDocument()));
        screen.OpenAsync(screen.Documents.Single(row => row.Number == 1)).GetAwaiter().GetResult();

        var outputDirectory = Path.Combine(FindRepositoryRoot(), "artifacts", "ui-snapshots");
        Directory.CreateDirectory(outputDirectory);

        var host = new Border
        {
            Background = (Brush)Application.Current.Resources["CreamBrush"],
            Child = new DocumentsView { DataContext = screen },
            Width = Width,
            Height = Height
        };

        host.Measure(new Size(Width, Height));
        host.Arrange(new Rect(0, 0, Width, Height));
        host.UpdateLayout();

        var bitmap = new RenderTargetBitmap(
            (int)Math.Round(Width * Dpi / 96),
            (int)Math.Round(Height * Dpi / 96),
            Dpi,
            Dpi,
            PixelFormats.Pbgra32);
        bitmap.Render(host);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        var path = Path.Combine(outputDirectory, "documents-open-150.png");
        using (var stream = File.Create(path))
        {
            encoder.Save(stream);
        }

        TestContext.Out.WriteLine(path);
        Assert.That(new FileInfo(path).Length, Is.GreaterThan(0), path);
    }

    private static DocumentModel BuildDocument() => new(
        new DocumentMetadata("Inventory and Technology Stack", "Contoso", "1", "1.0", new DateTimeOffset(2026, 11, 24, 9, 0, 0, TimeSpan.Zero)),
        new[]
        {
            new DocumentSection(
                "1. Projects",
                new DocumentElement[]
                {
                    new ParagraphElement("The solution holds two projects, both on .NET Framework 4.7.2.", DocumentElementConfidence.Confirmed),
                    new TableElement(
                        new List<string> { "Project", "Target", "Files" },
                        new[]
                        {
                            new TableRow(new List<TableCell> { new TableCell("Contoso.Web"), new TableCell("net472"), new TableCell("58") }),
                            new TableRow(new List<TableCell> { new TableCell("Contoso.Data"), new TableCell("net472"), new TableCell("33") })
                        },
                        "Projects and target frameworks",
                        DocumentElementConfidence.Confirmed),
                    new ParagraphElement("Package versions were read from the project files.", DocumentElementConfidence.Inferred)
                },
                new List<string> { "fact:project:1", "fact:project:2", "fact:package:1" }),
            new DocumentSection(
                "8. Method and limitations",
                new DocumentElement[]
                {
                    new ParagraphElement("The database was not supplied, so no table facts are included.", DocumentElementConfidence.Skipped)
                },
                Array.Empty<string>())
        });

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

    private sealed class FakePreviewSource : IDocumentPreviewSource
    {
        private readonly DocumentModel _document;

        public FakePreviewSource(DocumentModel document) => _document = document;

        public Task<DocumentModel?> LoadAsync(int documentNumber, string? workspaceFolder, CancellationToken cancellationToken)
        {
            _ = documentNumber;
            _ = workspaceFolder;
            _ = cancellationToken;
            return Task.FromResult<DocumentModel?>(_document);
        }
    }
}
