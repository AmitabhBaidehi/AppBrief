using AppBrief.Core.Security;
using AppBrief.Extractors.Code.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AppBrief.Extractors.Code.Parsing;

/// <summary>
/// Extracts deterministic L2 code patterns from Roslyn syntax trees:
/// business-rule candidates (FR-COD-14), code role/permission checks (FR-COD-15),
/// external integrations (FR-COD-16), and Model-View-Presenter bindings (FR-COD-17).
/// </summary>
public static class L2CodePatternsExtractor
{
    private static readonly string[] ValidationAttrNames =
    [
        "Required", "Range", "StringLength", "MaxLength", "MinLength",
        "RegularExpression", "EmailAddress", "Compare", "CustomValidation"
    ];

    public static void Extract(
        SyntaxNode root,
        string relativeFilePath,
        List<DiscoveredBusinessRule> businessRules,
        List<DiscoveredRoleRule> roleRules,
        List<DiscoveredExternalIntegration> integrations,
        List<DiscoveredMvpBinding> mvpBindings)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(businessRules);
        ArgumentNullException.ThrowIfNull(roleRules);
        ArgumentNullException.ThrowIfNull(integrations);
        ArgumentNullException.ThrowIfNull(mvpBindings);

        foreach (var typeDecl in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
        {
            var typeName = typeDecl.Identifier.ValueText;
            var typeLine = typeDecl.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            ExtractTypeAttributes(typeDecl, typeName, relativeFilePath, roleRules);
            ExtractMvpBinding(typeDecl, typeName, typeLine, relativeFilePath, mvpBindings);

            foreach (var prop in typeDecl.Members.OfType<PropertyDeclarationSyntax>())
            {
                ExtractPropertyValidators(prop, typeName, relativeFilePath, businessRules);
            }

            foreach (var method in typeDecl.Members.OfType<BaseMethodDeclarationSyntax>())
            {
                var memberName = method switch
                {
                    MethodDeclarationSyntax m => m.Identifier.ValueText,
                    ConstructorDeclarationSyntax => typeName,
                    _ => typeName
                };
                ExtractMethodAttributes(method, typeName, memberName, relativeFilePath, roleRules);
                ExtractMethodBodyPatterns(method, typeName, memberName, relativeFilePath, businessRules, roleRules, integrations);
            }
        }

        businessRules.Sort((a, b) => a.LineNumber != b.LineNumber
            ? a.LineNumber.CompareTo(b.LineNumber)
            : string.Compare(a.ConditionExpression, b.ConditionExpression, StringComparison.Ordinal));
        roleRules.Sort((a, b) => a.LineNumber != b.LineNumber
            ? a.LineNumber.CompareTo(b.LineNumber)
            : string.Compare(a.RoleOrPolicy, b.RoleOrPolicy, StringComparison.Ordinal));
        integrations.Sort((a, b) => a.LineNumber != b.LineNumber
            ? a.LineNumber.CompareTo(b.LineNumber)
            : string.Compare(a.Target, b.Target, StringComparison.Ordinal));
        mvpBindings.Sort((a, b) => a.LineNumber != b.LineNumber
            ? a.LineNumber.CompareTo(b.LineNumber)
            : string.Compare(a.PresenterType, b.PresenterType, StringComparison.Ordinal));
    }

    private static void ExtractTypeAttributes(
        TypeDeclarationSyntax typeDecl,
        string typeName,
        string relPath,
        List<DiscoveredRoleRule> roleRules)
    {
        foreach (var attr in typeDecl.AttributeLists.SelectMany(al => al.Attributes))
        {
            AddAuthorizeAttribute(attr, typeName, null, relPath, roleRules);
        }
    }

    private static void ExtractMethodAttributes(
        BaseMethodDeclarationSyntax method,
        string typeName,
        string memberName,
        string relPath,
        List<DiscoveredRoleRule> roleRules)
    {
        foreach (var attr in method.AttributeLists.SelectMany(al => al.Attributes))
        {
            AddAuthorizeAttribute(attr, typeName, memberName, relPath, roleRules);
        }
    }

    private static void AddAuthorizeAttribute(
        AttributeSyntax attr,
        string typeName,
        string? memberName,
        string relPath,
        List<DiscoveredRoleRule> roleRules)
    {
        var name = attr.Name.ToString();
        var simple = name.Contains('.', StringComparison.Ordinal) ? name[(name.LastIndexOf('.') + 1)..] : name;
        if (simple.EndsWith("Attribute", StringComparison.Ordinal))
        {
            simple = simple[..^"Attribute".Length];
        }

        var line = attr.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        if (simple is "Authorize" or "PrincipalPermission")
        {
            var args = attr.ArgumentList?.ToString() ?? string.Empty;
            var label = string.IsNullOrWhiteSpace(args) ? simple : SecretMasker.Mask(args.Trim('(', ')'));
            roleRules.Add(new DiscoveredRoleRule(simple, label, typeName, memberName, relPath, line));
        }
        else if (simple == "AllowAnonymous")
        {
            roleRules.Add(new DiscoveredRoleRule("AllowAnonymous", "Anonymous", typeName, memberName, relPath, line));
        }
    }

    private static void ExtractPropertyValidators(
        PropertyDeclarationSyntax prop,
        string typeName,
        string relPath,
        List<DiscoveredBusinessRule> businessRules)
    {
        var propName = prop.Identifier.ValueText;
        foreach (var attr in prop.AttributeLists.SelectMany(al => al.Attributes))
        {
            var name = attr.Name.ToString();
            var simple = name.Contains('.', StringComparison.Ordinal) ? name[(name.LastIndexOf('.') + 1)..] : name;
            if (simple.EndsWith("Attribute", StringComparison.Ordinal))
            {
                simple = simple[..^"Attribute".Length];
            }

            if (ValidationAttrNames.Contains(simple, StringComparer.Ordinal))
            {
                var line = attr.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                var args = attr.ArgumentList?.ToString() ?? "()";
                businessRules.Add(new DiscoveredBusinessRule(
                    "ValidationAttribute",
                    SecretMasker.Mask($"{propName} [{simple}{args}]"),
                    "Reject invalid property value",
                    typeName,
                    propName,
                    relPath,
                    line));
            }
        }
    }

    private static void ExtractMethodBodyPatterns(
        BaseMethodDeclarationSyntax method,
        string typeName,
        string memberName,
        string relPath,
        List<DiscoveredBusinessRule> businessRules,
        List<DiscoveredRoleRule> roleRules,
        List<DiscoveredExternalIntegration> integrations)
    {
        foreach (var ifStmt in method.DescendantNodes().OfType<IfStatementSyntax>())
        {
            var cond = ifStmt.Condition.ToString();
            var outcome = DescribeGuardOutcome(ifStmt.Statement);
            if (outcome is not null)
            {
                var line = ifStmt.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                var snippet = cond.Length > 140 ? cond[..140] : cond;
                businessRules.Add(new DiscoveredBusinessRule(
                    "GuardCondition",
                    SecretMasker.Mask(snippet),
                    outcome,
                    typeName,
                    memberName,
                    relPath,
                    line));
            }
        }

        foreach (var inv in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            var text = inv.Expression.ToString();
            var line = inv.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            if (text.Contains("IsInRole", StringComparison.Ordinal) ||
                text.Contains("AuthorizeAsync", StringComparison.Ordinal))
            {
                var arg = inv.ArgumentList.Arguments.FirstOrDefault()?.ToString() ?? text;
                roleRules.Add(new DiscoveredRoleRule("RoleCheck", SecretMasker.Mask(arg), typeName, memberName, relPath, line));
            }

            if (text.StartsWith("RuleFor", StringComparison.Ordinal))
            {
                businessRules.Add(new DiscoveredBusinessRule(
                    "FluentValidation",
                    SecretMasker.Mask(inv.ToString().Length > 140 ? inv.ToString()[..140] : inv.ToString()),
                    "Validate rule",
                    typeName,
                    memberName,
                    relPath,
                    line));
            }

            DetectIntegration(inv, text, typeName, memberName, relPath, line, integrations);
        }

        foreach (var obj in method.DescendantNodes().OfType<ObjectCreationExpressionSyntax>())
        {
            var typeText = obj.Type.ToString();
            var line = obj.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            if (typeText.Contains("SmtpClient", StringComparison.Ordinal))
            {
                integrations.Add(new DiscoveredExternalIntegration("Mail", "SmtpClient", typeName, memberName, relPath, line));
            }
            else if (typeText.Contains("HttpClient", StringComparison.Ordinal) || typeText.Contains("RestClient", StringComparison.Ordinal))
            {
                integrations.Add(new DiscoveredExternalIntegration("Http", typeText, typeName, memberName, relPath, line));
            }
            else if (typeText.Contains("QueueClient", StringComparison.Ordinal) || typeText.Contains("ServiceBus", StringComparison.Ordinal))
            {
                integrations.Add(new DiscoveredExternalIntegration("Queue", typeText, typeName, memberName, relPath, line));
            }
        }
    }

    private static void DetectIntegration(
        InvocationExpressionSyntax inv,
        string exprText,
        string typeName,
        string memberName,
        string relPath,
        int line,
        List<DiscoveredExternalIntegration> integrations)
    {
        if (exprText.EndsWith(".GetAsync", StringComparison.Ordinal) ||
            exprText.EndsWith(".PostAsync", StringComparison.Ordinal) ||
            exprText.EndsWith(".PutAsync", StringComparison.Ordinal) ||
            exprText.EndsWith(".DeleteAsync", StringComparison.Ordinal) ||
            exprText.EndsWith(".SendAsync", StringComparison.Ordinal))
        {
            var target = inv.ArgumentList.Arguments.FirstOrDefault()?.ToString() ?? exprText;
            integrations.Add(new DiscoveredExternalIntegration("Http", SecretMasker.Mask(target), typeName, memberName, relPath, line));
        }
        else if (exprText.StartsWith("File.", StringComparison.Ordinal) || exprText.StartsWith("Directory.", StringComparison.Ordinal))
        {
            var target = inv.ArgumentList.Arguments.FirstOrDefault()?.ToString() ?? string.Empty;
            if (!IsBareVariableIdentifier(target))
            {
                integrations.Add(new DiscoveredExternalIntegration("FileSystem", SecretMasker.Mask(target), typeName, memberName, relPath, line));
            }
        }
        else if (exprText.EndsWith(".SendMailAsync", StringComparison.Ordinal) || exprText.EndsWith(".Send", StringComparison.Ordinal) && exprText.Contains("smtp", StringComparison.OrdinalIgnoreCase))
        {
            integrations.Add(new DiscoveredExternalIntegration("Mail", SecretMasker.Mask(exprText), typeName, memberName, relPath, line));
        }
    }

    private static bool IsBareVariableIdentifier(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return true;
        var trimmed = value.Trim();
        if (trimmed.StartsWith('"')
            || trimmed.Contains('/', StringComparison.Ordinal)
            || trimmed.Contains('\\', StringComparison.Ordinal)
            || trimmed.Contains('.', StringComparison.Ordinal))
        {
            return false;
        }
        return trimmed.All(c => char.IsLetterOrDigit(c) || c == '_');
    }

    private static string? DescribeGuardOutcome(StatementSyntax stmt)
    {
        var text = stmt.ToString();
        if (text.Contains("throw ", StringComparison.Ordinal))
        {
            return "Throw exception";
        }
        if (text.Contains("ModelState.AddModelError", StringComparison.Ordinal))
        {
            return "Add model validation error";
        }
        if (text.Contains("BadRequest", StringComparison.Ordinal) ||
            text.Contains("Forbid", StringComparison.Ordinal) ||
            text.Contains("Unauthorized", StringComparison.Ordinal))
        {
            return "Return error/auth result";
        }
        if (stmt is ReturnStatementSyntax || (stmt is BlockSyntax b && b.Statements.Count == 1 && b.Statements[0] is ReturnStatementSyntax))
        {
            return "Early return";
        }
        return null;
    }

    private static void ExtractMvpBinding(
        TypeDeclarationSyntax typeDecl,
        string typeName,
        int typeLine,
        string relPath,
        List<DiscoveredMvpBinding> mvpBindings)
    {
        if (typeName.EndsWith("Presenter", StringComparison.Ordinal))
        {
            var viewParam = typeDecl.Members.OfType<ConstructorDeclarationSyntax>()
                .SelectMany(c => c.ParameterList.Parameters)
                .FirstOrDefault(p => p.Type?.ToString() is { } t && t.StartsWith('I') && t.EndsWith("View", StringComparison.Ordinal));
            if (viewParam?.Type is not null)
            {
                mvpBindings.Add(new DiscoveredMvpBinding(typeName, viewParam.Type.ToString(), null, relPath, typeLine));
            }
        }
        else if (typeDecl.BaseList is not null)
        {
            foreach (var baseType in typeDecl.BaseList.Types)
            {
                var bt = baseType.Type.ToString();
                var simple = bt.Contains('.', StringComparison.Ordinal) ? bt[(bt.LastIndexOf('.') + 1)..] : bt;
                if (simple.StartsWith('I') && simple.EndsWith("View", StringComparison.Ordinal))
                {
                    mvpBindings.Add(new DiscoveredMvpBinding(simple[1..^"View".Length] + "Presenter", simple, typeName, relPath, typeLine));
                }
            }
        }
    }
}
