using System.Globalization;
using AppBrief.Contracts.Facts;
using AppBrief.Core.Security;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Stages;

/// <summary>
/// Builds data-driven HLD (D04) sections directly from Fact Store facts:
/// module list by namespace/folder, roles/permissions summary, and actors table.
/// </summary>
public static class HldDeterministicSectionsBuilder
{
    private const string MissingText = "Not found in analysed inputs.";
    private static readonly string[] ModuleHeaders = ["Module / Namespace", "Folder", "Items", "Sample source"];
    private static readonly string[] RolePermissionHeaders = ["Role / Permission / Service", "Kind", "Location", "Fact ID"];
    private static readonly string[] ActorHeaders = ["Actor", "Kind", "Source", "Fact ID"];

    /// <summary>Builds the three deterministic HLD sections from the supplied facts.</summary>
    public static IReadOnlyList<DocumentSection> Build(IReadOnlyList<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return new[]
        {
            BuildModulesSection(facts),
            BuildRolesPermissionsSection(facts),
            BuildActorsSection(facts)
        };
    }

    private static DocumentSection BuildModulesSection(IReadOnlyList<Fact> facts)
    {
        var items = facts
            .Where(f => f.Type is EntityType.Module or EntityType.Type or EntityType.Project)
            .ToArray();

        var elements = new List<DocumentElement>();
        var factIds = items.Select(i => i.Id.Value).Distinct(StringComparer.Ordinal).ToArray();

        if (items.Length == 0)
        {
            elements.Add(new ClassifiedParagraphElement(MissingText, "Unknown"));
            return new DocumentSection("Modules by namespace and folder", elements, factIds);
        }

        var grouped = items
            .GroupBy(f => (Namespace: ExtractNamespace(f), Folder: ExtractFolder(f)))
            .OrderBy(g => g.Key.Namespace, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g.Key.Folder, StringComparer.OrdinalIgnoreCase)
            .Take(100)
            .Select(g => new TableRow(new[]
            {
                new TableCell(SecretMasker.Mask(g.Key.Namespace)),
                new TableCell(SecretMasker.Mask(g.Key.Folder)),
                new TableCell(g.Count().ToString(CultureInfo.InvariantCulture)),
                new TableCell(FormatLocation(g.First()))
            }))
            .ToArray();

        elements.Add(new TableElement(
            ModuleHeaders,
            grouped,
            "Modules by namespace and folder",
            DocumentElementConfidence.Confirmed));

        return new DocumentSection("Modules by namespace and folder", elements, factIds);
    }

    private static DocumentSection BuildRolesPermissionsSection(IReadOnlyList<Fact> facts)
    {
        var matches = facts
            .Where(f => f.Type == EntityType.Role
                || ((f.Type is EntityType.Type or EntityType.Member or EntityType.Page or EntityType.Rule)
                    && (f.Name.Contains("Role", StringComparison.OrdinalIgnoreCase)
                        || f.Name.Contains("Permission", StringComparison.OrdinalIgnoreCase)
                        || f.Name.Contains("Authorization", StringComparison.OrdinalIgnoreCase)
                        || f.Name.Contains("Authorize", StringComparison.OrdinalIgnoreCase)
                        || f.NaturalKey.Contains("PagePermission", StringComparison.OrdinalIgnoreCase))))
            .OrderBy(f => f.Type)
            .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .Take(100)
            .ToArray();

        var elements = new List<DocumentElement>();
        var factIds = matches.Select(m => m.Id.Value).Distinct(StringComparer.Ordinal).ToArray();

        if (matches.Length == 0)
        {
            elements.Add(new ClassifiedParagraphElement(MissingText, "Unknown"));
            return new DocumentSection("Roles and permissions summary", elements, factIds);
        }

        var rows = matches
            .Select(m => new TableRow(new[]
            {
                new TableCell(SecretMasker.Mask(m.Name)),
                new TableCell(m.Type.ToString()),
                new TableCell(FormatLocation(m)),
                new TableCell(m.Id.Value)
            }))
            .ToArray();

        elements.Add(new TableElement(
            RolePermissionHeaders,
            rows,
            "Roles and permissions summary",
            DocumentElementConfidence.Confirmed));

        return new DocumentSection("Roles and permissions summary", elements, factIds);
    }

    private static DocumentSection BuildActorsSection(IReadOnlyList<Fact> facts)
    {
        var roles = facts
            .Where(f => f.Type == EntityType.Role)
            .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var elements = new List<DocumentElement>();
        var factIds = roles.Select(r => r.Id.Value).Distinct(StringComparer.Ordinal).ToArray();

        if (roles.Length == 0)
        {
            elements.Add(new ClassifiedParagraphElement(MissingText, "Unknown"));
            return new DocumentSection("Actors", elements, factIds);
        }

        var rows = roles
            .GroupBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Take(50)
            .Select(g =>
            {
                var first = g.First();
                return new TableRow(new[]
                {
                    new TableCell(SecretMasker.Mask(first.Name)),
                    new TableCell("Role / Actor"),
                    new TableCell(FormatLocation(first)),
                    new TableCell(first.Id.Value)
                });
            })
            .ToArray();

        elements.Add(new TableElement(
            ActorHeaders,
            rows,
            "System actors",
            DocumentElementConfidence.Confirmed));

        return new DocumentSection("Actors", elements, factIds);
    }

    private static string ExtractNamespace(Fact fact)
    {
        var key = fact.NaturalKey;
        var lastDot = key.LastIndexOf('.');
        if (lastDot > 0)
        {
            return key[..lastDot];
        }
        return fact.Name;
    }

    private static string ExtractFolder(Fact fact)
    {
        var path = fact.Location.FilePath;
        if (string.IsNullOrWhiteSpace(path))
        {
            return "Not recorded";
        }
        var normalized = path.Replace('\\', '/');
        var lastSlash = normalized.LastIndexOf('/');
        return lastSlash > 0 ? normalized[..lastSlash] : ".";
    }

    private static string FormatLocation(Fact fact)
    {
        if (!string.IsNullOrWhiteSpace(fact.Location.FilePath))
        {
            return fact.Location.LineNumber is int ln and > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0}:{1}", fact.Location.FilePath, ln)
                : fact.Location.FilePath;
        }
        return fact.Location.DatabaseObject ?? fact.Location.DocumentLocation ?? "Not recorded";
    }
}
