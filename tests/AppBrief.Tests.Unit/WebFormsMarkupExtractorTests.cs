using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Core.Security;
using AppBrief.Extractors.Code.Models;
using AppBrief.Extractors.Code.Parsing;
using AppBrief.Extractors.Code.Stage;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public class WebFormsMarkupExtractorTests
{
    private string _repoRoot = null!;
    private string _fixtureDir = null!;

    [OneTimeSetUp]
    public void Setup()
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var dir = new DirectoryInfo(testDir);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
            {
                _repoRoot = dir.FullName;
                break;
            }
            dir = dir.Parent;
        }

        Assert.That(_repoRoot, Is.Not.Null, "Repository root must be discoverable.");
        _fixtureDir = Path.Combine(_repoRoot, "tests", "fixtures", "golden-webforms");
        Assert.That(Directory.Exists(_fixtureDir), Is.True, $"Fixture directory must exist at {_fixtureDir}");
    }

    [Test]
    public void Debug_TestAboutAndAdminEvents()
    {
        var aboutPath = Path.Combine(_fixtureDir, "GoldenShop.Web", "About.aspx");
        var aboutRes = WebFormsMarkupScanner.ParseFile(aboutPath, "GoldenShop.Web/About.aspx", "GoldenShop.Web");
        TestContext.Out.WriteLine($"About Events ({aboutRes.EventBindings.Count}): {string.Join(", ", aboutRes.EventBindings.Select(e => $"{e.ControlId}:{e.EventName}={e.HandlerMethodName}"))}");
        Assert.That(aboutRes.EventBindings.Any(e => e.HandlerMethodName == "NonExistingMethod_Click"), Is.True);

        var adminPath = Path.Combine(_fixtureDir, "GoldenShop.Web", "AdminDashboard.aspx");
        var adminRes = WebFormsMarkupScanner.ParseFile(adminPath, "GoldenShop.Web/AdminDashboard.aspx", "GoldenShop.Web");
        TestContext.Out.WriteLine($"Admin Events ({adminRes.EventBindings.Count}): {string.Join(", ", adminRes.EventBindings.Select(e => $"{e.ControlId}:{e.EventName}={e.HandlerMethodName}"))}");
        Assert.That(adminRes.EventBindings.Any(e => e.HandlerMethodName == "NonExistingAdminSync_Click"), Is.True);
    }

    [Test]
    public void ParseFile_DirectivesSnippet_ExtractsAttributesAccurately()
    {
        const string snippet = @"<%@ Page Title=""Home"" Language=""C#"" AutoEventWireup=""true"" CodeBehind=""Default.aspx.cs"" Inherits=""GoldenShop.Web.Pages.DefaultPage"" MasterPageFile=""~/Site.Master"" %>
<%@ Register TagPrefix=""uc"" TagName=""Header"" Src=""~/Header.ascx"" %>";

        var result = WebFormsMarkupScanner.ParseFile("dummy.aspx", "GoldenShop.Web/Default.aspx", "GoldenShop.Web", snippet);

        Assert.That(result.Directives.Count, Is.EqualTo(2));
        Assert.That(result.Directives[0].DirectiveType, Is.EqualTo("Page"));
        Assert.That(result.Directives[0].Attributes["Title"], Is.EqualTo("Home"));
        Assert.That(result.Directives[0].Attributes["Language"], Is.EqualTo("C#"));
        Assert.That(result.Directives[0].Attributes["CodeBehind"], Is.EqualTo("Default.aspx.cs"));
        Assert.That(result.Directives[0].Attributes["Inherits"], Is.EqualTo("GoldenShop.Web.Pages.DefaultPage"));
        Assert.That(result.Directives[0].Attributes["MasterPageFile"], Is.EqualTo("~/Site.Master"));

        Assert.That(result.Directives[1].DirectiveType, Is.EqualTo("Register"));
        Assert.That(result.Directives[1].Attributes["TagPrefix"], Is.EqualTo("uc"));
        Assert.That(result.Directives[1].Attributes["TagName"], Is.EqualTo("Header"));
        Assert.That(result.Directives[1].Attributes["Src"], Is.EqualTo("~/Header.ascx"));
    }

    [Test]
    public void ParseFile_NestedControlsAndEventBindings_BuildsHierarchy()
    {
        const string snippet = @"<%@ Page Title=""Catalog"" Language=""C#"" %>
<asp:Content ID=""MainContent"" runat=""server"">
    <asp:Panel ID=""FilterPanel"" runat=""server"">
        <asp:DropDownList ID=""CategoryList"" runat=""server"" OnSelectedIndexChanged=""Category_Changed"" />
        <asp:Button ID=""ApplyBtn"" runat=""server"" Text=""Apply"" OnClick=""Apply_Click"" />
    </asp:Panel>
</asp:Content>";

        var result = WebFormsMarkupScanner.ParseFile("dummy.aspx", "GoldenShop.Web/Catalog.aspx", "GoldenShop.Web", snippet);

        Assert.That(result.Controls.Count, Is.EqualTo(4));
        var content = result.Controls.First(c => c.ControlId == "MainContent");
        Assert.That(content.ParentControlId, Is.Null);

        var panel = result.Controls.First(c => c.ControlId == "FilterPanel");
        Assert.That(panel.ParentControlId, Is.EqualTo("MainContent"));

        var ddl = result.Controls.First(c => c.ControlId == "CategoryList");
        Assert.That(ddl.ParentControlId, Is.EqualTo("FilterPanel"));

        var btn = result.Controls.First(c => c.ControlId == "ApplyBtn");
        Assert.That(btn.ParentControlId, Is.EqualTo("FilterPanel"));

        Assert.That(result.EventBindings.Count, Is.EqualTo(2));
        Assert.That(result.EventBindings.Any(e => e.ControlId == "CategoryList" && e.EventName == "OnSelectedIndexChanged" && e.HandlerMethodName == "Category_Changed"), Is.True);
        Assert.That(result.EventBindings.Any(e => e.ControlId == "ApplyBtn" && e.EventName == "OnClick" && e.HandlerMethodName == "Apply_Click"), Is.True);
    }

    [Test]
    public void ParseFile_TolerantAgainstUnclosedTag_BuildsTreeGracefully()
    {
        const string snippet = @"<%@ Page Title=""Admin"" Language=""C#"" %>
<asp:Content ID=""AdminContent"" runat=""server"">
    <asp:Panel ID=""UnclosedPanel"" runat=""server"">
        <asp:Label ID=""InnerLabel"" runat=""server"" Text=""Test"" />
</asp:Content>";

        var result = WebFormsMarkupScanner.ParseFile("dummy.aspx", "GoldenShop.Web/AdminDashboard.aspx", "GoldenShop.Web", snippet);

        Assert.That(result.Controls.Count, Is.EqualTo(3));
        Assert.That(result.Controls.Any(c => c.ControlId == "InnerLabel" && c.ParentControlId == "UnclosedPanel"), Is.True);
        Assert.That(result.EdgeCases.Any(e => e.EdgeCaseType == "UnclosedTag"), Is.True);
    }

    [Test]
    public void ParseFile_DataBindingsAndExpressionBuilders_Extracted()
    {
        const string snippet = @"<%@ Page Title=""Bindings"" Language=""C#"" %>
<asp:Content ID=""MainContent"" runat=""server"">
    <asp:Label ID=""EnvLabel"" runat=""server"" Text=""<%$ AppSettings:EnvironmentName %>"" />
    <asp:Label ID=""EvalLabel"" runat=""server"" Text='<%# Eval(""Price"") %>' />
    <asp:Label ID=""BindLabel"" runat=""server"" Text='<%# Bind(""Sku"") %>' />
    <p>Time: <%= DateTime.UtcNow.ToString(""yyyy-MM-dd"") %></p>
</asp:Content>";

        var result = WebFormsMarkupScanner.ParseFile("dummy.aspx", "GoldenShop.Web/Test.aspx", "GoldenShop.Web", snippet);

        Assert.That(result.ExpressionBuilders.Count, Is.EqualTo(1));
        Assert.That(result.ExpressionBuilders[0].BuilderType, Is.EqualTo("AppSettings"));
        Assert.That(result.ExpressionBuilders[0].ExpressionKey, Is.EqualTo("EnvironmentName"));

        Assert.That(result.DataBindings.Count, Is.EqualTo(3));
        Assert.That(result.DataBindings.Any(d => d.BindingKind == "Eval" && d.TargetProperty == "Price"), Is.True);
        Assert.That(result.DataBindings.Any(d => d.BindingKind == "Bind" && d.TargetProperty == "Sku"), Is.True);
        Assert.That(result.DataBindings.Any(d => d.BindingKind == "OutputBlock"), Is.True);
    }

    [Test]
    public void ParseFile_PlantedSecretInMarkupAttribute_IsMasked()
    {
        const string snippet = @"<%@ Page Title=""Checkout"" Language=""C#"" %>
<asp:Content ID=""MainContent"" runat=""server"">
    <asp:TextBox ID=""TokenBox"" runat=""server"" Text=""FAKE_KEY_98765_WEB_SECRET"" />
</asp:Content>";

        var result = WebFormsMarkupScanner.ParseFile("dummy.aspx", "GoldenShop.Web/Checkout.aspx", "GoldenShop.Web", snippet);

        var box = result.Controls.First(c => c.ControlId == "TokenBox");
        Assert.That(box.Attributes["Text"], Does.Not.Contain("FAKE_KEY_98765_WEB_SECRET"));
        Assert.That(box.Attributes["Text"], Does.Contain("***MASKED***"));
    }

    [Test]
    public void ParseSiteMap_SiteMapDefensiveParser_ExtractsValidLinks()
    {
        var sitemapPath = Path.Combine(_fixtureDir, "GoldenShop.Web", "Site.sitemap");
        Assert.That(File.Exists(sitemapPath), Is.True);

        var links = WebFormsMarkupScanner.ParseSiteMap(sitemapPath, "GoldenShop.Web/Site.sitemap");

        Assert.That(links.Count, Is.EqualTo(4));
        Assert.That(links.Any(l => l.TargetAddress == "~/Default.aspx"), Is.True);
        Assert.That(links.Any(l => l.TargetAddress == "~/Catalog.aspx"), Is.True);
        Assert.That(links.Any(l => l.TargetAddress == "~/About.aspx"), Is.True);
        Assert.That(links.Any(l => l.TargetAddress == "~/Contact.aspx"), Is.True);
    }

    [Test]
    public async Task AT_01_GoldenWebForms_CompleteVerification()
    {
        var factsPath = Path.Combine(_fixtureDir, "expected-facts.json");
        var factsJson = await File.ReadAllTextAsync(factsPath);
        using var factsDoc = JsonDocument.Parse(factsJson);
        var root = factsDoc.RootElement;

        // 1. Run inventory stage
        using var store = CreateTestFactStore();
        await using var ledger = CreateTestCoverageLedger();

        var invStage = new CodeInventoryStage(store, ledger, _fixtureDir);
        var invStatus = await invStage.ExecuteAsync(new TestProgressReporter());
        Assert.That(invStatus, Is.EqualTo(WorkStatus.Done));

        // 2. Run C# extractor stage
        var csharpStage = new CSharpExtractorStage(store, ledger, _fixtureDir);
        var csharpUnits = await csharpStage.GetWorkUnitsAsync();
        foreach (var u in csharpUnits)
        {
            var res = await csharpStage.ExecuteUnitAsync(u, new TestProgressReporter());
            Assert.That(res.Status, Is.EqualTo(WorkStatus.Done));
        }

        // 3. Run WebForms markup extractor stage
        var markupStage = new WebFormsMarkupStage(store, ledger, _fixtureDir);
        var markupUnits = await markupStage.GetWorkUnitsAsync();
        foreach (var u in markupUnits)
        {
            var res = await markupStage.ExecuteUnitAsync(u, new TestProgressReporter());
            Assert.That(res.Status, Is.EqualTo(WorkStatus.Done));
        }

        // 4. Assert all facts from store match expected counts exactly
        var projects = new List<Fact>();
        await foreach (var p in store.QueryByTypeAsync(EntityType.Project)) projects.Add(p);
        Assert.That(projects.Count, Is.EqualTo(4), "Must have 4 projects.");

        var files = new List<Fact>();
        await foreach (var f in store.QueryByTypeAsync(EntityType.Document)) files.Add(f);
        Assert.That(files.Count, Is.EqualTo(67), "Must have 67 C# files.");

        var types = new List<Fact>();
        await foreach (var t in store.QueryByTypeAsync(EntityType.Type)) types.Add(t);
        Assert.That(types.Count, Is.EqualTo(54), "Must have 54 types.");

        var members = new List<Fact>();
        await foreach (var m in store.QueryByTypeAsync(EntityType.Member)) members.Add(m);
        Assert.That(members.Count, Is.EqualTo(102), "Must have 102 members.");

        var configs = new List<Fact>();
        await foreach (var c in store.QueryByTypeAsync(EntityType.ConfigurationSetting)) configs.Add(c);
        Assert.That(configs.Count, Is.EqualTo(8), "Must have 8 configuration settings.");

        // Markup Pages: 12 aspx + 1 master + 4 ascx + 2 ashx + 1 asmx + 1 asax = 21 markup pages
        var pages = new List<Fact>();
        await foreach (var pg in store.QueryByTypeAsync(EntityType.Page)) pages.Add(pg);
        Assert.That(pages.Count, Is.EqualTo(21), "Must have exactly 21 markup pages.");

        // Controls: 97 controls
        var controls = new List<Fact>();
        await foreach (var ctrl in store.QueryByTypeAsync(EntityType.Control)) controls.Add(ctrl);
        var expectedControls = root.GetProperty("markup_controls").EnumerateArray()
            .Select(c => $"{c.GetProperty("file").GetString()}#{c.GetProperty("id").GetString()}")
            .ToHashSet(StringComparer.Ordinal);
        var actualControls = controls.Select(c => c.NaturalKey).ToHashSet(StringComparer.Ordinal);
        var missing = expectedControls.Except(actualControls).ToList();
        var extra = actualControls.Except(expectedControls).ToList();
        await TestContext.Out.WriteLineAsync($"Missing controls ({missing.Count}): {string.Join(", ", missing)}");
        await TestContext.Out.WriteLineAsync($"Extra controls ({extra.Count}): {string.Join(", ", extra)}");
        Assert.That(controls.Count, Is.EqualTo(97), $"Must have exactly 97 markup controls. Missing: {string.Join(", ", missing)}");

        // Navigation Links / Routes: 13 markup links + 4 sitemap links = 17 navigation links
        var routes = new List<Fact>();
        await foreach (var r in store.QueryByTypeAsync(EntityType.Route)) routes.Add(r);
        Assert.That(routes.Count, Is.EqualTo(17), "Must have exactly 17 navigation routes.");

        // Coverage ledger checks:
        var allEntries = new List<CoverageEntry>();
        await foreach (var e in ledger.GetAllEntriesAsync())
        {
            allEntries.Add(e);
        }

        // 3 unresolved event handlers: NonExistingMethod_Click, MissingReorderMethod_Click, NonExistingAdminSync_Click
        var unresolvedHandlers = allEntries.Where(e => e.Status == CoverageItemStatus.Unresolved &&
            (e.Reason?.Contains("not resolved in code-behind", StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        await TestContext.Out.WriteLineAsync($"Unresolved handlers ({unresolvedHandlers.Count}): {string.Join(" | ", unresolvedHandlers.Select(u => $"{u.ItemIdentifier}: {u.Reason}"))}");
        Assert.That(unresolvedHandlers.Count, Is.EqualTo(3), "Must record exactly 3 unresolved event handlers.");

        // 1 broken navigation link: NonExistingPage.aspx
        var brokenLinks = allEntries.Where(e => e.Status == CoverageItemStatus.Unresolved &&
            (e.Reason?.Contains("Broken navigation link", StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        Assert.That(brokenLinks.Count, Is.EqualTo(1), "Must record 1 broken navigation link.");

        // 6 edge cases
        var unsupportedCases = allEntries.Where(e => e.Status == CoverageItemStatus.Unsupported && e.ItemType != "ReflectionPattern").ToList();
        Assert.That(unsupportedCases.Count, Is.EqualTo(6), "Must record exactly 6 unsupported edge cases.");
    }

    [Test]
    public async Task ReRun_IsIdempotent_NeverDuplicatesFacts()
    {
        using var store = CreateTestFactStore();
        await using var ledger = CreateTestCoverageLedger();

        var invStage = new CodeInventoryStage(store, ledger, _fixtureDir);
        await invStage.ExecuteAsync(new TestProgressReporter());

        var markupStage = new WebFormsMarkupStage(store, ledger, _fixtureDir);
        var units = await markupStage.GetWorkUnitsAsync();
        foreach (var u in units)
        {
            await markupStage.ExecuteUnitAsync(u, new TestProgressReporter());
        }

        var countFirst = 0;
        await foreach (var _ in store.QueryByTypeAsync(EntityType.Control)) countFirst++;

        // Run second time
        foreach (var u in units)
        {
            await markupStage.ExecuteUnitAsync(u, new TestProgressReporter());
        }

        var countSecond = 0;
        await foreach (var _ in store.QueryByTypeAsync(EntityType.Control)) countSecond++;

        Assert.That(countSecond, Is.EqualTo(countFirst), "Re-run must never duplicate facts in Fact Store.");
    }

    private static SqliteFactStore CreateTestFactStore()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"factstore_{Guid.NewGuid():N}.db");
        var store = new SqliteFactStore(tempFile);
        store.InitializeAsync().AsTask().GetAwaiter().GetResult();
        return store;
    }

    private static SqliteCoverageLedger CreateTestCoverageLedger()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"coverage_{Guid.NewGuid():N}.db");
        var ledger = new SqliteCoverageLedger(tempFile);
        ledger.InitializeAsync().AsTask().GetAwaiter().GetResult();
        return ledger;
    }

    private sealed class TestProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
    }
}
