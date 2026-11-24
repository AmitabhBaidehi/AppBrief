using AppBrief.Core.Workspace;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Workspace;

/// <summary>
/// Supplied documents: 0 to 15 per project, accepted types, class detection, copies kept in the workspace
/// (FR-INP-06, FR-INP-07, FR-DOC-10).
/// </summary>
[TestFixture]
public sealed class SuppliedDocumentLibraryTests
{
    private string _root = null!;
    private string _workspace = null!;
    private string _sources = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "AppBrief_Supplied_" + Guid.NewGuid().ToString("N"));
        _workspace = Path.Combine(_root, "workspace");
        _sources = Path.Combine(_root, "sources");
        Directory.CreateDirectory(_workspace);
        Directory.CreateDirectory(_sources);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
        {
            try { Directory.Delete(_root, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [Test]
    public async Task Add_FifteenDocumentsSucceed_SixteenthIsRejected()
    {
        var library = new SuppliedDocumentLibrary();

        for (var i = 1; i <= SuppliedDocumentLibrary.MaxDocuments; i++)
        {
            var path = CreateSource($"requirement-{i}.md");
            await library.AddAsync(_workspace, path);
        }

        Assert.That(library.List(_workspace).Count, Is.EqualTo(SuppliedDocumentLibrary.MaxDocuments));

        var sixteenth = CreateSource("requirement-16.md");
        var ex = Assert.ThrowsAsync<InvalidOperationException>(async () => await library.AddAsync(_workspace, sixteenth));
        Assert.That(ex!.Message, Does.Contain("15"));
    }

    [Test]
    public void Add_RejectsUnsupportedType()
    {
        var library = new SuppliedDocumentLibrary();
        var path = CreateSource("tool.exe");

        var ex = Assert.ThrowsAsync<InvalidOperationException>(async () => await library.AddAsync(_workspace, path));
        Assert.That(ex!.Message, Does.Contain(".exe"));
        Assert.That(library.List(_workspace), Is.Empty);
    }

    [Test]
    public async Task Add_CopiesFileIntoWorkspace_AndPersistsAcrossInstances()
    {
        var path = CreateSource("OrderProcess.vsdx", "diagram");
        var library = new SuppliedDocumentLibrary();

        var added = await library.AddAsync(_workspace, path);

        Assert.That(added.Kind, Is.EqualTo(SuppliedDocumentKind.FlowDiagram));
        Assert.That(File.Exists(path), Is.True, "The source file must never be moved or deleted");
        Assert.That(File.Exists(Path.Combine(_workspace, SuppliedDocumentLibrary.FolderName, "OrderProcess.vsdx")), Is.True);

        var reloaded = new SuppliedDocumentLibrary().List(_workspace);
        Assert.That(reloaded.Count, Is.EqualTo(1));
        Assert.That(reloaded[0].FileName, Is.EqualTo("OrderProcess.vsdx"));
        Assert.That(reloaded[0].Kind, Is.EqualTo(SuppliedDocumentKind.FlowDiagram));
        Assert.That(reloaded[0].SizeBytes, Is.GreaterThan(0));
    }

    [Test]
    public async Task Add_RejectsDuplicateFileName()
    {
        var library = new SuppliedDocumentLibrary();
        await library.AddAsync(_workspace, CreateSource("SRS.docx"));

        var ex = Assert.ThrowsAsync<InvalidOperationException>(async () => await library.AddAsync(_workspace, CreateSource("SRS.docx")));
        Assert.That(ex!.Message, Does.Contain("already supplied"));
    }

    [Test]
    public async Task Remove_DeletesCopyAndManifestEntry()
    {
        var library = new SuppliedDocumentLibrary();
        await library.AddAsync(_workspace, CreateSource("LoginTests.xlsx"));

        library.Remove(_workspace, "LoginTests.xlsx");

        Assert.That(library.List(_workspace), Is.Empty);
        Assert.That(File.Exists(Path.Combine(_workspace, SuppliedDocumentLibrary.FolderName, "LoginTests.xlsx")), Is.False);
    }

    [TestCase("Login-TestCases.xlsx", SuppliedDocumentKind.TestCases)]
    [TestCase("OrderProcess.vsdx", SuppliedDocumentKind.FlowDiagram)]
    [TestCase("Architecture-notes.docx", SuppliedDocumentKind.DesignNote)]
    [TestCase("SRS-requirements.docx", SuppliedDocumentKind.RequirementDocument)]
    [TestCase("UserManual.pdf", SuppliedDocumentKind.RequirementDocument)]
    [TestCase("scan.png", SuppliedDocumentKind.FlowDiagram)]
    [TestCase("misc.pptx", SuppliedDocumentKind.DesignNote)]
    public void Classify_DetectsTheDocumentClass(string fileName, SuppliedDocumentKind expected)
    {
        Assert.That(SuppliedDocumentLibrary.Classify(fileName), Is.EqualTo(expected));
    }

    private string CreateSource(string fileName, string content = "sample")
    {
        var path = Path.Combine(_sources, fileName);
        File.WriteAllText(path, content);
        return path;
    }
}
