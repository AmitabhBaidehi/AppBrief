using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace AppBrief.Documents.Exporters;

/// <summary>
/// Packages exported documents into a single ZIP archive organised by format folder with an index file (FR-EXP-02).
/// </summary>
public static class ZipPackExporter
{
    public static void CreatePack(IEnumerable<string> filePaths, string zipOutputPath, string projectName)
    {
        ArgumentNullException.ThrowIfNull(filePaths);
        ArgumentException.ThrowIfNullOrWhiteSpace(zipOutputPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);

        var files = filePaths
            .Where(File.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var directory = Path.GetDirectoryName(zipOutputPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var indexBuilder = new StringBuilder();
        indexBuilder.AppendLine(CultureInfo.InvariantCulture, $"# {projectName} — Documentation Pack");
        indexBuilder.AppendLine();
        indexBuilder.AppendLine("| Format | File |");
        indexBuilder.AppendLine("|---|---|");

        var temporaryPath = zipOutputPath + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            using (var archive = ZipFile.Open(temporaryPath, ZipArchiveMode.Create))
            {
                foreach (var file in files)
                {
                    var ext = Path.GetExtension(file).TrimStart('.').ToUpperInvariant();
                    var folder = string.IsNullOrWhiteSpace(ext) ? "OTHER" : ext;
                    var fileName = Path.GetFileName(file);
                    var entryPath = $"{folder}/{fileName}";

                    archive.CreateEntryFromFile(file, entryPath, CompressionLevel.Optimal);
                    indexBuilder.AppendLine(CultureInfo.InvariantCulture, $"| {folder} | `{entryPath}` |");
                }

                var indexEntry = archive.CreateEntry("index.md", CompressionLevel.Optimal);
                using var entryStream = indexEntry.Open();
                using var writer = new StreamWriter(entryStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                writer.Write(indexBuilder.ToString());
            }

            File.Move(temporaryPath, zipOutputPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
