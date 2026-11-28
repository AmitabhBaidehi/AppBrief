using System.Text.RegularExpressions;
using System.Xml;
using AppBrief.Core.Security;
using AppBrief.Extractors.Code.Models;

namespace AppBrief.Extractors.Code.Parsing;

/// <summary>
/// Defensive XML reader and parser for configuration files (*.config) such as web.config and app.config (FR-COD-08, NFR-SEC-03).
/// Masks secrets automatically via SecretMasker (AT-07).
/// </summary>
public static class ConfigFileParser
{
    private static readonly Regex SecretKeyNameRegex = new(
        @"(secret|password|pwd|token|apikey|api_key|clientsecret|credential|authorization|connstr|connectionstring)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// Parses a configuration file defensively and extracts appSettings, connectionStrings, auth, handlers, and endpoints.
    /// </summary>
    public static async ValueTask<IReadOnlyList<DiscoveredConfigEntry>> ParseConfigFileAsync(
        string filePath,
        string relativeFilePath,
        string owningProject,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        if (!File.Exists(filePath))
        {
            return Array.Empty<DiscoveredConfigEntry>();
        }

        var results = new List<DiscoveredConfigEntry>();
        var xmlContent = await File.ReadAllTextAsync(filePath, cancellationToken).ConfigureAwait(false);

        var xmlSettings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            Async = true
        };

        using var stringReader = new StringReader(xmlContent);
        using var reader = XmlReader.Create(stringReader, xmlSettings);
        var doc = new XmlDocument { XmlResolver = null };
        doc.Load(reader);

        // 1. appSettings (<add key="..." value="..." />)
        var appSettings = doc.SelectNodes("//appSettings/add");
        if (appSettings != null)
        {
            foreach (XmlNode node in appSettings)
            {
                var key = node.Attributes?["key"]?.Value;
                var rawVal = node.Attributes?["value"]?.Value ?? string.Empty;
                if (!string.IsNullOrEmpty(key))
                {
                    var isSecret = IsLikelySecret(key, rawVal);
                    var val = isSecret ? "***MASKED***" : rawVal;
                    results.Add(new DiscoveredConfigEntry(
                        relativeFilePath,
                        owningProject,
                        "appSettings",
                        key,
                        val,
                        isSecret));
                }
            }
        }

        // 2. connectionStrings (<add name="..." connectionString="..." providerName="..." />)
        var connStrings = doc.SelectNodes("//connectionStrings/add");
        if (connStrings != null)
        {
            foreach (XmlNode node in connStrings)
            {
                var name = node.Attributes?["name"]?.Value;
                var rawConnStr = node.Attributes?["connectionString"]?.Value ?? string.Empty;
                if (!string.IsNullOrEmpty(name))
                {
                    var val = SecretMasker.Mask(rawConnStr);
                    results.Add(new DiscoveredConfigEntry(
                        relativeFilePath,
                        owningProject,
                        "connectionStrings",
                        name,
                        val,
                        IsSecret: true));
                }
            }
        }

        // 3. authentication & authorization (<system.web><authentication mode="..." /><authorization>...</authorization></system.web>)
        var authNode = doc.SelectSingleNode("//system.web/authentication");
        if (authNode?.Attributes?["mode"] != null)
        {
            results.Add(new DiscoveredConfigEntry(
                relativeFilePath,
                owningProject,
                "authentication",
                "mode",
                authNode.Attributes["mode"]!.Value,
                IsSecret: false));
        }

        var authzNodes = doc.SelectNodes("//system.web/authorization");
        if (authzNodes != null)
        {
            var ruleIndex = 0;
            foreach (XmlNode authzNode in authzNodes)
            {
                var locationScope = authzNode.ParentNode?.ParentNode?.Name == "location"
                    ? authzNode.ParentNode.ParentNode.Attributes?["path"]?.Value
                    : null;
                foreach (XmlNode rule in authzNode.ChildNodes)
                {
                    if (rule.NodeType != XmlNodeType.Element) continue;
                    var verb = rule.Name;
                    var roles = rule.Attributes?["roles"]?.Value;
                    var scopePrefix = string.IsNullOrWhiteSpace(locationScope) ? string.Empty : $"{locationScope}:";
                    if (!string.IsNullOrEmpty(roles))
                    {
                        var key = ruleIndex == 0 && string.IsNullOrWhiteSpace(locationScope)
                            ? $"{verb}_roles"
                            : $"{scopePrefix}{verb}_roles_{ruleIndex}";
                        ruleIndex++;
                        results.Add(new DiscoveredConfigEntry(
                            relativeFilePath,
                            owningProject,
                            "authorization",
                            key,
                            roles,
                            IsSecret: false));
                    }
                }
            }
        }

        // 4. httpModules and httpHandlers (both system.web and system.webServer)
        var handlers = doc.SelectNodes("//httpHandlers/add | //system.webServer/handlers/add");
        if (handlers != null)
        {
            foreach (XmlNode h in handlers)
            {
                var type = h.Attributes?["type"]?.Value ?? string.Empty;
                var key = h.Attributes?["name"]?.Value ?? h.Attributes?["path"]?.Value;
                if (type.Contains(',', StringComparison.Ordinal))
                {
                    var typePart = type.Split(',')[0].Trim();
                    var shortName = typePart.Split('.').Last();
                    key = shortName;
                }

                if (!string.IsNullOrEmpty(key))
                {
                    results.Add(new DiscoveredConfigEntry(
                        relativeFilePath,
                        owningProject,
                        "httpHandlers",
                        key,
                        type,
                        IsSecret: false));
                }
            }
        }

        var modules = doc.SelectNodes("//httpModules/add | //system.webServer/modules/add");
        if (modules != null)
        {
            foreach (XmlNode m in modules)
            {
                var name = m.Attributes?["name"]?.Value;
                var type = m.Attributes?["type"]?.Value ?? string.Empty;
                if (!string.IsNullOrEmpty(name))
                {
                    results.Add(new DiscoveredConfigEntry(
                        relativeFilePath,
                        owningProject,
                        "httpModules",
                        name,
                        type,
                        IsSecret: false));
                }
            }
        }

        // 5. WCF Endpoints (system.serviceModel/client/endpoint)
        var endpoints = doc.SelectNodes("//system.serviceModel/client/endpoint");
        if (endpoints != null)
        {
            foreach (XmlNode ep in endpoints)
            {
                var name = ep.Attributes?["name"]?.Value ?? ep.Attributes?["contract"]?.Value;
                var address = ep.Attributes?["address"]?.Value ?? string.Empty;
                if (!string.IsNullOrEmpty(name))
                {
                    results.Add(new DiscoveredConfigEntry(
                        relativeFilePath,
                        owningProject,
                        "system.serviceModel",
                        name,
                        address,
                        IsSecret: false));
                }
            }
        }

        return results;
    }

    private static bool IsLikelySecret(string key, string value)
    {
        if (SecretKeyNameRegex.IsMatch(key)) return true;
        if (value.StartsWith("FAKE_", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("sk-", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("ghp_", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        return false;
    }
}
