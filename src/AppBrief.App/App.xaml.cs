using System.Windows;
using AppBrief.App.Services;
using Microsoft.Extensions.DependencyInjection;

namespace AppBrief.App;

/// <summary>
/// Application entry point. Delegates all service wiring to <see cref="CompositionRoot"/>.
/// </summary>
public partial class App : Application
{
    private IServiceProvider? _serviceProvider;

    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _serviceProvider = CompositionRoot.BuildServiceProvider();
        _serviceProvider.GetRequiredService<MainWindow>().Show();
    }

    /// <inheritdoc />
    protected override void OnExit(ExitEventArgs e)
    {
        if (_serviceProvider is IDisposable disposable)
        {
            disposable.Dispose();
        }

        base.OnExit(e);
    }
}
