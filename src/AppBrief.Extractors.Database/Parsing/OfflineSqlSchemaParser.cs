using System.IO.Compression;
using System.Xml;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace AppBrief.Extractors.Database.Parsing;

public sealed record OfflineColumnInfo(string Name, string DataType, bool IsNullable);

public sealed record OfflineTableInfo(string SchemaName, string TableName, IReadOnlyList<OfflineColumnInfo> Columns);

public sealed record OfflineRoutineInfo(string Kind, string SchemaName, string Name, string Definition);

public sealed record OfflineSchemaModel(
    IReadOnlyList<OfflineTableInfo> Tables,
    IReadOnlyList<OfflineRoutineInfo> Routines,
    IReadOnlyList<string> ParseErrors);

/// <summary>
/// Extracts database schema metadata offline from T-SQL DDL scripts or .dacpac archives (FR-DB-11, NFR-SEC-03).
/// </summary>
public static class OfflineSqlSchemaParser
{
    public static OfflineSchemaModel ParseSqlScript(string sqlText)
    {
        ArgumentNullException.ThrowIfNull(sqlText);
        if (string.IsNullOrWhiteSpace(sqlText))
        {
            return new OfflineSchemaModel(Array.Empty<OfflineTableInfo>(), Array.Empty<OfflineRoutineInfo>(), Array.Empty<string>());
        }

        var parser = new TSql160Parser(initialQuotedIdentifiers: true);
        using var reader = new StringReader(sqlText);
        var fragment = parser.Parse(reader, out var errors);

        var tables = new List<OfflineTableInfo>();
        var routines = new List<OfflineRoutineInfo>();
        var parseErrors = errors?.Select(e => $"Line {e.Line}: {e.Message}").ToList() ?? new List<string>();

        if (fragment is not null)
        {
            var visitor = new DdlSchemaVisitor(tables, routines);
            fragment.Accept(visitor);
        }

        return new OfflineSchemaModel(
            tables.OrderBy(t => t.SchemaName, StringComparer.Ordinal).ThenBy(t => t.TableName, StringComparer.Ordinal).ToArray(),
            routines.OrderBy(r => r.Kind, StringComparer.Ordinal).ThenBy(r => r.SchemaName, StringComparer.Ordinal).ThenBy(r => r.Name, StringComparer.Ordinal).ToArray(),
            parseErrors);
    }

    public static OfflineSchemaModel ParseDacpac(string dacpacPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dacpacPath);
        if (!File.Exists(dacpacPath))
        {
            throw new FileNotFoundException("DACPAC file was not found.", dacpacPath);
        }

        using var stream = new FileStream(dacpacPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var modelEntry = zip.Entries.FirstOrDefault(e => string.Equals(e.FullName, "model.xml", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException("DACPAC archive does not contain model.xml.");

        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        using var entryStream = modelEntry.Open();
        using var reader = XmlReader.Create(entryStream, settings);
        var doc = new XmlDocument { XmlResolver = null };
        doc.Load(reader);

        var tables = new List<OfflineTableInfo>();
        var routines = new List<OfflineRoutineInfo>();

        var tableNodes = doc.SelectNodes("//*[local-name()='Element' and @Type='SqlTable']");
        if (tableNodes is not null)
        {
            foreach (XmlNode node in tableNodes)
            {
                var (schema, name) = SplitDacpacName(node.Attributes?["Name"]?.Value);
                if (string.IsNullOrWhiteSpace(name)) continue;

                var cols = new List<OfflineColumnInfo>();
                var colNodes = node.SelectNodes(".//*[local-name()='Element' and @Type='SqlSimpleColumn']");
                if (colNodes is not null)
                {
                    foreach (XmlNode col in colNodes)
                    {
                        var (_, colName) = SplitDacpacName(col.Attributes?["Name"]?.Value);
                        if (!string.IsNullOrWhiteSpace(colName))
                        {
                            cols.Add(new OfflineColumnInfo(colName, "unknown", true));
                        }
                    }
                }
                tables.Add(new OfflineTableInfo(schema, name, cols));
            }
        }

        AddDacpacRoutines(doc, "SqlView", "View", routines);
        AddDacpacRoutines(doc, "SqlProcedure", "Procedure", routines);

        return new OfflineSchemaModel(
            tables.OrderBy(t => t.SchemaName, StringComparer.Ordinal).ThenBy(t => t.TableName, StringComparer.Ordinal).ToArray(),
            routines.OrderBy(r => r.Kind, StringComparer.Ordinal).ThenBy(r => r.SchemaName, StringComparer.Ordinal).ThenBy(r => r.Name, StringComparer.Ordinal).ToArray(),
            Array.Empty<string>());
    }

    private static void AddDacpacRoutines(XmlDocument doc, string elementType, string kind, List<OfflineRoutineInfo> routines)
    {
        var nodes = doc.SelectNodes($"//*[local-name()='Element' and @Type='{elementType}']");
        if (nodes is null) return;
        foreach (XmlNode node in nodes)
        {
            var (schema, name) = SplitDacpacName(node.Attributes?["Name"]?.Value);
            if (!string.IsNullOrWhiteSpace(name))
            {
                routines.Add(new OfflineRoutineInfo(kind, schema, name, string.Empty));
            }
        }
    }

    private static (string Schema, string Name) SplitDacpacName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return ("dbo", string.Empty);
        var parts = raw.Split('.').Select(p => p.Trim('[', ']')).ToArray();
        return parts.Length >= 2 ? (parts[^2], parts[^1]) : ("dbo", parts[^1]);
    }

    private sealed class DdlSchemaVisitor(
        List<OfflineTableInfo> tables,
        List<OfflineRoutineInfo> routines) : TSqlFragmentVisitor
    {
        public override void ExplicitVisit(CreateTableStatement node)
        {
            var schema = node.SchemaObjectName.SchemaIdentifier?.Value ?? "dbo";
            var table = node.SchemaObjectName.BaseIdentifier.Value;
            var cols = new List<OfflineColumnInfo>();
            if (node.Definition?.ColumnDefinitions is not null)
            {
                foreach (var col in node.Definition.ColumnDefinitions)
                {
                    var colName = col.ColumnIdentifier.Value;
                    var dataType = col.DataType?.Name?.BaseIdentifier?.Value ?? "unknown";
                    bool isNullable = !col.Constraints.OfType<NullableConstraintDefinition>().Any(n => !n.Nullable);
                    cols.Add(new OfflineColumnInfo(colName, dataType, isNullable));
                }
            }
            tables.Add(new OfflineTableInfo(schema, table, cols));
        }

        public override void ExplicitVisit(CreateViewStatement node)
        {
            var schema = node.SchemaObjectName.SchemaIdentifier?.Value ?? "dbo";
            var name = node.SchemaObjectName.BaseIdentifier.Value;
            routines.Add(new OfflineRoutineInfo("View", schema, name, string.Empty));
        }

        public override void ExplicitVisit(CreateProcedureStatement node)
        {
            var schema = node.ProcedureReference.Name.SchemaIdentifier?.Value ?? "dbo";
            var name = node.ProcedureReference.Name.BaseIdentifier.Value;
            routines.Add(new OfflineRoutineInfo("Procedure", schema, name, string.Empty));
        }
    }
}
