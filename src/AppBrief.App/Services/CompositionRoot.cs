using AppBrief.App.Run;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Configuration;
using AppBrief.Contracts.Workspace;
using AppBrief.Contracts.Security;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Mascot;
using AppBrief.Core.Identity;
using AppBrief.Core.Workspace;
using AppBrief.Extractors.Database.Connection;
using Microsoft.Extensions.DependencyInjection;

namespace AppBrief.App.Services;

/// <summary>
/// Composition root for the desktop shell (SRS Section 12, FR-UI-01).
/// </summary>
public static class CompositionRoot
{
    /// <summary>
    /// Types anchoring the application's references to every domain assembly.
    /// The application is the only project allowed to reference all of them (architecture rule 5).
    /// </summary>
    public static IReadOnlyList<Type> DomainAnchors { get; } = new[]
    {
        typeof(AppBrief.Security.Guards.CloudGuard),
        typeof(AppBrief.FactStore.Storage.SqliteFactStore),
        typeof(AppBrief.Pipeline.Engine.PipelineEngine),
        typeof(AppBrief.Extractors.Code.Scanning.SourceInventoryScanner),
        typeof(AppBrief.Extractors.Database.Connection.SqlConnectionTester),
        typeof(AppBrief.Diagrams.Engine.LayoutOrchestrator),
        typeof(AppBrief.Documents.Exporters.StandardDocumentExporter),
    };

    /// <summary>
    /// Registers every service used by the desktop shell.
    /// </summary>
    /// <param name="services">Service collection to populate.</param>
    /// <param name="preferencesDirectory">Optional directory override for user preferences (used by tests).</param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddAppServices(IServiceCollection services, string? preferencesDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        IProductIdentity identity = ProductIdentity.Instance;

        services.AddSingleton(identity);
        services.AddSingleton<IWorkspaceService, WorkspaceService>();
        services.AddSingleton<IMascotService, MascotService>();
        services.AddSingleton<ISecureSecretStore, AppBrief.Security.Credentials.DpapiSecureSecretStore>();
        services.AddSingleton<SqlConnectionTester>();
        services.AddSingleton<IFolderPicker, FolderPicker>();
        services.AddSingleton<IFilePicker, FilePicker>();
        services.AddSingleton<SuppliedDocumentStore>();
        services.AddSingleton<IDocumentExportService, DocumentExportService>();
        services.AddSingleton<IDiagramArtifactService, DiagramArtifactService>();
        services.AddSingleton<IUserPreferencesStore>(_ => new JsonUserPreferencesStore(preferencesDirectory, identity));
        services.AddSingleton<ICodeInventoryService, CodeInventoryService>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IUiDispatcher, WpfDispatcher>();
        services.AddSingleton<IConfirmationService, MessageBoxConfirmationService>();
        services.AddSingleton<IUserNotificationService, WindowsToastNotificationService>();
        services.AddSingleton<AppBrief.Core.Extensions.AnalyzerExtensionHost>();
        services.AddSingleton(_ => new ModelCatalogStore());
        services.AddSingleton(provider => new ModelHealthStore(timeProvider: provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<PipelineRunHost>();
        services.AddSingleton<IRunHost>(provider => provider.GetRequiredService<PipelineRunHost>());

        services.AddSingleton<InputsViewModel>();
        services.AddSingleton<AnalysisPlanViewModel>();
        services.AddSingleton<LiveRunViewModel>();
        services.AddSingleton<DocumentsViewModel>();
        services.AddSingleton<MainShellViewModel>();
        services.AddSingleton<MainWindow>();

        return services;
    }

    /// <summary>
    /// Builds a service provider for the desktop shell.
    /// </summary>
    /// <param name="preferencesDirectory">Optional directory override for user preferences (used by tests).</param>
    /// <returns>The configured service provider.</returns>
    public static ServiceProvider BuildServiceProvider(string? preferencesDirectory = null)
    {
        var services = new ServiceCollection();
        AddAppServices(services, preferencesDirectory);
        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        // Each document is published to the live run screen as soon as it is ready (FR-PRG-05).
        provider.GetRequiredService<PipelineRunHost>()
            .AttachArtifactSink(provider.GetRequiredService<LiveRunViewModel>());

        return provider;
    }
}
