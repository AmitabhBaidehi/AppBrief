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
using AppBrief.Tests.Golden.SvgAudit;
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
    private SvgAuditRunner _auditRunner = null!;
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
        _auditRunner = new SvgAuditRunner();

        var testDir = TestContext.CurrentContext.TestDirectory;
        if (Environment.GetEnvironmentVariable("GENERATE_SPIKE_ARTIFACTS") == "1")
        {
            var repoRoot = FindRepoRoot(testDir) ?? throw new InvalidOperationException("Cannot locate repo root.");
            _spikeOutputDir = Path.Combine(repoRoot, "docs", "spikes", "m1e");
        }
        else
        {
            _spikeOutputDir = Path.Combine(Path.GetTempPath(), "AppBrief_Spike_M1e_" + Guid.NewGuid().ToString("N"));
        }
        Directory.CreateDirectory(_spikeOutputDir);
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        if (Environment.GetEnvironmentVariable("GENERATE_SPIKE_ARTIFACTS") != "1" &&
            !string.IsNullOrEmpty(_spikeOutputDir) &&
            Directory.Exists(_spikeOutputDir))
        {
            try
            {
                Directory.Delete(_spikeOutputDir, recursive: true);
            }
            catch (IOException)
            {
                // Best effort cleanup in temp
            }
            catch (UnauthorizedAccessException)
            {
                // Best effort cleanup in temp
            }
        }
    }

    [Test]
    [TestCaseSource(nameof(FixtureNames))]
    public void RunAllStrategiesOnFixture_GeneratesM1dResults(string fixtureName)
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
        var inHouseAudit = _auditRunner.Audit(inHouseSvg, fixtureName, "InHouse");

        File.WriteAllText(Path.Combine(fixtureDir, "inhouse.svg"), inHouseSvg, Encoding.UTF8);
        File.WriteAllBytes(Path.Combine(fixtureDir, "inhouse.png"), inHousePng);
        File.WriteAllText(Path.Combine(fixtureDir, "inhouse.checks.json"), JsonSerializer.Serialize(inHouseReport, WriteOptions), Encoding.UTF8);
        File.WriteAllText(Path.Combine(fixtureDir, "inhouse.audit.json"), JsonSerializer.Serialize(inHouseAudit, WriteOptions), Encoding.UTF8);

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
        var hybridAudit = _auditRunner.Audit(hybridSvg, fixtureName, "MsaglHybrid");

        File.WriteAllText(Path.Combine(fixtureDir, "msagl_hybrid.svg"), hybridSvg, Encoding.UTF8);
        File.WriteAllBytes(Path.Combine(fixtureDir, "msagl_hybrid.png"), hybridPng);
        File.WriteAllText(Path.Combine(fixtureDir, "msagl_hybrid.checks.json"), JsonSerializer.Serialize(hybridReport, WriteOptions), Encoding.UTF8);
        File.WriteAllText(Path.Combine(fixtureDir, "msagl_hybrid.audit.json"), JsonSerializer.Serialize(hybridAudit, WriteOptions), Encoding.UTF8);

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
        var msaglAudit = _auditRunner.Audit(msaglSvg, fixtureName, "MsaglRaw");

        File.WriteAllText(Path.Combine(fixtureDir, "msagl.svg"), msaglSvg, Encoding.UTF8);
        File.WriteAllBytes(Path.Combine(fixtureDir, "msagl.png"), msaglPng);
        File.WriteAllText(Path.Combine(fixtureDir, "msagl.checks.json"), JsonSerializer.Serialize(msaglReport, WriteOptions), Encoding.UTF8);
        File.WriteAllText(Path.Combine(fixtureDir, "msagl.audit.json"), JsonSerializer.Serialize(msaglAudit, WriteOptions), Encoding.UTF8);

        TestContext.Out.WriteLine($"M1D_RES|{fixtureName}|Nodes:{graph.Nodes.Count}|Edges:{graph.Edges.Count}|InHouse_Fails:{inHouseReport.Findings.Count(f => f.Severity == CheckSeverity.Error)}|InHouse_Crossings:{inHouseReport.Metrics.EdgeCrossings}|InHouse_AuditFails:{inHouseAudit.Findings.Count}|Hybrid_Fails:{hybridReport.Findings.Count(f => f.Severity == CheckSeverity.Error)}|Hybrid_Crossings:{hybridReport.Metrics.EdgeCrossings}|Hybrid_AuditFails:{hybridAudit.Findings.Count}|NeedsSplit:{hybridPlan.NeedsSplit}");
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

    [Test]
    [Category("Slow")]
    public void Benchmark_NfrPrf06_True25NodeDiagrams()
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var fixtures = new[] { "ref-05-object-dependency", "ref-06-stress" };

        foreach (var fName in fixtures)
        {
            var fPath = Path.Combine(testDir, "Diagrams", "reference", $"{fName}.json");
            var json = File.ReadAllText(fPath);
            var graph = JsonSerializer.Deserialize<DiagramGraph>(json, ReadOptions)!;

            // Warm-up
            _msaglHybridEngine.BuildScene(graph);
            _inHouseEngine.BuildScene(graph);

            // Measure 5 runs for Hybrid
            var hybridTimes = new List<double>();
            for (int i = 0; i < 5; i++)
            {
                var sw = Stopwatch.StartNew();
                _msaglHybridEngine.BuildScene(graph);
                sw.Stop();
                hybridTimes.Add(sw.Elapsed.TotalMilliseconds);
            }
            hybridTimes.Sort();
            double hybridMedian = hybridTimes[2];
            double hybridMax = hybridTimes[4];

            // Measure 5 runs for In-house
            var inHouseTimes = new List<double>();
            for (int i = 0; i < 5; i++)
            {
                var sw = Stopwatch.StartNew();
                _inHouseEngine.BuildScene(graph);
                sw.Stop();
                inHouseTimes.Add(sw.Elapsed.TotalMilliseconds);
            }
            inHouseTimes.Sort();
            double inHouseMedian = inHouseTimes[2];
            double inHouseMax = inHouseTimes[4];

            TestContext.Out.WriteLine($"BENCHMARK_25NODE|{fName}|Nodes:{graph.Nodes.Count}|Edges:{graph.Edges.Count}|HybridMedianMs:{hybridMedian:F2}|HybridMaxMs:{hybridMax:F2}|InHouseMedianMs:{inHouseMedian:F2}|InHouseMaxMs:{inHouseMax:F2}");
            // NFR-PRF-06 exact threshold: Under 2 seconds (2000 ms)
            Assert.That(hybridMedian, Is.LessThan(2000.0), $"{fName} Hybrid median layout exceeded 2000ms SLA");
            Assert.That(hybridMax, Is.LessThan(2000.0), $"{fName} Hybrid max layout exceeded 2000ms SLA");
            Assert.That(inHouseMedian, Is.LessThan(2000.0), $"{fName} In-House median layout exceeded 2000ms SLA");
            Assert.That(inHouseMax, Is.LessThan(2000.0), $"{fName} In-House max layout exceeded 2000ms SLA");
        }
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
