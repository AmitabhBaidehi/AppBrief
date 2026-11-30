using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AppBrief.Extractors.Code.Parsing;

public sealed record SemanticCallEdge(
    string CallerSymbol,
    string TargetSymbol,
    string RelativeFilePath,
    int LineNumber,
    bool IsSemanticallyResolved);

/// <summary>
/// Resolves method-level call graphs using a Roslyn <see cref="CSharpCompilation"/> and <see cref="SemanticModel"/>,
/// falling back gracefully to syntax names when external assemblies are missing (FR-COD-11, FR-COD-18).
/// </summary>
public static class SemanticCallGraphResolver
{
    public static IReadOnlyList<SemanticCallEdge> Resolve(
        IReadOnlyList<(string RelativePath, string SourceText)> files,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count == 0) return Array.Empty<SemanticCallEdge>();

        var trees = files
            .Select(f => CSharpSyntaxTree.ParseText(f.SourceText, path: f.RelativePath, cancellationToken: cancellationToken))
            .ToArray();

        var refs = new List<MetadataReference>
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location)
        };

        var compilation = CSharpCompilation.Create(
            "AppBriefSemanticAnalysis",
            trees,
            refs,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var edges = new List<SemanticCallEdge>();
        foreach (var tree in trees)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var model = compilation.GetSemanticModel(tree);
            var root = tree.GetRoot(cancellationToken);

            foreach (var method in root.DescendantNodes().OfType<BaseMethodDeclarationSyntax>())
            {
                var callerSym = model.GetDeclaredSymbol(method, cancellationToken);
                var callerName = callerSym?.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)
                    ?? method.ToString().Split('(')[0].Trim();

                foreach (var inv in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    var line = inv.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    var symInfo = model.GetSymbolInfo(inv, cancellationToken);
                    if (symInfo.Symbol is IMethodSymbol targetSym)
                    {
                        edges.Add(new SemanticCallEdge(
                            callerName,
                            $"{targetSym.ContainingType.Name}.{targetSym.Name}",
                            tree.FilePath,
                            line,
                            true));
                    }
                    else
                    {
                        edges.Add(new SemanticCallEdge(
                            callerName,
                            inv.Expression.ToString(),
                            tree.FilePath,
                            line,
                            false));
                    }
                }
            }
        }

        return edges
            .OrderBy(e => e.RelativeFilePath, StringComparer.Ordinal)
            .ThenBy(e => e.LineNumber)
            .ThenBy(e => e.TargetSymbol, StringComparer.Ordinal)
            .ToArray();
    }
}
