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
        var parsed = StartupArgumentsParser.Parse(e.Args);
        if (parsed.ProjectFolder is not null || parsed.SourceFolder is not null)
        {
            var inputs = _serviceProvider.GetRequiredService<ViewModels.InputsViewModel>();
            if (!string.IsNullOrWhiteSpace(parsed.ProjectFolder))
            {
                inputs.WorkspaceFolder = parsed.ProjectFolder;
                inputs.OpenProject();
            }
            if (!string.IsNullOrWhiteSpace(parsed.SourceFolder))
            {
                inputs.SourceRoot = parsed.SourceFolder;
            }
        }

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

/// <summary>Parsed command-line startup arguments (FR-INT-03).</summary>
public sealed record ParsedStartupArguments(string? ProjectFolder, string? SourceFolder);

/// <summary>Parses command-line arguments passed by ScanSharp or a shortcut (FR-INT-03).</summary>
public static class StartupArgumentsParser
{
    public static ParsedStartupArguments Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        string? project = null;
        string? source = null;

        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            if (string.Equals(arg, "--project", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Count)
            {
                project = args[++i];
            }
            else if (string.Equals(arg, "--source", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Count)
            {
                source = args[++i];
            }
            else if (!arg.StartsWith('-') && source is null && System.IO.Directory.Exists(arg))
            {
                source = arg;
            }
        }

        return new ParsedStartupArguments(project, source);
    }
}
