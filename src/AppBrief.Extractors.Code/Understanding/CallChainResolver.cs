using System.Text.RegularExpressions;
using AppBrief.Contracts.Facts;
using AppBrief.Extractors.Code.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AppBrief.Extractors.Code.Understanding;

public sealed record ResolvedCallEdge(
    string CallerType,
    string CallerMethod,
    string TargetType,
    string TargetMethod,
    string RelativeFilePath,
    int LineNumber);

public sealed record ResolvedProcedureEdge(
    string CallerType,
    string CallerMethod,
    string ProcedureName,
    string RelativeFilePath,
    int LineNumber);

public sealed record ResolvedProcedureTableEdge(
    string ProcedureName,
    string TableName,
    string RelativeFilePath,
    int LineNumber);

public sealed record DiscoveredEntryPoint(
    string Kind,
    string TypeName,
    string MethodName,
    string RelativeFilePath,
    int LineNumber);

public sealed record CallGraphResolutionResult(
    IReadOnlyList<DiscoveredEntryPoint> EntryPoints,
    IReadOnlyList<ResolvedCallEdge> CallEdges,
    IReadOnlyList<ResolvedProcedureEdge> ProcedureEdges,
    IReadOnlyList<ResolvedProcedureTableEdge> ProcedureTableEdges);

/// <summary>
/// Resolves entry points and deterministic call chains (entry point -> service -> repository -> stored procedure -> table)
/// using Roslyn syntax trees and receiver-type resolution. Unresolved calls are skipped, never guessed.
/// </summary>
public static class CallChainResolver
{
    private static readonly Regex StoredProcRegex = new(
        @"""(?:\[?[A-Za-z0-9_]+\]?\.)?\[?((?:sp_|usp_)[A-Za-z0-9_]+)\]?""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex SqlProcStartRegex = new(
        @"CREATE\s+(?:OR\s+ALTER\s+)?PROC(?:EDURE)?\s+(?:\[?[A-Za-z0-9_]+\]?\.)?\[?([A-Za-z0-9_]+)\]?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex SqlTableRefRegex = new(
        @"\b(?:FROM|JOIN|INTO|UPDATE|DELETE\s+FROM)\s+(?:\[?[A-Za-z0-9_]+\]?\.)?\[?([A-Za-z_][A-Za-z0-9_]+)\]?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static CallGraphResolutionResult ResolveFromSourceRoot(string sourceRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        if (!Directory.Exists(sourceRoot))
        {
            return new CallGraphResolutionResult(
                Array.Empty<DiscoveredEntryPoint>(),
                Array.Empty<ResolvedCallEdge>(),
                Array.Empty<ResolvedProcedureEdge>(),
                Array.Empty<ResolvedProcedureTableEdge>());
        }

        var fullRoot = Path.GetFullPath(sourceRoot);
        var options = new CodeExtractorOptions();
        options.ExcludedDirectories.Add("PackageTmp");

        var csFiles = Directory.EnumerateFiles(fullRoot, "*.cs", SearchOption.AllDirectories)
            .Where(p => !IsIgnored(Path.GetRelativePath(fullRoot, p), options))
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Pass 1: collect all declared types and their methods + field/property types
        var methodsByType = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var fieldsByType = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var parsedTrees = new List<(string RelPath, CompilationUnitSyntax Root)>();

        foreach (var file in csFiles)
        {
            var rel = Path.GetRelativePath(fullRoot, file).Replace('\\', '/');
            try
            {
                var code = File.ReadAllText(file);
                var tree = CSharpSyntaxTree.ParseText(code, path: file);
                var root = tree.GetCompilationUnitRoot();
                parsedTrees.Add((rel, root));

                foreach (var typeDecl in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
                {
                    var typeName = typeDecl.Identifier.ValueText;
                    if (!methodsByType.TryGetValue(typeName, out var methodSet))
                    {
                        methodSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        methodsByType[typeName] = methodSet;
                    }
                    if (!fieldsByType.TryGetValue(typeName, out var fieldMap))
                    {
                        fieldMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        fieldsByType[typeName] = fieldMap;
                    }

                    foreach (var m in typeDecl.Members.OfType<MethodDeclarationSyntax>())
                    {
                        methodSet.Add(m.Identifier.ValueText);
                    }

                    foreach (var field in typeDecl.Members.OfType<FieldDeclarationSyntax>())
                    {
                        var fType = SimplifyTypeName(field.Declaration.Type.ToString());
                        foreach (var v in field.Declaration.Variables)
                        {
                            fieldMap[v.Identifier.ValueText] = fType;
                        }
                    }

                    foreach (var prop in typeDecl.Members.OfType<PropertyDeclarationSyntax>())
                    {
                        fieldMap[prop.Identifier.ValueText] = SimplifyTypeName(prop.Type.ToString());
                    }
                }
            }
            catch (IOException) { }
        }

        // Pass 2: collect entry points, receiver-typed call edges, and stored procedure calls
        var entryPoints = new List<DiscoveredEntryPoint>();
        var callEdges = new List<ResolvedCallEdge>();
        var procEdges = new List<ResolvedProcedureEdge>();
        var seenCalls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenProcs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (rel, root) in parsedTrees)
        {
            foreach (var typeDecl in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
            {
                var typeName = typeDecl.Identifier.ValueText;
                var typeFields = fieldsByType.GetValueOrDefault(typeName) ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                foreach (var method in typeDecl.Members.OfType<MethodDeclarationSyntax>())
                {
                    var methodName = method.Identifier.ValueText;
                    var line = method.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

                    if (TryClassifyEntryPoint(rel, typeName, method, out var epKind))
                    {
                        entryPoints.Add(new DiscoveredEntryPoint(epKind, typeName, methodName, rel, line));
                    }

                    // Build local variable + parameter type map for this method
                    var localTypes = new Dictionary<string, string>(typeFields, StringComparer.OrdinalIgnoreCase);
                    foreach (var param in method.ParameterList.Parameters)
                    {
                        if (param.Type is not null)
                        {
                            localTypes[param.Identifier.ValueText] = SimplifyTypeName(param.Type.ToString());
                        }
                    }
                    foreach (var local in method.DescendantNodes().OfType<VariableDeclarationSyntax>())
                    {
                        var declaredType = SimplifyTypeName(local.Type.ToString());
                        foreach (var v in local.Variables)
                        {
                            var inferred = declaredType;
                            if (string.Equals(inferred, "var", StringComparison.OrdinalIgnoreCase)
                                && v.Initializer?.Value is ObjectCreationExpressionSyntax objCreate)
                            {
                                inferred = SimplifyTypeName(objCreate.Type.ToString());
                            }
                            if (!string.Equals(inferred, "var", StringComparison.OrdinalIgnoreCase))
                            {
                                localTypes[v.Identifier.ValueText] = inferred;
                            }
                        }
                    }

                    // Resolve invocations
                    foreach (var inv in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
                    {
                        var callLine = inv.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                        string? targetType = null;
                        string? targetMethod = null;

                        if (inv.Expression is MemberAccessExpressionSyntax memberAccess)
                        {
                            targetMethod = memberAccess.Name.Identifier.ValueText;
                            if (memberAccess.Expression is IdentifierNameSyntax ident)
                            {
                                var name = ident.Identifier.ValueText;
                                if (localTypes.TryGetValue(name, out var resolved))
                                {
                                    targetType = resolved;
                                }
                                else if (methodsByType.ContainsKey(name))
                                {
                                    // Static class call: e.g. AuthorizationService.CanAccess(...)
                                    targetType = name;
                                }
                            }
                            else if (memberAccess.Expression is MemberAccessExpressionSyntax inner && inner.Expression is ThisExpressionSyntax)
                            {
                                var name = inner.Name.Identifier.ValueText;
                                if (localTypes.TryGetValue(name, out var resolved)) targetType = resolved;
                            }
                            else if (memberAccess.Expression is ObjectCreationExpressionSyntax newExpr)
                            {
                                targetType = SimplifyTypeName(newExpr.Type.ToString());
                            }
                            else if (memberAccess.Expression is ThisExpressionSyntax)
                            {
                                targetType = typeName;
                            }
                        }
                        else if (inv.Expression is IdentifierNameSyntax selfCall)
                        {
                            targetType = typeName;
                            targetMethod = selfCall.Identifier.ValueText;
                        }

                        if (targetType is not null && targetMethod is not null
                            && methodsByType.TryGetValue(targetType, out var targetMethods)
                            && targetMethods.Contains(targetMethod)
                            && !(string.Equals(targetType, typeName, StringComparison.OrdinalIgnoreCase)
                                 && string.Equals(targetMethod, methodName, StringComparison.OrdinalIgnoreCase)))
                        {
                            var edgeKey = $"{typeName}.{methodName}->{targetType}.{targetMethod}:{callLine}";
                            if (seenCalls.Add(edgeKey))
                            {
                                callEdges.Add(new ResolvedCallEdge(typeName, methodName, targetType, targetMethod, rel, callLine));
                            }
                        }
                    }

                    // Extract stored procedure literals inside this method
                    var methodText = method.ToString();
                    var methodStartLine = method.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    foreach (Match m in StoredProcRegex.Matches(methodText))
                    {
                        var proc = m.Groups[1].Value.Trim();
                        var pKey = $"{typeName}.{methodName}->{proc}";
                        if (seenProcs.Add(pKey))
                        {
                            procEdges.Add(new ResolvedProcedureEdge(typeName, methodName, proc, rel, methodStartLine));
                        }
                    }
                }
            }
        }

        // Pass 3: extract procedure -> table edges from .sql scripts
        var procTableEdges = ExtractProcedureTableEdges(fullRoot, options);

        return new CallGraphResolutionResult(entryPoints, callEdges, procEdges, procTableEdges);
    }

    private static List<ResolvedProcedureTableEdge> ExtractProcedureTableEdges(string fullRoot, CodeExtractorOptions options)
    {
        var edges = new List<ResolvedProcedureTableEdge>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sqlKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SELECT", "WHERE", "SET", "VALUES", "AS", "ON", "AND", "OR", "INNER", "LEFT", "RIGHT", "OUTER", "JOIN", "INSERTED", "DELETED"
        };

        foreach (var sqlFile in Directory.EnumerateFiles(fullRoot, "*.sql", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(fullRoot, sqlFile).Replace('\\', '/');
            if (IsIgnored(rel, options)) continue;
            try
            {
                var lines = File.ReadAllLines(sqlFile);
                string? currentProc = null;
                for (var i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];
                    var procMatch = SqlProcStartRegex.Match(line);
                    if (procMatch.Success)
                    {
                        currentProc = procMatch.Groups[1].Value.Trim();
                    }
                    if (line.Trim().Equals("GO", StringComparison.OrdinalIgnoreCase))
                    {
                        currentProc = null;
                        continue;
                    }
                    if (currentProc is null) continue;

                    foreach (Match tm in SqlTableRefRegex.Matches(line))
                    {
                        var tbl = tm.Groups[1].Value.Trim();
                        if (sqlKeywords.Contains(tbl) || tbl.StartsWith('@') || tbl.StartsWith('#')) continue;
                        if (seen.Add($"{currentProc}->{tbl}"))
                        {
                            edges.Add(new ResolvedProcedureTableEdge(currentProc, tbl, rel, i + 1));
                        }
                    }
                }
            }
            catch (IOException) { }
        }
        return edges;
    }

    private static bool TryClassifyEntryPoint(string relPath, string typeName, MethodDeclarationSyntax method, out string kind)
    {
        var methodName = method.Identifier.ValueText;
        var hasWebMethod = method.AttributeLists
            .SelectMany(a => a.Attributes)
            .Any(a => a.Name.ToString().Contains("WebMethod", StringComparison.OrdinalIgnoreCase));

        if (relPath.EndsWith(".asmx.cs", StringComparison.OrdinalIgnoreCase) && hasWebMethod)
        {
            kind = "ASMX WebMethod";
            return true;
        }
        if (relPath.EndsWith(".ashx.cs", StringComparison.OrdinalIgnoreCase) && methodName.Equals("ProcessRequest", StringComparison.OrdinalIgnoreCase))
        {
            kind = "ASHX Handler";
            return true;
        }
        if (relPath.EndsWith("Global.asax.cs", StringComparison.OrdinalIgnoreCase)
            && (methodName.Equals("Application_Start", StringComparison.OrdinalIgnoreCase) || methodName.Contains("Start", StringComparison.OrdinalIgnoreCase)))
        {
            kind = "Global.asax Startup";
            return true;
        }
        if (relPath.EndsWith(".aspx.cs", StringComparison.OrdinalIgnoreCase))
        {
            if (hasWebMethod)
            {
                kind = "ASPX WebMethod";
                return true;
            }
            if (methodName.Equals("Page_Load", StringComparison.OrdinalIgnoreCase)
                || methodName.EndsWith("_Click", StringComparison.OrdinalIgnoreCase)
                || methodName.EndsWith("_SelectedIndexChanged", StringComparison.OrdinalIgnoreCase)
                || methodName.EndsWith("_Command", StringComparison.OrdinalIgnoreCase)
                || method.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
            {
                kind = "ASPX Handler";
                return true;
            }
        }
        if (typeName.EndsWith("Handler", StringComparison.OrdinalIgnoreCase) && method.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword)))
        {
            kind = "HTTP Handler";
            return true;
        }
        kind = string.Empty;
        return false;
    }

    private static string SimplifyTypeName(string raw)
    {
        var s = raw.Trim();
        var lt = s.IndexOf('<', StringComparison.Ordinal);
        if (lt > 0) s = s[..lt];
        var dot = s.LastIndexOf('.');
        return dot >= 0 ? s[(dot + 1)..] : s;
    }

    private static bool IsIgnored(string relPath, CodeExtractorOptions options)
    {
        var norm = relPath.Replace('\\', '/');
        var parts = norm.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Any(p => options.ExcludedDirectories.Contains(p));
    }
}
