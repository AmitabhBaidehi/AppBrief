using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AppBrief.Contracts.Diagrams;
using AppBrief.Diagrams.Checking;
using AppBrief.Diagrams.Engine;
using AppBrief.Diagrams.Rendering;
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

    private MsaglLayoutEngine _msaglEngine = null!;
    private LayeredLayoutEngine _inHouseEngine = null!;
    private SvgRenderer _svgRenderer = null!;
    private PngRenderer _pngRenderer = null!;
    private DiagramChecker _checker = null!;
    private string _spikeOutputDir = null!;

    [OneTimeSetUp]
    public void Setup()
    {
        _msaglEngine = new MsaglLayoutEngine();
        _inHouseEngine = new LayeredLayoutEngine();
        _svgRenderer = new SvgRenderer();
        _pngRenderer = new PngRenderer();
        _checker = new DiagramChecker();

        var testDir = TestContext.CurrentContext.TestDirectory;
        var repoRoot = FindRepoRoot(testDir) ?? throw new InvalidOperationException("Cannot locate repo root.");
        _spikeOutputDir = Path.Combine(repoRoot, "docs", "spikes", "m1b");
        Directory.CreateDirectory(_spikeOutputDir);
    }

    [Test]
    [TestCaseSource(nameof(FixtureNames))]
    public void RunBothEnginesOnFixture_GeneratesSideBySideComparison(string fixtureName)
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var fixturePath = Path.Combine(testDir, "Diagrams", "reference", $"{fixtureName}.json");
        Assert.That(File.Exists(fixturePath), Is.True, $"Fixture file missing: {fixturePath}");

        var json = File.ReadAllText(fixturePath);
        var graph = JsonSerializer.Deserialize<DiagramGraph>(json, ReadOptions);
        Assert.That(graph, Is.Not.Null);

        var fixtureDir = Path.Combine(_spikeOutputDir, fixtureName);
        Directory.CreateDirectory(fixtureDir);

        // --- 1. RUN MSAGL ---
        var msaglTimes = new List<double>();
        var sw = Stopwatch.StartNew();
        var msaglScene = _msaglEngine.BuildScene(graph!);
        msaglTimes.Add(sw.Elapsed.TotalMilliseconds);
        for (int i = 0; i < 4; i++)
        {
            sw.Restart();
            _ = _msaglEngine.BuildScene(graph!);
            msaglTimes.Add(sw.Elapsed.TotalMilliseconds);
        }
        msaglTimes.Sort();
        double msaglMedianMs = msaglTimes[2];

        sw.Restart();
        var msaglSvg = _svgRenderer.Render(msaglScene);
        var msaglPng = _pngRenderer.Render(msaglScene);
        double msaglRenderMs = sw.Elapsed.TotalMilliseconds;

        var msaglReport = _checker.Check(msaglScene, msaglMedianMs);

        File.WriteAllText(Path.Combine(fixtureDir, "msagl.svg"), msaglSvg, Encoding.UTF8);
        File.WriteAllBytes(Path.Combine(fixtureDir, "msagl.png"), msaglPng);
        File.WriteAllText(Path.Combine(fixtureDir, "msagl.checks.json"), JsonSerializer.Serialize(msaglReport, WriteOptions), Encoding.UTF8);

        // --- 2. RUN IN-HOUSE ENGINE ---
        var inHouseTimes = new List<double>();
        sw.Restart();
        var inHouseScene = _inHouseEngine.BuildScene(graph!);
        inHouseTimes.Add(sw.Elapsed.TotalMilliseconds);
        for (int i = 0; i < 4; i++)
        {
            sw.Restart();
            _ = _inHouseEngine.BuildScene(graph!);
            inHouseTimes.Add(sw.Elapsed.TotalMilliseconds);
        }
        inHouseTimes.Sort();
        double inHouseMedianMs = inHouseTimes[2];

        sw.Restart();
        var inHouseSvg = _svgRenderer.Render(inHouseScene);
        var inHousePng = _pngRenderer.Render(inHouseScene);
        double inHouseRenderMs = sw.Elapsed.TotalMilliseconds;

        var inHouseReport = _checker.Check(inHouseScene, inHouseMedianMs);

        File.WriteAllText(Path.Combine(fixtureDir, "inhouse.svg"), inHouseSvg, Encoding.UTF8);
        File.WriteAllBytes(Path.Combine(fixtureDir, "inhouse.png"), inHousePng);
        File.WriteAllText(Path.Combine(fixtureDir, "inhouse.checks.json"), JsonSerializer.Serialize(inHouseReport, WriteOptions), Encoding.UTF8);

        TestContext.Out.WriteLine($"M1B_RES|{fixtureName}|MSAGL_Ms:{msaglMedianMs:F1}|MSAGL_Fails:{msaglReport.Findings.Count}|InHouse_Ms:{inHouseMedianMs:F1}|InHouse_Fails:{inHouseReport.Findings.Count}|InHouse_Crossings:{inHouseReport.Metrics.EdgeCrossings}");

        // NFR-PRF-06 Check: 25-node diagram layout under 2 seconds (2000 ms) for both engines
        if (graph!.Nodes.Count >= 25)
        {
            Assert.That(msaglMedianMs, Is.LessThan(2000.0), $"MSAGL layout time {msaglMedianMs}ms exceeded 2000ms target.");
            Assert.That(inHouseMedianMs, Is.LessThan(2000.0), $"In-House layout time {inHouseMedianMs}ms exceeded 2000ms target.");
        }
    }

    [Test]
    public void InHouseEngine_Is100PercentDeterministic()
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var fixturePath = Path.Combine(testDir, "Diagrams", "reference", "ref-01-project-dependency.json");
        var json = File.ReadAllText(fixturePath);
        var graph = JsonSerializer.Deserialize<DiagramGraph>(json, ReadOptions);

        var scene1 = _inHouseEngine.BuildScene(graph!);
        var svg1 = _svgRenderer.Render(scene1);

        var scene2 = _inHouseEngine.BuildScene(graph!);
        var svg2 = _svgRenderer.Render(scene2);

        var hash1 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(svg1)));
        var hash2 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(svg2)));

        Assert.That(hash1, Is.EqualTo(hash2), "In-House SVG output must be 100% byte-identical across runs.");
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
