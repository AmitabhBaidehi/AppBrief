using System.IO;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace AppBrief.Extractors.Database.Parsing;

/// <summary>
/// Wrapper for Microsoft.SqlServer.TransactSql.ScriptDom parser with compatibility-level fallback
/// and failure isolation (FR-DB-03, NFR-REL-02).
/// </summary>
public sealed class TSqlModuleParser
{
    private static readonly string[] EmptyErrors = Array.Empty<string>();
    private static readonly string[] EmptyModuleError = new[] { "Empty or null module definition." };
    private readonly int _compatibilityLevel;

    public TSqlModuleParser(int compatibilityLevel = 160)
    {
        _compatibilityLevel = compatibilityLevel;
    }

    /// <summary>
    /// Parses a stored module definition (view, procedure, function, trigger) and extracts its references.
    /// </summary>
    public ModuleParseResult ParseModule(string sqlDefinition, string defaultSchema)
    {
        if (string.IsNullOrWhiteSpace(sqlDefinition))
        {
            return new ModuleParseResult(
                Success: false,
                References: Array.Empty<ParsedObjectReference>(),
                DynamicSqlOccurrences: Array.Empty<DynamicSqlOccurrence>(),
                TempTablesUsed: Array.Empty<string>(),
                ParseErrors: EmptyModuleError);
        }

        var parser = CreateParser(_compatibilityLevel);
        using var reader = new StringReader(sqlDefinition);
        var fragment = parser.Parse(reader, out var errors);

        if (errors != null && errors.Count > 0)
        {
            var errorList = errors.Select(e => $"Line {e.Line}, Col {e.Column}: {e.Message}").ToList();

            // Try fallback parser to newest if current failed and wasn't newest
            if (_compatibilityLevel < 160)
            {
                var fallbackParser = new TSql160Parser(initialQuotedIdentifiers: true);
                using var fallbackReader = new StringReader(sqlDefinition);
                var fallbackFragment = fallbackParser.Parse(fallbackReader, out var fallbackErrors);
                if (fallbackErrors == null || fallbackErrors.Count == 0)
                {
                    fragment = fallbackFragment;
                    errorList.Clear();
                }
            }

            if (fragment == null || errorList.Count > 0)
            {
                return new ModuleParseResult(
                    Success: false,
                    References: Array.Empty<ParsedObjectReference>(),
                    DynamicSqlOccurrences: Array.Empty<DynamicSqlOccurrence>(),
                    TempTablesUsed: Array.Empty<string>(),
                    ParseErrors: errorList);
            }
        }

        var cteCollector = new CteCollectorVisitor();
        fragment.Accept(cteCollector);

        var visitor = new SqlReferenceVisitor(defaultSchema, cteCollector.CteNames);
        fragment.Accept(visitor);

        var allReferences = new List<ParsedObjectReference>(visitor.References);
        var allDynamic = new List<DynamicSqlOccurrence>(visitor.DynamicSqlOccurrences);

        // Nested parse for literal dynamic SQL statements
        foreach (var dyn in visitor.DynamicSqlOccurrences)
        {
            if (dyn.IsLiteral && !string.IsNullOrWhiteSpace(dyn.LiteralSqlText))
            {
                var nestedResult = ParseModule(dyn.LiteralSqlText, defaultSchema);
                if (nestedResult.Success)
                {
                    foreach (var nRef in nestedResult.References)
                    {
                        allReferences.Add(nRef with { ExtractionMethod = "ParsedFromLiteral" });
                    }
                }
            }
        }

        // Deduplicate operations per referenced target
        var consolidated = allReferences
            .GroupBy(r => (r.ServerName, r.DatabaseName, r.SchemaName, r.ObjectName, r.Operation, r.ExtractionMethod),
                     (k, g) => g.First())
            .ToList();

        return new ModuleParseResult(
            Success: true,
            References: consolidated,
            DynamicSqlOccurrences: allDynamic,
            TempTablesUsed: visitor.TempTablesUsed,
            ParseErrors: EmptyErrors);
    }

    private static TSqlParser CreateParser(int compatibilityLevel)
    {
        return compatibilityLevel switch
        {
            >= 160 => new TSql160Parser(initialQuotedIdentifiers: true),
            >= 150 => new TSql150Parser(initialQuotedIdentifiers: true),
            >= 140 => new TSql140Parser(initialQuotedIdentifiers: true),
            >= 130 => new TSql130Parser(initialQuotedIdentifiers: true),
            >= 120 => new TSql120Parser(initialQuotedIdentifiers: true),
            >= 110 => new TSql110Parser(initialQuotedIdentifiers: true),
            _ => new TSql160Parser(initialQuotedIdentifiers: true)
        };
    }
}
