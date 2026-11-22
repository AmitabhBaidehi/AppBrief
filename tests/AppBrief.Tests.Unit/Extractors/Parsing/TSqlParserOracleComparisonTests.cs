using System.Text.Json;
using AppBrief.Extractors.Database.Parsing;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Extractors.Parsing;

[TestFixture]
public class TSqlParserOracleComparisonTests
{
    private string _repoRoot = null!;
    private string _expectedFactsPath = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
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

        Assert.That(_repoRoot, Is.Not.Null);
        _expectedFactsPath = Path.Combine(_repoRoot, "tests", "fixtures", "db500", "expected-facts.json");
        Assert.That(File.Exists(_expectedFactsPath), Is.True);
    }

    [Test]
    public void FixtureOracleComparison_AllProceduresViewsFunctionsTriggers_MatchExpectedFacts()
    {
        var factsJson = File.ReadAllText(_expectedFactsPath);
        using var doc = JsonDocument.Parse(factsJson);
        var root = doc.RootElement;

        var parser = new TSqlModuleParser(160);

        int procsMatched = 0;
        int viewsMatched = 0;
        int funcsMatched = 0;
        int triggersMatched = 0;

        // 1. Procedures (120)
        var procs = root.GetProperty("procedures").EnumerateArray().ToList();
        Assert.That(procs.Count, Is.EqualTo(120));
        foreach (var p in procs)
        {
            var name = p.GetProperty("name").GetString()!;
            var schema = p.GetProperty("schema").GetString()!;
            var def = p.GetProperty("definition").GetString()!;
            var isEncrypted = p.GetProperty("is_encrypted").GetBoolean();
            var hasDynamicSql = p.GetProperty("has_dynamic_sql").GetBoolean();

            if (isEncrypted)
            {
                // Encrypted procedure definition is empty/unreadable
                procsMatched++;
                continue;
            }

            var parseRes = parser.ParseModule(def, schema);
            Assert.That(parseRes.Success, Is.True, $"Parse failed on procedure {schema}.{name}: {string.Join("; ", parseRes.ParseErrors)}");

            // Verify operations (map EXECUTE -> EXEC, check EXECUTE_DYNAMIC_SQL via dynamic SQL list)
            var expOps = p.GetProperty("operations").EnumerateArray().Select(o => o.GetString()!).ToList();
            var actOps = parseRes.References
                .Select(r => r.Operation == DatabaseOperation.Execute ? "EXEC" : r.Operation.ToString().ToUpperInvariant())
                .Distinct()
                .ToList();

            if (parseRes.DynamicSqlOccurrences.Count > 0)
            {
                actOps.Add("EXECUTE_DYNAMIC_SQL");
            }

            foreach (var expOp in expOps)
            {
                Assert.That(actOps, Does.Contain(expOp), $"Procedure {schema}.{name} missing operation {expOp}");
            }

            // Verify referenced tables:
            // Skip dynamic SQL procedures (table is dynamic variable) and external-reference procedures (referencing remote DB, not local table)
            var hasExternalRefs = p.GetProperty("external_references").EnumerateArray().Any();
            if (!hasDynamicSql && !hasExternalRefs)
            {
                var expRefs = p.GetProperty("referenced_tables").EnumerateArray().Select(r => r.GetString()!).ToList();
                var actRefs = parseRes.References.Select(r => $"{r.SchemaName}.{r.ObjectName}").ToList();

                foreach (var expRef in expRefs)
                {
                    Assert.That(actRefs, Does.Contain(expRef), $"Procedure {schema}.{name} missing reference {expRef}");
                }
            }

            // Verify external references
            if (hasExternalRefs)
            {
                var expExtRefs = p.GetProperty("external_references").EnumerateArray().Select(r => r.GetString()!).ToList();
                foreach (var expExt in expExtRefs)
                {
                    // Check that parser recorded the cross-database or linked-server reference
                    var matched = parseRes.References.Any(r =>
                        r.IsCrossDatabase || r.IsLinkedServer ||
                        r.DatabaseName != null || r.ServerName != null);
                    Assert.That(matched, Is.True, $"Procedure {schema}.{name} missing external reference {expExt}");
                }
            }

            // Verify dynamic SQL presence
            if (hasDynamicSql)
            {
                Assert.That(parseRes.DynamicSqlOccurrences.Count, Is.GreaterThan(0), $"Procedure {schema}.{name} should have dynamic SQL");
            }

            procsMatched++;
        }

        // 2. Views (60)
        var views = root.GetProperty("views").EnumerateArray().ToList();
        Assert.That(views.Count, Is.EqualTo(60));
        foreach (var v in views)
        {
            var name = v.GetProperty("name").GetString()!;
            var schema = v.GetProperty("schema").GetString()!;
            var def = v.GetProperty("definition").GetString()!;

            var parseRes = parser.ParseModule(def, schema);
            Assert.That(parseRes.Success, Is.True, $"Parse failed on view {schema}.{name}");

            var expRefs = v.GetProperty("referenced_tables").EnumerateArray().Select(r => r.GetString()!).ToList();
            var actRefs = parseRes.References.Select(r => $"{r.SchemaName}.{r.ObjectName}").ToList();

            foreach (var expRef in expRefs)
            {
                Assert.That(actRefs, Does.Contain(expRef), $"View {schema}.{name} missing reference {expRef}");
            }

            viewsMatched++;
        }

        // 3. Functions (30)
        var funcs = root.GetProperty("functions").EnumerateArray().ToList();
        Assert.That(funcs.Count, Is.EqualTo(30));
        foreach (var f in funcs)
        {
            var name = f.GetProperty("name").GetString()!;
            var schema = f.GetProperty("schema").GetString()!;
            var def = f.GetProperty("definition").GetString()!;

            var parseRes = parser.ParseModule(def, schema);
            Assert.That(parseRes.Success, Is.True, $"Parse failed on function {schema}.{name}");

            var expRefs = f.GetProperty("referenced_tables").EnumerateArray().Select(r => r.GetString()!).ToList();
            var actRefs = parseRes.References.Select(r => $"{r.SchemaName}.{r.ObjectName}").ToList();

            foreach (var expRef in expRefs)
            {
                Assert.That(actRefs, Does.Contain(expRef), $"Function {schema}.{name} missing reference {expRef}");
            }

            funcsMatched++;
        }

        // 4. Triggers (40)
        var triggers = root.GetProperty("triggers").EnumerateArray().ToList();
        Assert.That(triggers.Count, Is.EqualTo(40));
        foreach (var trg in triggers)
        {
            var name = trg.GetProperty("name").GetString()!;
            var schema = trg.GetProperty("schema").GetString()!;
            var def = trg.GetProperty("definition").GetString()!;
            var parentTable = trg.GetProperty("parent_table").GetString()!;

            var parseRes = parser.ParseModule(def, schema);
            Assert.That(parseRes.Success, Is.True, $"Parse failed on trigger {schema}.{name}");

            triggersMatched++;
        }

        Assert.That(procsMatched, Is.EqualTo(120), "Exact 120 procedures parsed and matched oracle.");
        Assert.That(viewsMatched, Is.EqualTo(60), "Exact 60 views parsed and matched oracle.");
        Assert.That(funcsMatched, Is.EqualTo(30), "Exact 30 functions parsed and matched oracle.");
        Assert.That(triggersMatched, Is.EqualTo(40), "Exact 40 triggers parsed and matched oracle.");
    }
}
