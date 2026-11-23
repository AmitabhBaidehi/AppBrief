using System.Text.Json;
using System.Text.RegularExpressions;
using AppBrief.Core.Security;
using AppBrief.Extractors.Code.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AppBrief.Extractors.Code.Parsing;

/// <summary>
/// Syntax-level extractor for ASP.NET MVC and ASP.NET Core controllers, actions, routes, areas,
/// Razor views, models, filters, DI registrations, and middleware pipeline (FR-COD-05).
/// </summary>
public static class MvcCoreExtractor
{

    public static MvcExtractionResult Extract(
        string projectDir,
        string relativeProjectPath,
        string projectName,
        IReadOnlyList<string> csharpFiles,
        IReadOnlyList<string> cshtmlFiles,
        CancellationToken cancellationToken = default)
    {
        var controllers = new List<MvcControllerInfo>();
        var actions = new List<MvcActionInfo>();
        var areas = new List<MvcAreaInfo>();
        var razorViews = new List<RazorViewInfo>();
        var razorPages = new List<RazorViewInfo>();
        var viewLinks = new List<ViewLinkInfo>();
        var diRegistrations = new List<DiRegistrationInfo>();
        var pipelineMiddlewares = new List<PipelineMiddlewareInfo>();
        var filters = new List<FilterRegistrationInfo>();

        var areaNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. First pass: Detect areas from folder structure or AreaRegistration classes
        foreach (var csFile in csharpFiles)
        {
            var relPath = NormalizePath(Path.GetRelativePath(projectDir, csFile));
            var fullRelPath = NormalizePath(Path.Combine(relativeProjectPath, relPath));

            // Check if inside Areas/<AreaName>/
            var areaName = GetAreaFromPath(relPath);
            if (!string.IsNullOrEmpty(areaName) && areaNames.Add(areaName))
            {
                var areaDirRel = NormalizePath(Path.Combine(relativeProjectPath, $"Areas/{areaName}"));
                areas.Add(new MvcAreaInfo(areaName, areaDirRel));
            }
        }

        // 2. Parse C# files for controllers, actions, filters, DI, middleware, minimal APIs
        foreach (var csFile in csharpFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relPath = NormalizePath(Path.GetRelativePath(projectDir, csFile));
            var fullRelPath = NormalizePath(Path.Combine(relativeProjectPath, relPath));
            var sourceText = File.ReadAllText(csFile);
            var tree = CSharpSyntaxTree.ParseText(sourceText, cancellationToken: cancellationToken);
            var root = tree.GetCompilationUnitRoot(cancellationToken);

            // Check for Controllers
            var classDecls = root.DescendantNodes().OfType<ClassDeclarationSyntax>();
            foreach (var cls in classDecls)
            {
                // Is controller?
                if (IsControllerClass(cls))
                {
                    var areaName = GetAreaFromAttributes(cls) ?? GetAreaFromPath(relPath);
                    var routePrefix = GetRoutePrefix(cls);

                    var line = cls.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    var ctrlInfo = new MvcControllerInfo(
                        cls.Identifier.Text,
                        areaName,
                        routePrefix ?? string.Empty,
                        fullRelPath,
                        line,
                        projectName);

                    controllers.Add(ctrlInfo);

                    // Extract actions
                    ExtractActions(cls, ctrlInfo, fullRelPath, actions);
                }

                // Check for FilterConfig registrations
                ExtractFilterConfig(cls, fullRelPath, filters);

                // Check for UnityConfig / DI registrations
                ExtractUnityConfig(cls, fullRelPath, diRegistrations);
            }

            // Extract DI and Middleware and Minimal APIs from Program.cs or Startup.cs
            var fileName = Path.GetFileName(csFile);
            if (fileName.Equals("Program.cs", StringComparison.OrdinalIgnoreCase) ||
                fileName.Equals("Startup.cs", StringComparison.OrdinalIgnoreCase))
            {
                ExtractProgramOrStartup(root, fullRelPath, diRegistrations, pipelineMiddlewares, actions);
            }
        }

        // 3. Parse Razor views (.cshtml)
        foreach (var cshtmlFile in cshtmlFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relPath = NormalizePath(Path.GetRelativePath(projectDir, cshtmlFile));
            var fullRelPath = NormalizePath(Path.Combine(relativeProjectPath, relPath));
            var content = File.ReadAllText(cshtmlFile);

            ParseRazorFile(fullRelPath, content, razorViews, razorPages, viewLinks);
        }

        // 4. Resolve viewLinks isBroken status against extracted actions
        var resolvedLinks = new List<ViewLinkInfo>();
        foreach (var link in viewLinks)
        {
            var targetCtrl = link.Controller.EndsWith("Controller", StringComparison.OrdinalIgnoreCase)
                ? link.Controller
                : link.Controller + "Controller";

            var exists = actions.Any(a =>
                string.Equals(a.ControllerName, targetCtrl, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(a.ActionName, link.Action, StringComparison.OrdinalIgnoreCase));

            resolvedLinks.Add(link with { IsBroken = !exists });
        }

        return new MvcExtractionResult(
            controllers,
            actions,
            areas,
            razorViews,
            razorPages,
            resolvedLinks,
            diRegistrations,
            pipelineMiddlewares,
            filters);
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/');

    private static string? GetAreaFromPath(string relativePath)
    {
        var parts = relativePath.Split('/');
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (string.Equals(parts[i], "Areas", StringComparison.OrdinalIgnoreCase) && i + 1 < parts.Length)
            {
                return parts[i + 1];
            }
        }
        return null;
    }

    private static bool IsControllerClass(ClassDeclarationSyntax cls)
    {
        // Must not be abstract, generic, or have [NonController]
        if (cls.Modifiers.Any(m => m.Text == "abstract")) return false;
        if (cls.TypeParameterList != null && cls.TypeParameterList.Parameters.Count > 0) return false;
        if (cls.AttributeLists.SelectMany(a => a.Attributes).Any(a => GetSimpleAttributeName(a) == "NonController")) return false;

        // Has [ApiController]
        if (cls.AttributeLists.SelectMany(a => a.Attributes).Any(a => GetSimpleAttributeName(a) == "ApiController")) return true;

        // Suffix "Controller"
        if (cls.Identifier.Text.EndsWith("Controller", StringComparison.Ordinal))
        {
            // Inherits Controller, ControllerBase, or custom base
            if (cls.BaseList != null && cls.BaseList.Types.Count > 0) return true;
        }

        return false;
    }

    private static string? GetAreaFromAttributes(ClassDeclarationSyntax cls)
    {
        foreach (var attr in cls.AttributeLists.SelectMany(a => a.Attributes))
        {
            if (GetSimpleAttributeName(attr) == "Area")
            {
                var arg = attr.ArgumentList?.Arguments.FirstOrDefault()?.Expression;
                if (arg is LiteralExpressionSyntax lit)
                {
                    return lit.Token.ValueText;
                }
            }
        }
        return null;
    }

    private static string? GetRoutePrefix(ClassDeclarationSyntax cls)
    {
        foreach (var attr in cls.AttributeLists.SelectMany(a => a.Attributes))
        {
            var name = GetSimpleAttributeName(attr);
            if (name is "RoutePrefix" or "Route")
            {
                var arg = attr.ArgumentList?.Arguments.FirstOrDefault()?.Expression;
                if (arg is LiteralExpressionSyntax lit)
                {
                    return lit.Token.ValueText;
                }
            }
        }
        return null;
    }

    private static void ExtractActions(
        ClassDeclarationSyntax cls,
        MvcControllerInfo ctrlInfo,
        string fullRelPath,
        List<MvcActionInfo> actions)
    {
        var methods = cls.Members.OfType<MethodDeclarationSyntax>();
        foreach (var m in methods)
        {
            if (!m.Modifiers.Any(mod => mod.Text == "public")) continue;
            if (m.Modifiers.Any(mod => mod.Text == "static")) continue;

            var attrs = m.AttributeLists.SelectMany(a => a.Attributes).ToList();
            if (attrs.Any(a => GetSimpleAttributeName(a) == "NonAction")) continue;

            // Determine HTTP Verb
            string httpVerb = "GET"; // Default
            string? actionRouteTemplate = null;

            foreach (var a in attrs)
            {
                var aname = GetSimpleAttributeName(a);
                if (aname == "HttpGet")
                {
                    httpVerb = "GET";
                    var t = GetFirstStringArgument(a);
                    if (!string.IsNullOrEmpty(t)) actionRouteTemplate = t;
                }
                else if (aname == "HttpPost")
                {
                    httpVerb = "POST";
                    var t = GetFirstStringArgument(a);
                    if (!string.IsNullOrEmpty(t)) actionRouteTemplate = t;
                }
                else if (aname == "HttpPut")
                {
                    httpVerb = "PUT";
                    var t = GetFirstStringArgument(a);
                    if (!string.IsNullOrEmpty(t)) actionRouteTemplate = t;
                }
                else if (aname == "HttpDelete")
                {
                    httpVerb = "DELETE";
                    var t = GetFirstStringArgument(a);
                    if (!string.IsNullOrEmpty(t)) actionRouteTemplate = t;
                }
                else if (aname == "HttpPatch")
                {
                    httpVerb = "PATCH";
                    var t = GetFirstStringArgument(a);
                    if (!string.IsNullOrEmpty(t)) actionRouteTemplate = t;
                }
                else if (aname == "Route")
                {
                    var t = GetFirstStringArgument(a);
                    if (!string.IsNullOrEmpty(t)) actionRouteTemplate = t;
                }
            }

            // Determine Roles from [Authorize(Roles = "...")]
            var roles = new List<string>();
            var authAttrs = attrs.Where(a => GetSimpleAttributeName(a) == "Authorize").ToList();
            // Also check class-level authorize
            var clsAuthAttrs = cls.AttributeLists.SelectMany(a => a.Attributes).Where(a => GetSimpleAttributeName(a) == "Authorize").ToList();
            var allAuth = authAttrs.Concat(clsAuthAttrs).ToList();
            foreach (var auth in allAuth)
            {
                if (auth.ArgumentList != null)
                {
                    foreach (var arg in auth.ArgumentList.Arguments)
                    {
                        if (arg.NameEquals?.Name.Identifier.Text == "Roles" && arg.Expression is LiteralExpressionSyntax lit)
                        {
                            var rStr = lit.Token.ValueText;
                            roles.AddRange(rStr.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
                        }
                    }
                }
            }

            // Compute Route
            var route = ComputeActionRoute(ctrlInfo, m.Identifier.Text, actionRouteTemplate);

            var line = m.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            var retType = m.ReturnType.ToString();
            var paramTypes = m.ParameterList.Parameters.Select(p => p.Type?.ToString() ?? "object").ToList();

            actions.Add(new MvcActionInfo(
                ctrlInfo.Name,
                m.Identifier.Text,
                httpVerb,
                route,
                roles.Distinct(StringComparer.Ordinal).ToList(),
                line,
                fullRelPath,
                retType,
                paramTypes));
        }
    }

    private static string ComputeActionRoute(MvcControllerInfo ctrlInfo, string actionName, string? actionRouteTemplate)
    {
        var ctrlBaseName = ctrlInfo.Name.EndsWith("Controller", StringComparison.Ordinal)
            ? ctrlInfo.Name[..^"Controller".Length]
            : ctrlInfo.Name;

        if (!string.IsNullOrEmpty(ctrlInfo.RoutePrefix))
        {
            var prefix = ctrlInfo.RoutePrefix;
            // Replace [controller] and [action] (in lowercase per ASP.NET Core URL conventions if template is lowercase)
            var lowerBaseName = string.Create(ctrlBaseName.Length, ctrlBaseName, (span, name) =>
            {
                for (int i = 0; i < name.Length; i++)
                {
                    span[i] = char.ToLowerInvariant(name[i]);
                }
            });
            prefix = prefix.Replace("[controller]", lowerBaseName, StringComparison.OrdinalIgnoreCase);
            prefix = prefix.Replace("[action]", actionName, StringComparison.OrdinalIgnoreCase);

            if (string.IsNullOrEmpty(actionRouteTemplate))
            {
                return prefix;
            }

            if (actionRouteTemplate.StartsWith('/'))
            {
                return actionRouteTemplate[1..];
            }

            return $"{prefix.TrimEnd('/')}/{actionRouteTemplate.TrimStart('/')}";
        }

        if (!string.IsNullOrEmpty(actionRouteTemplate))
        {
            if (actionRouteTemplate.StartsWith('/'))
            {
                return actionRouteTemplate[1..];
            }
            return actionRouteTemplate;
        }

        // Conventional route
        if (!string.IsNullOrEmpty(ctrlInfo.Area))
        {
            return $"{ctrlInfo.Area}/{ctrlBaseName}/{actionName}";
        }

        return $"{ctrlBaseName}/{actionName}";
    }

    private static void ExtractFilterConfig(ClassDeclarationSyntax cls, string fullRelPath, List<FilterRegistrationInfo> filters)
    {
        if (cls.Identifier.Text != "FilterConfig") return;
        var invocations = cls.DescendantNodes().OfType<InvocationExpressionSyntax>();
        foreach (var inv in invocations)
        {
            if (inv.Expression is MemberAccessExpressionSyntax ma && ma.Name.Identifier.Text == "Add")
            {
                var arg = inv.ArgumentList.Arguments.FirstOrDefault()?.Expression;
                if (arg is ObjectCreationExpressionSyntax oc)
                {
                    var filterName = oc.Type.ToString();
                    var line = inv.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    filters.Add(new FilterRegistrationInfo(filterName, "Global", fullRelPath, line));
                }
            }
        }
    }

    private static void ExtractUnityConfig(ClassDeclarationSyntax cls, string fullRelPath, List<DiRegistrationInfo> diRegistrations)
    {
        if (cls.Identifier.Text != "UnityConfig") return;
        var invocations = cls.DescendantNodes().OfType<InvocationExpressionSyntax>();
        foreach (var inv in invocations)
        {
            if (inv.Expression is MemberAccessExpressionSyntax ma && ma.Name.Identifier.Text == "RegisterType")
            {
                if (ma.Name is GenericNameSyntax gn && gn.TypeArgumentList.Arguments.Count == 2)
                {
                    var serviceType = gn.TypeArgumentList.Arguments[0].ToString();
                    var implType = gn.TypeArgumentList.Arguments[1].ToString();
                    var line = inv.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    diRegistrations.Add(new DiRegistrationInfo(
                        serviceType,
                        implType,
                        "Transient",
                        "UnityRegisterType",
                        fullRelPath,
                        line));
                }
            }
        }
    }

    private static void ExtractProgramOrStartup(
        CompilationUnitSyntax root,
        string fullRelPath,
        List<DiRegistrationInfo> diRegistrations,
        List<PipelineMiddlewareInfo> pipelineMiddlewares,
        List<MvcActionInfo> actions)
    {
        var startupClass = root.DescendantNodes().OfType<ClassDeclarationSyntax>()
            .FirstOrDefault(c => c.Identifier.Text.Equals("Startup", StringComparison.OrdinalIgnoreCase));

        IEnumerable<InvocationExpressionSyntax> middlewareInvocations;
        IEnumerable<InvocationExpressionSyntax> diInvocations;

        if (startupClass != null)
        {
            var configureMethod = startupClass.Members.OfType<MethodDeclarationSyntax>()
                .FirstOrDefault(m => m.Identifier.Text.Equals("Configure", StringComparison.OrdinalIgnoreCase));
            middlewareInvocations = configureMethod?.Body != null
                ? configureMethod.Body.DescendantNodes().OfType<InvocationExpressionSyntax>()
                : Enumerable.Empty<InvocationExpressionSyntax>();

            var configureServicesMethod = startupClass.Members.OfType<MethodDeclarationSyntax>()
                .FirstOrDefault(m => m.Identifier.Text.Equals("ConfigureServices", StringComparison.OrdinalIgnoreCase));
            diInvocations = configureServicesMethod?.Body != null
                ? configureServicesMethod.Body.DescendantNodes().OfType<InvocationExpressionSyntax>()
                : Enumerable.Empty<InvocationExpressionSyntax>();
        }
        else
        {
            var allInvocations = root.DescendantNodes().OfType<InvocationExpressionSyntax>().ToList();
            middlewareInvocations = allInvocations;
            diInvocations = allInvocations;
        }

        foreach (var inv in diInvocations)
        {
            if (inv.Expression is not MemberAccessExpressionSyntax ma) continue;
            var methodName = ma.Name.Identifier.Text;
            var line = inv.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            // DI registrations
            if (methodName is "AddScoped" or "AddTransient" or "AddSingleton")
            {
                var lifetime = methodName switch
                {
                    "AddScoped" => "Scoped",
                    "AddTransient" => "Transient",
                    "AddSingleton" => "Singleton",
                    _ => "Scoped"
                };

                if (ma.Name is GenericNameSyntax gn && gn.TypeArgumentList.Arguments.Count == 2)
                {
                    var srv = gn.TypeArgumentList.Arguments[0].ToString();
                    var impl = gn.TypeArgumentList.Arguments[1].ToString();
                    diRegistrations.Add(new DiRegistrationInfo(srv, impl, lifetime, methodName, fullRelPath, line));
                }
            }
            else if (methodName == "AddDbContext")
            {
                if (ma.Name is GenericNameSyntax gn && gn.TypeArgumentList.Arguments.Count >= 1)
                {
                    var dbType = gn.TypeArgumentList.Arguments[0].ToString();
                    diRegistrations.Add(new DiRegistrationInfo(dbType, dbType, "Scoped", "AddDbContext", fullRelPath, line));
                }
            }
        }

        int middlewareOrder = 1;
        foreach (var inv in middlewareInvocations)
        {
            if (inv.Expression is not MemberAccessExpressionSyntax ma) continue;
            var methodName = ma.Name.Identifier.Text;
            var line = inv.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            // Middleware pipeline
            // e.g. app.UseRouting(), app.UseAuthentication(), app.UseAuthorization(), app.UseMiddleware<CustomAuditMiddleware>(), app.MapControllers(), app.MapRazorPages()
            if (methodName.StartsWith("Use", StringComparison.Ordinal) || methodName.StartsWith("Map", StringComparison.Ordinal))
            {
                if (methodName == "UseMiddleware" && ma.Name is GenericNameSyntax gn && gn.TypeArgumentList.Arguments.Count >= 1)
                {
                    var mwName = gn.TypeArgumentList.Arguments[0].ToString();
                    pipelineMiddlewares.Add(new PipelineMiddlewareInfo(mwName, middlewareOrder++, line, fullRelPath));
                }
                else if (methodName == "MapGet" || methodName == "MapPost")
                {
                    // Minimal API actions!
                    var verb = methodName == "MapGet" ? "GET" : "POST";
                    var routeArg = inv.ArgumentList.Arguments.FirstOrDefault()?.Expression;
                    if (routeArg is LiteralExpressionSyntax lit)
                    {
                        var route = lit.Token.ValueText;
                        actions.Add(new MvcActionInfo(
                            "MinimalApi",
                            methodName,
                            verb,
                            route,
                            Array.Empty<string>(),
                            line,
                            fullRelPath));
                    }
                }
                else if (!methodName.Equals("UseEndpoints", StringComparison.OrdinalIgnoreCase))
                {
                    pipelineMiddlewares.Add(new PipelineMiddlewareInfo(methodName, middlewareOrder++, line, fullRelPath));
                }
            }
        }
    }

    private static void ParseRazorFile(
        string fullRelPath,
        string content,
        List<RazorViewInfo> razorViews,
        List<RazorViewInfo> razorPages,
        List<ViewLinkInfo> viewLinks)
    {
        var lines = content.Split('\n');
        bool isRazorPage = false;
        string? modelType = null;
        string? layout = null;

        for (int i = 0; i < lines.Length; i++)
        {
            var rawLine = lines[i].Trim();
            var lineNum = i + 1;

            if (rawLine.StartsWith("@page", StringComparison.OrdinalIgnoreCase))
            {
                isRazorPage = true;
            }
            else if (rawLine.StartsWith("@model ", StringComparison.OrdinalIgnoreCase))
            {
                modelType = rawLine[7..].Trim();
            }
            else if (rawLine.Contains("Layout =", StringComparison.OrdinalIgnoreCase))
            {
                // e.g. Layout = "~/Views/Shared/_Layout.cshtml";
                var match = Regex.Match(rawLine, @"Layout\s*=\s*""([^""]+)""");
                if (match.Success)
                {
                    layout = match.Groups[1].Value;
                }
            }

            // Detect @Html.ActionLink("linkText", "Action", "Controller")
            if (rawLine.Contains("Html.ActionLink", StringComparison.Ordinal))
            {
                var match = Regex.Match(rawLine, @"Html\.ActionLink\s*\(\s*""[^""]*""\s*,\s*""([^""]+)""\s*,\s*""([^""]+)""");
                if (match.Success)
                {
                    var action = match.Groups[1].Value;
                    var controller = match.Groups[2].Value;
                    viewLinks.Add(new ViewLinkInfo(fullRelPath, controller, action, lineNum, IsBroken: false));
                }
            }
        }

        if (isRazorPage)
        {
            // Route from file name, e.g. Pages/Index.cshtml -> /Index
            var idx = fullRelPath.IndexOf("/Pages/", StringComparison.OrdinalIgnoreCase);
            var pageSub = idx >= 0 ? fullRelPath[(idx + "/Pages".Length)..] : fullRelPath;
            if (pageSub.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase))
            {
                pageSub = pageSub[..^".cshtml".Length];
            }
            var route = pageSub.StartsWith('/') ? pageSub : "/" + pageSub;

            var modelClass = modelType?.Split('.').Last();

            razorPages.Add(new RazorViewInfo(
                fullRelPath,
                modelType,
                layout,
                "Page",
                route,
                modelClass));
        }
        else
        {
            razorViews.Add(new RazorViewInfo(
                fullRelPath,
                modelType,
                layout,
                "View"));
        }
    }

    private static string GetSimpleAttributeName(AttributeSyntax attr)
    {
        var name = attr.Name.ToString();
        if (name.EndsWith("Attribute", StringComparison.Ordinal))
        {
            name = name[..^"Attribute".Length];
        }
        var lastDot = name.LastIndexOf('.');
        if (lastDot >= 0)
        {
            name = name[(lastDot + 1)..];
        }
        return name;
    }

    private static string? GetFirstStringArgument(AttributeSyntax attr)
    {
        var arg = attr.ArgumentList?.Arguments.FirstOrDefault()?.Expression;
        if (arg is LiteralExpressionSyntax lit)
        {
            return lit.Token.ValueText;
        }
        return null;
    }
}
