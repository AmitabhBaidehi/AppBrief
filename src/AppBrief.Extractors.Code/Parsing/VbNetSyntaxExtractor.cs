using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AppBrief.Extractors.Code.Models;

namespace AppBrief.Extractors.Code.Parsing;

/// <summary>
/// Deterministic VB.NET source extractor supporting namespaces, modules, classes, structures, interfaces,
/// inheritance, interface implementations, and Sub/Function/Property members (FR-COD-19).
/// </summary>
public static partial class VbNetSyntaxExtractor
{
    private static readonly string[] LineSeparators = { "\r\n", "\n" };

    public static FileExtractionResult ExtractFile(
        string filePath,
        string relativeFilePath,
        string owningProject,
        string sourceText,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sourceText);
        cancellationToken.ThrowIfCancellationRequested();

        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sourceText)));
        var lines = sourceText.Split(LineSeparators, StringSplitOptions.None);

        var types = new List<DiscoveredType>();
        var currentNamespace = string.Empty;
        MutableVbType? currentType = null;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var raw = lines[i].Trim();
            if (raw.Length == 0 || raw.StartsWith('\'')) continue;
            var lineNo = i + 1;

            var nsMatch = NamespaceRegex().Match(raw);
            if (nsMatch.Success)
            {
                currentNamespace = nsMatch.Groups[1].Value;
                continue;
            }
            if (raw.Equals("End Namespace", StringComparison.OrdinalIgnoreCase))
            {
                currentNamespace = string.Empty;
                continue;
            }

            var typeMatch = TypeRegex().Match(raw);
            if (typeMatch.Success)
            {
                if (currentType is not null)
                {
                    types.Add(currentType.ToImmutable());
                }

                var modifiers = typeMatch.Groups[1].Value.Trim();
                var kindWord = typeMatch.Groups[2].Value.ToUpperInvariant() switch
                {
                    "STRUCTURE" => "struct",
                    "MODULE" => "class",
                    "INTERFACE" => "interface",
                    "ENUM" => "enum",
                    _ => "class"
                };
                var name = typeMatch.Groups[3].Value;
                var fqn = string.IsNullOrEmpty(currentNamespace) ? name : $"{currentNamespace}.{name}";
                currentType = new MutableVbType(fqn, name, currentNamespace, kindWord, modifiers, relativeFilePath, lineNo,
                    modifiers.Contains("Partial", StringComparison.OrdinalIgnoreCase));
                continue;
            }

            if (currentType is not null && EndTypeRegex().IsMatch(raw))
            {
                types.Add(currentType.ToImmutable());
                currentType = null;
                continue;
            }

            if (currentType is null) continue;

            var inheritsMatch = InheritsRegex().Match(raw);
            if (inheritsMatch.Success)
            {
                currentType.BaseTypes.Add(inheritsMatch.Groups[1].Value.Trim());
                continue;
            }

            var implMatch = ImplementsRegex().Match(raw);
            if (implMatch.Success)
            {
                foreach (var iface in implMatch.Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    currentType.Interfaces.Add(iface.Trim());
                }
                continue;
            }

            var memberMatch = MemberRegex().Match(raw);
            if (memberMatch.Success)
            {
                var mods = memberMatch.Groups[1].Value.Trim();
                var mKind = memberMatch.Groups[2].Value.Equals("Property", StringComparison.OrdinalIgnoreCase) ? "property" : "method";
                var mName = memberMatch.Groups[3].Value;
                var retMatch = ReturnAsRegex().Match(raw);
                var retType = retMatch.Success ? retMatch.Groups[1].Value.Trim() : (memberMatch.Groups[2].Value.Equals("Sub", StringComparison.OrdinalIgnoreCase) ? "Void" : "Object");
                currentType.Members.Add(new DiscoveredMember(mName, mKind, mods, retType, lineNo, Array.Empty<DiscoveredAttributeInfo>(), raw));
            }
        }

        if (currentType is not null)
        {
            types.Add(currentType.ToImmutable());
        }

        return new FileExtractionResult(
            relativeFilePath,
            owningProject,
            hash,
            types,
            Array.Empty<DiscoveredReflectionPattern>(),
            HasSyntaxErrors: false,
            Array.Empty<string>());
    }

    private sealed class MutableVbType(
        string fqn,
        string name,
        string ns,
        string kind,
        string modifiers,
        string relPath,
        int lineNumber,
        bool isPartial)
    {
        public List<string> BaseTypes { get; } = new();
        public List<string> Interfaces { get; } = new();
        public List<DiscoveredMember> Members { get; } = new();

        public DiscoveredType ToImmutable() => new(
            fqn, name, ns, kind, modifiers, relPath, lineNumber, isPartial, false, null,
            BaseTypes, Interfaces, Array.Empty<DiscoveredAttributeInfo>(), Members);
    }

    [GeneratedRegex(@"^Namespace\s+([A-Za-z_][A-Za-z0-9_\.]*)", RegexOptions.IgnoreCase)]
    private static partial Regex NamespaceRegex();

    [GeneratedRegex(@"^((?:(?:Public|Private|Friend|Protected|MustInherit|NotInheritable|Partial|Static)\s+)*)(Class|Module|Structure|Interface|Enum)\s+([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.IgnoreCase)]
    private static partial Regex TypeRegex();

    [GeneratedRegex(@"^End\s+(?:Class|Module|Structure|Interface|Enum)\b", RegexOptions.IgnoreCase)]
    private static partial Regex EndTypeRegex();

    [GeneratedRegex(@"^Inherits\s+(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex InheritsRegex();

    [GeneratedRegex(@"^Implements\s+(.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex ImplementsRegex();

    [GeneratedRegex(@"^((?:(?:Public|Private|Friend|Protected|Shared|Overrides|Overridable|MustOverride|Async|ReadOnly|WriteOnly)\s+)*)(Sub|Function|Property)\s+([A-Za-z_][A-Za-z0-9_]*)", RegexOptions.IgnoreCase)]
    private static partial Regex MemberRegex();

    [GeneratedRegex(@"\)\s+As\s+([^\r\n]+)$", RegexOptions.IgnoreCase)]
    private static partial Regex ReturnAsRegex();
}
