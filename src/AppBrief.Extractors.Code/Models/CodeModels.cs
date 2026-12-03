namespace AppBrief.Extractors.Code.Models;

/// <summary>
/// Configurable options for code and project scanning, inventory, and default exclusions (FR-INP-09).
/// </summary>
public sealed class CodeExtractorOptions
{
    /// <summary>
    /// Default directory patterns excluded from code analysis.
    /// </summary>
    public HashSet<string> ExcludedDirectories { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin",
        "obj",
        "PackageTmp",
        ".git",
        "packages",
        "node_modules",
        ".vs"
    };

    /// <summary>
    /// Default file extensions or suffixes excluded from code analysis.
    /// </summary>
    public HashSet<string> ExcludedFileSuffixes { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ".min.js",
        ".min.css",
        ".g.cs"
    };

    /// <summary>
    /// Maximum concurrency degree for parallel C# file parsing within a project.
    /// </summary>
    public int MaxDegreeOfParallelism { get; set; } = Math.Min(4, Math.Max(1, Environment.ProcessorCount));

    /// <summary>
    /// Whether designer files (*.designer.cs) are parsed as partial types (flagged as generated parts).
    /// </summary>
    public bool ParseDesignerFilesAsPartial { get; set; } = true;
}

/// <summary>
/// Represents an exclusion encountered during source root inventory (FR-INP-09).
/// </summary>
public sealed record DiscoveredExclusion(
    string RelativePath,
    string ExclusionRule,
    bool IsDirectory);

/// <summary>
/// Discovered solution and project files in the source root (FR-INP-03).
/// </summary>
public sealed record SourceInventory(
    IReadOnlyList<string> SolutionFiles,
    IReadOnlyList<DiscoveredProject> Projects,
    IReadOnlyList<DiscoveredFile> IncludedFiles,
    IReadOnlyList<DiscoveredExclusion> ExcludedItems,
    int TotalFiles,
    int TotalLinesOfCode);

public sealed record DiscoveredProject(
    string ProjectName,
    string RelativePath,
    string ProjectStyle, // "old" or "sdk"
    IReadOnlyList<string> TargetFrameworks,
    IReadOnlyList<string> ProjectReferences,
    IReadOnlyList<DiscoveredPackageRef> PackageReferences,
    IReadOnlyList<DiscoveredAssemblyRef> AssemblyReferences);

public sealed record DiscoveredPackageRef(string PackageId, string Version);

public sealed record DiscoveredAssemblyRef(string AssemblyName, string? HintPath, bool Exists, bool IsMissingRequired);

public sealed record DiscoveredFile(
    string RelativePath,
    string ProjectName,
    int LineCount,
    string Sha256Hash,
    bool IsDesignerFile);

public sealed record DiscoveredType(
    string TypeFqn,
    string Name,
    string Namespace,
    string Kind, // class, interface, struct, enum
    string Modifiers,
    string RelativeFilePath,
    int LineNumber,
    bool IsPartial,
    bool IsNested,
    string? ParentTypeFqn,
    IReadOnlyList<string> BaseTypes,
    IReadOnlyList<string> Interfaces,
    IReadOnlyList<DiscoveredAttributeInfo> Attributes,
    IReadOnlyList<DiscoveredMember> Members);

public sealed record DiscoveredMember(
    string Name,
    string MemberKind, // method, constructor, property, field, event
    string Modifiers,
    string ReturnType,
    int LineNumber,
    IReadOnlyList<DiscoveredAttributeInfo> Attributes,
    string Signature);

public sealed record DiscoveredAttributeInfo(string Name, string Arguments);

public sealed record DiscoveredReflectionPattern(
    string RelativeFilePath,
    int LineNumber,
    string PatternType, // Activator.CreateInstance, Type.GetType, Assembly.Load, MethodInfo.Invoke, dynamic
    string ExpressionSnippet,
    string Reason);

public sealed record DiscoveredConfigEntry(
    string RelativeFilePath,
    string OwningProject,
    string Section,
    string Key,
    string Value,
    bool IsSecret);

public sealed record DiscoveredDataAccess(
    string Technology,
    string OperationKind,
    string TargetName,
    string RelativeFilePath,
    int LineNumber,
    string? ContainingMethod = null);

public sealed record DiscoveredEntryPoint(
    string Kind,
    string Name,
    string? RouteOrTrigger,
    string RelativeFilePath,
    int LineNumber,
    string? ContainingType = null);

public sealed record DiscoveredMethodCall(
    string CallerTypeName,
    string CallerMethodName,
    int CallerLine,
    string TargetName,
    string? QualifierName,
    string RelativeFilePath,
    int CallLine);

public sealed record DiscoveredBusinessRule(
    string Kind,
    string ConditionExpression,
    string Outcome,
    string ContainingType,
    string ContainingMember,
    string RelativeFilePath,
    int LineNumber);

public sealed record DiscoveredRoleRule(
    string Kind,
    string RoleOrPolicy,
    string TargetType,
    string? TargetMember,
    string RelativeFilePath,
    int LineNumber);

public sealed record DiscoveredExternalIntegration(
    string Kind,
    string Target,
    string ContainingType,
    string ContainingMember,
    string RelativeFilePath,
    int LineNumber);

public sealed record DiscoveredMvpBinding(
    string PresenterType,
    string ViewInterface,
    string? ViewType,
    string RelativeFilePath,
    int LineNumber);

public sealed record FileExtractionResult(
    string RelativeFilePath,
    string OwningProject,
    string Sha256Hash,
    IReadOnlyList<DiscoveredType> Types,
    IReadOnlyList<DiscoveredReflectionPattern> ReflectionPatterns,
    bool HasSyntaxErrors,
    IReadOnlyList<string> ErrorMessages,
    IReadOnlyList<DiscoveredDataAccess>? DataAccessUsages = null,
    IReadOnlyList<DiscoveredEntryPoint>? EntryPoints = null,
    IReadOnlyList<DiscoveredMethodCall>? MethodCalls = null,
    IReadOnlyList<DiscoveredBusinessRule>? BusinessRules = null,
    IReadOnlyList<DiscoveredRoleRule>? RoleRules = null,
    IReadOnlyList<DiscoveredExternalIntegration>? ExternalIntegrations = null,
    IReadOnlyList<DiscoveredMvpBinding>? MvpBindings = null);
