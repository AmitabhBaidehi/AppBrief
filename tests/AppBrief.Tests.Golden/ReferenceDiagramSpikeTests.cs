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

    private MsaglLayoutEngine _engine = null!;
    private SvgRenderer _svgRenderer = null!;
    private PngRenderer _pngRenderer = null!;
    private DiagramChecker _checker = null!;
    private string _spikeOutputDir = null!;

    [OneTimeSetUp]
    public void Setup()
    {
        _engine = new MsaglLayoutEngine();
        _svgRenderer = new SvgRenderer();
        _pngRenderer = new PngRenderer();
        _checker = new DiagramChecker();

        var testDir = TestContext.CurrentContext.TestDirectory;
        var repoRoot = FindRepoRoot(testDir) ?? throw new InvalidOperationException("Cannot locate repo root.");
        _spikeOutputDir = Path.Combine(repoRoot, "docs", "spikes", "m1a");
        Directory.CreateDirectory(_spikeOutputDir);
    }

    [Test]
    [TestCaseSource(nameof(FixtureNames))]
    public void RunReferenceDiagram_GeneratesSvgPngAndCheckReport(string fixtureName)
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var fixturePath = Path.Combine(testDir, "Diagrams", "reference", $"{fixtureName}.json");
        Assert.That(File.Exists(fixturePath), Is.True, $"Fixture file missing: {fixturePath}");

        var json = File.ReadAllText(fixturePath);
        var graph = JsonSerializer.Deserialize<DiagramGraph>(json, ReadOptions);
        Assert.That(graph, Is.Not.Null);

        // Benchmark Layout (5 iterations to measure median)
        var times = new List<double>();
        var sw = Stopwatch.StartNew();
        var scene = _engine.BuildScene(graph!);
        times.Add(sw.Elapsed.TotalMilliseconds);

        for (int i = 0; i < 4; i++)
        {
            sw.Restart();
            _ = _engine.BuildScene(graph!);
            times.Add(sw.Elapsed.TotalMilliseconds);
        }
        times.Sort();
        double medianLayoutMs = times[2];

        // Benchmark Render
        sw.Restart();
        var svg = _svgRenderer.Render(scene);
        var png = _pngRenderer.Render(scene);
        double renderMs = sw.Elapsed.TotalMilliseconds;

        // Run Automated Checks
        var report = _checker.Check(scene, medianLayoutMs);

        // Write outputs to docs\spikes\m1a\
        File.WriteAllText(Path.Combine(_spikeOutputDir, $"{fixtureName}.svg"), svg, Encoding.UTF8);
        File.WriteAllBytes(Path.Combine(_spikeOutputDir, $"{fixtureName}.png"), png);

        var reportJson = JsonSerializer.Serialize(report, WriteOptions);
        File.WriteAllText(Path.Combine(_spikeOutputDir, $"{fixtureName}-checks.json"), reportJson, Encoding.UTF8);

        // Output diagnostics for spike report aggregation
        TestContext.Out.WriteLine($"DIAG_RESULT|{fixtureName}|Nodes:{graph!.Nodes.Count}|Edges:{graph.Edges.Count}|LayoutMs:{medianLayoutMs:F2}|RenderMs:{renderMs:F2}|Crossings:{report.Metrics.EdgeCrossings}|Bends:{report.Metrics.TotalBends}|PNGBytes:{png.Length}|Success:{report.IsSuccess}|Findings:{report.Findings.Count}");

        // NFR-PRF-06 Check: 25-node diagram layout under 2 seconds (2000 ms)
        if (graph.Nodes.Count >= 25)
        {
            Assert.That(medianLayoutMs, Is.LessThan(2000.0), $"Layout time {medianLayoutMs}ms exceeded 2000ms target.");
        }
    }

    [Test]
    public void Determinism_SameInputProducesByteIdenticalSvg()
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var fixturePath = Path.Combine(testDir, "Diagrams", "reference", "ref-01-project-dependency.json");
        var json = File.ReadAllText(fixturePath);
        var graph = JsonSerializer.Deserialize<DiagramGraph>(json, ReadOptions);

        var scene1 = _engine.BuildScene(graph!);
        var svg1 = _svgRenderer.Render(scene1);

        var scene2 = _engine.BuildScene(graph!);
        var svg2 = _svgRenderer.Render(scene2);

        var hash1 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(svg1)));
        var hash2 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(svg2)));

        Assert.That(hash1, Is.EqualTo(hash2), "SVG output must be byte-identical across runs.");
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
