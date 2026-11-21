using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AppBrief.Contracts.Diagrams;
using AppBrief.Diagrams.Checking;
using AppBrief.Diagrams.Engine;
using AppBrief.Diagrams.Rendering;
using AppBrief.Diagrams.Scene;
using NUnit.Framework;

namespace AppBrief.Tests.Golden;

[TestFixture]
public class ReferenceDiagramSpikeTests
{
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    private static readonly string[] FixtureNames = new[]
    {
        "ref-01-project-dependency",
        "ref-02-technology-stack",
        "ref-03-erd-overview",
        "ref-04-erd-subject-area",
        "ref-05-object-dependency",
        "ref-06-stress"
    };

    private MsaglLayoutEngine _msaglRawEngine = null!;
    private MsaglPlacementEngine _msaglHybridEngine = null!;
    private LayeredLayoutEngine _inHouseEngine = null!;
    private PagePlanner _planner = null!;
    private SvgRenderer _svgRenderer = null!;
    private PngRenderer _pngRenderer = null!;
    private string _spikeOutputDir = null!;

    [OneTimeSetUp]
    public void Setup()
    {
        _msaglRawEngine = new MsaglLayoutEngine();
        _msaglHybridEngine = new MsaglPlacementEngine();
        _inHouseEngine = new LayeredLayoutEngine();
        _planner = new PagePlanner();
        _svgRenderer = new SvgRenderer();
        _pngRenderer = new PngRenderer();

        var testDir = TestContext.CurrentContext.TestDirectory;
        var repoRoot = FindRepoRoot(testDir) ?? throw new InvalidOperationException("Cannot locate repo root.");
        _spikeOutputDir = Path.Combine(repoRoot, "docs", "spikes", "m1c");
        Directory.CreateDirectory(_spikeOutputDir);
    }

    [Test]
    [TestCaseSource(nameof(FixtureNames))]
    public void RunAllStrategiesOnFixture_GeneratesM1cResults(string fixtureName)
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var fixturePath = Path.Combine(testDir, "Diagrams", "reference", $"{fixtureName}.json");
        Assert.That(File.Exists(fixturePath), Is.True, $"Fixture file missing: {fixturePath}");

        var json = File.ReadAllText(fixturePath);
        var graph = JsonSerializer.Deserialize<DiagramGraph>(json, ReadOptions);
        Assert.That(graph, Is.Not.Null);

        var fixtureDir = Path.Combine(_spikeOutputDir, fixtureName);
        Directory.CreateDirectory(fixtureDir);

        // 1. IN-HOUSE LAYERED / BANDS
        var sw = Stopwatch.StartNew();
        var inHouseScene = _inHouseEngine.BuildScene(graph!);
        double inHouseMs = sw.Elapsed.TotalMilliseconds;
        var inHousePlan = _planner.Plan(inHouseScene.TotalWidth);
        var inHouseChecker = new DiagramChecker(inHousePlan.Target);
        var inHouseReport = inHouseChecker.Check(inHouseScene, inHouseMs);

        var inHouseSvg = _svgRenderer.Render(inHouseScene);
        var inHousePng = _pngRenderer.Render(inHouseScene);
        File.WriteAllText(Path.Combine(fixtureDir, "inhouse.svg"), inHouseSvg, Encoding.UTF8);
        File.WriteAllBytes(Path.Combine(fixtureDir, "inhouse.png"), inHousePng);
        File.WriteAllText(Path.Combine(fixtureDir, "inhouse.checks.json"), JsonSerializer.Serialize(inHouseReport, WriteOptions), Encoding.UTF8);

        // 2. MSAGL HYBRID (MSAGL placement + ObstacleAwareRouter)
        // If Bands mode, MSAGL hybrid is not applicable (fallback to in-house)
        DiagramScene hybridScene;
        double hybridMs = 0;
        if (graph!.Mode != LayoutMode.Bands)
        {
            sw.Restart();
            hybridScene = _msaglHybridEngine.BuildScene(graph);
            hybridMs = sw.Elapsed.TotalMilliseconds;
        }
        else
        {
            hybridScene = inHouseScene;
            hybridMs = inHouseMs;
        }
        var hybridPlan = _planner.Plan(hybridScene.TotalWidth);
        var hybridChecker = new DiagramChecker(hybridPlan.Target);
        var hybridReport = hybridChecker.Check(hybridScene, hybridMs);

        var hybridSvg = _svgRenderer.Render(hybridScene);
        var hybridPng = _pngRenderer.Render(hybridScene);
        File.WriteAllText(Path.Combine(fixtureDir, "msagl_hybrid.svg"), hybridSvg, Encoding.UTF8);
        File.WriteAllBytes(Path.Combine(fixtureDir, "msagl_hybrid.png"), hybridPng);
        File.WriteAllText(Path.Combine(fixtureDir, "msagl_hybrid.checks.json"), JsonSerializer.Serialize(hybridReport, WriteOptions), Encoding.UTF8);

        // 3. RAW MSAGL (Baseline comparison)
        DiagramScene msaglScene;
        double msaglMs = 0;
        if (graph.Mode != LayoutMode.Bands)
        {
            sw.Restart();
            msaglScene = _msaglRawEngine.BuildScene(graph);
            msaglMs = sw.Elapsed.TotalMilliseconds;
        }
        else
        {
            msaglScene = inHouseScene;
            msaglMs = inHouseMs;
        }
        var msaglPlan = _planner.Plan(msaglScene.TotalWidth);
        var msaglChecker = new DiagramChecker(msaglPlan.Target);
        var msaglReport = msaglChecker.Check(msaglScene, msaglMs);

        var msaglSvg = _svgRenderer.Render(msaglScene);
        var msaglPng = _pngRenderer.Render(msaglScene);
        File.WriteAllText(Path.Combine(fixtureDir, "msagl.svg"), msaglSvg, Encoding.UTF8);
        File.WriteAllBytes(Path.Combine(fixtureDir, "msagl.png"), msaglPng);
        File.WriteAllText(Path.Combine(fixtureDir, "msagl.checks.json"), JsonSerializer.Serialize(msaglReport, WriteOptions), Encoding.UTF8);

        TestContext.Out.WriteLine($"M1C_RES|{fixtureName}|InHouse_Fails:{inHouseReport.Findings.Count(f => f.Severity == CheckSeverity.Error)}|InHouse_Crossings:{inHouseReport.Metrics.EdgeCrossings}|Hybrid_Fails:{hybridReport.Findings.Count(f => f.Severity == CheckSeverity.Error)}|Hybrid_Crossings:{hybridReport.Metrics.EdgeCrossings}|NeedsSplit:{hybridPlan.NeedsSplit}");
    }

    [Test]
    public void Engines_Are100PercentDeterministic()
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var fixturePath = Path.Combine(testDir, "Diagrams", "reference", "ref-01-project-dependency.json");
        var json = File.ReadAllText(fixturePath);
        var graph = JsonSerializer.Deserialize<DiagramGraph>(json, ReadOptions);

        var scene1 = _msaglHybridEngine.BuildScene(graph!);
        var svg1 = _svgRenderer.Render(scene1);

        var scene2 = _msaglHybridEngine.BuildScene(graph!);
        var svg2 = _svgRenderer.Render(scene2);

        var hash1 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(svg1)));
        var hash2 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(svg2)));

        Assert.That(hash1, Is.EqualTo(hash2), "Hybrid output must be 100% byte-identical across runs.");
    }

    private static string? FindRepoRoot(string startDir)
    {
        var dir = new DirectoryInfo(startDir);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        return null;
    }
}
