using System.Windows;
using AppBrief.Contracts.Configuration;
using AppBrief.Core.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace AppBrief.App;

/// <summary>
/// Application entry point and composition root.
/// </summary>
public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Initializes application services.
    /// </summary>
    public App()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IProductIdentity>(ProductIdentity.Instance);
        services.AddTransient<MainWindow>();

        // Reference types from all src projects to guarantee runtime assembly loading in composition root
        var security = new AppBrief.Security.Guards.CloudGuard();
        using var factStore = new AppBrief.FactStore.Storage.SqliteFactStore("Data Source=:memory:");
        var pipeline = new AppBrief.Pipeline.Engine.PipelineEngine(Array.Empty<AppBrief.Contracts.Pipeline.IPipelineStage>());
        var codeExtractor = new AppBrief.Extractors.Code.Analyzers.CodeExtractorPlaceholder();
        var dbExtractor = new AppBrief.Extractors.Database.Analyzers.DatabaseExtractorPlaceholder();
        var diagrams = new AppBrief.Diagrams.Engine.DiagramLayoutPlaceholder();
        var documents = new AppBrief.Documents.Exporters.DocumentExporterPlaceholder();

        _ = security.ActiveMode;
        _ = factStore.GetType();
        _ = pipeline.GetType();
        _ = codeExtractor.Id;
        _ = dbExtractor.Id;
        _ = diagrams.GetType();
        _ = documents.Format;
    }

    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }
}
