namespace AppBrief.Extractors.Code.Models;

/// <summary>
/// Domain model for a SharePoint solution package (manifest.xml / Package.package) (FR-COD-07).
/// </summary>
public sealed record SharePointPackageInfo(
    string Name,
    string? SolutionId,
    int FeaturesCount,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Domain model for a SharePoint feature (Feature.xml / *.feature) (FR-COD-07).
/// </summary>
public sealed record SharePointFeatureInfo(
    string Id,
    string Title,
    string Scope,
    string? ReceiverClass,
    IReadOnlyList<string> ElementManifests,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Domain model for a SharePoint field / site column (FR-COD-07).
/// </summary>
public sealed record SharePointFieldInfo(
    string Id,
    string Name,
    string Type,
    string Group,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Domain model for a SharePoint content type (FR-COD-07).
/// </summary>
public sealed record SharePointContentTypeInfo(
    string Id,
    string Name,
    string Group,
    int FieldsCount,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Domain model for a SharePoint list template (FR-COD-07).
/// </summary>
public sealed record SharePointListTemplateInfo(
    string Name,
    string DisplayName,
    int Type,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Domain model for a SharePoint list instance (FR-COD-07).
/// </summary>
public sealed record SharePointListInstanceInfo(
    string Title,
    string ListPath,
    int TemplateType,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Domain model for a SharePoint custom action (FR-COD-07).
/// </summary>
public sealed record SharePointCustomActionInfo(
    string Id,
    string Location,
    string? RegistrationType,
    string? RegistrationId,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Domain model for a SharePoint event receiver (FR-COD-07).
/// </summary>
public sealed record SharePointReceiverInfo(
    string Name,
    string Type,
    string Class,
    string Assembly,
    bool IsResolved,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Domain model for a SharePoint timer job (FR-COD-07).
/// </summary>
public sealed record SharePointTimerJobInfo(
    string Name,
    string Class,
    string JobNameConstant,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Domain model for a SharePoint web part (FR-COD-07).
/// </summary>
public sealed record SharePointWebPartInfo(
    string Name,
    string Title,
    string Class,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Domain model for a SharePoint application page (.aspx under Layouts) (FR-COD-07).
/// </summary>
public sealed record SharePointApplicationPageInfo(
    string PagePath,
    string Class,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Aggregated result of SharePoint 2016 extraction.
/// </summary>
public sealed record SharePointExtractionResult(
    SharePointPackageInfo? Package,
    IReadOnlyList<SharePointFeatureInfo> Features,
    IReadOnlyList<SharePointFieldInfo> Fields,
    IReadOnlyList<SharePointContentTypeInfo> ContentTypes,
    IReadOnlyList<SharePointListTemplateInfo> ListTemplates,
    IReadOnlyList<SharePointListInstanceInfo> ListInstances,
    IReadOnlyList<SharePointCustomActionInfo> CustomActions,
    IReadOnlyList<SharePointReceiverInfo> Receivers,
    IReadOnlyList<SharePointTimerJobInfo> TimerJobs,
    IReadOnlyList<SharePointWebPartInfo> WebParts,
    IReadOnlyList<SharePointApplicationPageInfo> ApplicationPages,
    IReadOnlyList<string> UnresolvedReferences,
    IReadOnlyList<string> EdgeCases);
