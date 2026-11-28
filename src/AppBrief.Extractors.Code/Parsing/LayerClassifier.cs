using AppBrief.Extractors.Code.Models;

namespace AppBrief.Extractors.Code.Parsing;

/// <summary>
/// Deterministic rule-based architectural layer classifier for C# types (FR-COD-13).
/// </summary>
public static class LayerClassifier
{
    public const string Presentation = "Presentation";
    public const string Business = "Business";
    public const string DataAccess = "DataAccess";
    public const string Integration = "Integration";
    public const string Infrastructure = "Infrastructure";

    public static string Classify(
        DiscoveredType type,
        IReadOnlyList<DiscoveredDataAccess>? fileDataAccess = null,
        IReadOnlyList<DiscoveredEntryPoint>? fileEntryPoints = null)
    {
        ArgumentNullException.ThrowIfNull(type);

        var fqn = type.TypeFqn;
        var name = type.Name;
        var bases = type.BaseTypes;

        // 1. Presentation: Controllers, Pages, Views, ViewModels, WebForms entry points
        if (name.EndsWith("Controller", StringComparison.Ordinal)
            || name.EndsWith("Page", StringComparison.Ordinal)
            || name.EndsWith("ViewModel", StringComparison.Ordinal)
            || bases.Any(b => b.Contains("Page", StringComparison.Ordinal)
                || b.Contains("UserControl", StringComparison.Ordinal)
                || b.Contains("Controller", StringComparison.Ordinal)
                || b.Contains("MasterPage", StringComparison.Ordinal))
            || fqn.Contains(".Web.", StringComparison.OrdinalIgnoreCase)
            || fqn.Contains(".UI.", StringComparison.OrdinalIgnoreCase)
            || fqn.Contains(".Presentation.", StringComparison.OrdinalIgnoreCase)
            || (fileEntryPoints?.Any(e => e.ContainingType == name && e.Kind is "WebFormsPageEvent" or "MvcOrApiAction") == true))
        {
            return Presentation;
        }

        // 2. Integration: ASMX/WCF/API clients, external gateways, service contracts
        if (name.EndsWith("Client", StringComparison.Ordinal)
            || name.EndsWith("Gateway", StringComparison.Ordinal)
            || name.EndsWith("Adapter", StringComparison.Ordinal)
            || name.EndsWith("Proxy", StringComparison.Ordinal)
            || type.Attributes.Any(a => a.Name.Contains("ServiceContract", StringComparison.Ordinal) || a.Name.Contains("WebService", StringComparison.Ordinal))
            || fqn.Contains(".Integration", StringComparison.OrdinalIgnoreCase)
            || (fileEntryPoints?.Any(e => e.ContainingType == name && e.Kind is "WebMethod" or "OperationContract") == true))
        {
            return Integration;
        }

        // 3. DataAccess: Repositories, DbContext, DAOs, or types using ADO.NET/Dapper/EF
        if (name.EndsWith("Repository", StringComparison.Ordinal)
            || name.EndsWith("Dao", StringComparison.Ordinal)
            || name.EndsWith("DbContext", StringComparison.Ordinal)
            || bases.Any(b => b.Contains("DbContext", StringComparison.Ordinal))
            || fqn.Contains(".Data.", StringComparison.OrdinalIgnoreCase)
            || fqn.Contains(".DataAccess.", StringComparison.OrdinalIgnoreCase)
            || fqn.Contains(".Repositories", StringComparison.OrdinalIgnoreCase)
            || (fileDataAccess?.Any(d => d.Technology is "ADO.NET" or "Dapper" or "EntityFramework") == true))
        {
            return DataAccess;
        }

        // 4. Infrastructure: Logging, Security, Caching, Config, Diagnostics, Extensions
        if (name.EndsWith("Logger", StringComparison.Ordinal)
            || name.EndsWith("Helper", StringComparison.Ordinal)
            || name.EndsWith("Extensions", StringComparison.Ordinal)
            || name.EndsWith("Filter", StringComparison.Ordinal)
            || name.EndsWith("Middleware", StringComparison.Ordinal)
            || fqn.Contains(".Infrastructure", StringComparison.OrdinalIgnoreCase)
            || fqn.Contains(".Common", StringComparison.OrdinalIgnoreCase)
            || fqn.Contains(".Diagnostics", StringComparison.OrdinalIgnoreCase)
            || fqn.Contains(".Security", StringComparison.OrdinalIgnoreCase))
        {
            return Infrastructure;
        }

        // 5. Default: Business / Domain
        return Business;
    }
}
