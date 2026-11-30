using System.Security.Cryptography;
using AppBrief.Extractors.Code.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AppBrief.Extractors.Code.Parsing;

/// <summary>
/// Roslyn syntax tree based C# extractor (FR-COD-01, FR-COD-03, FR-COD-18, FR-COV-01, AT-01, AT-20).
/// Extracts types, members, hierarchies, attributes, and reflection/late-bound patterns defensively without semantic model or MSBuild.
/// </summary>
public static class CSharpSyntaxExtractor
{
    /// <summary>
    /// Parses a single C# source file and extracts types, members, and reflection patterns.
    /// Never crashes the pipeline if a file has syntax errors; records errors as diagnostics and parses what it can.
    /// </summary>
    public static FileExtractionResult ExtractFile(
        string filePath,
        string relativeFilePath,
        string owningProject,
        string sourceText,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sourceText);
        cancellationToken.ThrowIfCancellationRequested();

        var hash = Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(sourceText)));
        var syntaxTree = CSharpSyntaxTree.ParseText(sourceText, cancellationToken: cancellationToken);
        var root = syntaxTree.GetCompilationUnitRoot(cancellationToken);

        var diagnostics = syntaxTree.GetDiagnostics(cancellationToken);
        var hasSyntaxErrors = false;
        var errorMessages = new List<string>();

        foreach (var diag in diagnostics)
        {
            if (diag.Severity == DiagnosticSeverity.Error)
            {
                hasSyntaxErrors = true;
                var lineSpan = diag.Location.GetLineSpan();
                errorMessages.Add($"Line {lineSpan.StartLinePosition.Line + 1}: {diag.GetMessage(System.Globalization.CultureInfo.InvariantCulture)}");
            }
        }

        var types = new List<DiscoveredType>();
        var reflectionPatterns = new List<DiscoveredReflectionPattern>();
        var dataAccess = new List<DiscoveredDataAccess>();
        var entryPoints = new List<DiscoveredEntryPoint>();
        var methodCalls = new List<DiscoveredMethodCall>();
        var businessRules = new List<DiscoveredBusinessRule>();
        var roleRules = new List<DiscoveredRoleRule>();
        var externalIntegrations = new List<DiscoveredExternalIntegration>();
        var mvpBindings = new List<DiscoveredMvpBinding>();

        // Traverse root nodes
        TraverseCompilationUnit(root, relativeFilePath, owningProject, types, reflectionPatterns, cancellationToken);
        ExtractDataAccessAndEntryPoints(root, relativeFilePath, dataAccess, entryPoints, methodCalls);
        L2CodePatternsExtractor.Extract(root, relativeFilePath, businessRules, roleRules, externalIntegrations, mvpBindings);

        // Sort ordinally for determinism
        types.Sort((a, b) => string.Compare(a.TypeFqn, b.TypeFqn, StringComparison.Ordinal));
        reflectionPatterns.Sort((a, b) => a.LineNumber != b.LineNumber
            ? a.LineNumber.CompareTo(b.LineNumber)
            : string.Compare(a.ExpressionSnippet, b.ExpressionSnippet, StringComparison.Ordinal));
        dataAccess.Sort((a, b) => a.LineNumber != b.LineNumber
            ? a.LineNumber.CompareTo(b.LineNumber)
            : string.Compare(a.TargetName, b.TargetName, StringComparison.Ordinal));
        entryPoints.Sort((a, b) => a.LineNumber != b.LineNumber
            ? a.LineNumber.CompareTo(b.LineNumber)
            : string.Compare(a.Name, b.Name, StringComparison.Ordinal));
        methodCalls.Sort((a, b) => a.CallLine != b.CallLine
            ? a.CallLine.CompareTo(b.CallLine)
            : string.Compare(a.TargetName, b.TargetName, StringComparison.Ordinal));

        return new FileExtractionResult(
            relativeFilePath,
            owningProject,
            hash,
            types,
            reflectionPatterns,
            hasSyntaxErrors,
            errorMessages,
            dataAccess,
            entryPoints,
            methodCalls,
            businessRules,
            roleRules,
            externalIntegrations,
            mvpBindings);
    }

    private static void TraverseCompilationUnit(
        CompilationUnitSyntax root,
        string relPath,
        string proj,
        List<DiscoveredType> types,
        List<DiscoveredReflectionPattern> reflectionPatterns,
        CancellationToken cancellationToken)
    {
        // 1. Check for reflection patterns in the entire tree
        CheckReflectionPatterns(root, relPath, reflectionPatterns);

        // 2. Traverse namespace declarations and top-level types
        foreach (var member in root.Members)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (member is BaseNamespaceDeclarationSyntax nsSyntax)
            {
                var nsName = nsSyntax.Name.ToString();
                foreach (var nsMember in nsSyntax.Members)
                {
                    if (nsMember is BaseTypeDeclarationSyntax typeSyntax)
                    {
                        ProcessType(typeSyntax, nsName, parentFqn: null, relPath, proj, types, cancellationToken);
                    }
                }
            }
            else if (member is BaseTypeDeclarationSyntax typeSyntax)
            {
                ProcessType(typeSyntax, currentNamespace: string.Empty, parentFqn: null, relPath, proj, types, cancellationToken);
            }
        }
    }

    private static void ProcessType(
        BaseTypeDeclarationSyntax typeSyntax,
        string currentNamespace,
        string? parentFqn,
        string relPath,
        string proj,
        List<DiscoveredType> types,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var typeName = typeSyntax.Identifier.ValueText;
        var arity = 0;
        if (typeSyntax is TypeDeclarationSyntax tds && tds.TypeParameterList != null)
        {
            arity = tds.TypeParameterList.Parameters.Count;
        }

        var localNameWithArity = arity > 0 ? $"{typeName}`{arity}" : typeName;
        string typeFqn;
        if (parentFqn != null)
        {
            typeFqn = $"{parentFqn}+{localNameWithArity}";
        }
        else if (!string.IsNullOrEmpty(currentNamespace))
        {
            typeFqn = $"{currentNamespace}.{localNameWithArity}";
        }
        else
        {
            typeFqn = localNameWithArity;
        }

        var kind = typeSyntax switch
        {
            ClassDeclarationSyntax => "class",
            InterfaceDeclarationSyntax => "interface",
            StructDeclarationSyntax => "struct",
            EnumDeclarationSyntax => "enum",
            RecordDeclarationSyntax rds when rds.ClassOrStructKeyword.Text == "struct" => "struct",
            RecordDeclarationSyntax => "class",
            _ => "type"
        };

        var isPartial = typeSyntax.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword));
        var isNested = parentFqn != null;

        var modifiers = string.Join(" ", typeSyntax.Modifiers.Select(m => m.Text));
        var line = typeSyntax.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

        // Base types and interfaces
        var baseTypes = new List<string>();
        var interfaces = new List<string>();
        if (typeSyntax.BaseList != null)
        {
            for (int i = 0; i < typeSyntax.BaseList.Types.Count; i++)
            {
                var baseTypeSyntax = typeSyntax.BaseList.Types[i];
                var nameStr = baseTypeSyntax.Type.ToString();
                // Roslyn doesn't do semantic resolution without compilation, so convention:
                // If it starts with 'I' and second letter is uppercase, or if i > 0 and class already has a base, treat as interface
                if (i == 0 && kind == "class" && !(nameStr.Length >= 2 && nameStr[0] == 'I' && char.IsUpper(nameStr[1])))
                {
                    baseTypes.Add(nameStr);
                }
                else
                {
                    interfaces.Add(nameStr);
                }
            }
        }

        // Attributes
        var attributes = ExtractAttributes(typeSyntax.AttributeLists);

        // Members
        var members = new List<DiscoveredMember>();
        if (typeSyntax is TypeDeclarationSyntax typeDecl)
        {
            foreach (var m in typeDecl.Members)
            {
                if (m is BaseTypeDeclarationSyntax nestedType)
                {
                    ProcessType(nestedType, currentNamespace, typeFqn, relPath, proj, types, cancellationToken);
                }
                else
                {
                    var discMember = ExtractMember(m, typeFqn);
                    if (discMember != null)
                    {
                        members.Add(discMember);
                    }
                }
            }
        }
        else if (typeSyntax is EnumDeclarationSyntax enumDecl)
        {
            foreach (var enumMember in enumDecl.Members)
            {
                var mLine = enumMember.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                var mAttrs = ExtractAttributes(enumMember.AttributeLists);
                members.Add(new DiscoveredMember(
                    enumMember.Identifier.ValueText,
                    "field",
                    "public",
                    enumDecl.Identifier.ValueText,
                    mLine,
                    mAttrs,
                    Signature: enumMember.Identifier.ValueText));
            }
        }

        members.Sort((a, b) => a.LineNumber != b.LineNumber
            ? a.LineNumber.CompareTo(b.LineNumber)
            : string.Compare(a.Name, b.Name, StringComparison.Ordinal));

        types.Add(new DiscoveredType(
            typeFqn,
            typeName,
            currentNamespace,
            kind,
            modifiers,
            relPath,
            line,
            isPartial,
            isNested,
            parentFqn,
            baseTypes,
            interfaces,
            attributes,
            members));
    }

    private static DiscoveredMember? ExtractMember(MemberDeclarationSyntax memberSyntax, string parentTypeFqn)
    {
        var line = memberSyntax.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        var modifiers = string.Join(" ", memberSyntax.Modifiers.Select(m => m.Text));
        var attrs = ExtractAttributes(memberSyntax.AttributeLists);

        switch (memberSyntax)
        {
            case MethodDeclarationSyntax method:
                return new DiscoveredMember(
                    method.Identifier.ValueText,
                    "method",
                    modifiers,
                    method.ReturnType.ToString(),
                    line,
                    attrs,
                    Signature: $"{method.ReturnType} {method.Identifier.ValueText}{method.ParameterList}");

            case ConstructorDeclarationSyntax ctor:
                return new DiscoveredMember(
                    ctor.Identifier.ValueText,
                    "constructor",
                    modifiers,
                    "void",
                    line,
                    attrs,
                    Signature: $"{ctor.Identifier.ValueText}{ctor.ParameterList}");

            case PropertyDeclarationSyntax prop:
                return new DiscoveredMember(
                    prop.Identifier.ValueText,
                    "property",
                    modifiers,
                    prop.Type.ToString(),
                    line,
                    attrs,
                    Signature: $"{prop.Type} {prop.Identifier.ValueText}");

            case FieldDeclarationSyntax field:
                var varDecl = field.Declaration.Variables.FirstOrDefault();
                var fName = varDecl?.Identifier.ValueText ?? "field";
                return new DiscoveredMember(
                    fName,
                    "field",
                    modifiers,
                    field.Declaration.Type.ToString(),
                    line,
                    attrs,
                    Signature: $"{field.Declaration.Type} {fName}");

            case EventDeclarationSyntax evt:
                return new DiscoveredMember(
                    evt.Identifier.ValueText,
                    "event",
                    modifiers,
                    evt.Type.ToString(),
                    line,
                    attrs,
                    Signature: $"{evt.Type} {evt.Identifier.ValueText}");

            case EventFieldDeclarationSyntax evtField:
                var evtVar = evtField.Declaration.Variables.FirstOrDefault();
                var evtName = evtVar?.Identifier.ValueText ?? "event";
                return new DiscoveredMember(
                    evtName,
                    "event",
                    modifiers,
                    evtField.Declaration.Type.ToString(),
                    line,
                    attrs,
                    Signature: $"{evtField.Declaration.Type} {evtName}");

            default:
                return null;
        }
    }

    private static IReadOnlyList<DiscoveredAttributeInfo> ExtractAttributes(SyntaxList<AttributeListSyntax> attributeLists)
    {
        var list = new List<DiscoveredAttributeInfo>();
        foreach (var attrList in attributeLists)
        {
            foreach (var attr in attrList.Attributes)
            {
                var attrName = attr.Name.ToString();
                var argText = attr.ArgumentList?.ToString() ?? string.Empty;
                list.Add(new DiscoveredAttributeInfo(attrName, argText));
            }
        }
        return list;
    }

    private static void CheckReflectionPatterns(
        CompilationUnitSyntax root,
        string relPath,
        List<DiscoveredReflectionPattern> patterns)
    {
        // 1. Invocations: Activator.CreateInstance, Type.GetType, Assembly.Load*, MethodInfo.Invoke
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            var exprText = invocation.Expression.ToString();
            var line = invocation.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            if (exprText.Contains("Activator.CreateInstance", StringComparison.Ordinal))
            {
                // In GoldenShop fixture and standard reflection idiom, Activator.CreateInstance(t) uses Type.GetType on the previous line.
                // Deduplicate or record pattern for the instantiation site.
                patterns.Add(new DiscoveredReflectionPattern(
                    relPath,
                    line,
                    "Activator.CreateInstance / Type.GetType",
                    exprText,
                    "Late-bound reflection instantiation via Type.GetType / Activator.CreateInstance."));
            }
            else if (exprText.Contains("Type.GetType", StringComparison.Ordinal))
            {
                // Only add if not immediately followed by Activator.CreateInstance in the same method
                var containingMethod = invocation.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault();
                if (containingMethod == null || !containingMethod.ToString().Contains("Activator.CreateInstance", StringComparison.Ordinal))
                {
                    patterns.Add(new DiscoveredReflectionPattern(
                        relPath,
                        line,
                        "Type.GetType",
                        exprText,
                        "Late-bound type resolution via Type.GetType. Target type cannot be resolved statically."));
                }
            }
            else if (exprText.Contains("Assembly.Load", StringComparison.Ordinal))
            {
                patterns.Add(new DiscoveredReflectionPattern(
                    relPath,
                    line,
                    "Assembly.Load",
                    exprText,
                    "Dynamic assembly loading via Assembly.Load. Dependencies cannot be verified statically."));
            }
            else if (exprText.EndsWith(".Invoke", StringComparison.Ordinal) || exprText.Contains(".Invoke(", StringComparison.Ordinal))
            {
                if (exprText.Contains("method", StringComparison.OrdinalIgnoreCase) ||
                    exprText.Contains("methodInfo", StringComparison.OrdinalIgnoreCase))
                {
                    patterns.Add(new DiscoveredReflectionPattern(
                        relPath,
                        line,
                        "MethodInfo.Invoke",
                        exprText,
                        "Late-bound method invocation via MethodInfo.Invoke."));
                }
            }
        }

        // 2. dynamic keyword usage
        foreach (var id in root.DescendantTokens())
        {
            if (id.IsKind(SyntaxKind.IdentifierToken) && id.ValueText == "dynamic")
            {
                var line = id.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                // Avoid duplicating if already added for this line
                if (!patterns.Any(p => p.LineNumber == line && p.PatternType == "dynamic"))
                {
                    patterns.Add(new DiscoveredReflectionPattern(
                        relPath,
                        line,
                        "dynamic",
                        "dynamic keyword",
                        "Dynamic dispatch bypasses compile-time type verification."));
                }
            }
        }
    }

    private static void ExtractDataAccessAndEntryPoints(
        CompilationUnitSyntax root,
        string relPath,
        List<DiscoveredDataAccess> dataAccess,
        List<DiscoveredEntryPoint> entryPoints,
        List<DiscoveredMethodCall> methodCalls)
    {
        foreach (var prop in root.DescendantNodes().OfType<PropertyDeclarationSyntax>())
        {
            var typeText = prop.Type.ToString();
            if (typeText.StartsWith("DbSet<", StringComparison.Ordinal) || typeText.Contains(".DbSet<", StringComparison.Ordinal))
            {
                var start = typeText.IndexOf('<', StringComparison.Ordinal);
                var end = typeText.LastIndexOf('>');
                if (start >= 0 && end > start)
                {
                    var entity = typeText[(start + 1)..end].Trim();
                    var line = prop.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    dataAccess.Add(new DiscoveredDataAccess("EntityFramework", "DbSet", entity, relPath, line, prop.Identifier.ValueText));
                }
            }
        }

        foreach (var obj in root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>())
        {
            var typeName = obj.Type.ToString();
            if (typeName.EndsWith("SqlCommand", StringComparison.Ordinal) || typeName.EndsWith("SqlDataAdapter", StringComparison.Ordinal))
            {
                var firstArg = obj.ArgumentList?.Arguments.FirstOrDefault()?.Expression;
                if (firstArg is LiteralExpressionSyntax lit && lit.IsKind(SyntaxKind.StringLiteralExpression))
                {
                    var sql = AppBrief.Core.Security.SecretMasker.Mask(lit.Token.ValueText);
                    var line = obj.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    var method = obj.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault()?.Identifier.ValueText;
                    var opKind = sql.Contains(' ', StringComparison.Ordinal) ? "InlineSql" : "StoredProcedure";
                    dataAccess.Add(new DiscoveredDataAccess("ADO.NET", opKind, sql.Length > 120 ? sql[..120] : sql, relPath, line, method));
                }
            }
        }

        foreach (var inv in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            var name = inv.Expression switch
            {
                MemberAccessExpressionSyntax ma => ma.Name.Identifier.ValueText,
                IdentifierNameSyntax id => id.Identifier.ValueText,
                _ => string.Empty
            };

            if (name is "Query" or "QueryAsync" or "QueryFirst" or "QueryFirstOrDefault" or "QueryFirstOrDefaultAsync"
                or "QuerySingle" or "QuerySingleOrDefault" or "Execute" or "ExecuteAsync"
                or "FromSqlRaw" or "FromSqlInterpolated" or "ExecuteSqlRaw" or "ExecuteSqlRawAsync")
            {
                var firstArg = inv.ArgumentList.Arguments.FirstOrDefault()?.Expression;
                if (firstArg is LiteralExpressionSyntax lit && lit.IsKind(SyntaxKind.StringLiteralExpression))
                {
                    var sql = AppBrief.Core.Security.SecretMasker.Mask(lit.Token.ValueText);
                    var tech = name.Contains("Sql", StringComparison.Ordinal) ? "EntityFramework" : "Dapper";
                    var line = inv.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    var method = inv.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault()?.Identifier.ValueText;
                    dataAccess.Add(new DiscoveredDataAccess(tech, "SqlQuery", sql.Length > 120 ? sql[..120] : sql, relPath, line, method));
                }
            }
        }

        foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            var mName = method.Identifier.ValueText;
            var line = method.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            var cls = method.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault();
            var clsName = cls?.Identifier.ValueText;

            var attrs = method.AttributeLists.SelectMany(al => al.Attributes).ToList();
            foreach (var attr in attrs)
            {
                var attrName = attr.Name.ToString();
                var simple = attrName.Contains('.', StringComparison.Ordinal) ? attrName[(attrName.LastIndexOf('.') + 1)..] : attrName;
                if (simple.EndsWith("Attribute", StringComparison.Ordinal)) simple = simple[..^9];

                if (simple is "HttpGet" or "HttpPost" or "HttpPut" or "HttpDelete" or "HttpPatch")
                {
                    var route = attr.ArgumentList?.Arguments.FirstOrDefault()?.ToString().Trim('"');
                    entryPoints.Add(new DiscoveredEntryPoint("MvcOrApiAction", mName, $"{simple} {route}".Trim(), relPath, line, clsName));
                }
                else if (simple is "WebMethod" or "OperationContract")
                {
                    entryPoints.Add(new DiscoveredEntryPoint(simple, mName, simple, relPath, line, clsName));
                }
            }

            if (mName is "Page_Load" or "Page_Init" or "Page_PreRender" || mName.EndsWith("_Click", StringComparison.Ordinal) || mName.EndsWith("_RowCommand", StringComparison.Ordinal))
            {
                entryPoints.Add(new DiscoveredEntryPoint("WebFormsPageEvent", mName, mName, relPath, line, clsName));
            }
            else if (mName is "Application_Start" or "Application_End" or "Application_Error" or "Session_Start" or "Session_End" or "Application_BeginRequest")
            {
                entryPoints.Add(new DiscoveredEntryPoint("GlobalAsaxHandler", mName, mName, relPath, line, clsName));
            }
            else if (mName is "ExecuteAsync" or "StartAsync" && cls?.BaseList?.Types.Any(bt => bt.ToString().Contains("BackgroundService", StringComparison.Ordinal) || bt.ToString().Contains("IHostedService", StringComparison.Ordinal)) == true)
            {
                entryPoints.Add(new DiscoveredEntryPoint("BackgroundJob", mName, clsName, relPath, line, clsName));
            }

            if (clsName is not null)
            {
                foreach (var inv in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    string? qualifier = null;
                    string target;
                    if (inv.Expression is MemberAccessExpressionSyntax ma)
                    {
                        target = ma.Name.Identifier.ValueText;
                        qualifier = ma.Expression.ToString();
                    }
                    else if (inv.Expression is IdentifierNameSyntax id)
                    {
                        target = id.Identifier.ValueText;
                    }
                    else
                    {
                        continue;
                    }

                    if (target is "ToString" or "Equals" or "GetHashCode" or "GetType" or "ConfigureAwait" or "ThrowIfNull" or "nameof")
                    {
                        continue;
                    }

                    var callLine = inv.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    methodCalls.Add(new DiscoveredMethodCall(clsName, mName, line, target, qualifier, relPath, callLine));
                }
            }
        }
    }
}
