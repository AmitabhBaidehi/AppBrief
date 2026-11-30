using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using AppBrief.App.Run;
using AppBrief.App.Services;
using AppBrief.App.ViewModels;
using AppBrief.Core.Workspace;
using AppBrief.Contracts.Pipeline;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Validation;
using AppBrief.Extractors.Database.Connection;
using Microsoft.Data.SqlClient;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
[Category("Integration")]
public sealed class Gate1CombinedRunIntegrationTests
{
    private static readonly int[] ExpectedDocumentNumbers = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16];

    [Test]
    public async Task CombinedCodeAndDatabaseRun_WritesDocumentsAndErdsWithoutSourceMutation()
    {
        var repoRoot = FindRepositoryRoot();
        var sourceRoot = Path.Combine(repoRoot, "tests", "fixtures", "golden-webforms");
        var server = Environment.GetEnvironmentVariable("APPBRIEF_TEST_SQLSERVER");
        if (string.IsNullOrWhiteSpace(server)) server = "(localdb)\\MSSQLLocalDB";

        var databaseName = "AppBrief_Gate1_" + Guid.NewGuid().ToString("N")[..10];
        var workspaceRoot = Path.Combine(Path.GetTempPath(), "AppBrief_Gate1_" + Guid.NewGuid().ToString("N"));
        var workspaceService = new WorkspaceService();
        var sourceSnapshot = await ComputeDirectorySnapshotAsync(sourceRoot).ConfigureAwait(false);
        bool databaseCreated = false;
        PipelineRunHost? host = null;
        LiveRunViewModel? live = null;

        try
        {
            await CreateDatabaseAsync(server, databaseName).ConfigureAwait(false);
            databaseCreated = true;
            var schemaPath = Path.Combine(repoRoot, "tests", "fixtures", "db500", "schema.sql");
            ApplyDb500Schema(server, databaseName, schemaPath);

            var options = new SqlConnectionOptions(
                server,
                databaseName,
                SqlAuthMode.Windows,
                trustServerCertificate: true,
                connectTimeoutSeconds: 15,
                commandTimeoutSeconds: 30);
            var databaseSnapshot = await ComputeDatabaseSnapshotAsync(options).ConfigureAwait(false);

            var workspace = workspaceService.CreateWorkspace(workspaceRoot, "Gate1Combined", null, [sourceRoot]);
            host = new PipelineRunHost(workspaceService, new DiagramArtifactService());
            live = new LiveRunViewModel(host, new RecordingDispatcher(), new FakeConfirmation(), TimeProvider.System);
            host.AttachArtifactSink(live);

            var request = new RunRequest(workspaceRoot, "Gate1Combined", sourceRoot, options, databaseName);
            var plan = host.CreatePlan(request);
            Assert.That(plan.Steps.Any(step => step.Id.Value == "code.inventory"), Is.True);
            Assert.That(plan.Steps.Any(step => step.Id.Value == "db.catalog"), Is.True);
            Assert.That(plan.Steps.Any(step => step.Id.Value.Contains("ai", StringComparison.OrdinalIgnoreCase)), Is.False,
                "Phase 1 run plan must not contain an AI step.");

            await live.StartAsync(request).ConfigureAwait(false);

            Assert.That(live.Stages.All(stage => stage.Status is StepStatus.Done or StepStatus.Warning), Is.True,
                string.Join(" | ", live.Stages.Select(stage => $"{stage.Name}={stage.StatusLabel}: {stage.Detail}")));
            var outcome = host.LastDocumentOutcome;
            Assert.That(outcome, Is.Not.Null);
            Assert.That(outcome!.Produced.Select(document => document.DocumentNumber), Is.EquivalentTo(ExpectedDocumentNumbers));
            Assert.That(outcome.Failed, Is.Empty, string.Join(" | ", outcome.Failed.Select(failure => $"{failure.DocumentNumber}: {failure.Cause}")));
            Assert.That(outcome.Skipped, Is.Empty);

            var outputDirectory = Path.Combine(workspace.OutputsDirectory, DocumentWritingStage.RevisionFolder);
            var outputs = Directory.GetFiles(outputDirectory, "*", SearchOption.TopDirectoryOnly);
            Assert.That(outputs.Count(path => path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)), Is.EqualTo(16));
            Assert.That(outputs.Count(path => path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)), Is.EqualTo(16));
            Assert.That(outputs.Count(path => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase)), Is.EqualTo(16));

            foreach (var docxPath in outputs.Where(path => path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase)))
            {
                await using var docx = File.OpenRead(docxPath);
                var validation = DocxValidator.Validate(docx);
                Assert.That(validation.SchemaErrorCount, Is.Zero, string.Join("; ", validation.SchemaErrors));
            }

            var databaseDocument = outcome.Produced.Single(document => document.DocumentNumber == 2);
            var databaseDocx = databaseDocument.Paths.Single(path => path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase));
            var databaseMarkdown = databaseDocument.Paths.Single(path => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase));
            var markdownText = await File.ReadAllTextAsync(databaseMarkdown).ConfigureAwait(false);
            await using (var docxStream = new FileStream(databaseDocx, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan))
            using (var archive = new ZipArchive(docxStream, ZipArchiveMode.Read))
            {
                var entryNames = archive.Entries.Select(entry => entry.FullName).ToArray();
                Assert.That(archive.Entries.Any(entry => entry.FullName.StartsWith("media/", StringComparison.OrdinalIgnoreCase) || entry.FullName.StartsWith("word/media/", StringComparison.OrdinalIgnoreCase)), Is.True,
                    "The database DOCX must embed the ERD image.");
            }

            var databasePdf = databaseDocument.Paths.Single(path => path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase));
            var pdfText = Encoding.Latin1.GetString(await File.ReadAllBytesAsync(databasePdf).ConfigureAwait(false));
            Assert.That(pdfText, Does.Contain("/XObject"), "The database PDF must embed the ERD image.");

            Assert.That(markdownText, Does.Contain("data:image/svg+xml;base64,"), "The database Markdown must embed the ERD SVG.");
            Assert.That(markdownText, Does.Not.Contain("ERD diagrams not yet available"), "The database Markdown must not report a rendered ERD as skipped.");

            Assert.That(await ComputeDirectorySnapshotAsync(sourceRoot).ConfigureAwait(false), Is.EqualTo(sourceSnapshot),
                "The source-code fixture must not be changed by the run.");
            Assert.That(await ComputeDatabaseSnapshotAsync(options).ConfigureAwait(false), Is.EqualTo(databaseSnapshot),
                "The source database schema, definitions and row counts must not be changed by the run.");
        }
        catch (SqlException exception) when (!databaseCreated)
        {
            Assert.Ignore($"SQL Server '{server}' is unavailable for the combined acceptance run: {exception.Number}.");
        }
        finally
        {
            live?.Dispose();
            host?.Dispose();
            try
            {
                if (databaseCreated)
                {
                    await DropDatabaseAsync(server, databaseName).ConfigureAwait(false);
                }
            }
            finally
            {
                if (Directory.Exists(workspaceRoot))
                {
                    try
                    {
                        Directory.Delete(workspaceRoot, recursive: true);
                    }
                    catch (IOException exception)
                    {
                        await TestContext.Out.WriteLineAsync($"Temporary SQLite workspace files will be removed when the test process exits: {exception.Message}").ConfigureAwait(false);
                    }
                }
            }
        }
    }

    private static async Task CreateDatabaseAsync(string server, string databaseName)
    {
        await using var connection = new SqlConnection(BuildMasterConnectionString(server));
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@databaseName); EXEC sys.sp_executesql @sql;";
        command.Parameters.Add("@databaseName", System.Data.SqlDbType.NVarChar, 128).Value = databaseName;
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    private static void ApplyDb500Schema(string server, string databaseName, string schemaPath)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "sqlcmd",
            RedirectStandardOutput = false,
            RedirectStandardError = false,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("-S");
        startInfo.ArgumentList.Add(server);
        startInfo.ArgumentList.Add("-d");
        startInfo.ArgumentList.Add(databaseName);
        startInfo.ArgumentList.Add("-E");
        startInfo.ArgumentList.Add("-i");
        startInfo.ArgumentList.Add(schemaPath);

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start sqlcmd for the synthetic db500 schema.");
        if (!process.WaitForExit(60_000))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("Timed out applying the db500 synthetic schema after 60 seconds.");
        }

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"sqlcmd failed to apply the db500 synthetic schema (exit code {process.ExitCode}).");
        }
    }

    private static async Task DropDatabaseAsync(string server, string databaseName)
    {
        await using var connection = new SqlConnection(BuildMasterConnectionString(server));
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "IF DB_ID(@databaseName) IS NOT NULL BEGIN DECLARE @sql nvarchar(max) = N'ALTER DATABASE ' + QUOTENAME(@databaseName) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + QUOTENAME(@databaseName); EXEC sys.sp_executesql @sql; END;";
        command.Parameters.Add("@databaseName", System.Data.SqlDbType.NVarChar, 128).Value = databaseName;
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    private static string BuildMasterConnectionString(string server) => new SqlConnectionStringBuilder
    {
        DataSource = server,
        InitialCatalog = "master",
        IntegratedSecurity = true,
        TrustServerCertificate = true,
        ConnectTimeout = 5,
        Encrypt = SqlConnectionEncryptOption.Optional
    }.ConnectionString;

    private static async Task<string> ComputeDatabaseSnapshotAsync(SqlConnectionOptions options)
    {
        await using var connection = new SqlConnection(options.BuildConnectionString());
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT o.object_id, o.type, o.name, CONVERT(varchar(30), o.modify_date, 126),
                   COALESCE(OBJECT_DEFINITION(o.object_id), N''),
                   COALESCE(SUM(CASE WHEN p.index_id IN (0, 1) THEN p.rows ELSE 0 END), 0)
            FROM sys.objects AS o
            LEFT JOIN sys.partitions AS p ON p.object_id = o.object_id
            WHERE o.is_ms_shipped = 0
            GROUP BY o.object_id, o.type, o.name, o.modify_date
            ORDER BY o.object_id;
            """;
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        var snapshot = new StringBuilder();
        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            for (var column = 0; column < reader.FieldCount; column++)
            {
                snapshot.Append(await reader.IsDBNullAsync(column).ConfigureAwait(false)
                    ? string.Empty
                    : Convert.ToString(reader.GetValue(column), System.Globalization.CultureInfo.InvariantCulture));
                snapshot.Append('\u001f');
            }

            snapshot.Append('\n');
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(snapshot.ToString())));
    }

    private static async Task<string> ComputeDirectorySnapshotAsync(string directory)
    {
        var snapshot = new StringBuilder();
        foreach (var path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.Ordinal))
        {
            snapshot.Append(Path.GetRelativePath(directory, path));
            snapshot.Append('\u001f');
            var fileBytes = await File.ReadAllBytesAsync(path).ConfigureAwait(false);
            snapshot.Append(Convert.ToHexString(SHA256.HashData(fileBytes)));
            snapshot.Append('\n');
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(snapshot.ToString())));
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Directory.Build.props"))) return directory.FullName;
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Repository root not found from the App tests directory.");
    }
}
