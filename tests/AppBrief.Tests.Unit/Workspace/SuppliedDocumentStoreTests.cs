using System.Security.Cryptography;
using System.Text.Json;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Workspace;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Workspace;

/// <summary>
/// Supplied documents: accepted types, rejections, 15-file limit, copy semantics and persistence
/// (FR-INP-06, FR-INP-07).
/// </summary>
[TestFixture]
public sealed class SuppliedDocumentStoreTests
{
    private static readonly string[] AcceptedSamples = { "manual.md", "notes.txt", "spec.docx", "cases.xlsx", "deck.pptx", "scan.pdf", "flow.vsdx", "image.png", "photo.jpg" };
    private static readonly string[] ExpectedOrder = { "first.md", "second.md" };

    private string _root = null!;
    private string _workspace = null!;
    private string _sources = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "AppBrief_Store_" + Guid.NewGuid().ToString("N"));
        _workspace = Path.Combine(_root, "workspace");
        _sources = Path.Combine(_root, "sources");
        Directory.CreateDirectory(_workspace);
        Directory.CreateDirectory(_sources);
    }

    [TearDown]
    public void TearDown()
    {
        if (!Directory.Exists(_root))
        {
            return;
        }

        try
        {
            Directory.Delete(_root, true);
        }
        catch (IOException)
        {
            // A locked temporary file never fails the test result.
        }
        catch (UnauthorizedAccessException)
        {
            // Same as above.
        }
    }

    [Test]
    public async Task AcceptedTypes_AreStoredUnderTheInputsFolder()
    {
        var store = new SuppliedDocumentStore();
        var entries = new List<SuppliedDocumentEntry>();

        foreach (var name in AcceptedSamples)
        {
            var result = await store.AddAsync(_workspace, entries, CreateSource(name));
            Assert.That(result.IsAccepted, Is.True, $"{name} should be accepted: {result.Message}");
            entries.Add(result.Entry!);
        }

        Assert.That(entries.Count, Is.EqualTo(AcceptedSamples.Length));

        foreach (var entry in entries)
        {
            Assert.That(File.Exists(Path.Combine(_workspace, entry.StoredRelativePath)), Is.True);
            Assert.That(entry.StoredRelativePath, Does.StartWith(WorkspaceService.InputsDirName));
            Assert.That(entry.Type, Is.EqualTo(SuppliedDocumentType.Other));
        }
    }

    [Test]
    public async Task LegacyFormat_IsRejectedWithConversionHint()
    {
        var result = await new SuppliedDocumentStore().AddAsync(_workspace, Array.Empty<SuppliedDocumentEntry>(), CreateSource("old.doc"));

        Assert.That(result.IsAccepted, Is.False);
        Assert.That(result.Message, Is.EqualTo("Old format. Save it as .docx and add it again."));
    }

    [Test]
    public async Task UnsupportedType_IsRejectedWithAcceptedTypes()
    {
        var result = await new SuppliedDocumentStore().AddAsync(_workspace, Array.Empty<SuppliedDocumentEntry>(), CreateSource("tool.exe"));

        Assert.That(result.IsAccepted, Is.False);
        Assert.That(result.Message, Does.Contain("md, txt, docx, xlsx, pptx, pdf, vsdx, png or jpg"));
    }

    [Test]
    public async Task SixteenthFile_IsRejected()
    {
        var store = new SuppliedDocumentStore();
        var entries = new List<SuppliedDocumentEntry>();

        for (var index = 1; index <= SuppliedDocumentStore.MaxDocuments; index++)
        {
            var result = await store.AddAsync(_workspace, entries, CreateSource($"file-{index}.md"));
            entries.Add(result.Entry!);
        }

        var rejected = await store.AddAsync(_workspace, entries, CreateSource("file-16.md"));

        Assert.That(rejected.IsAccepted, Is.False);
        Assert.That(rejected.Message, Is.EqualTo("A project can hold up to 15 documents. Remove one before adding another."));
    }

    [Test]
    public async Task DuplicateNameAndSize_IsRejected()
    {
        var store = new SuppliedDocumentStore();
        var first = await store.AddAsync(_workspace, Array.Empty<SuppliedDocumentEntry>(), CreateSource("spec.docx", "same content"));
        var second = await store.AddAsync(_workspace, new[] { first.Entry! }, CreateSource("spec.docx", "same content"));

        Assert.That(second.IsAccepted, Is.False);
        Assert.That(second.Message, Is.EqualTo("Already added."));
    }

    [Test]
    public async Task SameNameDifferentSize_GetsDeterministicSuffix()
    {
        var store = new SuppliedDocumentStore();
        var first = await store.AddAsync(_workspace, Array.Empty<SuppliedDocumentEntry>(), CreateSource("spec.docx", "short"));
        var second = await store.AddAsync(_workspace, new[] { first.Entry! }, CreateSource("spec.docx", "a longer body"));

        Assert.That(second.IsAccepted, Is.True);
        Assert.That(second.Entry!.StoredRelativePath, Is.EqualTo(Path.Combine(WorkspaceService.InputsDirName, "spec (2).docx")));
        Assert.That(second.Entry.OriginalFileName, Is.EqualTo("spec.docx"));
    }

    [Test]
    public async Task Remove_DeletesOnlyTheCopy_AndTheOriginalIsUnchanged()
    {
        var path = CreateSource("manual.md", "original body");
        var before = Sha256(path);
        var store = new SuppliedDocumentStore();
        var added = await store.AddAsync(_workspace, Array.Empty<SuppliedDocumentEntry>(), path);

        var removed = store.Remove(_workspace, added.Entry!);

        Assert.That(removed, Is.True);
        Assert.That(File.Exists(Path.Combine(_workspace, added.Entry!.StoredRelativePath)), Is.False);
        Assert.That(File.Exists(path), Is.True);
        Assert.That(Sha256(path), Is.EqualTo(before));
    }

    [Test]
    public async Task List_RoundTripsThroughTheProjectFile()
    {
        var store = new SuppliedDocumentStore();
        var entries = new List<SuppliedDocumentEntry>();
        entries.Add((await store.AddAsync(_workspace, entries, CreateSource("first.md"))).Entry!);
        entries.Add((await store.AddAsync(_workspace, entries, CreateSource("second.md"))).Entry!);

        var service = new WorkspaceService();
        service.CreateWorkspace(_workspace, "Contoso", null, null);
        var project = service.ReadProjectFile(_workspace) with { SuppliedDocuments = entries };
        service.SaveProjectFile(_workspace, project);

        var reloaded = service.ReadProjectFile(_workspace).SuppliedDocuments;

        Assert.That(reloaded, Is.Not.Null);
        Assert.That(reloaded!.Select(item => item.OriginalFileName), Is.EqualTo(ExpectedOrder));
        Assert.That(reloaded.Select(item => item.Id), Is.EqualTo(entries.Select(item => item.Id)));
        Assert.That(reloaded.Select(item => item.Type), Is.EqualTo(entries.Select(item => item.Type)));
    }

    [Test]
    public void ProjectFileWithoutSuppliedDocuments_LoadsAsEmpty()
    {
        var path = Path.Combine(_workspace, WorkspaceService.ProjectFileName);
        File.WriteAllText(path, "{\"projectName\":\"Contoso\",\"formatVersion\":1}");

        using (var document = JsonDocument.Parse(File.ReadAllText(path)))
        {
            Assert.That(document.RootElement.TryGetProperty("suppliedDocuments", out _), Is.False);
        }

        var project = new WorkspaceService().ReadProjectFile(_workspace);

        Assert.That(project.SuppliedDocuments, Is.Null);
        Assert.That(project.FormatVersion, Is.EqualTo(WorkspaceService.SupportedFormatVersion));
    }

    private string CreateSource(string fileName, string content = "sample")
    {
        var path = Path.Combine(_sources, fileName);
        File.WriteAllText(path, content);
        return path;
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
