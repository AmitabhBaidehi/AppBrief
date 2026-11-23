using System.Reflection;
using NetArchTest.Rules;
using NUnit.Framework;

namespace AppBrief.Tests.Architecture;

[TestFixture]
public class DependencyRulesTests
{
    private static readonly Assembly ContractsAssembly = typeof(Contracts.Facts.EntityId).Assembly;
    private static readonly Assembly CoreAssembly = typeof(Core.Identity.ProductIdentity).Assembly;
    private static readonly Assembly SecurityAssembly = typeof(Security.Guards.CloudGuard).Assembly;
    private static readonly Assembly FactStoreAssembly = typeof(FactStore.Storage.SqliteFactStore).Assembly;
    private static readonly Assembly PipelineAssembly = typeof(Pipeline.Engine.PipelineEngine).Assembly;
    private static readonly Assembly ExtractorsCodeAssembly = typeof(Extractors.Code.Analyzers.CodeExtractorPlaceholder).Assembly;
    private static readonly Assembly ExtractorsDatabaseAssembly = typeof(Extractors.Database.Analyzers.DatabaseExtractorPlaceholder).Assembly;
    private static readonly Assembly DiagramsAssembly = typeof(Diagrams.Engine.DiagramLayoutPlaceholder).Assembly;
    private static readonly Assembly DocumentsAssembly = typeof(Documents.Exporters.DocumentExporterPlaceholder).Assembly;
    private static readonly Assembly AppAssembly = typeof(App.App).Assembly;

    [Test]
    public void Rule1_Contracts_ReferencesNoOtherProjects()
    {
        var referencedAssemblies = ContractsAssembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .Where(name => name != null && name.StartsWith("AppBrief", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.That(referencedAssemblies, Is.Empty, "Contracts must have 0 project references.");
    }

    [Test]
    public void Rule2_NonAppProjects_DoNotReferenceUiAssemblies()
    {
        var nonAppAssemblies = new[]
        {
            ContractsAssembly,
            CoreAssembly,
            SecurityAssembly,
            FactStoreAssembly,
            PipelineAssembly,
            ExtractorsCodeAssembly,
            ExtractorsDatabaseAssembly,
            DiagramsAssembly,
            DocumentsAssembly
        };

        var prohibitedUiNames = new[]
        {
            "PresentationFramework",
            "PresentationCore",
            "WindowsBase",
            "System.Windows",
            "Microsoft.Web.WebView2"
        };

        foreach (var assembly in nonAppAssemblies)
        {
            var referenced = assembly.GetReferencedAssemblies()
                .Select(a => a.Name ?? string.Empty);

            foreach (var prohibited in prohibitedUiNames)
            {
                Assert.That(referenced, Does.Not.Contain(prohibited),
                    $"{assembly.GetName().Name} must not reference UI assembly {prohibited}");
            }
        }
    }

    [Test]
    public void Rule3_Extractors_DoNotReferenceEachOtherOrInternalEngines()
    {
        var result = Types.InAssembly(ExtractorsCodeAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "AppBrief.Extractors.Database",
                "AppBrief.FactStore",
                "AppBrief.Pipeline",
                "AppBrief.Diagrams",
                "AppBrief.Documents")
            .GetResult();

        Assert.That(result.IsSuccessful, Is.True, "Extractors.Code must not depend on Extractors.Database, FactStore, Pipeline, Diagrams, or Documents");

        result = Types.InAssembly(ExtractorsDatabaseAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "AppBrief.Extractors.Code",
                "AppBrief.FactStore",
                "AppBrief.Pipeline",
                "AppBrief.Diagrams",
                "AppBrief.Documents")
            .GetResult();

        Assert.That(result.IsSuccessful, Is.True, "Extractors.Database must not depend on Extractors.Code, FactStore, Pipeline, Diagrams, or Documents");
    }

    [Test]
    public void Rule4_DiagramsAndDocuments_DoNotReferenceEachOtherOrExtractorsOrFactStoreOrPipelineDirectly()
    {
        var diagramsResult = Types.InAssembly(DiagramsAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "AppBrief.Documents",
                "AppBrief.Extractors.Code",
                "AppBrief.Extractors.Database",
                "AppBrief.FactStore",
                "AppBrief.Pipeline")
            .GetResult();

        Assert.That(diagramsResult.IsSuccessful, Is.True, "Diagrams must not reference Documents, Extractors, FactStore, or Pipeline directly.");

        var documentsResult = Types.InAssembly(DocumentsAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "AppBrief.Diagrams",
                "AppBrief.Extractors.Code",
                "AppBrief.Extractors.Database",
                "AppBrief.FactStore",
                "AppBrief.Pipeline")
            .GetResult();

        Assert.That(documentsResult.IsSuccessful, Is.True, "Documents must not reference Diagrams, Extractors, FactStore, or Pipeline directly.");
    }

    [Test]
    public void Rule5_App_IsOnlyNonTestProjectReferencingAllOthers_AndNoSrcProjectReferencesApp()
    {
        var srcAssemblies = new[]
        {
            ContractsAssembly,
            CoreAssembly,
            SecurityAssembly,
            FactStoreAssembly,
            PipelineAssembly,
            ExtractorsCodeAssembly,
            ExtractorsDatabaseAssembly,
            DiagramsAssembly,
            DocumentsAssembly
        };

        // Assert no src project references App
        foreach (var assembly in srcAssemblies)
        {
            var referenced = assembly.GetReferencedAssemblies()
                .Select(a => a.Name ?? string.Empty);

            Assert.That(referenced, Does.Not.Contain("AppBrief.App"),
                $"{assembly.GetName().Name} must not reference AppBrief.App.");
        }

        // Assert App references all required domain src assemblies
        var appReferenced = AppAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var assembly in srcAssemblies)
        {
            var expectedName = assembly.GetName().Name!;
            Assert.That(appReferenced, Does.Contain(expectedName),
                $"AppBrief.App must reference {expectedName} as the composition root.");
        }
    }

    [Test]
    public void Rule6_NonTestProjects_DoNotReferenceTestingFrameworks()
    {
        var productionAssemblies = new[]
        {
            ContractsAssembly,
            CoreAssembly,
            SecurityAssembly,
            FactStoreAssembly,
            PipelineAssembly,
            ExtractorsCodeAssembly,
            ExtractorsDatabaseAssembly,
            DiagramsAssembly,
            DocumentsAssembly,
            AppAssembly
        };

        foreach (var assembly in productionAssemblies)
        {
            var referenced = assembly.GetReferencedAssemblies()
                .Select(a => a.Name ?? string.Empty);

            Assert.That(referenced, Does.Not.Contain("nunit.framework"),
                $"{assembly.GetName().Name} must not reference NUnit.");
        }
    }

    [Test]
    public void Rule7_SvgAudit_DoesNotReferenceLayoutOrDiagramCheckerTypes()
    {
        // Locate AppBrief.Tests.Golden.dll from output directory or adjacent test directories
        var testDir = TestContext.CurrentContext.TestDirectory;
        var goldenPath = Path.Combine(testDir, "AppBrief.Tests.Golden.dll");
        if (!File.Exists(goldenPath))
        {
            var altPath = Path.Combine(testDir, "..", "..", "..", "..", "AppBrief.Tests.Golden", "bin", "Release", "net10.0", "AppBrief.Tests.Golden.dll");
            if (File.Exists(altPath)) goldenPath = altPath;
        }

        if (!File.Exists(goldenPath))
        {
            Assert.Inconclusive($"Could not locate AppBrief.Tests.Golden.dll at {goldenPath}");
            return;
        }

        var goldenAssembly = Assembly.LoadFrom(goldenPath);
        var auditTypes = goldenAssembly.GetTypes()
            .Where(t => t.Namespace != null && t.Namespace.Contains("SvgAudit", StringComparison.Ordinal))
            .ToList();

        Assert.That(auditTypes, Is.Not.Empty, "SvgAudit types must exist in AppBrief.Tests.Golden.");

        foreach (var type in auditTypes)
        {
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            foreach (var f in fields)
            {
                var fTypeName = f.FieldType.FullName ?? "";
                Assert.That(fTypeName, Does.Not.Contain("DiagramChecker"));
                Assert.That(fTypeName, Does.Not.Contain("DiagramScene"));
                Assert.That(fTypeName, Does.Not.Contain("ObstacleAwareRouter"));
                Assert.That(fTypeName, Does.Not.Contain("MsaglPlacementEngine"));
            }
        }
    }

    [Test]
    public void Rule8_FactStore_DependsOnlyOnContractsAndCore()
    {
        var result = Types.InAssembly(FactStoreAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "AppBrief.App",
                "AppBrief.Pipeline",
                "AppBrief.Extractors.Code",
                "AppBrief.Extractors.Database",
                "AppBrief.Diagrams",
                "AppBrief.Documents")
            .GetResult();

        Assert.That(result.IsSuccessful, Is.True, "FactStore may depend only on Contracts and Core, never on App, Pipeline, Extractors, Diagrams, or Documents.");
    }

    [Test]
    public void Rule9_Contracts_HasNoSqliteReference()
    {
        var referencedAssemblies = ContractsAssembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .Where(name => name != null && name.Contains("Sqlite", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.That(referencedAssemblies, Is.Empty, "Contracts must have 0 references to SQLite assemblies.");
    }

    [Test]
    public void Rule10_SqlClientAndScriptDom_OnlyReferencedByExtractorsDatabase()
    {
        var allAssemblies = new[]
        {
            ContractsAssembly,
            CoreAssembly,
            SecurityAssembly,
            FactStoreAssembly,
            PipelineAssembly,
            ExtractorsCodeAssembly,
            DiagramsAssembly,
            DocumentsAssembly,
            AppAssembly
        };

        var violatingAssemblies = allAssemblies
            .Where(asm => asm.GetReferencedAssemblies()
                .Any(r => r.Name != null && (
                    r.Name.StartsWith("Microsoft.Data.SqlClient", StringComparison.OrdinalIgnoreCase) ||
                    r.Name.StartsWith("Microsoft.SqlServer.TransactSql.ScriptDom", StringComparison.OrdinalIgnoreCase))))
            .Select(asm => asm.GetName().Name)
            .ToList();

        Assert.That(violatingAssemblies, Is.Empty,
            "Only AppBrief.Extractors.Database is permitted to reference Microsoft.Data.SqlClient or Microsoft.SqlServer.TransactSql.ScriptDom.");
    }

    [Test]
    public void Rule11_Roslyn_OnlyReferencedByExtractorsCode()
    {
        var allAssemblies = new[]
        {
            ContractsAssembly,
            CoreAssembly,
            SecurityAssembly,
            FactStoreAssembly,
            PipelineAssembly,
            ExtractorsDatabaseAssembly,
            DiagramsAssembly,
            DocumentsAssembly,
            AppAssembly
        };

        var violatingAssemblies = allAssemblies
            .Where(asm => asm.GetReferencedAssemblies()
                .Any(r => r.Name != null && r.Name.StartsWith("Microsoft.CodeAnalysis", StringComparison.OrdinalIgnoreCase)))
            .Select(asm => asm.GetName().Name)
            .ToList();

        Assert.That(violatingAssemblies, Is.Empty,
            "Only AppBrief.Extractors.Code is permitted to reference Microsoft.CodeAnalysis assemblies.");
    }
}
