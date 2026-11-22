namespace AppBrief.Extractors.Database.Parsing;

/// <summary>
/// Types of database operations performed against a referenced entity (FR-DB-03).
/// </summary>
public enum DatabaseOperation
{
    Select,
    Insert,
    Update,
    Delete,
    Merge,
    Execute
}

/// <summary>
/// A normalized reference to a database object extracted from a T-SQL module body (FR-DB-03, FR-DB-04).
/// </summary>
public sealed record ParsedObjectReference(
    string? ServerName,
    string? DatabaseName,
    string SchemaName,
    string ObjectName,
    DatabaseOperation Operation,
    bool IsCrossDatabase,
    bool IsLinkedServer,
    bool IsExternalFunction,
    string ExtractionMethod = "T-SqlParser");

/// <summary>
/// Details of a dynamic SQL construct detected within a T-SQL module body (FR-DB-03, FR-COV-01, AT-20).
/// </summary>
public sealed record DynamicSqlOccurrence(
    bool IsLiteral,
    string? LiteralSqlText,
    string ConstructType,
    int Line,
    int Column,
    string Reason);

/// <summary>
/// Complete parse result for a single stored T-SQL module definition (FR-DB-03, FR-COV-02).
/// </summary>
public sealed record ModuleParseResult(
    bool Success,
    IReadOnlyList<ParsedObjectReference> References,
    IReadOnlyList<DynamicSqlOccurrence> DynamicSqlOccurrences,
    IReadOnlyList<string> TempTablesUsed,
    IReadOnlyList<string> ParseErrors);
