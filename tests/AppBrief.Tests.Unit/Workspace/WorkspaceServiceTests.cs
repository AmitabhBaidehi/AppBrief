using AppBrief.Contracts.Workspace;
using AppBrief.Core.Workspace;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public class WorkspaceServiceTests
{
    private string _tempDir = null!;

    [SetUp]
    public void SetUp()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "AppBrief_WorkspaceTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempDir))
        {
            try
            {
                Directory.Delete(_tempDir, recursive: true);
            }
            catch (IOException)
            {
                // Ignore cleanup error in test tear-down
            }
            catch (UnauthorizedAccessException)
            {
                // Ignore cleanup error in test tear-down
            }
        }
    }

    private static readonly string[] SampleInputPaths = [@"C:\src\Contoso", @"C:\db\schema.sql"];

    [Test]
    public void CreateWorkspace_CreatesStandardFolderLayoutAndProjectFile()
    {
        var service = new WorkspaceService();
        var workspaceDir = Path.Combine(_tempDir, "TestProject");

        var layout = service.CreateWorkspace(
            workspaceDir,
            projectName: "Contoso Legacy App",
            clientLabel: "Contoso Financial",
            inputPaths: SampleInputPaths);

        Assert.That(Directory.Exists(layout.RootDirectory), Is.True);
        Assert.That(Directory.Exists(layout.InputsDirectory), Is.True);
        Assert.That(Directory.Exists(layout.CacheDirectory), Is.True);
        Assert.That(Directory.Exists(layout.OutputsDirectory), Is.True);
        Assert.That(Directory.Exists(layout.LogsDirectory), Is.True);
        Assert.That(File.Exists(layout.ProjectFilePath), Is.True);
        Assert.That(layout.FactStorePath, Is.EqualTo(Path.Combine(workspaceDir, "facts.db")));

        var project = service.ReadProjectFile(workspaceDir);
        Assert.That(project.ProjectName, Is.EqualTo("Contoso Legacy App"));
        Assert.That(project.ClientLabel, Is.EqualTo("Contoso Financial"));
        Assert.That(project.FormatVersion, Is.EqualTo(WorkspaceService.SupportedFormatVersion));
        Assert.That(project.InputPaths, Has.Count.EqualTo(2));
    }

    [Test]
    public void OpenWorkspace_ThrowsActionableException_WhenFormatVersionIsNewer()
    {
        var service = new WorkspaceService();
        var workspaceDir = Path.Combine(_tempDir, "FutureProject");

        service.CreateWorkspace(workspaceDir, "Future App");

        // Manually overwrite project file with a newer format version
        var project = service.ReadProjectFile(workspaceDir);
        var futureProject = project with { FormatVersion = WorkspaceService.SupportedFormatVersion + 1 };
        service.SaveProjectFile(workspaceDir, futureProject);

        var ex = Assert.Throws<InvalidOperationException>(() => service.OpenWorkspace(workspaceDir));
        Assert.That(ex!.Message, Does.Contain("newer than supported format version"));
        Assert.That(ex.Message, Does.Contain("What happened:"));
        Assert.That(ex.Message, Does.Contain("What to do:"));
    }

    [Test]
    public void OpenWorkspace_ThrowsActionableException_WhenProjectFileMissing()
    {
        var service = new WorkspaceService();
        var emptyFolder = Path.Combine(_tempDir, "EmptyFolder");
        Directory.CreateDirectory(emptyFolder);

        var ex = Assert.Throws<FileNotFoundException>(() => service.OpenWorkspace(emptyFolder));
        Assert.That(ex!.Message, Does.Contain("What happened:"));
        Assert.That(ex.Message, Does.Contain("What to do:"));
    }
}
