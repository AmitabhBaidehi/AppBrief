namespace AppBrief.Extractors.Code.Models;

/// <summary>
/// Domain model for an ASMX or WCF service contract (FR-COD-06).
/// </summary>
public sealed record ServiceContractInfo(
    string Name,
    string ContractType, // "ASMX" or "WCF_ServiceContract"
    string Namespace,
    string TargetNamespace,
    string RelativePath,
    int LineNumber,
    string? OwningProject = null);

/// <summary>
/// Domain model for a web service operation (FR-COD-06).
/// </summary>
public sealed record ServiceOperationInfo(
    string ServiceName,
    string OperationName,
    string? MessageName,
    bool IsOneWay,
    string? FaultContract,
    int LineNumber,
    string RelativePath,
    string? ReturnType = null,
    IReadOnlyList<string>? ParameterTypes = null);

/// <summary>
/// Domain model for a WCF DataContract (FR-COD-06).
/// </summary>
public sealed record DataContractInfo(
    string Name,
    string Namespace,
    string RelativePath,
    int LineNumber);

/// <summary>
/// Domain model for a WCF configuration endpoint (FR-COD-06, FR-COD-08).
/// </summary>
public sealed record ConfigEndpointInfo(
    string Service,
    string Binding,
    string Contract,
    string Address,
    int LineNumber,
    string RelativePath);

/// <summary>
/// Domain model for an unresolved WCF service endpoint (FR-COD-06, FR-COD-18).
/// </summary>
public sealed record UnresolvedEndpointInfo(
    string Service,
    string Contract,
    string Reason,
    string RelativePath);

/// <summary>
/// Domain model for a Web API controller (FR-COD-06).
/// </summary>
public sealed record WebApiControllerInfo(
    string Name,
    string? RoutePrefix,
    string RelativePath,
    int LineNumber,
    string? OwningProject = null);

/// <summary>
/// Domain model for a Web API action (FR-COD-06).
/// </summary>
public sealed record WebApiActionInfo(
    string ControllerName,
    string ActionName,
    string Verb,
    string Route,
    int LineNumber,
    string RelativePath,
    string? ReturnType = null,
    IReadOnlyList<string>? ParameterTypes = null);

/// <summary>
/// Item in the interface catalogue (FR-COD-06).
/// </summary>
public sealed record InterfaceCatalogueItem(
    string InterfaceOrServiceName,
    string OperationName,
    string VerbOrAction,
    IReadOnlyList<string> InputTypes,
    string OutputType,
    string? EndpointAddress,
    string RelativeFilePath,
    int LineNumber);

/// <summary>
/// Combined result of Web Services extraction.
/// </summary>
public sealed record ServicesExtractionResult(
    IReadOnlyList<ServiceContractInfo> ServiceContracts,
    IReadOnlyList<ServiceOperationInfo> Operations,
    IReadOnlyList<DataContractInfo> DataContracts,
    IReadOnlyList<ConfigEndpointInfo> ConfigEndpoints,
    IReadOnlyList<UnresolvedEndpointInfo> UnresolvedEndpoints,
    IReadOnlyList<WebApiControllerInfo> WebApiControllers,
    IReadOnlyList<WebApiActionInfo> WebApiActions,
    IReadOnlyList<InterfaceCatalogueItem> CatalogueItems);
