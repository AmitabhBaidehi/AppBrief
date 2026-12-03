using System.IO;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Understanding;
using AppBrief.Extractors.Code.Understanding;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Understanding;

[TestFixture]
public sealed class Phase1CallGraphAndCapabilitiesTests
{
    [Test]
    public void CallChainResolver_ResolvesExactChains_AndLeavesUnresolvedCallsUnresolved()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-CallChain-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Web"));
        Directory.CreateDirectory(Path.Combine(root, "Services"));
        Directory.CreateDirectory(Path.Combine(root, "Repos"));
        Directory.CreateDirectory(Path.Combine(root, "Db"));
        try
        {
            File.WriteAllText(Path.Combine(root, "Web", "Global.asax.cs"),
                "public class Global { protected void Application_Start() { } }");
            File.WriteAllText(Path.Combine(root, "Web", "Bugs.aspx.cs"), """
                public class BugsPage {
                    private readonly BugService _svc = new BugService();
                    protected void Page_Load() { _svc.SaveBug(); }
                    public void btnClose_Click() { _svc.CloseBug(); UnknownHelper.DoMystery(); }
                }
                """);
            File.WriteAllText(Path.Combine(root, "Web", "Issues.aspx.cs"), """
                public class IssuesPage {
                    private readonly IssueService _svc = new IssueService();
                    protected void Page_Load() { _svc.GetIssues(); }
                }
                """);
            File.WriteAllText(Path.Combine(root, "Web", "Audit.aspx.cs"), """
                public class AuditPage {
                    private readonly BugService _svc = new BugService();
                    public void btnExport_Click() { _svc.Export(); }
                }
                """);
            File.WriteAllText(Path.Combine(root, "Services", "BugService.cs"), """
                public class BugService {
                    private readonly BugRepo _repo = new BugRepo();
                    public void SaveBug() { _repo.InsertBug(); }
                    public void CloseBug() { _repo.UpdateStatus(); }
                    public void Export() { }
                }
                """);
            File.WriteAllText(Path.Combine(root, "Services", "IssueService.cs"), """
                public class IssueService {
                    private readonly IssueRepo _repo = new IssueRepo();
                    public void GetIssues() { _repo.ListIssues(); }
                }
                """);
            File.WriteAllText(Path.Combine(root, "Repos", "BugRepo.cs"), """
                public class BugRepo {
                    public void InsertBug() { var s = "sp_InsertBug"; }
                    public void UpdateStatus() { var s = "sp_UpdateBugStatus"; }
                }
                """);
            File.WriteAllText(Path.Combine(root, "Repos", "IssueRepo.cs"), """
                public class IssueRepo {
                    public void ListIssues() { var s = "sp_ListIssues"; }
                }
                """);
            File.WriteAllText(Path.Combine(root, "Db", "procs.sql"), """
                CREATE PROCEDURE dbo.sp_InsertBug AS BEGIN INSERT INTO dbo.Bugs VALUES (1) END
                GO
                CREATE PROCEDURE dbo.sp_UpdateBugStatus AS BEGIN UPDATE dbo.Bugs SET Status = 1 END
                GO
                CREATE PROCEDURE dbo.sp_ListIssues AS BEGIN SELECT * FROM dbo.Issues END
                GO
                """);

            var res = CallChainResolver.ResolveFromSourceRoot(root);

            Assert.Multiple(() =>
            {
                Assert.That(res.EntryPoints.Any(e => e.Kind == "Global.asax Startup" && e.MethodName == "Application_Start"), Is.True);
                Assert.That(res.EntryPoints.Any(e => e.TypeName == "BugsPage" && e.MethodName == "btnClose_Click"), Is.True);
                Assert.That(res.CallEdges.Any(c => c.CallerType == "BugsPage" && c.TargetType == "BugService" && c.TargetMethod == "SaveBug"), Is.True);
                Assert.That(res.CallEdges.Any(c => c.CallerType == "BugService" && c.TargetType == "BugRepo" && c.TargetMethod == "InsertBug"), Is.True);
                Assert.That(res.CallEdges.Any(c => c.TargetMethod == "DoMystery"), Is.False, "Unresolved call must not be guessed.");
                Assert.That(res.ProcedureEdges.Any(p => p.CallerType == "BugRepo" && p.ProcedureName == "sp_InsertBug"), Is.True);
                Assert.That(res.ProcedureTableEdges.Any(pt => pt.ProcedureName == "sp_InsertBug" && pt.TableName == "Bugs"), Is.True);
            });
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    [Test]
    public void UiCapabilityExtractor_ReadsSiteMasterAndAspxText_WithCapabilityMapOverride()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-UiCap-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Web"));
        try
        {
            File.WriteAllText(Path.Combine(root, "Web", "Site.Master"),
                "<nav><a href=\"Web/CustomTracker.aspx\">Bug &amp; Defect</a></nav>");
            File.WriteAllText(Path.Combine(root, "Web", "CustomTracker.aspx"),
                "<title>Defect Board</title><asp:Button Text=\"Report Bug\" />");

            var facts = new[]
            {
                new Fact(EntityIdGenerator.Compute(EntityType.Page, "Web/CustomTracker.aspx"), EntityType.Page, "Web/CustomTracker.aspx", "CustomTracker.aspx", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Web/CustomTracker.aspx", 1), "t", "1", "h"),
                new Fact(EntityIdGenerator.Compute(EntityType.ServiceOperation, "BugService.Save"), EntityType.ServiceOperation, "BugService.Save", "BugService.Save", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Services/BugService.cs", 5), "t", "1", "h")
            };

            var caps = UiCapabilityExtractor.Extract(facts, root);
            Assert.That(caps.Any(c => c.Capability == "Defect & Bug Tracking" && c.Pages.Contains("CustomTracker.aspx") && c.Services.Contains("BugService.Save")), Is.True);
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }
}
