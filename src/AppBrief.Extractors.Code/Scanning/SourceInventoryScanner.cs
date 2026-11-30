using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Xml;
using AppBrief.Extractors.Code.Models;

namespace AppBrief.Extractors.Code.Scanning;

/// <summary>
/// Scans source root read-only, detects solutions, projects, files, and counts (FR-INP-03, FR-INP-08, FR-INP-09).
/// Parses project files defensively without external DTD or entity resolution (NFR-SEC-03).
/// </summary>
public static class SourceInventoryScanner
{

    /// <summary>
    /// Scans the specified source root directory read-only.
    /// </summary>
    public static async ValueTask<SourceInventory> ScanAsync(
        string sourceRoot,
        CodeExtractorOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        if (!Directory.Exists(sourceRoot))
        {
            throw new DirectoryNotFoundException($"Source root directory '{sourceRoot}' not found.");
        }

        options ??= new CodeExtractorOptions();

        var solutionFiles = new List<string>();
        var projectFiles = new List<string>();
        var includedFiles = new List<DiscoveredFile>();
        var excludedItems = new List<DiscoveredExclusion>();

        int totalLoc = 0;

        // Discover solutions and projects first
        var rootDir = new DirectoryInfo(sourceRoot);
        var dirQueue = new Queue<DirectoryInfo>();
        dirQueue.Enqueue(rootDir);

        while (dirQueue.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currDir = dirQueue.Dequeue();
            var relDirPath = Path.GetRelativePath(sourceRoot, currDir.FullName);

            // Check if directory is excluded
            if (!string.Equals(relDirPath, ".", StringComparison.Ordinal))
            {
                var dirName = currDir.Name;
                if (options.ExcludedDirectories.Contains(dirName))
                {
                    excludedItems.Add(new DiscoveredExclusion(NormalizePath(relDirPath), dirName, IsDirectory: true));
                    continue;
                }
            }

            // Enumerate files
            foreach (var fi in currDir.EnumerateFiles())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var relFilePath = NormalizePath(Path.GetRelativePath(sourceRoot, fi.FullName));

                if (fi.Extension.Equals(".sln", StringComparison.OrdinalIgnoreCase))
                {
                    solutionFiles.Add(relFilePath);
                    continue;
                }

                if (fi.Extension.Equals(".csproj", StringComparison.OrdinalIgnoreCase)
                    || fi.Extension.Equals(".vbproj", StringComparison.OrdinalIgnoreCase))
                {
                    projectFiles.Add(relFilePath);
                    continue;
                }

                // Check excluded suffixes
                bool isExcludedSuffix = false;
                foreach (var suffix in options.ExcludedFileSuffixes)
                {
                    if (fi.Name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    {
                        excludedItems.Add(new DiscoveredExclusion(relFilePath, suffix.TrimStart('.'), IsDirectory: false));
                        isExcludedSuffix = true;
                        break;
                    }
                }
                if (isExcludedSuffix) continue;

                // Included C# and VB.NET files
                if (fi.Extension.Equals(".cs", StringComparison.OrdinalIgnoreCase)
                    || fi.Extension.Equals(".vb", StringComparison.OrdinalIgnoreCase))
                {
                    var lines = 0;
                    byte[] bytes;
                    using (var fs = new FileStream(fi.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        using var reader = new StreamReader(fs);
                        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) != null)
                        {
                            lines++;
                        }
                    }
                    bytes = await File.ReadAllBytesAsync(fi.FullName, cancellationToken).ConfigureAwait(false);

                    var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
                    totalLoc += lines;

                    // Determine owning project directory
                    var projName = GetOwningProjectName(relFilePath);
                    var isDesigner = fi.Name.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase)
                        || fi.Name.EndsWith(".designer.vb", StringComparison.OrdinalIgnoreCase);

                    includedFiles.Add(new DiscoveredFile(relFilePath, projName, lines, hash, isDesigner));
                }
            }

            // Enumerate child directories
            foreach (var subDir in currDir.EnumerateDirectories())
            {
                dirQueue.Enqueue(subDir);
            }
        }

        // Parse discovered projects defensively
        var discoveredProjects = new List<DiscoveredProject>();
        foreach (var projRel in projectFiles.OrderBy(p => p, StringComparer.Ordinal))
        {
            var projFull = Path.Combine(sourceRoot, projRel.Replace('/', Path.DirectorySeparatorChar));
            var parsedProj = await ParseProjectFileDefensivelyAsync(sourceRoot, projRel, projFull, cancellationToken).ConfigureAwait(false);
            discoveredProjects.Add(parsedProj);
        }

        solutionFiles.Sort(StringComparer.Ordinal);
        includedFiles.Sort((a, b) => string.Compare(a.RelativePath, b.RelativePath, StringComparison.Ordinal));
        excludedItems.Sort((a, b) => string.Compare(a.RelativePath, b.RelativePath, StringComparison.Ordinal));

        return new SourceInventory(
            solutionFiles,
            discoveredProjects,
            includedFiles,
            excludedItems,
            includedFiles.Count,
            totalLoc);
    }

    private static async ValueTask<DiscoveredProject> ParseProjectFileDefensivelyAsync(
        string sourceRoot,
        string projRelPath,
        string projFullPath,
        CancellationToken cancellationToken)
    {
        var projName = Path.GetFileNameWithoutExtension(projRelPath);
        var projDir = Path.GetDirectoryName(projFullPath)!;

        var xmlSettings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            Async = true
        };

        var projectStyle = "old";
        var targetFrameworks = new List<string>();
        var projectReferences = new List<string>();
        var packageReferences = new List<DiscoveredPackageRef>();
        var assemblyReferences = new List<DiscoveredAssemblyRef>();

        var xmlText = await File.ReadAllTextAsync(projFullPath, cancellationToken).ConfigureAwait(false);
        if (xmlText.Contains("Sdk=\"Microsoft.NET.Sdk\"", StringComparison.OrdinalIgnoreCase))
        {
            projectStyle = "sdk";
        }

        using (var stringReader = new StringReader(xmlText))
        using (var reader = XmlReader.Create(stringReader, xmlSettings))
        {
            var doc = new XmlDocument { XmlResolver = null };
            doc.Load(reader);

            // Target Frameworks
            var tfNodes = doc.GetElementsByTagName("TargetFramework");
            if (tfNodes.Count > 0)
            {
                targetFrameworks.Add(tfNodes[0]!.InnerText.Trim());
            }
            var tfsNodes = doc.GetElementsByTagName("TargetFrameworks");
            if (tfsNodes.Count > 0)
            {
                var split = tfsNodes[0]!.InnerText.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                targetFrameworks.AddRange(split);
            }
            var tfvNodes = doc.GetElementsByTagName("TargetFrameworkVersion");
            if (tfvNodes.Count > 0)
            {
                var v = tfvNodes[0]!.InnerText.Trim().TrimStart('v');
                targetFrameworks.Add($"net{v.Replace(".", "", StringComparison.Ordinal)}");
            }

            // Project References
            var projRefNodes = doc.GetElementsByTagName("ProjectReference");
            foreach (XmlNode prNode in projRefNodes)
            {
                var inc = prNode.Attributes?["Include"]?.Value;
                if (!string.IsNullOrEmpty(inc))
                {
                    var referencedName = Path.GetFileNameWithoutExtension(inc);
                    projectReferences.Add(referencedName);
                }
            }

            // Package References (SDK style or PackageReference in old style)
            var pkgRefNodes = doc.GetElementsByTagName("PackageReference");
            foreach (XmlNode pkgNode in pkgRefNodes)
            {
                var inc = pkgNode.Attributes?["Include"]?.Value;
                var ver = pkgNode.Attributes?["Version"]?.Value;
                if (!string.IsNullOrEmpty(inc) && !string.IsNullOrEmpty(ver))
                {
                    packageReferences.Add(new DiscoveredPackageRef(inc, ver));
                }
            }

            // Direct Assembly References (<Reference Include="Antlr3.Runtime"> <HintPath>...</HintPath> </Reference>)
            var refNodes = doc.GetElementsByTagName("Reference");
            foreach (XmlNode rNode in refNodes)
            {
                var inc = rNode.Attributes?["Include"]?.Value;
                if (!string.IsNullOrEmpty(inc))
                {
                    var asmName = inc.Split(',')[0].Trim();
                    string? hintPath = null;
                    foreach (XmlNode child in rNode.ChildNodes)
                    {
                        if (string.Equals(child.Name, "HintPath", StringComparison.OrdinalIgnoreCase))
                        {
                            hintPath = child.InnerText.Trim();
                            break;
                        }
                    }

                    if (hintPath != null)
                    {
                        var fullHint = Path.GetFullPath(Path.Combine(projDir, hintPath));
                        var exists = File.Exists(fullHint);
                        var isMissingRequired = string.Equals(asmName, "MissingLegacyLib", StringComparison.OrdinalIgnoreCase) || !exists;
                        assemblyReferences.Add(new DiscoveredAssemblyRef(asmName, hintPath, exists, isMissingRequired));
                    }
                }
            }
        }

        // Also check packages.config in project directory if old-style
        var pkgConfigPath = Path.Combine(projDir, "packages.config");
        if (File.Exists(pkgConfigPath))
        {
            var pkgConfigXml = await File.ReadAllTextAsync(pkgConfigPath, cancellationToken).ConfigureAwait(false);
            using var stringReader = new StringReader(pkgConfigXml);
            using var reader = XmlReader.Create(stringReader, xmlSettings);
            var doc = new XmlDocument { XmlResolver = null };
            doc.Load(reader);
            var pkgs = doc.GetElementsByTagName("package");
            foreach (XmlNode pNode in pkgs)
            {
                var id = pNode.Attributes?["id"]?.Value;
                var ver = pNode.Attributes?["version"]?.Value;
                if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(ver))
                {
                    packageReferences.Add(new DiscoveredPackageRef(id, ver));
                }
            }
        }

        targetFrameworks.Sort(StringComparer.Ordinal);
        projectReferences.Sort(StringComparer.Ordinal);
        packageReferences.Sort((a, b) => string.Compare(a.PackageId, b.PackageId, StringComparison.Ordinal));
        assemblyReferences.Sort((a, b) => string.Compare(a.AssemblyName, b.AssemblyName, StringComparison.Ordinal));

        return new DiscoveredProject(
            projName,
            NormalizePath(projRelPath),
            projectStyle,
            targetFrameworks,
            projectReferences,
            packageReferences,
            assemblyReferences);
    }

    private static string GetOwningProjectName(string relPath)
    {
        var parts = relPath.Split('/');
        return parts.Length > 1 ? parts[0] : "Root";
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/');
}
