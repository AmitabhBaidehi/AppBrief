using System.Text.Json;
using System.Xml;
using AppBrief.Extractors.Code.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AppBrief.Extractors.Code.Parsing;

/// <summary>
/// Syntax-level extractor for ASMX, WCF services, data contracts, and Web API controllers (FR-COD-06).
/// </summary>
public static class WebServicesExtractor
{
    public static ServicesExtractionResult Extract(
        string projectDir,
        string relativeProjectPath,
        string projectName,
        IReadOnlyList<string> csharpFiles,
        IReadOnlyList<string> configFiles,
        CancellationToken cancellationToken = default)
    {
        var serviceContracts = new List<ServiceContractInfo>();
        var operations = new List<ServiceOperationInfo>();
        var dataContracts = new List<DataContractInfo>();
        var configEndpoints = new List<ConfigEndpointInfo>();
        var unresolvedEndpoints = new List<UnresolvedEndpointInfo>();
        var webApiControllers = new List<WebApiControllerInfo>();
        var webApiActions = new List<WebApiActionInfo>();
        var catalogueItems = new List<InterfaceCatalogueItem>();

        // 1. Parse C# files
        foreach (var csFile in csharpFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relPath = NormalizePath(Path.GetRelativePath(projectDir, csFile));
            var fullRelPath = NormalizePath(Path.Combine(relativeProjectPath, relPath));
            var sourceText = File.ReadAllText(csFile);
            var tree = CSharpSyntaxTree.ParseText(sourceText, cancellationToken: cancellationToken);
            var root = tree.GetCompilationUnitRoot(cancellationToken);

            // A. Check for Classes
            var classDecls = root.DescendantNodes().OfType<ClassDeclarationSyntax>();
            foreach (var cls in classDecls)
            {
                var attrs = cls.AttributeLists.SelectMany(a => a.Attributes).ToList();
                var ns = GetNamespace(cls);
                var line = cls.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

                // ASMX: [WebService]
                var webServiceAttr = attrs.FirstOrDefault(a => GetSimpleAttributeName(a) == "WebService");
                if (webServiceAttr != null)
                {
                    var targetNs = GetAttributeProperty(webServiceAttr, "Namespace") ?? "http://tempuri.org/";
                    var contract = new ServiceContractInfo(
                        cls.Identifier.Text,
                        "ASMX",
                        ns,
                        targetNs,
                        fullRelPath,
                        line,
                        projectName);
                    serviceContracts.Add(contract);

                    // Operations: [WebMethod]
                    ExtractAsmxOperations(cls, contract, fullRelPath, operations, catalogueItems);
                }

                // WCF DataContract: [DataContract]
                var dataContractAttr = attrs.FirstOrDefault(a => GetSimpleAttributeName(a) == "DataContract");
                if (dataContractAttr != null)
                {
                    var dcNs = GetAttributeProperty(dataContractAttr, "Namespace") ?? string.Empty;
                    dataContracts.Add(new DataContractInfo(cls.Identifier.Text, dcNs, fullRelPath, line));
                }

                // Web API: inherits ApiController
                if (IsWebApiController(cls))
                {
                    var routePrefix = GetRoutePrefix(cls);
                    var ctrlInfo = new WebApiControllerInfo(
                        cls.Identifier.Text,
                        routePrefix,
                        fullRelPath,
                        line,
                        projectName);
                    webApiControllers.Add(ctrlInfo);

                    ExtractWebApiActions(cls, ctrlInfo, fullRelPath, webApiActions, catalogueItems);
                }
            }

            // B. Check for Interfaces ([ServiceContract])
            var interfaceDecls = root.DescendantNodes().OfType<InterfaceDeclarationSyntax>();
            foreach (var iface in interfaceDecls)
            {
                var attrs = iface.AttributeLists.SelectMany(a => a.Attributes).ToList();
                var scAttr = attrs.FirstOrDefault(a => GetSimpleAttributeName(a) == "ServiceContract");
                if (scAttr != null)
                {
                    var ns = GetNamespace(iface);
                    var targetNs = GetAttributeProperty(scAttr, "Namespace") ?? string.Empty;
                    var line = iface.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

                    var contract = new ServiceContractInfo(
                        iface.Identifier.Text,
                        "WCF_ServiceContract",
                        ns,
                        targetNs,
                        fullRelPath,
                        line,
                        projectName);
                    serviceContracts.Add(contract);

                    ExtractWcfOperations(iface, contract, fullRelPath, operations, catalogueItems);
                }
            }
        }

        // 2. Parse configuration files (Web.config / app.config) for WCF endpoints
        foreach (var cfgFile in configFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relPath = NormalizePath(Path.GetRelativePath(projectDir, cfgFile));
            var fullRelPath = NormalizePath(Path.Combine(relativeProjectPath, relPath));

            ParseEndpointsFromConfig(cfgFile, fullRelPath, configEndpoints);
        }

        // 3. Resolve unresolved endpoints against known serviceContracts
        var knownContracts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var sc in serviceContracts)
        {
            knownContracts.Add(sc.Name);
            knownContracts.Add($"{sc.Namespace}.{sc.Name}");
        }

        foreach (var ep in configEndpoints)
        {
            // Ignore standard mex endpoint contract
            if (string.Equals(ep.Contract, "IMetadataExchange", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var shortName = ep.Contract.Split('.').Last();
            if (!knownContracts.Contains(ep.Contract) && !knownContracts.Contains(shortName))
            {
                unresolvedEndpoints.Add(new UnresolvedEndpointInfo(
                    ep.Service,
                    ep.Contract,
                    "Contract interface not found in solution source",
                    ep.RelativePath));
            }
        }

        return new ServicesExtractionResult(
            serviceContracts,
            operations,
            dataContracts,
            configEndpoints,
            unresolvedEndpoints,
            webApiControllers,
            webApiActions,
            catalogueItems);
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/');

    private static string GetNamespace(BaseTypeDeclarationSyntax decl)
    {
        var parent = decl.Parent;
        while (parent != null)
        {
            if (parent is BaseNamespaceDeclarationSyntax ns)
            {
                return ns.Name.ToString();
            }
            parent = parent.Parent;
        }
        return string.Empty;
    }

    private static bool IsWebApiController(ClassDeclarationSyntax cls)
    {
        if (cls.Modifiers.Any(m => m.Text == "abstract")) return false;
        if (cls.BaseList != null)
        {
            foreach (var bt in cls.BaseList.Types)
            {
                var name = bt.Type.ToString();
                if (name is "ApiController" or "IHttpController") return true;
            }
        }
        return false;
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

    private static void ExtractAsmxOperations(
        ClassDeclarationSyntax cls,
        ServiceContractInfo contract,
        string fullRelPath,
        List<ServiceOperationInfo> operations,
        List<InterfaceCatalogueItem> catalogueItems)
    {
        var methods = cls.Members.OfType<MethodDeclarationSyntax>();
        foreach (var m in methods)
        {
            if (!m.Modifiers.Any(mod => mod.Text == "public")) continue;
            var attrs = m.AttributeLists.SelectMany(a => a.Attributes).ToList();
            var wmAttr = attrs.FirstOrDefault(a => GetSimpleAttributeName(a) == "WebMethod");
            if (wmAttr == null) continue;

            var opName = m.Identifier.Text;
            var msgName = GetAttributeProperty(wmAttr, "MessageName") ?? opName;
            var line = m.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            var retType = m.ReturnType.ToString();
            var paramTypes = m.ParameterList.Parameters.Select(p => p.Type?.ToString() ?? "object").ToList();

            operations.Add(new ServiceOperationInfo(
                contract.Name,
                opName,
                msgName,
                IsOneWay: false,
                FaultContract: null,
                line,
                fullRelPath,
                retType,
                paramTypes));

            catalogueItems.Add(new InterfaceCatalogueItem(
                contract.Name,
                msgName,
                "SOAP",
                paramTypes,
                retType,
                null,
                fullRelPath,
                line));
        }
    }

    private static void ExtractWcfOperations(
        InterfaceDeclarationSyntax iface,
        ServiceContractInfo contract,
        string fullRelPath,
        List<ServiceOperationInfo> operations,
        List<InterfaceCatalogueItem> catalogueItems)
    {
        var methods = iface.Members.OfType<MethodDeclarationSyntax>();
        foreach (var m in methods)
        {
            var attrs = m.AttributeLists.SelectMany(a => a.Attributes).ToList();
            var opAttr = attrs.FirstOrDefault(a => GetSimpleAttributeName(a) == "OperationContract");
            if (opAttr == null) continue;

            var opName = m.Identifier.Text;
            var line = m.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            bool isOneWay = false;
            var isOneWayStr = GetAttributeProperty(opAttr, "IsOneWay");
            if (bool.TryParse(isOneWayStr, out var parsedOneWay))
            {
                isOneWay = parsedOneWay;
            }

            string? faultContract = null;
            var faultAttr = attrs.FirstOrDefault(a => GetSimpleAttributeName(a) == "FaultContract");
            if (faultAttr != null)
            {
                var arg = faultAttr.ArgumentList?.Arguments.FirstOrDefault()?.Expression;
                if (arg is TypeOfExpressionSyntax toe)
                {
                    faultContract = toe.Type.ToString();
                }
            }

            var retType = m.ReturnType.ToString();
            var paramTypes = m.ParameterList.Parameters.Select(p => p.Type?.ToString() ?? "object").ToList();

            operations.Add(new ServiceOperationInfo(
                contract.Name,
                opName,
                MessageName: null,
                isOneWay,
                faultContract,
                line,
                fullRelPath,
                retType,
                paramTypes));

            catalogueItems.Add(new InterfaceCatalogueItem(
                contract.Name,
                opName,
                "WCF",
                paramTypes,
                retType,
                null,
                fullRelPath,
                line));
        }
    }

    private static void ExtractWebApiActions(
        ClassDeclarationSyntax cls,
        WebApiControllerInfo ctrlInfo,
        string fullRelPath,
        List<WebApiActionInfo> actions,
        List<InterfaceCatalogueItem> catalogueItems)
    {
        var methods = cls.Members.OfType<MethodDeclarationSyntax>();
        foreach (var m in methods)
        {
            if (!m.Modifiers.Any(mod => mod.Text == "public")) continue;
            if (m.Modifiers.Any(mod => mod.Text == "static")) continue;

            var attrs = m.AttributeLists.SelectMany(a => a.Attributes).ToList();
            if (attrs.Any(a => GetSimpleAttributeName(a) == "NonAction")) continue;

            var methodName = m.Identifier.Text;
            var line = m.Identifier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            // Verb: from attribute or method prefix convention (Get, Post, Put, Delete)
            string verb = "GET";
            string? routeTemplate = null;

            foreach (var a in attrs)
            {
                var aname = GetSimpleAttributeName(a);
                if (aname == "HttpGet") { verb = "GET"; routeTemplate ??= GetFirstStringArgument(a); }
                else if (aname == "HttpPost") { verb = "POST"; routeTemplate ??= GetFirstStringArgument(a); }
                else if (aname == "HttpPut") { verb = "PUT"; routeTemplate ??= GetFirstStringArgument(a); }
                else if (aname == "HttpDelete") { verb = "DELETE"; routeTemplate ??= GetFirstStringArgument(a); }
                else if (aname == "Route") { routeTemplate = GetFirstStringArgument(a); }
            }

            // Fallback verb to method prefix convention
            if (!attrs.Any(a => GetSimpleAttributeName(a).StartsWith("Http", StringComparison.Ordinal)))
            {
                if (methodName.StartsWith("Post", StringComparison.OrdinalIgnoreCase)) verb = "POST";
                else if (methodName.StartsWith("Put", StringComparison.OrdinalIgnoreCase)) verb = "PUT";
                else if (methodName.StartsWith("Delete", StringComparison.OrdinalIgnoreCase)) verb = "DELETE";
                else verb = "GET";
            }

            // Route computation
            string route;
            if (!string.IsNullOrEmpty(ctrlInfo.RoutePrefix))
            {
                if (string.IsNullOrEmpty(routeTemplate))
                {
                    route = ctrlInfo.RoutePrefix;
                }
                else
                {
                    route = $"{ctrlInfo.RoutePrefix.TrimEnd('/')}/{routeTemplate.TrimStart('/')}";
                }
            }
            else
            {
                // Fallback to conventional route: api/{controller}
                var ctrlBaseName = ctrlInfo.Name.EndsWith("ApiController", StringComparison.OrdinalIgnoreCase)
                    ? ctrlInfo.Name[..^"ApiController".Length]
                    : (ctrlInfo.Name.EndsWith("Controller", StringComparison.OrdinalIgnoreCase)
                        ? ctrlInfo.Name[..^"Controller".Length]
                        : ctrlInfo.Name);

                var lowerBaseName = string.Create(ctrlBaseName.Length, ctrlBaseName, (span, name) =>
                {
                    for (int i = 0; i < name.Length; i++)
                    {
                        span[i] = char.ToLowerInvariant(name[i]);
                    }
                });

                route = $"api/{lowerBaseName}";
            }

            var retType = m.ReturnType.ToString();
            var paramTypes = m.ParameterList.Parameters.Select(p => p.Type?.ToString() ?? "object").ToList();

            actions.Add(new WebApiActionInfo(
                ctrlInfo.Name,
                methodName,
                verb,
                route,
                line,
                fullRelPath,
                retType,
                paramTypes));

            catalogueItems.Add(new InterfaceCatalogueItem(
                ctrlInfo.Name,
                methodName,
                verb,
                paramTypes,
                retType,
                route,
                fullRelPath,
                line));
        }
    }

    private static void ParseEndpointsFromConfig(
        string cfgFile,
        string fullRelPath,
        List<ConfigEndpointInfo> configEndpoints)
    {
        var lines = File.ReadAllLines(cfgFile);
        string currentService = string.Empty;

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            var lineNum = i + 1;

            if (line.StartsWith("<service ", StringComparison.OrdinalIgnoreCase))
            {
                // Extract name="..."
                var match = System.Text.RegularExpressions.Regex.Match(line, @"name=""([^""]+)""");
                if (match.Success)
                {
                    currentService = match.Groups[1].Value;
                }
            }
            else if (line.StartsWith("</service>", StringComparison.OrdinalIgnoreCase))
            {
                currentService = string.Empty;
            }
            else if (line.StartsWith("<endpoint ", StringComparison.OrdinalIgnoreCase))
            {
                // Extract address, binding, contract
                var addrMatch = System.Text.RegularExpressions.Regex.Match(line, @"address=""([^""]*)""");
                var bindMatch = System.Text.RegularExpressions.Regex.Match(line, @"binding=""([^""]*)""");
                var contractMatch = System.Text.RegularExpressions.Regex.Match(line, @"contract=""([^""]*)""");

                var addr = addrMatch.Success ? addrMatch.Groups[1].Value : string.Empty;
                var bind = bindMatch.Success ? bindMatch.Groups[1].Value : string.Empty;
                var contract = contractMatch.Success ? contractMatch.Groups[1].Value : string.Empty;

                if (!string.IsNullOrEmpty(contract))
                {
                    configEndpoints.Add(new ConfigEndpointInfo(
                        currentService,
                        bind,
                        contract,
                        addr,
                        lineNum,
                        fullRelPath));
                }
            }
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

    private static string? GetAttributeProperty(AttributeSyntax attr, string propertyName)
    {
        if (attr.ArgumentList == null) return null;
        foreach (var arg in attr.ArgumentList.Arguments)
        {
            if (arg.NameEquals?.Name.Identifier.Text == propertyName)
            {
                if (arg.Expression is LiteralExpressionSyntax lit)
                {
                    return lit.Token.ValueText;
                }
            }
        }
        return null;
    }
}
