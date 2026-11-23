using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AppBrief.Extractors.Code.Models;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AppBrief.Extractors.Code.Parsing;

/// <summary>
/// Tolerant parser and syntax extractor for SharePoint 2016 full-trust solution projects (FR-COD-07).
/// Analyzes solution manifests, features, Elements.xml, Web Parts, receivers, jobs, and application pages.
/// </summary>
public static class SharePointExtractor
{
    public static SharePointExtractionResult Extract(
        string projectDir,
        string relativeProjectPath,
        string projectName,
        IReadOnlyList<string> projectFiles,
        CancellationToken cancellationToken = default)
    {
        SharePointPackageInfo? package = null;
        var features = new List<SharePointFeatureInfo>();
        var fields = new List<SharePointFieldInfo>();
        var contentTypes = new List<SharePointContentTypeInfo>();
        var listTemplates = new List<SharePointListTemplateInfo>();
        var listInstances = new List<SharePointListInstanceInfo>();
        var customActions = new List<SharePointCustomActionInfo>();
        var receivers = new List<SharePointReceiverInfo>();
        var timerJobs = new List<SharePointTimerJobInfo>();
        var webParts = new List<SharePointWebPartInfo>();
        var applicationPages = new List<SharePointApplicationPageInfo>();
        var unresolvedRefs = new List<string>();
        var edgeCases = new List<string>();

        // Map discovered C# classes
        var discoveredClasses = new HashSet<string>(StringComparer.Ordinal);
        var csharpFiles = projectFiles.Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var csFile in csharpFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relPath = NormalizePath(Path.GetRelativePath(projectDir, csFile));
            var fullRelPath = NormalizePath(Path.Combine(relativeProjectPath, relPath));
            var text = File.ReadAllText(csFile);
            var tree = CSharpSyntaxTree.ParseText(text, cancellationToken: cancellationToken);
            var root = tree.GetCompilationUnitRoot(cancellationToken);

            foreach (var cls in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
            {
                var ns = (cls.Parent as BaseNamespaceDeclarationSyntax)?.Name.ToString() ?? "";
                var fullName = string.IsNullOrEmpty(ns) ? cls.Identifier.Text : $"{ns}.{cls.Identifier.Text}";
                discoveredClasses.Add(fullName);

                // Check base types for Timer Jobs (SPJobDefinition)
                var baseTypes = cls.BaseList?.Types.Select(t => t.Type.ToString()).ToList() ?? new List<string>();
                if (baseTypes.Any(b => b.Contains("SPJobDefinition", StringComparison.Ordinal)))
                {
                    var line = cls.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    // Look for JobName constant
                    string jobNameConst = cls.Identifier.Text;
                    var constField = cls.Members.OfType<FieldDeclarationSyntax>()
                        .FirstOrDefault(f => f.Modifiers.Any(m => m.Text == "const") && f.Declaration.Variables.Any(v => v.Identifier.Text == "JobName"));
                    if (constField != null)
                    {
                        var initExpr = constField.Declaration.Variables.First(v => v.Identifier.Text == "JobName").Initializer?.Value;
                        if (initExpr is LiteralExpressionSyntax lit)
                        {
                            jobNameConst = lit.Token.ValueText;
                        }
                    }

                    timerJobs.Add(new SharePointTimerJobInfo(cls.Identifier.Text, fullName, jobNameConst, fullRelPath, line));
                }
            }
        }

        // 1. Package / manifest files (.package, manifest.xml)
        var packageFiles = projectFiles.Where(f => f.EndsWith(".package", StringComparison.OrdinalIgnoreCase) ||
                                                  Path.GetFileName(f).Equals("manifest.xml", StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var pkgFile in packageFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relPath = NormalizePath(Path.GetRelativePath(projectDir, pkgFile));
            var fullRelPath = NormalizePath(Path.Combine(relativeProjectPath, relPath));
            try
            {
                var doc = XDocument.Load(pkgFile, LoadOptions.SetLineInfo);
                var root = doc.Root;
                if (root != null)
                {
                    var pkgName = root.Attribute("name")?.Value ?? projectName;
                    var pkgId = root.Attribute("id")?.Value;
                    var featRefs = root.Descendants().Where(e => e.Name.LocalName == "featureReference").ToList();
                    var line = GetLineNumber(root);
                    package = new SharePointPackageInfo(pkgName, pkgId, featRefs.Count, fullRelPath, line);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                edgeCases.Add(fullRelPath);
            }
        }

        // 2. Feature files (.feature, feature.xml)
        var featureFiles = projectFiles.Where(f => f.EndsWith(".feature", StringComparison.OrdinalIgnoreCase) ||
                                                  Path.GetFileName(f).Equals("feature.xml", StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var featFile in featureFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relPath = NormalizePath(Path.GetRelativePath(projectDir, featFile));
            var fullRelPath = NormalizePath(Path.Combine(relativeProjectPath, relPath));
            try
            {
                var doc = XDocument.Load(featFile, LoadOptions.SetLineInfo);
                var root = doc.Root;
                if (root != null)
                {
                    var featId = root.Attribute("Id")?.Value ?? "";
                    var featTitle = root.Attribute("Title")?.Value ?? "";
                    var featScope = root.Attribute("Scope")?.Value ?? "Web";
                    var receiverClass = root.Attribute("ReceiverClass")?.Value;
                    var line = GetLineNumber(root);

                    var elementManifests = new List<string>();
                    foreach (var em in root.Descendants().Where(e => e.Name.LocalName == "ElementManifest"))
                    {
                        var loc = em.Attribute("Location")?.Value;
                        if (!string.IsNullOrEmpty(loc))
                        {
                            elementManifests.Add(NormalizePath(loc));
                        }
                    }

                    features.Add(new SharePointFeatureInfo(featId, featTitle, featScope, receiverClass, elementManifests, fullRelPath, line));
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                edgeCases.Add(fullRelPath);
            }
        }

        // 3. Elements.xml files & other XML manifests
        var xmlFiles = projectFiles.Where(f => f.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var xmlFile in xmlFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relPath = NormalizePath(Path.GetRelativePath(projectDir, xmlFile));
            var fullRelPath = NormalizePath(Path.Combine(relativeProjectPath, relPath));

            try
            {
                var doc = XDocument.Load(xmlFile, LoadOptions.SetLineInfo);
                var root = doc.Root;
                if (root == null) continue;

                if (root.Name.LocalName == "Elements")
                {
                    // Fields
                    foreach (var elem in root.Elements().Where(e => e.Name.LocalName == "Field"))
                    {
                        var id = elem.Attribute("ID")?.Value ?? "";
                        var name = elem.Attribute("Name")?.Value ?? "";
                        var type = elem.Attribute("Type")?.Value ?? "";
                        var group = elem.Attribute("Group")?.Value ?? "";
                        var line = GetLineNumber(elem);
                        fields.Add(new SharePointFieldInfo(id, name, type, group, fullRelPath, line));
                    }

                    // ContentTypes
                    foreach (var elem in root.Elements().Where(e => e.Name.LocalName == "ContentType"))
                    {
                        var id = elem.Attribute("ID")?.Value ?? "";
                        var name = elem.Attribute("Name")?.Value ?? "";
                        var group = elem.Attribute("Group")?.Value ?? "";
                        var fieldRefs = elem.Descendants().Where(e => e.Name.LocalName == "FieldRef").ToList();
                        var line = GetLineNumber(elem);
                        contentTypes.Add(new SharePointContentTypeInfo(id, name, group, fieldRefs.Count, fullRelPath, line));
                    }

                    // ListTemplate
                    foreach (var elem in root.Elements().Where(e => e.Name.LocalName == "ListTemplate"))
                    {
                        var name = elem.Attribute("Name")?.Value ?? "";
                        var displayName = elem.Attribute("DisplayName")?.Value ?? name;
                        _ = int.TryParse(elem.Attribute("Type")?.Value, out var type);
                        var line = GetLineNumber(elem);
                        listTemplates.Add(new SharePointListTemplateInfo(name, displayName, type, fullRelPath, line));
                    }

                    // ListInstance
                    foreach (var elem in root.Elements().Where(e => e.Name.LocalName == "ListInstance"))
                    {
                        var title = elem.Attribute("Title")?.Value ?? "";
                        var url = elem.Attribute("Url")?.Value ?? "";
                        _ = int.TryParse(elem.Attribute("TemplateType")?.Value, out var templateType);
                        var line = GetLineNumber(elem);
                        listInstances.Add(new SharePointListInstanceInfo(title, url, templateType, fullRelPath, line));
                    }

                    // CustomAction
                    foreach (var elem in root.Elements().Where(e => e.Name.LocalName == "CustomAction"))
                    {
                        var id = elem.Attribute("Id")?.Value ?? "";
                        var location = elem.Attribute("Location")?.Value ?? "";
                        var regType = elem.Attribute("RegistrationType")?.Value;
                        var regId = elem.Attribute("RegistrationId")?.Value;
                        var line = GetLineNumber(elem);
                        customActions.Add(new SharePointCustomActionInfo(id, location, regType, regId, fullRelPath, line));
                    }

                    // Receivers
                    foreach (var receiversBlock in root.Elements().Where(e => e.Name.LocalName == "Receivers"))
                    {
                        foreach (var elem in receiversBlock.Elements().Where(e => e.Name.LocalName == "Receiver"))
                        {
                            var name = elem.Element(elem.Name.Namespace + "Name")?.Value ?? "";
                            var type = elem.Element(elem.Name.Namespace + "Type")?.Value ?? "";
                            var assembly = elem.Element(elem.Name.Namespace + "Assembly")?.Value ?? "";
                            var className = elem.Element(elem.Name.Namespace + "Class")?.Value ?? "";
                            var line = GetLineNumber(elem);

                            bool isResolved = discoveredClasses.Contains(className);
                            if (!isResolved)
                            {
                                unresolvedRefs.Add(className);
                            }

                            receivers.Add(new SharePointReceiverInfo(name, type, className, assembly, isResolved, fullRelPath, line));
                        }
                    }

                    // Unknown elements edge case
                    foreach (var elem in root.Elements())
                    {
                        if (elem.Name.LocalName is not ("Field" or "ContentType" or "ListTemplate" or "ListInstance" or "CustomAction" or "Receivers" or "Module" or "Workflow"))
                        {
                            edgeCases.Add($"{fullRelPath}:{elem.Name.LocalName}");
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                edgeCases.Add(fullRelPath);
            }
        }

        // 4. WebParts (.webpart, .dwp)
        var webpartFiles = projectFiles.Where(f => f.EndsWith(".webpart", StringComparison.OrdinalIgnoreCase) ||
                                                  f.EndsWith(".dwp", StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var wpFile in webpartFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relPath = NormalizePath(Path.GetRelativePath(projectDir, wpFile));
            var fullRelPath = NormalizePath(Path.Combine(relativeProjectPath, relPath));
            var wpName = Path.GetFileNameWithoutExtension(wpFile);

            try
            {
                var doc = XDocument.Load(wpFile, LoadOptions.SetLineInfo);
                var root = doc.Root;
                string title = wpName;
                string className = "";

                if (root != null)
                {
                    var typeElem = root.Descendants().FirstOrDefault(e => e.Name.LocalName == "type");
                    var typeNameAttr = typeElem?.Attribute("name")?.Value ?? "";
                    if (!string.IsNullOrEmpty(typeNameAttr))
                    {
                        className = typeNameAttr.Split(',')[0].Trim();
                    }

                    var propTitle = root.Descendants().FirstOrDefault(e => e.Name.LocalName == "property" && e.Attribute("name")?.Value == "Title");
                    if (propTitle != null)
                    {
                        title = propTitle.Value;
                    }
                }

                int line = root != null ? GetLineNumber(root) : 1;
                webParts.Add(new SharePointWebPartInfo(wpName, title, className, fullRelPath, line));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                edgeCases.Add(fullRelPath);
            }
        }

        // 5. Layouts Application Pages (.aspx under Layouts)
        var layoutPages = projectFiles.Where(f => f.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase) &&
                                                 NormalizePath(f).Contains("/Layouts/", StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var pageFile in layoutPages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relPath = NormalizePath(Path.GetRelativePath(projectDir, pageFile));
            var fullRelPath = NormalizePath(Path.Combine(relativeProjectPath, relPath));

            // Extract Layouts URL (relative to Layouts)
            var layoutsIdx = fullRelPath.IndexOf("Layouts/", StringComparison.OrdinalIgnoreCase);
            var url = layoutsIdx >= 0 ? fullRelPath[layoutsIdx..] : relPath;

            var content = File.ReadAllText(pageFile);
            var lines = content.Split('\n');
            string pageClass = "";
            int line = 1;

            for (int i = 0; i < lines.Length; i++)
            {
                var l = lines[i];
                if (l.Contains("<%@ Page", StringComparison.OrdinalIgnoreCase))
                {
                    line = i + 1;
                    var match = Regex.Match(l, @"Inherits=""([^""]+)""");
                    if (match.Success)
                    {
                        pageClass = match.Groups[1].Value;
                    }
                    break;
                }
            }

            applicationPages.Add(new SharePointApplicationPageInfo(url, pageClass, fullRelPath, line));
        }

        return new SharePointExtractionResult(
            package,
            features,
            fields,
            contentTypes,
            listTemplates,
            listInstances,
            customActions,
            receivers,
            timerJobs,
            webParts,
            applicationPages,
            unresolvedRefs,
            edgeCases);
    }

    private static int GetLineNumber(XObject obj)
    {
        if (obj is IXmlLineInfo info && info.HasLineInfo())
        {
            return info.LineNumber;
        }
        return 1;
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/');
}
