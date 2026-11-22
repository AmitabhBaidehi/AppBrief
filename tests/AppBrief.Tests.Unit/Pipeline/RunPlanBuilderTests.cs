using AppBrief.Contracts.Pipeline;
using AppBrief.Pipeline.Planning;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Pipeline;

[TestFixture]
public class RunPlanBuilderTests
{
    private static readonly string[] ExpectedSortedOrder = ["step.a", "step.b", "step.c", "step.d", "step.e"];
    private static readonly string[] ExpectedSubsetOrder = ["inv", "db_ext", "db_analysis", "doc_db"];
    private static readonly StepId[] Wave0Expected = [new StepId("step.a")];
    private static readonly StepId[] Wave1Expected = [new StepId("step.b"), new StepId("step.c")];
    private static readonly StepId[] Wave2Expected = [new StepId("step.d")];
    private static readonly StepId[] Wave3Expected = [new StepId("step.e")];
    private static readonly StepId[] RequestedDocDb = [new StepId("doc_db")];

    [Test]
    public void Build_SamePlanShuffledInput_GivesIdenticalOrderAndWaves()
    {
        var steps1 = new List<PlanStep>
        {
            new("step.d", "stage.d", PipelineLayer.L3Writing, new StepId[] { "step.b", "step.c" }),
            new("step.a", "stage.a", PipelineLayer.L0Inventory, Array.Empty<StepId>()),
            new("step.c", "stage.c", PipelineLayer.L2Analysis, new StepId[] { "step.a" }),
            new("step.b", "stage.b", PipelineLayer.L1FactExtraction, new StepId[] { "step.a" }),
            new("step.e", "stage.e", PipelineLayer.L4Verification, new StepId[] { "step.d" })
        };

        var steps2 = new List<PlanStep>
        {
            new("step.e", "stage.e", PipelineLayer.L4Verification, new StepId[] { "step.d" }),
            new("step.c", "stage.c", PipelineLayer.L2Analysis, new StepId[] { "step.a" }),
            new("step.a", "stage.a", PipelineLayer.L0Inventory, Array.Empty<StepId>()),
            new("step.d", "stage.d", PipelineLayer.L3Writing, new StepId[] { "step.b", "step.c" }),
            new("step.b", "stage.b", PipelineLayer.L1FactExtraction, new StepId[] { "step.a" })
        };

        var plan1 = RunPlanBuilder.Build("run-1", steps1);
        var plan2 = RunPlanBuilder.Build("run-1", steps2);

        var order1 = plan1.Steps.Select(s => s.Id.Value).ToList();
        var order2 = plan2.Steps.Select(s => s.Id.Value).ToList();

        Assert.That(order1, Is.EqualTo(order2), "Shuffled candidate step order must yield identical topological order.");
        Assert.That(order1, Is.EqualTo(ExpectedSortedOrder));

        Assert.That(plan1.Waves.Count, Is.EqualTo(4));
        Assert.That(plan1.Waves[0], Is.EqualTo(Wave0Expected));
        Assert.That(plan1.Waves[1], Is.EqualTo(Wave1Expected));
        Assert.That(plan1.Waves[2], Is.EqualTo(Wave2Expected));
        Assert.That(plan1.Waves[3], Is.EqualTo(Wave3Expected));

        for (int i = 0; i < plan1.Waves.Count; i++)
        {
            Assert.That(plan1.Waves[i], Is.EqualTo(plan2.Waves[i]));
        }
    }

    [Test]
    public void Build_DependencyCycle_ThrowsWithActionableCyclePathDiagnostic()
    {
        var steps = new List<PlanStep>
        {
            new("step.1", "stage.1", PipelineLayer.L0Inventory, new StepId[] { "step.3" }),
            new("step.2", "stage.2", PipelineLayer.L1FactExtraction, new StepId[] { "step.1" }),
            new("step.3", "stage.3", PipelineLayer.L2Analysis, new StepId[] { "step.2" })
        };

        var ex = Assert.Throws<InvalidOperationException>(() => RunPlanBuilder.Build("run-cycle", steps));

        Assert.That(ex!.Message, Does.Contain("Dependency cycle detected"));
        Assert.That(ex.Message, Does.Contain("step.1 -> step.3 -> step.2 -> step.1"));
        Assert.That(ex.Message, Does.Contain("What to do:"));
    }

    [Test]
    public void Build_MissingDependency_ThrowsWithActionableDiagnostic()
    {
        var steps = new List<PlanStep>
        {
            new("step.1", "stage.1", PipelineLayer.L0Inventory, new StepId[] { "step.missing" })
        };

        var ex = Assert.Throws<InvalidOperationException>(() => RunPlanBuilder.Build("run-missing", steps));

        Assert.That(ex!.Message, Does.Contain("Step 'step.1' depends on missing step 'step.missing'"));
        Assert.That(ex.Message, Does.Contain("What to do:"));
    }

    [Test]
    public void Build_DuplicateStepId_ThrowsWithActionableDiagnostic()
    {
        var steps = new List<PlanStep>
        {
            new("step.dup", "stage.1", PipelineLayer.L0Inventory, Array.Empty<StepId>()),
            new("step.dup", "stage.2", PipelineLayer.L1FactExtraction, Array.Empty<StepId>())
        };

        var ex = Assert.Throws<InvalidOperationException>(() => RunPlanBuilder.Build("run-dup", steps));

        Assert.That(ex!.Message, Does.Contain("Duplicate step ID in candidate steps: 'step.dup'"));
        Assert.That(ex.Message, Does.Contain("What to do:"));
    }

    [Test]
    public void Build_SubsetClosure_IncludesOnlyRequestedStepsAndDependencies_MarksDependencyOnly()
    {
        // Pipeline DAG:
        // L0: inv
        // L1: db_ext (deps: inv), code_ext (deps: inv)
        // L2: db_analysis (deps: db_ext), code_analysis (deps: code_ext)
        // L3: doc_db (deps: db_analysis), doc_code (deps: code_analysis)
        var allSteps = new List<PlanStep>
        {
            new("inv", "stage.inv", PipelineLayer.L0Inventory, Array.Empty<StepId>()),
            new("db_ext", "stage.db_ext", PipelineLayer.L1FactExtraction, new StepId[] { "inv" }),
            new("code_ext", "stage.code_ext", PipelineLayer.L1FactExtraction, new StepId[] { "inv" }),
            new("db_analysis", "stage.db_analysis", PipelineLayer.L2Analysis, new StepId[] { "db_ext" }),
            new("code_analysis", "stage.code_analysis", PipelineLayer.L2Analysis, new StepId[] { "code_ext" }),
            new("doc_db", "stage.doc_db", PipelineLayer.L3Writing, new StepId[] { "db_analysis" }),
            new("doc_code", "stage.doc_code", PipelineLayer.L3Writing, new StepId[] { "code_analysis" })
        };

        // User only selects doc_db
        var plan = RunPlanBuilder.Build("run-subset", allSteps, RequestedDocDb);

        // Check topological order: inv -> db_ext -> db_analysis -> doc_db
        var orderedIds = plan.Steps.Select(s => s.Id.Value).ToList();
        Assert.That(orderedIds, Is.EqualTo(ExpectedSubsetOrder));

        // Check IsDependencyOnly flag
        var invStep = plan.Steps.Single(s => s.Id.Value == "inv");
        var dbExtStep = plan.Steps.Single(s => s.Id.Value == "db_ext");
        var dbAnalysisStep = plan.Steps.Single(s => s.Id.Value == "db_analysis");
        var docDbStep = plan.Steps.Single(s => s.Id.Value == "doc_db");

        Assert.That(invStep.IsDependencyOnly, Is.True, "Prerequisite 'inv' must be marked as dependency-only");
        Assert.That(dbExtStep.IsDependencyOnly, Is.True, "Prerequisite 'db_ext' must be marked as dependency-only");
        Assert.That(dbAnalysisStep.IsDependencyOnly, Is.True, "Prerequisite 'db_analysis' must be marked as dependency-only");
        Assert.That(docDbStep.IsDependencyOnly, Is.False, "Explicitly requested 'doc_db' must NOT be dependency-only");

        // Code steps must not be in the plan
        var includedIds = plan.Steps.Select(s => s.Id.Value).ToList();
        Assert.That(includedIds, Does.Not.Contain("code_ext"));
        Assert.That(includedIds, Does.Not.Contain("code_analysis"));
        Assert.That(includedIds, Does.Not.Contain("doc_code"));
    }
}
