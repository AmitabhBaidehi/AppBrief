using System.IO;
using AppBrief.Contracts.Documents;
using AppBrief.Documents.Exporters;
using AppBrief.Documents.Model;
using AppBrief.Documents.Writers;
using Microsoft.Win32;

namespace AppBrief.App.Services;

/// <summary>Exports a previewed document or generated files to a user-selected destination.</summary>
public interface IDocumentExportService
{
    /// <summary>Exports one document and returns its destination, or null when the user cancels.</summary>
    Task<string?> ExportDocumentAsync(DocumentModel document, ExportFormat format, string defaultFileName, CancellationToken cancellationToken);

    /// <summary>Packages generated files and returns the destination, or null when the user cancels.</summary>
    Task<string?> ExportPackAsync(IReadOnlyList<string> filePaths, string projectName, CancellationToken cancellationToken);
}

/// <inheritdoc />
public sealed class DocumentExportService : IDocumentExportService
{
    public async Task<string?> ExportDocumentAsync(
        DocumentModel document,
        ExportFormat format,
        string defaultFileName,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultFileName);
        cancellationToken.ThrowIfCancellationRequested();

        var (extension, filter) = format switch
        {
            ExportFormat.Docx => ("docx", "Word document (*.docx)|*.docx"),
            ExportFormat.Pdf => ("pdf", "PDF document (*.pdf)|*.pdf"),
            ExportFormat.Markdown => ("md", "Markdown document (*.md)|*.md"),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported document format.")
        };

        var destination = PickDestination("Export document", filter, Path.ChangeExtension(defaultFileName, extension));
        if (destination is null)
        {
            return null;
        }

        await Task.Run(async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var directory = Path.GetDirectoryName(destination);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var temporaryPath = destination + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                {
                    switch (format)
                    {
                        case ExportFormat.Docx:
                            DocxDocumentWriter.Write(document, stream);
                            break;
                        case ExportFormat.Pdf:
                            PdfDocumentWriter.Write(document, stream);
                            break;
                        case ExportFormat.Markdown:
                            await MarkdownDocumentWriter.WriteAsync(document, stream, cancellationToken).ConfigureAwait(false);
                            break;
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();
                File.Move(temporaryPath, destination, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }, cancellationToken).ConfigureAwait(false);

        return destination;
    }

    public async Task<string?> ExportPackAsync(
        IReadOnlyList<string> filePaths,
        string projectName,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filePaths);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        cancellationToken.ThrowIfCancellationRequested();

        var destination = PickDestination("Export ZIP pack", "ZIP archive (*.zip)|*.zip", $"{projectName}-documentation.zip");
        if (destination is null)
        {
            return null;
        }

        await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            ZipPackExporter.CreatePack(filePaths, destination, projectName);
        }, cancellationToken).ConfigureAwait(false);

        return destination;
    }

    private static string? PickDestination(string title, string filter, string fileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = filter,
            FileName = fileName,
            AddExtension = true,
            OverwritePrompt = true,
            CheckPathExists = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
