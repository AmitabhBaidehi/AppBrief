using System.IO;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Workspace;
using AppBrief.Core.Workspace;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Database.Connection;

namespace AppBrief.Tests.App;

/// <summary>
/// Test doubles and helpers for the desktop view models.
/// </summary>
internal sealed class TestHarness : IDisposable
{
    private readonly string _root;

    public TestHarness()
    {
        _root = Path.Combine(Path.GetTempPath(), "appbrief-ui-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        Workspace = new WorkspaceService();
        Preferences = new JsonUserPreferencesStore(Path.Combine(_root, "prefs"), Core.Identity.ProductIdentity.Instance);
        Inventory = new FakeInventory();
        Picker = new FakeFolderPicker();
        ViewModel = new InputsViewModel(Workspace, Picker, Preferences, Inventory, new SqlConnectionTester());
    }

    public string Root => _root;

    public WorkspaceService Workspace { get; }

    public JsonUserPreferencesStore Preferences { get; }

    public FakeInventory Inventory { get; }

    public FakeFolderPicker Picker { get; }

    public InputsViewModel ViewModel { get; }

    public string CreateFolder(string name)
    {
        var path = Path.Combine(_root, name);
        Directory.CreateDirectory(path);
        return path;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // Temporary test data; best effort cleanup.
        }
    }
}

internal sealed class FakeFolderPicker : IFolderPicker
{
    public string? Result { get; set; }

    public string? PickFolder(string title, string? initialDirectory)
    {
        _ = title;
        _ = initialDirectory;
        return Result;
    }
}

internal sealed class FakeInventory : ICodeInventoryService
{
    public SourceInventory Result { get; set; } = new(
        Array.Empty<string>(),
        Array.Empty<DiscoveredProject>(),
        Array.Empty<DiscoveredFile>(),
        Array.Empty<DiscoveredExclusion>(),
        0,
        0);

    public Exception? Failure { get; set; }

    public Task<SourceInventory> ScanAsync(string sourceRoot, IProgress<InventoryScanProgress>? progress, CancellationToken cancellationToken)
    {
        _ = sourceRoot;
        progress?.Report(new InventoryScanProgress("Reading"));
        cancellationToken.ThrowIfCancellationRequested();
        return Failure is null ? Task.FromResult(Result) : Task.FromException<SourceInventory>(Failure);
    }
}
