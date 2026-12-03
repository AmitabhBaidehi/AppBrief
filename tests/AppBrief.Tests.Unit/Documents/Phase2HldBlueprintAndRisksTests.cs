using System.IO;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Validation;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class Phase2HldBlueprintAndRisksTests
{
    [Test]
    public void RiskCatalogue_DetectsR1ThroughR8_OnSmallFixtures()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-HldRisks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(Path.Combine(root, "Web"));
        Directory.CreateDirectory(Path.Combine(root, "Database"));
        try
        {
            File.WriteAllText(Path.Combine(root, "Web", "Web.config"), """
                <configuration>
                  <appSettings>
                    <add key="ApiSecretKey" value="supersecret123" />
                  </appSettings>
                  <connectionStrings>
                    <add name="MainDb" connectionString="Server=.;Database=App;User ID=sa;Password=pwd;" />
                  </connectionStrings>
                  <system.web>
                    <authentication mode="Windows" />
                    <sessionState mode="InProc" />
                  </system.web>
                  <system.webServer>
                    <httpProtocol><customHeaders>
                      <add name="Content-Security-Policy" value="default-src 'self' 'unsafe-inline'" />
                    </customHeaders></httpProtocol>
                  </system.webServer>
                </configuration>
                """);
            File.WriteAllText(Path.Combine(root, "Web", "Global.asax.cs"),
                "public class Global { protected void Application_Start() { var t = new System.Threading.Timer(_ => {}, null, 0, 1000); } }");
            File.WriteAllText(Path.Combine(root, "Web", "Repo.cs"),
                "public class Repo { void Run(System.Data.SqlClient.SqlCommand cmd) { cmd.CommandText = \"sp_MissingProc\"; } }");
            File.WriteAllText(Path.Combine(root, "Web", "Svc.asmx.cs"),
                "using System; public class Svc { [WebMethod] public string Ping() { try { return \"ok\"; } catch (Exception ex) { return ex.Message; } } }");
            File.WriteAllText(Path.Combine(root, "Database", "README.md"),
                "Known missing procedures in scripts.");

            var facts = new[]
            {
                new Fact(EntityIdGenerator.Compute(EntityType.Project, "Web"), EntityType.Project, "Web", "Web", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Web/Web.csproj", 1), "t", "1", "h"),
                new Fact(EntityIdGenerator.Compute(EntityType.Page, "Web/Login.aspx"), EntityType.Page, "Web/Login.aspx", "Login.aspx", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Web/Login.aspx", 1), "t", "1", "h")
            };

            var risks = HldRiskCatalogue.Evaluate(facts, root);
            var ids = risks.Select(r => r.Id).ToHashSet(StringComparer.Ordinal);

            Assert.Multiple(() =>
            {
                Assert.That(ids, Does.Contain("R1"));
                Assert.That(ids, Does.Contain("R2"));
                Assert.That(ids, Does.Contain("R3"));
                Assert.That(ids, Does.Contain("R4"));
                Assert.That(ids, Does.Contain("R5"));
                Assert.That(ids, Does.Contain("R6"));
                Assert.That(ids, Does.Contain("R7"));
                Assert.That(ids, Does.Contain("R8"));
                Assert.That(risks.All(r => !r.Finding.Contains("supersecret123", StringComparison.Ordinal)), Is.True);
            });
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    [Test]
    public async Task HldBlueprintBuilder_ProducesAll15OrderedSections_OnMinimalFacts()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-HldBp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            await using var store = new SqliteFactStore(Path.Combine(root, "facts.db"));
            await store.InitializeAsync();
            var facts = new[]
            {
                new Fact(EntityIdGenerator.Compute(EntityType.Project, "App.Web"), EntityType.Project, "App.Web", "App.Web", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("App.Web/App.Web.csproj", 1), "t", "1", "h"),
                new Fact(EntityIdGenerator.Compute(EntityType.Page, "App.Web/Bugs/BugList.aspx"), EntityType.Page, "App.Web/Bugs/BugList.aspx", "BugList.aspx", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("App.Web/Bugs/BugList.aspx", 1), "t", "1", "h"),
                new Fact(EntityIdGenerator.Compute(EntityType.Table, "dbo.Bugs"), EntityType.Table, "dbo.Bugs", "dbo.Bugs", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("db/01.sql", 1), "t", "1", "h"),
                new Fact(EntityIdGenerator.Compute(EntityType.Rule, "ActionRouter:Save:10"), EntityType.Rule, "ActionRouter:Save:10", "bug == null -> Throw exception", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("App.Business/ActionRouter.cs", 10), "t", "1", "h", "{\"ContainingType\":\"ActionRouter\"}")
            };
            foreach (var f in facts) await store.SaveFactAsync(f);

            var (sections, _) = await HldBlueprintBuilder.BuildAsync("SampleApp", null, facts, store, null);

            Assert.That(sections.Count, Is.EqualTo(15));
            Assert.That(sections[0].Title, Is.EqualTo("1. Executive Summary"));
            Assert.That(sections[12].Title, Is.EqualTo("13. Architecture Risks"));
            Assert.That(sections[14].Title, Is.EqualTo("15. Source References"));
            Assert.That(sections.SelectMany(s => s.Elements.OfType<TableElement>()).All(t => t.Rows.Count <= 25), Is.True);
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }
}
