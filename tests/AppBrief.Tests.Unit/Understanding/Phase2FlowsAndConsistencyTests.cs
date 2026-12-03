using System.IO;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Understanding;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Understanding;

[TestFixture]
public sealed class Phase2FlowsAndConsistencyTests
{
    [Test]
    public void GuardTranslator_TranslatesKnownPatterns_AndStripsGuardConditionPrefix()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GuardTranslator.TranslateCondition("GuardCondition: item == null"), Is.EqualTo("Item must exist"));
            Assert.That(GuardTranslator.TranslateCondition("!_permissionValidator.CanUserAct(item.Type, userId)"), Is.EqualTo("Actor must be allowed to user act"));
            Assert.That(GuardTranslator.TranslateCondition("GuardCondition: string.IsNullOrWhiteSpace(comment)"), Is.EqualTo("Comment is required"));
            Assert.That(GuardTranslator.TranslateCondition("status == \"Closed\" && !IsAdminOrManager(roleId)"), Is.EqualTo("Closing needs manager/admin rights"));
            var unknown = GuardTranslator.TranslateCondition("GuardCondition: customFlag == 42");
            Assert.That(unknown, Does.Not.Contain("GuardCondition:"));
            Assert.That(unknown, Does.EndWith("(code)"));
        });
    }

    [Test]
    public void ConsistencyChecker_DetectsAllSixInconsistencies_WithBothSidesEvidence()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-Consistency-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Web"));
        Directory.CreateDirectory(Path.Combine(root, "Db"));
        try
        {
            File.WriteAllText(Path.Combine(root, "Web", "Web.config"), """
                <configuration>
                  <appSettings>
                    <add key="UsedKey" value="1" />
                    <add key="UnusedKey" value="2" />
                  </appSettings>
                  <system.web>
                    <authentication mode="Windows" />
                    <sessionState mode="InProc" />
                  </system.web>
                </configuration>
                """);
            File.WriteAllText(Path.Combine(root, "Web", "Service.cs"), """
                using System.Configuration;
                public class Service {
                    void Run() {
                        var a = ConfigurationManager.AppSettings["UsedKey"];
                        var b = ConfigurationManager.AppSettings["MissingKey"];
                        var p = "sp_MissingFromSql";
                    }
                }
                """);
            File.WriteAllText(Path.Combine(root, "Db", "README.md"), "Contains missing procedures.");
            File.WriteAllText(Path.Combine(root, "Db", "procs.sql"), "CREATE PROCEDURE dbo.sp_Defined AS SELECT 1");

            var facts = new[]
            {
                new Fact(EntityIdGenerator.Compute(EntityType.Page, "Web/Login.aspx"), EntityType.Page, "Web/Login.aspx", "Login.aspx", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Web/Login.aspx", 1), "t", "1", "h"),
                new Fact(EntityIdGenerator.Compute(EntityType.Procedure, "dbo.sp_Defined"), EntityType.Procedure, "dbo.sp_Defined", "dbo.sp_Defined", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Db/procs.sql", 1), "t", "1", "h")
            };

            var findings = ConsistencyChecker.Evaluate(facts, root);
            var ids = findings.Select(f => f.RuleId).ToHashSet(StringComparer.Ordinal);

            Assert.Multiple(() =>
            {
                Assert.That(ids, Does.Contain("CONS-AUTH"));
                Assert.That(ids, Does.Contain("CONS-SESSION"));
                Assert.That(ids, Does.Contain("CONS-PROCS"));
                Assert.That(ids, Does.Contain("CONS-README"));
                Assert.That(ids, Does.Contain("CONS-CFG-MISSING"));
                Assert.That(ids, Does.Contain("CONS-CFG-UNUSED"));
                Assert.That(findings.All(f => !string.IsNullOrWhiteSpace(f.LeftEvidence) && !string.IsNullOrWhiteSpace(f.RightEvidence)), Is.True);
            });
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    [Test]
    public async Task FlowAnalyzer_RanksAndBuildsTopWorkflows_WithStepsAndRules()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-Flows-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            await using var store = new SqliteFactStore(Path.Combine(root, "facts.db"));
            await store.InitializeAsync();

            var f1 = new Fact(EntityIdGenerator.Compute(EntityType.Rule, "ActionRouter:1"), EntityType.Rule, "ActionRouter:1", "GuardCondition: item == null -> Return fail", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Business/ActionRouter.cs", 25), "t", "1", "h", "{\"ContainingType\":\"ActionRouter\"}");
            var f2 = new Fact(EntityIdGenerator.Compute(EntityType.Rule, "ActionRouter:2"), EntityType.Rule, "ActionRouter:2", "GuardCondition: string.IsNullOrWhiteSpace(comment) -> Return fail", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Business/ActionRouter.cs", 32), "t", "1", "h", "{\"ContainingType\":\"ActionRouter\"}");
            await store.SaveFactAsync(f1);
            await store.SaveFactAsync(f2);

            var flows = await FlowAnalyzer.AnalyzeTopFlowsAsync(new[] { f1, f2 }, store, 3);
            Assert.That(flows.Count, Is.EqualTo(1));
            Assert.That(flows[0].Steps.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(flows[0].BusinessRules[0].ConditionInWords, Is.EqualTo("Item must exist"));
            Assert.That(flows[0].SequenceMermaid, Does.StartWith("sequenceDiagram"));
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }
}
