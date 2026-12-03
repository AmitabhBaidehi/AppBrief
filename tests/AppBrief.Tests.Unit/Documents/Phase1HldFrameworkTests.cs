using System.IO;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;
using AppBrief.Documents.Stages;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class Phase1HldFrameworkTests
{
    private static readonly string[] FourHeaders = ["H1", "H2", "H3", "H4"];

    [Test]
    public void FactReadFilter_DropsObjBinPackageTmp_BareFileSystem_BlankNames_AndDedupesWithCounts()
    {
        var raw = new[]
        {
            MakeFact(EntityType.Type, "A", "A", "src/obj/Debug/A.cs"),
            MakeFact(EntityType.Type, "B", "B", "src\\bin\\Release\\B.cs"),
            MakeFact(EntityType.Page, "P", "P", "Web/obj/PackageTmp/Default.aspx"),
            MakeFact(EntityType.Integration, "ITM:FileSystem:filePath", "FileSystem:filePath", "Web/Page.cs", 10),
            MakeFact(EntityType.Integration, "ITM:FileSystem:filePath2", "path", "Web/Page.cs", 11),
            MakeFact(EntityType.Type, "Blank", "", "src/Blank.cs"),
            MakeFact(EntityType.Integration, "ITM:Sql:1", "SqlCommand:SELECT", "Web/Page.cs", 20),
            MakeFact(EntityType.Integration, "ITM:Sql:2", "SqlCommand:SELECT", "Web/Page.cs", 35),
            MakeFact(EntityType.Integration, "ITM:FileSystem:real", "FileSystem:\"C:/uploads/doc.pdf\"", "Web/Upload.cs", 12)
        };

        var result = FactReadFilter.FilterAndDedupe(raw);

        Assert.That(result.Facts.Any(f => (f.Location.FilePath ?? "").Contains("obj", StringComparison.OrdinalIgnoreCase)), Is.False);
        Assert.That(result.Facts.Any(f => (f.Location.FilePath ?? "").Contains("bin", StringComparison.OrdinalIgnoreCase)), Is.False);
        Assert.That(result.Facts.Any(f => (f.Location.FilePath ?? "").Contains("PackageTmp", StringComparison.OrdinalIgnoreCase)), Is.False);
        Assert.That(result.Facts.Any(f => f.Name == "FileSystem:filePath"), Is.False);
        Assert.That(result.Facts.Any(f => string.IsNullOrWhiteSpace(f.Name)), Is.False);

        var sql = result.Facts.Single(f => f.Name == "SqlCommand:SELECT");
        Assert.That(result.CallSiteCountsByFactId[sql.Id.Value], Is.EqualTo(2));
        Assert.That(result.Facts.Any(f => f.Name.Contains("uploads", StringComparison.Ordinal)), Is.True);
    }

    [Test]
    public async Task HldBuildContext_CapsBodyTablesAt25Rows_AndExportsOverflowToCsvAndJson()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-Phase1Hld-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            await using var store = new SqliteFactStore(Path.Combine(root, "facts.db"));
            await store.InitializeAsync();
            var ctx = new HldBuildContext("Proj", null, Array.Empty<Fact>(), Array.Empty<Fact>(), new Dictionary<string, int>(), store, null);

            var rows = Enumerable.Range(1, 32)
                .Select(i => new TableRow(new[] { new TableCell($"R{i}"), new TableCell("K"), new TableCell("V"), new TableCell("Loc") }))
                .ToArray();

            var bodyTable = ctx.BuildCappedTable("Test Section", FourHeaders, rows, "Test Caption");
            Assert.That(bodyTable.Rows.Count, Is.EqualTo(25));
            Assert.That(ctx.AppendixOverflowTables.Count, Is.EqualTo(1));
            Assert.That(ctx.AppendixOverflowTables[0].FullTable.Rows.Count, Is.EqualTo(7));

            await ctx.ExportOverflowFilesAsync(root, "Proj-D04", CancellationToken.None);
            Assert.That(File.Exists(Path.Combine(root, "Proj-D04-overflow.csv")), Is.True);
            Assert.That(File.Exists(Path.Combine(root, "Proj-D04-overflow.json")), Is.True);
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    private static Fact MakeFact(EntityType type, string key, string name, string file, int line = 1) =>
        new(
            EntityIdGenerator.Compute(type, key),
            type,
            key,
            name,
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(file, line),
            "test",
            "1.0",
            "h");
}
