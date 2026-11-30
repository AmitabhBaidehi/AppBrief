using AppBrief.Contracts.Facts;
using AppBrief.Core.Analysis;
using AppBrief.Extractors.Code.Parsing;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class L2AnalysisTests
{
    [Test]
    public void CSharpSyntaxExtractor_ExtractsBusinessRulesRolesIntegrationsAndMvp()
    {
        const string source = """
            using System;
            using System.ComponentModel.DataAnnotations;
            using System.Net.Http;

            namespace Sample.Web;

            public interface IOrderView { }

            public sealed class OrderPresenter
            {
                public OrderPresenter(IOrderView view) { }
            }

            [Authorize(Roles = "Admin,Manager")]
            public sealed class OrderController : IOrderView
            {
                [Range(1, 1000)]
                public int Quantity { get; set; }

                public async void Submit(int amount, HttpClient http)
                {
                    if (amount <= 0)
                    {
                        throw new ArgumentOutOfRangeException(nameof(amount));
                    }
                    await http.PostAsync("https://api.example.com/orders", null!);
                }
            }
            """;

        var result = CSharpSyntaxExtractor.ExtractFile("OrderController.cs", "OrderController.cs", "Sample.Web", source, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.BusinessRules, Is.Not.Null);
            Assert.That(result.BusinessRules!.Any(r => r.Kind == "ValidationAttribute" && r.ContainingMember == "Quantity"), Is.True);
            Assert.That(result.BusinessRules!.Any(r => r.Kind == "GuardCondition" && r.Outcome == "Throw exception"), Is.True);
            Assert.That(result.RoleRules, Is.Not.Null);
            Assert.That(result.RoleRules!.Any(r => r.Kind == "Authorize" && r.RoleOrPolicy.Contains("Admin", StringComparison.Ordinal)), Is.True);
            Assert.That(result.ExternalIntegrations, Is.Not.Null);
            Assert.That(result.ExternalIntegrations!.Any(i => i.Kind == "Http" && i.Target.Contains("api.example.com", StringComparison.Ordinal)), Is.True);
            Assert.That(result.MvpBindings, Is.Not.Null);
            Assert.That(result.MvpBindings!.Any(m => m.PresenterType == "OrderPresenter" && m.ViewInterface == "IOrderView"), Is.True);
        });
    }

    [Test]
    public void CrudMatrixBuilder_AggregatesProcedureAndCodeOperationsDeterministically()
    {
        var tableId = EntityIdGenerator.Compute(EntityType.Table, "db:table:dbo.Orders");
        var procId = EntityIdGenerator.Compute(EntityType.Procedure, "db:proc:dbo.usp_SaveOrder");
        var codeId = EntityIdGenerator.Compute(EntityType.Integration, "Sample:data:Repo.cs:10:Orders");
        var loc = new SourceLocation("Repo.cs", 10);

        var facts = new[]
        {
            new Fact(tableId, EntityType.Table, "db:table:dbo.Orders", "dbo.Orders", FactKind.Extracted, Confidence.Confirmed, loc, "SqlServer", "1", "h1", "{}"),
            new Fact(procId, EntityType.Procedure, "db:proc:dbo.usp_SaveOrder", "dbo.usp_SaveOrder", FactKind.Extracted, Confidence.Confirmed, loc, "SqlServer", "1", "h2", "{}"),
            new Fact(codeId, EntityType.Integration, "Sample:data:Repo.cs:10:Orders", "EntityFramework:DbSet<Orders>", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h3", "{}")
        };
        var rels = new[]
        {
            new Relationship(procId, tableId, "Inserts", "INSERT", FactKind.Extracted, Confidence.Confirmed, "ScriptDom", "1", "h2", loc),
            new Relationship(procId, tableId, "Updates", "UPDATE", FactKind.Extracted, Confidence.Confirmed, "ScriptDom", "1", "h2", loc)
        };

        var rows = CrudMatrixBuilder.Build(facts, rels);

        Assert.Multiple(() =>
        {
            Assert.That(rows, Has.Count.EqualTo(2));
            var procRow = rows.Single(r => r.ActorKind == "Procedure");
            Assert.That(procRow.TableName, Is.EqualTo("dbo.Orders"));
            Assert.That(procRow.Create, Is.True);
            Assert.That(procRow.Update, Is.True);
            Assert.That(procRow.Delete, Is.False);
            var codeRow = rows.Single(r => r.ActorKind == "Code");
            Assert.That(codeRow.Read, Is.True);
        });
    }
}
