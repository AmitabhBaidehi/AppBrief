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
    }

    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }
}
