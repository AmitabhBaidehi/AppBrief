namespace AppBrief.Extractors.Code.Models;

/// <summary>
/// Domain model for an ASP.NET / ASP.NET Core controller (FR-COD-05).
/// </summary>
public sealed record MvcControllerInfo(
    string Name,
    string? Area,
    string? RoutePrefix,
    string RelativeFilePath,
    int LineNumber,
    string? OwningProject = null);

/// <summary>
/// Domain model for an ASP.NET / ASP.NET Core action (FR-COD-05).
/// </summary>
public sealed record MvcActionInfo(
    string ControllerName,
    string ActionName,
    string HttpVerb,
    string Route,
    IReadOnlyList<string> Roles,
    int LineNumber,
    string RelativeFilePath,
    string? ReturnType = null,
    IReadOnlyList<string>? ParameterTypes = null);

/// <summary>
/// Domain model for an ASP.NET MVC Area (FR-COD-05).
/// </summary>
public sealed record MvcAreaInfo(
    string Name,
    string RelativePath);

/// <summary>
/// Domain model for a Razor Page or View (FR-COD-05).
/// </summary>
public sealed record RazorViewInfo(
    string RelativePath,
    string? ModelType,
    string? Layout,
    string? ViewType, // "View" or "Page"
    string? Route = null,
    string? ModelClass = null);

/// <summary>
/// Domain model for a view-to-action link detected in Razor views (FR-COD-05).
/// </summary>
public sealed record ViewLinkInfo(
    string RelativeFilePath,
    string Controller,
    string Action,
    int LineNumber,
    bool IsBroken);

/// <summary>
/// Domain model for a dependency injection registration (FR-COD-05).
/// </summary>
public sealed record DiRegistrationInfo(
    string ServiceType,
    string ImplementationType,
    string Lifetime,
    string Pattern,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Domain model for middleware in ASP.NET Core pipeline (FR-COD-05).
/// </summary>
public sealed record PipelineMiddlewareInfo(
    string MiddlewareName,
    int Order,
    int LineNumber,
    string RelativeFilePath);

/// <summary>
/// Domain model for an MVC filter registration (FR-COD-05).
/// </summary>
public sealed record FilterRegistrationInfo(
    string FilterName,
    string Scope,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Combined result of MVC / ASP.NET Core extraction.
/// </summary>
public sealed record MvcExtractionResult(
    IReadOnlyList<MvcControllerInfo> Controllers,
    IReadOnlyList<MvcActionInfo> Actions,
    IReadOnlyList<MvcAreaInfo> Areas,
    IReadOnlyList<RazorViewInfo> RazorViews,
    IReadOnlyList<RazorViewInfo> RazorPages,
    IReadOnlyList<ViewLinkInfo> ViewLinks,
    IReadOnlyList<DiRegistrationInfo> DiRegistrations,
    IReadOnlyList<PipelineMiddlewareInfo> PipelineMiddlewares,
    IReadOnlyList<FilterRegistrationInfo> Filters);
