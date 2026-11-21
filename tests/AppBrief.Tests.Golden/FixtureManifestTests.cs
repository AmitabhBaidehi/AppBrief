using System.Text.Json;
using AppBrief.Contracts.Diagrams;
using NUnit.Framework;

namespace AppBrief.Tests.Golden;

[TestFixture]
public class FixtureManifestTests
{
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    [Test]
    public void AllFixtures_MatchRequiredSpecificationManifest()
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var dir = Path.Combine(testDir, "Diagrams", "reference");

        var expectedCounts = new Dictionary<string, (int Nodes, int Edges)>
        {
            { "ref-01-project-dependency.json", (12, 13) },
            { "ref-02-technology-stack.json", (20, 13) },
            { "ref-03-erd-overview.json", (10, 10) },
            { "ref-04-erd-subject-area.json", (12, 12) },
            { "ref-05-object-dependency.json", (25, 23) },
            { "ref-06-stress.json", (25, 24) }
        };

        foreach (var (fileName, (expectedNodes, expectedEdges)) in expectedCounts)
        {
            var filePath = Path.Combine(dir, fileName);
            Assert.That(File.Exists(filePath), Is.True, $"Fixture {fileName} missing");

            var json = File.ReadAllText(filePath);
            var graph = JsonSerializer.Deserialize<DiagramGraph>(json, ReadOptions);
            Assert.That(graph, Is.Not.Null, $"Failed to deserialize {fileName}");

            Assert.That(graph!.Nodes.Count, Is.EqualTo(expectedNodes), $"Fixture {fileName} node count mismatch");
            Assert.That(graph.Edges.Count, Is.EqualTo(expectedEdges), $"Fixture {fileName} edge count mismatch");
        }

        // Structural assertions:
        // ref-02: 5 layer groups declared or partitioned across 5 DiagramLayers (0 to 4)
        var ref02Json = File.ReadAllText(Path.Combine(dir, "ref-02-technology-stack.json"));
        var ref02 = JsonSerializer.Deserialize<DiagramGraph>(ref02Json, ReadOptions)!;
        var ref02Layers = ref02.Nodes.Select(n => (int)n.Layer).Distinct().ToList();
        Assert.That(ref02Layers.Count, Is.EqualTo(5), "ref-02 must span all 5 architectural layers (0 to 4)");

        // ref-04: multi-attribute entity nodes with Junction table
        var ref04Json = File.ReadAllText(Path.Combine(dir, "ref-04-erd-subject-area.json"));
        var ref04 = JsonSerializer.Deserialize<DiagramGraph>(ref04Json, ReadOptions)!;
        Assert.That(ref04.Nodes.Any(n => n.Label.Contains("Junction", StringComparison.OrdinalIgnoreCase)), Is.True, "ref-04 must include junction table");

        // ref-06: 8-in hub and 8-out hub and 60+ char titles
        var ref06Json = File.ReadAllText(Path.Combine(dir, "ref-06-stress.json"));
        var ref06 = JsonSerializer.Deserialize<DiagramGraph>(ref06Json, ReadOptions)!;
        var inDegree = ref06.Edges.GroupBy(e => e.TargetId.Value).ToDictionary(g => g.Key, g => g.Count());
        var outDegree = ref06.Edges.GroupBy(e => e.SourceId.Value).ToDictionary(g => g.Key, g => g.Count());

        Assert.That(inDegree.Values.Max(), Is.GreaterThanOrEqualTo(8), "ref-06 must have an 8-in hub");
        Assert.That(outDegree.Values.Max(), Is.GreaterThanOrEqualTo(8), "ref-06 must have an 8-out hub");
        Assert.That(ref06.Nodes.Any(n => n.Label.Length >= 60), Is.True, "ref-06 must have 60+ character node titles");
    }
}
