namespace AppBrief.Extractors.Code.Models;

/// <summary>
/// WebForms markup file categories.
/// </summary>
public enum WebFormsFileType
{
    Page,          // .aspx
    MasterPage,    // .master
    UserControl,   // .ascx
    Handler,       // .ashx
    WebService,    // .asmx
    Application    // Global.asax
}

/// <summary>
/// Represents a parsed ASP.NET WebForms directive (&lt;%@ ... %&gt;).
/// </summary>
public sealed record DiscoveredDirective(
    string DirectiveType,
    int LineNumber,
    IReadOnlyDictionary<string, string> Attributes);

/// <summary>
/// Represents a server-side control instance (&lt;asp:...&gt;, &lt;uc:...&gt;, or html with runat="server").
/// </summary>
public sealed record DiscoveredControlNode(
    string ControlId,
    string TagPrefix,
    string TagName,
    string ControlType,
    int LineNumber,
    string? ParentControlId,
    IReadOnlyDictionary<string, string> Attributes);

/// <summary>
/// Event handler declaration bound to a control (e.g. OnClick="Submit_Click").
/// </summary>
public sealed record DiscoveredEventBinding(
    string ControlId,
    string EventName,
    string HandlerMethodName,
    int LineNumber);

/// <summary>
/// Data-binding expression (&lt;%# ... %&gt;).
/// </summary>
public sealed record DiscoveredDataBinding(
    string BindingKind, // Eval, Bind, Container.DataItem, ItemExpression, MethodCall, OutputBlock
    string Expression,
    string? TargetProperty,
    int LineNumber);

/// <summary>
/// Expression builder expression (&lt;%$ ... %&gt;).
/// </summary>
public sealed record DiscoveredExpressionBuilder(
    string BuilderType, // AppSettings, ConnectionStrings, Resources, RouteUrl
    string ExpressionKey,
    string RawExpression,
    int LineNumber);

/// <summary>
/// Navigation link found in markup, sitemap, or code redirect.
/// </summary>
public sealed record DiscoveredNavigationLink(
    string SourceFile,
    string TargetAddress,
    string LinkType, // HyperLink, Anchor, Redirect, Transfer, Sitemap
    int LineNumber,
    bool IsExternal,
    bool IsBroken);

/// <summary>
/// Edge-case or unsupported pattern encountered during markup parsing (FR-COV-01/02).
/// </summary>
public sealed record DiscoveredMarkupEdgeCase(
    string EdgeCaseType,
    string Description,
    int LineNumber);

/// <summary>
/// Aggregated extraction result for an individual WebForms markup file.
/// </summary>
public sealed record MarkupFileExtractionResult(
    string RelativeFilePath,
    string OwningProject,
    WebFormsFileType FileType,
    string Sha256Hash,
    IReadOnlyList<DiscoveredDirective> Directives,
    IReadOnlyList<DiscoveredControlNode> Controls,
    IReadOnlyList<DiscoveredEventBinding> EventBindings,
    IReadOnlyList<DiscoveredDataBinding> DataBindings,
    IReadOnlyList<DiscoveredExpressionBuilder> ExpressionBuilders,
    IReadOnlyList<DiscoveredNavigationLink> NavigationLinks,
    IReadOnlyList<DiscoveredMarkupEdgeCase> EdgeCases,
    string? CodeBehindFile,
    string? InheritsType,
    string? MasterPageFile,
    bool HasParsingErrors,
    IReadOnlyList<string> ErrorMessages);
