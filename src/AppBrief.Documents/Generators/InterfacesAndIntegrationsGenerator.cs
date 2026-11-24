using System.Globalization;
using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Generators;

/// <summary>
/// Generator for Document 4: Interfaces, APIs and Integrations (SRS section 8 catalog row, FR-COD-06,
/// FR-GEN-03, FR-GEN-04, FR-GEN-10, FR-QG-04, FR-QG-10, FR-EXP-03, FR-EXP-05).
/// Deterministically constructs the document model from Fact Store facts only: ASMX web services,
/// WCF service contracts, Web API controllers, operations, endpoints, and data contracts.
/// </summary>
public sealed class InterfacesAndIntegrationsGenerator
{
    public const string DocumentTitle = "Interfaces, APIs and Integrations";
    public const string DocumentId = "DOC-04";

    private static readonly string[] SummaryHeaders = { "Interface Category", "Count", "Description" };
    private static readonly string[] ServiceHeaders = { "Service / Controller", "Protocol", "Contract / Prefix", "Source File", "Line" };
    private static readonly string[] OperationHeaders = { "Service", "Operation", "Verb / Message", "Parameters", "Return Type", "Source File" };
    private static readonly string[] EndpointHeaders = { "Service", "Contract", "Binding", "Address", "Config File" };
    private static readonly string[] DataContractHeaders = { "Data Contract", "Namespace", "Source File", "Line" };
    private static readonly string[] UndeterminedHeaders = { "Category", "Reason Not Determined" };

    private readonly IFactStore _factStore;
    private readonly ICoverageLedger? _coverageLedger;
    private readonly TimeProvider _timeProvider;

    public InterfacesAndIntegrationsGenerator(
        IFactStore factStore,
        ICoverageLedger? coverageLedger = null,
        TimeProvider? timeProvider = null)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _coverageLedger = coverageLedger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<DocumentModel> BuildDocumentAsync(
        string projectName,
        string revision = "1.0",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);

        var now = _timeProvider.GetUtcNow();

        var operationFacts = await LoadAsync(EntityType.ServiceOperation, cancellationToken).ConfigureAwait(false);
        var configFacts = await LoadAsync(EntityType.ConfigurationSetting, cancellationToken).ConfigureAwait(false);
        var typeFacts = await LoadAsync(EntityType.Type, cancellationToken).ConfigureAwait(false);

        var services = typeFacts.Select(ParseService).Where(s => s != null).Select(s => s!).OrderBy(s => s.Name, StringComparer.Ordinal).ToList();
        var operations = operationFacts.Select(ParseOperation).OrderBy(o => o.ServiceName, StringComparer.Ordinal).ThenBy(o => o.OperationName, StringComparer.Ordinal).ToList();
        var endpoints = configFacts.Select(ParseEndpoint).Where(e => e != null).Select(e => e!).OrderBy(e => e.Service, StringComparer.Ordinal).ToList();
        var dataContracts = typeFacts.Select(ParseDataContract).Where(dc => dc != null).Select(dc => dc!).OrderBy(dc => dc.Name, StringComparer.Ordinal).ToList();

        var metadata = new DocumentMetadata(
            Title: DocumentTitle,
            ProjectName: projectName,
            DocumentId: DocumentId,
            Revision: revision,
            CreatedAtUtc: now);

        var sections = new List<DocumentSection>();
        var sectionNumber = 1;

        // Section 1: Executive Integration Summary
        sections.Add(BuildSummarySection(sectionNumber++, projectName, services, operations, endpoints, dataContracts, typeFacts));

        // Section 2: Service Contracts & API Controllers
        sections.Add(BuildServicesSection(sectionNumber++, services, typeFacts));

        // Section 3: Operations and API Endpoints Catalog
        sections.Add(BuildOperationsSection(sectionNumber++, operations, operationFacts));

        // Section 4: Configuration & Binding Endpoints (WCF / Config)
        sections.Add(BuildEndpointsSection(sectionNumber++, endpoints, configFacts));

        // Section 5: Data Contracts and DTOs
        sections.Add(BuildDataContractsSection(sectionNumber++, dataContracts, typeFacts));

        // Section 6: Method and Limitations
        sections.Add(BuildMethodAndLimitationsSection(sectionNumber++, services, operations));

        return new DocumentModel(metadata, sections);
    }

    private static DocumentSection BuildSummarySection(
        int number,
        string projectName,
        IReadOnlyList<ParsedService> services,
        IReadOnlyList<ParsedOperation> operations,
        IReadOnlyList<ParsedEndpoint> endpoints,
        IReadOnlyList<ParsedDataContract> dataContracts,
        IReadOnlyList<Fact> serviceFacts)
    {
        var asmxCount = services.Count(s => string.Equals(s.Protocol, "ASMX", StringComparison.OrdinalIgnoreCase));
        var wcfCount = services.Count(s => string.Equals(s.Protocol, "WCF", StringComparison.OrdinalIgnoreCase));
        var webApiCount = services.Count(s => string.Equals(s.Protocol, "WebApi", StringComparison.OrdinalIgnoreCase));

        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                $"This document catalogs the external interfaces, web services, REST endpoints, and integration boundaries exposed by {projectName}. "
                + "Information is deterministically reverse-engineered from source declarations and configuration settings.",
                DocumentElementConfidence.Confirmed),
            new ParagraphElement(
                $"Identified {services.Count.ToString(CultureInfo.InvariantCulture)} service contracts/controllers, {operations.Count.ToString(CultureInfo.InvariantCulture)} operations, "
                + $"{endpoints.Count.ToString(CultureInfo.InvariantCulture)} configured endpoints, and {dataContracts.Count.ToString(CultureInfo.InvariantCulture)} data contract schemas.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>
        {
            Row("ASMX Web Services", asmxCount.ToString(CultureInfo.InvariantCulture), "Legacy SOAP services (.asmx)"),
            Row("WCF Service Contracts", wcfCount.ToString(CultureInfo.InvariantCulture), "Windows Communication Foundation contracts"),
            Row("ASP.NET Web API Controllers", webApiCount.ToString(CultureInfo.InvariantCulture), "HTTP REST / Web API controllers"),
            Row("Service Operations / Actions", operations.Count.ToString(CultureInfo.InvariantCulture), "Exposed methods and endpoints"),
            Row("WCF Endpoints", endpoints.Count.ToString(CultureInfo.InvariantCulture), "Configured bindings and addresses"),
            Row("Data Contracts / DTOs", dataContracts.Count.ToString(CultureInfo.InvariantCulture), "WCF DataContracts and message bodies")
        };

        content.Add(new TableElement(SummaryHeaders, rows, "Interface and API Metrics Summary", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Executive Integration Summary",
            content,
            serviceFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildServicesSection(
        int number,
        IReadOnlyList<ParsedService> services,
        IReadOnlyList<Fact> serviceFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "The table below enumerates all identified service entry points, indicating protocol type, target namespace or route prefix, and source declaration.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var s in services)
        {
            rows.Add(Row(
                s.Name,
                s.Protocol,
                string.IsNullOrEmpty(s.NamespaceOrRoute) ? "-" : s.NamespaceOrRoute,
                s.RelativePath,
                s.LineNumber > 0 ? s.LineNumber.ToString(CultureInfo.InvariantCulture) : "-"));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "-", "-", "-", "-"));
        }

        content.Add(new TableElement(ServiceHeaders, rows, "Exposed Services and Controllers", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Service Contracts and Controllers",
            content,
            serviceFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildOperationsSection(
        int number,
        IReadOnlyList<ParsedOperation> operations,
        IReadOnlyList<Fact> operationFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "Each service or controller exposes one or more operations or HTTP actions. "
                + "The catalog records operation signatures, HTTP verbs, and parameters.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var op in operations)
        {
            rows.Add(Row(
                op.ServiceName,
                op.OperationName,
                string.IsNullOrEmpty(op.VerbOrMessage) ? "POST" : op.VerbOrMessage,
                op.Parameters.Count > 0 ? string.Join(", ", op.Parameters) : "None",
                string.IsNullOrEmpty(op.ReturnType) ? "void" : op.ReturnType,
                op.RelativePath));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "-", "-", "-", "-", "-"));
        }

        content.Add(new TableElement(OperationHeaders, rows, "Service Operations and Actions", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Operations and API Endpoints Catalog",
            content,
            operationFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildEndpointsSection(
        int number,
        IReadOnlyList<ParsedEndpoint> endpoints,
        IReadOnlyList<Fact> configFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "Configuration endpoints map service contracts to communication bindings (e.g., basicHttpBinding, netTcpBinding, wsHttpBinding) and network addresses.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var ep in endpoints)
        {
            rows.Add(Row(
                ep.Service,
                ep.Contract,
                ep.Binding,
                string.IsNullOrEmpty(ep.Address) ? "(Relative / Default)" : ep.Address,
                ep.ConfigFile));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "-", "-", "-", "-"));
        }

        content.Add(new TableElement(EndpointHeaders, rows, "Configured Service Endpoints", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Configuration and Binding Endpoints",
            content,
            configFacts.Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildDataContractsSection(
        int number,
        IReadOnlyList<ParsedDataContract> dataContracts,
        IReadOnlyList<Fact> typeFacts)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "Data contracts define the structured data transfer objects (DTOs) and XML/JSON serialization schemas exchanged across interface boundaries.",
                DocumentElementConfidence.Confirmed)
        };

        var rows = new List<TableRow>();
        foreach (var dc in dataContracts)
        {
            rows.Add(Row(
                dc.Name,
                string.IsNullOrEmpty(dc.Namespace) ? "-" : dc.Namespace,
                dc.RelativePath,
                dc.LineNumber > 0 ? dc.LineNumber.ToString(CultureInfo.InvariantCulture) : "-"));
        }

        if (rows.Count == 0)
        {
            rows.Add(Row("None", "-", "-", "-"));
        }

        content.Add(new TableElement(DataContractHeaders, rows, "Data Contracts and DTOs", DocumentElementConfidence.Confirmed));

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Data Contracts and Schemas",
            content,
            typeFacts.Where(f => dataContracts.Any(d => d.Name == f.Name)).Select(f => f.Id.Value).ToList());
    }

    private static DocumentSection BuildMethodAndLimitationsSection(
        int number,
        IReadOnlyList<ParsedService> services,
        IReadOnlyList<ParsedOperation> operations)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(
                "This document was generated deterministically by AppBrief's web services and API extraction stage. "
                + "No speculative heuristics or external network probing were performed.",
                DocumentElementConfidence.Confirmed),
            new ParagraphElement(
                "All interface operations, controllers, and WCF contracts reflect exact C# syntax declarations and web.config bindings.",
                DocumentElementConfidence.Confirmed)
        };

        var notDeterminedRows = new List<TableRow>();
        if (services.Count == 0)
        {
            notDeterminedRows.Add(Row("Service Entry Points", "No ASMX web services, WCF contracts, or Web API controllers were discovered in code."));
        }
        if (operations.Count == 0)
        {
            notDeterminedRows.Add(Row("Operations", "No exposed WebMethod, OperationContract, or Web API action attributes were detected."));
        }

        if (notDeterminedRows.Count > 0)
        {
            content.Add(new TableElement(
                UndeterminedHeaders,
                notDeterminedRows,
                "Undetermined Categories",
                DocumentElementConfidence.Confirmed));
        }

        return new DocumentSection(
            $"{number.ToString(CultureInfo.InvariantCulture)}. Method and Limitations",
            content,
            Array.Empty<string>());
    }

    private static TableRow Row(params string[] values)
    {
        return new TableRow(values.Select(v => new TableCell(v)).ToList());
    }

    private async Task<IReadOnlyList<Fact>> LoadAsync(EntityType type, CancellationToken cancellationToken)
    {
        var results = new List<Fact>();
        await foreach (var fact in _factStore.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false))
        {
            results.Add(fact);
        }
        return results;
    }

    private static ParsedService? ParseService(Fact fact)
    {
        if (string.IsNullOrWhiteSpace(fact.DisplayDataJson) || !fact.DisplayDataJson.Contains("\"ContractType\"", StringComparison.OrdinalIgnoreCase))
        {
            if (fact.ExtractionMethod != "WebServicesExtractor") return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(fact.DisplayDataJson ?? "{}");
            var root = doc.RootElement;
            var name = root.TryGetProperty("Name", out var n) ? n.GetString() ?? fact.Name : fact.Name;
            var type = root.TryGetProperty("ContractType", out var ct) ? ct.GetString() ?? "Service" : "Service";
            var ns = root.TryGetProperty("TargetNamespace", out var tns) ? tns.GetString() : null;
            if (string.IsNullOrEmpty(ns) && root.TryGetProperty("RoutePrefix", out var rp))
            {
                ns = rp.GetString();
            }

            var path = root.TryGetProperty("RelativePath", out var p) ? p.GetString() ?? fact.Location.FilePath ?? string.Empty : fact.Location.FilePath ?? string.Empty;
            var line = root.TryGetProperty("LineNumber", out var ln) ? ln.GetInt32() : fact.Location.LineNumber ?? 0;

            var protocol = type.Contains("ASMX", StringComparison.OrdinalIgnoreCase) ? "ASMX" :
                           type.Contains("WebApi", StringComparison.OrdinalIgnoreCase) ? "WebApi" : "WCF";

            return new ParsedService(name, protocol, ns ?? string.Empty, path, line);
        }
        catch (JsonException)
        {
            return new ParsedService(fact.Name, "Service", string.Empty, fact.Location.FilePath ?? string.Empty, fact.Location.LineNumber ?? 0);
        }
    }

    private static ParsedOperation ParseOperation(Fact fact)
    {
        if (string.IsNullOrWhiteSpace(fact.DisplayDataJson))
        {
            return new ParsedOperation("Unknown", fact.Name, "POST", "void", Array.Empty<string>(), fact.Location.FilePath ?? string.Empty);
        }

        try
        {
            using var doc = JsonDocument.Parse(fact.DisplayDataJson);
            var root = doc.RootElement;
            var service = root.TryGetProperty("ServiceName", out var sn) ? sn.GetString() ?? "Unknown" : "Unknown";
            if (service == "Unknown" && root.TryGetProperty("ControllerName", out var cn))
            {
                service = cn.GetString() ?? "Unknown";
            }

            var opName = root.TryGetProperty("OperationName", out var on) ? on.GetString() ?? fact.Name : fact.Name;
            if (opName == fact.Name && root.TryGetProperty("ActionName", out var an))
            {
                opName = an.GetString() ?? fact.Name;
            }

            var verb = root.TryGetProperty("Verb", out var v) ? v.GetString() ?? "POST" : "POST";
            var ret = root.TryGetProperty("ReturnType", out var rt) ? rt.GetString() ?? "void" : "void";
            var path = root.TryGetProperty("RelativePath", out var rp) ? rp.GetString() ?? fact.Location.FilePath ?? string.Empty : fact.Location.FilePath ?? string.Empty;

            var paramList = new List<string>();
            if (root.TryGetProperty("ParameterTypes", out var pt) && pt.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in pt.EnumerateArray())
                {
                    if (item.GetString() is { } str) paramList.Add(str);
                }
            }

            return new ParsedOperation(service, opName, verb, ret, paramList, path);
        }
        catch (JsonException)
        {
            return new ParsedOperation("Unknown", fact.Name, "POST", "void", Array.Empty<string>(), fact.Location.FilePath ?? string.Empty);
        }
    }

    private static ParsedEndpoint? ParseEndpoint(Fact fact)
    {
        if (string.IsNullOrWhiteSpace(fact.DisplayDataJson) || !fact.DisplayDataJson.Contains("\"Contract\"", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(fact.DisplayDataJson);
            var root = doc.RootElement;
            if (!root.TryGetProperty("Contract", out var c)) return null;

            var service = root.TryGetProperty("Service", out var s) ? s.GetString() ?? "Service" : "Service";
            var contract = c.GetString() ?? "Contract";
            var binding = root.TryGetProperty("Binding", out var b) ? b.GetString() ?? "basicHttpBinding" : "basicHttpBinding";
            var address = root.TryGetProperty("Address", out var a) ? a.GetString() ?? string.Empty : string.Empty;
            var file = fact.Location.FilePath ?? "web.config";

            return new ParsedEndpoint(service, contract, binding, address, file);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ParsedDataContract? ParseDataContract(Fact fact)
    {
        if (string.IsNullOrWhiteSpace(fact.DisplayDataJson) || !fact.DisplayDataJson.Contains("\"DataContract\"", StringComparison.OrdinalIgnoreCase) && !fact.NaturalKey.Contains(":DataContract:", StringComparison.OrdinalIgnoreCase))
        {
            // check if fact is an extracted DataContract
            if (fact.ExtractionMethod != "WebServicesExtractor") return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(fact.DisplayDataJson ?? "{}");
            var root = doc.RootElement;
            var name = root.TryGetProperty("Name", out var n) ? n.GetString() ?? fact.Name : fact.Name;
            var ns = root.TryGetProperty("Namespace", out var nsEl) ? nsEl.GetString() ?? string.Empty : string.Empty;
            var path = root.TryGetProperty("RelativePath", out var p) ? p.GetString() ?? fact.Location.FilePath ?? string.Empty : fact.Location.FilePath ?? string.Empty;
            var line = root.TryGetProperty("LineNumber", out var ln) ? ln.GetInt32() : fact.Location.LineNumber ?? 0;

            return new ParsedDataContract(name, ns, path, line);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record ParsedService(string Name, string Protocol, string NamespaceOrRoute, string RelativePath, int LineNumber);
    private sealed record ParsedOperation(string ServiceName, string OperationName, string VerbOrMessage, string ReturnType, IReadOnlyList<string> Parameters, string RelativePath);
    private sealed record ParsedEndpoint(string Service, string Contract, string Binding, string Address, string ConfigFile);
    private sealed record ParsedDataContract(string Name, string Namespace, string RelativePath, int LineNumber);
}
