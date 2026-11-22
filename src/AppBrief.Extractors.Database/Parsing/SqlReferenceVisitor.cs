using System.Text.RegularExpressions;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace AppBrief.Extractors.Database.Parsing;

/// <summary>
/// Pre-pass visitor to collect all Common Table Expression (CTE) names across the script.
/// </summary>
public sealed class CteCollectorVisitor : TSqlFragmentVisitor
{
    private readonly HashSet<string> _cteNames = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlySet<string> CteNames => _cteNames;

    public override void ExplicitVisit(CommonTableExpression node)
    {
        if (node.ExpressionName?.Value != null)
        {
            _cteNames.Add(node.ExpressionName.Value);
        }
        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(WithCtesAndXmlNamespaces node)
    {
        if (node.CommonTableExpressions != null)
        {
            foreach (var cte in node.CommonTableExpressions)
            {
                if (cte.ExpressionName?.Value != null)
                {
                    _cteNames.Add(cte.ExpressionName.Value);
                }
            }
        }
        base.ExplicitVisit(node);
    }
}

/// <summary>
/// Parser visitor extracting referenced tables, views, procedures, functions, operations,
/// dynamic SQL expressions, temp tables, and cross-db / linked-server calls (FR-DB-03, FR-DB-04).
/// </summary>
public sealed partial class SqlReferenceVisitor : TSqlFragmentVisitor
{
    private readonly string _defaultSchema;
    private readonly IReadOnlySet<string> _cteNames;
    private readonly HashSet<string> _tempTables = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<ParsedObjectReference> _references = new();
    private readonly List<DynamicSqlOccurrence> _dynamicSql = new();

    public SqlReferenceVisitor(string defaultSchema, IReadOnlySet<string> cteNames)
    {
        _defaultSchema = string.IsNullOrWhiteSpace(defaultSchema) ? "dbo" : defaultSchema;
        _cteNames = cteNames;
    }

    public IReadOnlyList<ParsedObjectReference> References => _references;
    public IReadOnlyList<DynamicSqlOccurrence> DynamicSqlOccurrences => _dynamicSql;
    public IReadOnlyList<string> TempTablesUsed => _tempTables.OrderBy(t => t, StringComparer.Ordinal).ToList();

    public override void ExplicitVisit(NamedTableReference node)
    {
        if (node.SchemaObject != null)
        {
            RecordSchemaObject(node.SchemaObject, DatabaseOperation.Select);
        }
        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(InsertStatement node)
    {
        if (node.InsertSpecification?.Target is NamedTableReference target && target.SchemaObject != null)
        {
            RecordSchemaObject(target.SchemaObject, DatabaseOperation.Insert);
        }
        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(UpdateStatement node)
    {
        if (node.UpdateSpecification?.Target is NamedTableReference target && target.SchemaObject != null)
        {
            RecordSchemaObject(target.SchemaObject, DatabaseOperation.Update);
        }
        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(DeleteStatement node)
    {
        if (node.DeleteSpecification?.Target is NamedTableReference target && target.SchemaObject != null)
        {
            RecordSchemaObject(target.SchemaObject, DatabaseOperation.Delete);
        }
        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(MergeStatement node)
    {
        if (node.MergeSpecification?.Target is NamedTableReference target && target.SchemaObject != null)
        {
            RecordSchemaObject(target.SchemaObject, DatabaseOperation.Merge);
        }
        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(ExecuteStatement node)
    {
        if (node.ExecuteSpecification?.ExecutableEntity is ExecutableProcedureReference procRef)
        {
            if (procRef.ProcedureReference?.ProcedureVariable != null)
            {
                // Dynamic SQL via EXEC @procVar
                _dynamicSql.Add(new DynamicSqlOccurrence(
                    IsLiteral: false,
                    LiteralSqlText: null,
                    ConstructType: "EXEC @variable",
                    Line: node.StartLine,
                    Column: node.StartColumn,
                    Reason: "Dynamic procedure name stored in variable."));
            }
            else if (procRef.ProcedureReference?.ProcedureReference != null)
            {
                var procObj = procRef.ProcedureReference.ProcedureReference.Name;
                var procName = procObj?.BaseIdentifier?.Value;

                // Check for sp_executesql
                if (string.Equals(procName, "sp_executesql", StringComparison.OrdinalIgnoreCase))
                {
                    HandleSpExecuteSql(procRef.Parameters, node.StartLine, node.StartColumn);
                }
                else if (procObj != null)
                {
                    RecordSchemaObject(procObj, DatabaseOperation.Execute);
                }
            }
        }
        else if (node.ExecuteSpecification?.ExecutableEntity is ExecutableStringList stringList)
        {
            // EXEC ('SELECT ...') or EXEC (@sql) or EXEC ('...' + @x)
            HandleExecStringList(stringList, node.StartLine, node.StartColumn);
        }

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(OpenRowsetTableReference node)
    {
        _references.Add(new ParsedObjectReference(
            ServerName: null,
            DatabaseName: null,
            SchemaName: "EXTERNAL",
            ObjectName: "OPENROWSET",
            Operation: DatabaseOperation.Select,
            IsCrossDatabase: false,
            IsLinkedServer: true,
            IsExternalFunction: true));

        base.ExplicitVisit(node);
    }

    public override void ExplicitVisit(OpenQueryTableReference node)
    {
        var server = node.LinkedServer?.Value;
        _references.Add(new ParsedObjectReference(
            ServerName: server,
            DatabaseName: null,
            SchemaName: "EXTERNAL",
            ObjectName: "OPENQUERY",
            Operation: DatabaseOperation.Select,
            IsCrossDatabase: false,
            IsLinkedServer: true,
            IsExternalFunction: true));

        base.ExplicitVisit(node);
    }

    private void HandleSpExecuteSql(IList<ExecuteParameter> parameters, int line, int col)
    {
        if (parameters.Count > 0 && parameters[0].ParameterValue is StringLiteral strLit)
        {
            _dynamicSql.Add(new DynamicSqlOccurrence(
                IsLiteral: true,
                LiteralSqlText: strLit.Value,
                ConstructType: "sp_executesql literal",
                Line: line,
                Column: col,
                Reason: "Literal dynamic SQL statement passed to sp_executesql."));
        }
        else
        {
            _dynamicSql.Add(new DynamicSqlOccurrence(
                IsLiteral: false,
                LiteralSqlText: null,
                ConstructType: "sp_executesql variable",
                Line: line,
                Column: col,
                Reason: "Runtime-computed dynamic SQL expression passed to sp_executesql."));
        }
    }

    private void HandleExecStringList(ExecutableStringList stringList, int line, int col)
    {
        if (stringList.Strings.Count == 1 && stringList.Strings[0] is StringLiteral lit)
        {
            _dynamicSql.Add(new DynamicSqlOccurrence(
                IsLiteral: true,
                LiteralSqlText: lit.Value,
                ConstructType: "EXEC ('...') literal",
                Line: line,
                Column: col,
                Reason: "Literal dynamic SQL statement in EXEC()."));
        }
        else
        {
            _dynamicSql.Add(new DynamicSqlOccurrence(
                IsLiteral: false,
                LiteralSqlText: null,
                ConstructType: "EXEC (@sql) expression",
                Line: line,
                Column: col,
                Reason: "Dynamic SQL statement built from variables or expressions in EXEC()."));
        }
    }

    private void RecordSchemaObject(SchemaObjectName obj, DatabaseOperation operation)
    {
        var rawName = obj.BaseIdentifier?.Value;
        if (string.IsNullOrEmpty(rawName)) return;

        // Skip CTEs
        if (_cteNames.Contains(rawName)) return;

        // Skip or record Temp tables & table variables
        if (rawName.StartsWith('#'))
        {
            _tempTables.Add(rawName);
            if (operation != DatabaseOperation.Select)
            {
                // Record temp table operation
                _references.Add(new ParsedObjectReference(
                    ServerName: null,
                    DatabaseName: null,
                    SchemaName: _defaultSchema,
                    ObjectName: rawName,
                    Operation: operation,
                    IsCrossDatabase: false,
                    IsLinkedServer: false,
                    IsExternalFunction: false));
            }
            return;
        }
        if (rawName.StartsWith('@'))
        {
            return;
        }

        var schema = obj.SchemaIdentifier?.Value;
        var database = obj.DatabaseIdentifier?.Value;
        var server = obj.ServerIdentifier?.Value;

        var isLinked = !string.IsNullOrEmpty(server);
        var isCrossDb = !isLinked && !string.IsNullOrEmpty(database);

        var finalSchema = string.IsNullOrEmpty(schema) ? _defaultSchema : schema;

        _references.Add(new ParsedObjectReference(
            ServerName: server,
            DatabaseName: database,
            SchemaName: finalSchema,
            ObjectName: rawName,
            Operation: operation,
            IsCrossDatabase: isCrossDb,
            IsLinkedServer: isLinked,
            IsExternalFunction: false));
    }
}
