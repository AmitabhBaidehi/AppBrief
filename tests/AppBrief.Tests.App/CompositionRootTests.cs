using System.IO;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Configuration;
using AppBrief.Contracts.Workspace;
using AppBrief.Extractors.Database.Connection;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public class CompositionRootTests
{
    private static readonly string[] ExpectedAssemblies =
    {
        "AppBrief.Diagrams",
        "AppBrief.Documents",
        "AppBrief.Extractors.Code",
        "AppBrief.Extractors.Database",
        "AppBrief.FactStore",
        "AppBrief.Pipeline",
        "AppBrief.Security"
    };

    [Test]
    public void CompositionRoot_ResolvesEveryServiceWithoutCreatingAWindow()
    {
        var preferences = Path.Combine(Path.GetTempPath(), "appbrief-smoke-" + Guid.NewGuid().ToString("N"));

        try
        {
            using var provider = CompositionRoot.BuildServiceProvider(preferences);

            Assert.Multiple(() =>
            {
                Assert.That(provider.GetRequiredService<IProductIdentity>().Name, Is.Not.Empty);
                Assert.That(provider.GetRequiredService<IWorkspaceService>(), Is.Not.Null);
                Assert.That(provider.GetRequiredService<SqlConnectionTester>(), Is.Not.Null);
                Assert.That(provider.GetRequiredService<IFolderPicker>(), Is.Not.Null);
                Assert.That(provider.GetRequiredService<IUserPreferencesStore>(), Is.Not.Null);
                Assert.That(provider.GetRequiredService<ICodeInventoryService>(), Is.Not.Null);
                Assert.That(provider.GetRequiredService<InputsViewModel>(), Is.Not.Null);
                Assert.That(provider.GetRequiredService<AnalysisPlanViewModel>(), Is.Not.Null);
                Assert.That(provider.GetRequiredService<MainShellViewModel>(), Is.Not.Null);
            });

            var shell = provider.GetRequiredService<MainShellViewModel>();
            Assert.That(shell.CurrentContent, Is.InstanceOf<InputsViewModel>());
            Assert.That(shell.ProductName, Is.EqualTo(provider.GetRequiredService<IProductIdentity>().Name));
        }
        finally
        {
            if (Directory.Exists(preferences))
            {
                Directory.Delete(preferences, recursive: true);
            }
        }
    }

    [Test]
    public void DomainAnchors_CoverEveryDomainAssembly()
    {
        var assemblies = CompositionRoot.DomainAnchors
            .Select(type => type.Assembly.GetName().Name)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        Assert.That(assemblies, Is.EqualTo(ExpectedAssemblies));
    }
}
