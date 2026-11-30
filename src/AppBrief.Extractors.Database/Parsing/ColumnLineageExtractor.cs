using System.IO;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace AppBrief.Extractors.Database.Parsing;

public sealed record ColumnLineageEdge(
    string TargetObject,
    string TargetColumn,
    string SourceObjectOrAlias,
    string SourceColumn,
    string Operation);

/// <summary>
/// Extracts column-level T-SQL lineage across INSERT/SELECT/UPDATE statements using ScriptDom (FR-DB-10).
/// </summary>
public sealed class ColumnLineageExtractor : TSqlFragmentVisitor
{
    private readonly string _defaultSchema;
    private readonly List<ColumnLineageEdge> _edges = new();

    private ColumnLineageExtractor(string defaultSchema)
    {
        _defaultSchema = string.IsNullOrWhiteSpace(defaultSchema) ? "dbo" : defaultSchema;
    }

    public static IReadOnlyList<ColumnLineageEdge> Extract(string tsqlDefinition, string defaultSchema = "dbo")
    {
        if (string.IsNullOrWhiteSpace(tsqlDefinition))
        {
            return Array.Empty<ColumnLineageEdge>();
        }

        var parser = new TSql160Parser(initialQuotedIdentifiers: true);
        using var reader = new StringReader(tsqlDefinition);
        var fragment = parser.Parse(reader, out var errors);
        if (fragment is null || (errors is { Count: > 0 } && fragment is not TSqlScript))
        {
            return Array.Empty<ColumnLineageEdge>();
        }

        var visitor = new ColumnLineageExtractor(defaultSchema);
        fragment.Accept(visitor);
        return visitor._edges;
    }

    public override void ExplicitVisit(InsertStatement node)
    {
        var spec = node.InsertSpecification;
        if (spec?.Target is NamedTableReference targetRef &&
            spec.InsertSource is SelectInsertSource selectSource &&
            selectSource.Select is QuerySpecification query)
        {
            var targetObject = FormatSchemaObject(targetRef.SchemaObject);
            var defaultSource = FirstFromTable(query) ?? "QuerySource";
            var count = Math.Min(spec.Columns?.Count ?? 0, query.SelectElements?.Count ?? 0);

            for (var i = 0; i < count; i++)
            {
                var targetCol = spec.Columns![i].MultiPartIdentifier?.Identifiers.LastOrDefault()?.Value;
                if (string.IsNullOrWhiteSpace(targetCol)) continue;

                if (query.SelectElements![i] is SelectScalarExpression scalar &&
                    TryReadColumnRef(scalar.Expression, defaultSource, out var srcObj, out var srcCol))
                {
                    _edges.Add(new ColumnLineageEdge(targetObject, targetCol, srcObj, srcCol, "Insert"));
                }
            }
        }

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(UpdateStatement node)
    {
        var spec = node.UpdateSpecification;
        if (spec?.Target is NamedTableReference targetRef && spec.SetClauses is not null)
        {
            var targetObject = FormatSchemaObject(targetRef.SchemaObject);
            foreach (var clause in spec.SetClauses.OfType<AssignmentSetClause>())
            {
                var targetCol = clause.Column?.MultiPartIdentifier?.Identifiers.LastOrDefault()?.Value;
                if (string.IsNullOrWhiteSpace(targetCol)) continue;

                if (TryReadColumnRef(clause.NewValue, targetObject, out var srcObj, out var srcCol))
                {
                    _edges.Add(new ColumnLineageEdge(targetObject, targetCol, srcObj, srcCol, "Update"));
                }
            }
        }

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(QuerySpecification node)
    {
        var defaultSource = FirstFromTable(node) ?? "QuerySource";
        if (node.SelectElements is not null)
        {
            foreach (var scalar in node.SelectElements.OfType<SelectScalarExpression>())
            {
                var alias = scalar.ColumnName?.Value;
                if (string.IsNullOrWhiteSpace(alias)) continue;

                if (TryReadColumnRef(scalar.Expression, defaultSource, out var srcObj, out var srcCol))
                {
                    _edges.Add(new ColumnLineageEdge("OutputResult", alias, srcObj, srcCol, "Select"));
                }
            }
        }

        base.ExplicitVisit(node);
    }

    private string FormatSchemaObject(SchemaObjectName? name)
    {
        if (name?.BaseIdentifier?.Value is null) return $"{_defaultSchema}.Unknown";
        var schema = name.SchemaIdentifier?.Value ?? _defaultSchema;
        return $"{schema}.{name.BaseIdentifier.Value}";
    }

    private string? FirstFromTable(QuerySpecification query)
    {
        var first = query.FromClause?.TableReferences?.OfType<NamedTableReference>().FirstOrDefault();
        return first?.SchemaObject is null ? null : FormatSchemaObject(first.SchemaObject);
    }

    private static bool TryReadColumnRef(ScalarExpression? expr, string fallbackObject, out string sourceObject, out string sourceColumn)
    {
        if (expr is ColumnReferenceExpression colRef && colRef.MultiPartIdentifier?.Identifiers is { Count: > 0 } ids)
        {
            sourceColumn = ids[^1].Value;
            sourceObject = ids.Count >= 2 ? ids[^2].Value : fallbackObject;
            return !string.IsNullOrWhiteSpace(sourceColumn);
        }

        sourceObject = string.Empty;
        sourceColumn = string.Empty;
        return false;
    }
}
