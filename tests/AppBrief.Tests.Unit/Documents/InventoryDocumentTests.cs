using System.Text;
using System.Text.Json;
using AppBrief.Contracts.Documents;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Documents.Exporters;
using AppBrief.Documents.Generators;
using AppBrief.Documents.Model;
using AppBrief.Documents.Validation;
using AppBrief.Documents.Writers;
using AppBrief.Extractors.Code.Stage;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

/// <summary>
/// Document 1 (Inventory and Technology Stack) generator, determinism and export wiring tests (FR-GEN-03,
/// FR-GEN-04, FR-GEN-10, FR-QG-04, FR-QG-10, FR-EXP-03, FR-EXP-05).
/// Counts are asserted against inventory facts read from the Fact Store and the fixture oracle, never typed constants.
/// </summary>
[TestFixture]
public sealed class InventoryDocumentTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 11, 23, 10, 0, 0, TimeSpan.Zero);

    private string _tempDir = null!;

    [SetUp]
    public void SetUp()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "AppBrief_Doc1_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [TestCase("golden-webforms")]
    [TestCase("golden-mvc-core")]
    public async Task Generator_ProjectsFilesAndLines_EqualInventoryFactsAndOracle(string fixture)
    {
        await using var env = await DocumentEnvironment.CreateAsync(_tempDir, fixture);
        var doc = await env.GenerateAsync();

        var projectNames = await env.ReadProjectNamesAsync();
        var fileFacts = await env.ReadFileFactsAsync();

        Assert.That(projectNames.Count, Is.EqualTo(env.OracleProjectCount), "Project facts must match the fixture oracle");
        Assert.That(fileFacts.Count, Is.EqualTo(env.OracleFileCount), "File facts must match the fixture oracle");

        var projectsTable = FindTable(doc, "1. Projects");
        Assert.That(projectsTable.Rows.Count, Is.EqualTo(projectNames.Count));
        Assert.That(
            projectsTable.Rows.Select(r => r.Cells[0].Text).ToList(),
            Is.EqualTo(projectNames.OrderBy(n => n, StringComparer.Ordinal).ToList()));

        var expectedPerProject = fileFacts
            .GroupBy(f => f.ProjectName, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => (
                Project: g.Key,
                Files: g.Count().ToString(System.Globalization.CultureInfo.InvariantCulture),
                Lines: g.Sum(f => f.LineCount).ToString(System.Globalization.CultureInfo.InvariantCulture),
                Designers: g.Count(f => f.IsDesignerFile).ToString(System.Globalization.CultureInfo.InvariantCulture)))
            .ToList();

        var filesTable = FindTable(doc, "2. Files and lines of code by project");
        var actualPerProject = filesTable.Rows
            .Select(r => (Project: r.Cells[0].Text, Files: r.Cells[1].Text, Lines: r.Cells[2].Text, Designers: r.Cells[3].Text))
            .ToList();

        Assert.That(actualPerProject, Is.EqualTo(expectedPerProject));

        var totalLines = fileFacts.Sum(f => f.LineCount);
        var fileSection = FindSection(doc, "2. Files and lines of code by project");
        var totalStatement = fileSection.Elements
            .OfType<ParagraphElement>()
            .Any(p => p.Text.Contains($"{totalLines} lines of code", StringComparison.Ordinal));

        Assert.That(totalStatement, Is.True, "The stated LOC total must equal the sum of inventory line counts");
    }

    [Test]
    public async Task Template_DeclaresQueriesDeterminismAndSchema_AndMatchesGeneratedSections_FR_GEN_03()
    {
        await using var env = await DocumentEnvironment.CreateAsync(_tempDir, "golden-mvc-core");
        var doc = await env.GenerateAsync();

        Assert.That(InventoryDocumentTemplate.Sections, Is.Not.Empty);
        foreach (var template in InventoryDocumentTemplate.Sections)
        {
            Assert.That(template.Title, Is.Not.Empty);
            Assert.That(template.Queries, Is.Not.Empty, $"Section '{template.SectionId}' must declare its fact queries");
            Assert.That(template.IsDeterministic, Is.True, $"Section '{template.SectionId}' is AI-written; Phase 1 emits deterministic sections only");
            Assert.That(Enum.IsDefined(template.OutputSchema), Is.True, $"Section '{template.SectionId}' must declare its output schema");
        }

        Assert.That(
            doc.Sections.Select(s => s.Title).ToList(),
            Is.EqualTo(InventoryDocumentTemplate.Sections.Select(s => s.Title).ToList()));
    }

    [Test]
    public async Task Generator_TwoConsecutiveGenerations_ProduceByteIdenticalMarkdown()
    {
        await using var env = await DocumentEnvironment.CreateAsync(_tempDir, "golden-webforms");

        var first = await RenderMarkdownAsync(await env.GenerateAsync());
        var second = await RenderMarkdownAsync(await env.GenerateAsync());

        Assert.That(first, Is.EqualTo(second));
    }

    [Test]
    public async Task Generator_Markdown_IsUtf8WithoutBom()
    {
        await using var env = await DocumentEnvironment.CreateAsync(_tempDir, "golden-webforms");
        var bytes = await RenderMarkdownAsync(await env.GenerateAsync());

        Assert.That(bytes.Length, Is.GreaterThan(10));
        Assert.That(bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, Is.False, "Markdown must not carry a UTF-8 BOM");

        var text = Encoding.UTF8.GetString(bytes);
        Assert.That(text, Does.StartWith("# Inventory and Technology Stack"));
        Assert.That(text, Does.Contain("## 2. Files and lines of code by project"));
        Assert.That(text, Does.Contain("| Project | Files | Lines of code | Designer-generated files |"));
    }

    [Test]
    public async Task Generator_Docx_ValidatesWithZeroSchemaErrors_FR_EXP_03()
    {
        await using var env = await DocumentEnvironment.CreateAsync(_tempDir, "golden-mvc-core");
        var doc = await env.GenerateAsync();

        using var ms = new MemoryStream();
        DocxDocumentWriter.Write(doc, ms);
        ms.Position = 0;

        var result = DocxValidator.Validate(ms);

        Assert.That(result.SchemaErrorCount, Is.EqualTo(0), $"OpenXmlValidator errors: {string.Join("; ", result.SchemaErrors)}");
        Assert.That(result.HasMainDocumentPart, Is.True);
        Assert.That(result.HasHeaderPart, Is.True);
        Assert.That(result.HasFooterPart, Is.True);
        Assert.That(result.IsValid, Is.True);
    }

    [Test]
    public async Task Generator_MethodAndLimitationsIsLast_AndEveryStatementCarriesConfidenceLabel_FR_QG_04_FR_QG_10()
    {
        await using var env = await DocumentEnvironment.CreateAsync(_tempDir, "golden-webforms");
        var doc = await env.GenerateAsync();

        Assert.That(doc.Sections[^1].Title, Is.EqualTo("8. Method and limitations"));

        var labelled = 0;
        foreach (var section in doc.Sections)
        {
            foreach (var paragraph in section.Elements.OfType<ParagraphElement>())
            {
                Assert.That(paragraph.Confidence, Is.Not.EqualTo(DocumentElementConfidence.None), $"Unlabelled statement in '{section.Title}'");
                labelled++;
            }

            foreach (var table in section.Elements.OfType<TableElement>())
            {
                Assert.That(table.Confidence, Is.Not.EqualTo(DocumentElementConfidence.None), $"Unlabelled table in '{section.Title}'");
                labelled++;
            }
        }

        Assert.That(labelled, Is.GreaterThan(0));

        var notDetermined = doc.Sections
            .SelectMany(s => s.Elements.OfType<TableElement>())
            .Single(t => t.Caption == "Categories That Could Not Be Determined");
        var names = notDetermined.Rows.Select(r => r.Cells[0].Text).ToList();
        Assert.That(names, Does.Contain("Build and deployment artefacts"));
        Assert.That(notDetermined.Confidence, Is.EqualTo(DocumentElementConfidence.Skipped));

        var projectNames = await env.ReadProjectNamesAsync();
        var inputs = doc.Sections
            .SelectMany(s => s.Elements.OfType<TableElement>())
            .Single(t => t.Caption == "Inputs Used by This Export");
        Assert.That(
            inputs.Rows.Single(r => r.Cells[0].Text == "Project facts").Cells[2].Text,
            Is.EqualTo(projectNames.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    [TestCase(ExportFormat.Markdown)]
    [TestCase(ExportFormat.Docx)]
    public async Task StandardDocumentExporter_Document1_UsesProjectIdentityFromProjectMetadata(ExportFormat format)
    {
        await using var env = await DocumentEnvironment.CreateAsync(_tempDir, "golden-mvc-core");
        var output = Path.Combine(_tempDir, "export-1");

        var exporter = new StandardDocumentExporter(format, env.FactStore, env.CoverageLedger, new FixedTimeProvider(FixedNow));
        await exporter.ExportAsync(1, new ExportOptions(output, format));

        var files = Directory.GetFiles(output);
        Assert.That(files.Length, Is.EqualTo(1));

        var projectNames = await env.ReadProjectNamesAsync();
        var expectedProject = projectNames.OrderBy(n => n, StringComparer.Ordinal).First();
        Assert.That(Path.GetFileName(files[0]), Does.StartWith(expectedProject + "-"));

        if (format == ExportFormat.Markdown)
        {
            var text = await File.ReadAllTextAsync(files[0]);
            Assert.That(text, Does.StartWith("# Inventory and Technology Stack"));
            Assert.That(text, Does.Contain($"| **Project** | {expectedProject} |"));
        }
    }

    [Test]
    public async Task StandardDocumentExporter_Document2_UsesSuppliedDatabaseAndProjectMetadata()
    {
        await using var env = await DocumentEnvironment.CreateAsync(_tempDir, "golden-mvc-core");
        var output = Path.Combine(_tempDir, "export-2");

        var exporter = new StandardDocumentExporter(ExportFormat.Markdown, env.FactStore, env.CoverageLedger, new FixedTimeProvider(FixedNow));
        await exporter.ExportAsync(2, new ExportOptions(output, ExportFormat.Markdown, DatabaseName: "GoldenShopDb"));

        var files = Directory.GetFiles(output);
        Assert.That(files.Length, Is.EqualTo(1));

        var text = await File.ReadAllTextAsync(files[0]);
        Assert.That(text, Does.StartWith("# Database Documentation"));
        Assert.That(text, Does.Contain("GoldenShopDb"));
        Assert.That(text, Does.Not.Contain("AppBrief Enterprise"));
        Assert.That(text, Does.Not.Contain("EnterpriseDb"));
    }

    [Test]
    public async Task StandardDocumentExporter_UnsupportedDocumentId_Throws()
    {
        await using var env = await DocumentEnvironment.CreateAsync(_tempDir, "golden-mvc-core");
        var exporter = new StandardDocumentExporter(ExportFormat.Markdown, env.FactStore);

        Assert.ThrowsAsync<NotSupportedException>(async () =>
            await exporter.ExportAsync(3, new ExportOptions(Path.Combine(_tempDir, "export-3"), ExportFormat.Markdown, DatabaseName: "Db")));
    }

    private static DocumentSection FindSection(DocumentModel doc, string title)
    {
        return doc.Sections.Single(s => s.Title == title);
    }

    private static TableElement FindTable(DocumentModel doc, string sectionTitle)
    {
        return FindSection(doc, sectionTitle).Elements.OfType<TableElement>().Single();
    }

    private static async Task<byte[]> RenderMarkdownAsync(DocumentModel doc)
    {
        using var ms = new MemoryStream();
        await MarkdownDocumentWriter.WriteAsync(doc, ms);
        return ms.ToArray();
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;
    }

    private sealed class TestProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
    }

    private sealed class DocumentEnvironment : IAsyncDisposable
    {
        private readonly string _fixtureDir;

        private DocumentEnvironment(
            string fixtureDir,
            SqliteFactStore factStore,
            SqliteCoverageLedger coverageLedger,
            int oracleProjectCount,
            int oracleFileCount)
        {
            _fixtureDir = fixtureDir;
            FactStore = factStore;
            CoverageLedger = coverageLedger;
            OracleProjectCount = oracleProjectCount;
            OracleFileCount = oracleFileCount;
        }

        public SqliteFactStore FactStore { get; }

        public SqliteCoverageLedger CoverageLedger { get; }

        public int OracleProjectCount { get; }

        public int OracleFileCount { get; }

        public static async Task<DocumentEnvironment> CreateAsync(string tempDir, string fixtureName)
        {
            var repoRoot = FindRepoRoot();
            var fixtureDir = Path.Combine(repoRoot, "tests", "fixtures", fixtureName);
            var storePath = Path.Combine(tempDir, fixtureName + "-facts.db");
            var coveragePath = Path.Combine(tempDir, fixtureName + "-coverage.db");

            var store = new SqliteFactStore(storePath);
            await store.InitializeAsync();
            var ledger = new SqliteCoverageLedger(coveragePath);
            await ledger.InitializeAsync();

            using (var oracle = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(fixtureDir, "expected-facts.json"))))
            {
                var projectCount = oracle.RootElement.GetProperty("projects").GetArrayLength();
                // The source inventory admits C# source files only; markup files are extracted by the markup stage.
                var fileCount = oracle.RootElement.GetProperty("files").EnumerateArray()
                    .Count(f => f.GetProperty("path").GetString()!.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));

                var inventory = new CodeInventoryStage(store, ledger, fixtureDir);
                var status = await inventory.ExecuteAsync(new TestProgressReporter());
                Assert.That(status, Is.EqualTo(WorkStatus.Done));

                return new DocumentEnvironment(fixtureDir, store, ledger, projectCount, fileCount);
            }
        }

        public Task<DocumentModel> GenerateAsync()
        {
            var generator = new InventoryAndTechnologyStackGenerator(FactStore, new FixedTimeProvider(FixedNow));
            return generator.BuildDocumentAsync("Fixture Project", "1.0");
        }

        public async Task<List<string>> ReadProjectNamesAsync()
        {
            var names = new List<string>();
            await foreach (var fact in FactStore.QueryByTypeAsync(EntityType.Project))
            {
                names.Add(fact.Name);
            }

            names.Sort(StringComparer.Ordinal);
            return names;
        }

        public async Task<List<(string ProjectName, int LineCount, bool IsDesignerFile)>> ReadFileFactsAsync()
        {
            var files = new List<(string ProjectName, int LineCount, bool IsDesignerFile)>();
            await foreach (var fact in FactStore.QueryByTypeAsync(EntityType.Document))
            {
                if (string.IsNullOrWhiteSpace(fact.DisplayDataJson))
                {
                    continue;
                }

                using var json = JsonDocument.Parse(fact.DisplayDataJson);
                var root = json.RootElement;
                files.Add((
                    root.TryGetProperty("ProjectName", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString()! : string.Empty,
                    root.TryGetProperty("LineCount", out var l) && l.TryGetInt32(out var lines) ? lines : 0,
                    root.TryGetProperty("IsDesignerFile", out var d) && (d.ValueKind is JsonValueKind.True or JsonValueKind.False) && d.GetBoolean()));
            }

            return files;
        }

        public async ValueTask DisposeAsync()
        {
            await CoverageLedger.DisposeAsync();
            FactStore.Dispose();
        }

        private static string FindRepoRoot()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "AppBrief.slnx")))
                {
                    return dir.FullName;
                }
                dir = dir.Parent;
            }

            throw new DirectoryNotFoundException("Repository root (AppBrief.slnx) not found from the test directory.");
        }
    }
}
