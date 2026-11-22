using AppBrief.Contracts.Pipeline;
using AppBrief.Pipeline.Progress;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Pipeline;

[TestFixture]
public class ProgressReporterAndLogTests
{
    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2026, 11, 22, 14, 0, 0, TimeSpan.Zero);
        private long _timestamp = 1000000;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public override long GetTimestamp() => _timestamp;

        public void Advance(TimeSpan delta)
        {
            _utcNow = _utcNow.Add(delta);
            _timestamp += (long)(delta.TotalSeconds * TimestampFrequency);
        }
    }

    [Test]
    public void ProgressReporter_EtaNullInitially_ThenCalculatedAfterThroughputSamples()
    {
        var clock = new FakeTimeProvider();
        var reporter = new PipelineProgressReporter(clock);

        reporter.RegisterSteps(new[]
        {
            new PlanStep("step1", "stage1", PipelineLayer.L1FactExtraction, Array.Empty<StepId>())
        });

        // Initial snapshot: 0 completed out of 100
        reporter.ReportProgress(new RunProgressSnapshot("step1", 0, 100, "Starting"));
        var snap1 = reporter.GetCurrentSnapshot();
        Assert.That(snap1.StepStates[0].EstimatedRemaining, Is.Null, "ETA must be null without throughput samples.");

        // Advance 2 seconds and report 20 units completed (rate = 10 units/sec)
        clock.Advance(TimeSpan.FromSeconds(2));
        reporter.ReportProgress(new RunProgressSnapshot("step1", 20, 100, "Item 20"));

        var snap2 = reporter.GetCurrentSnapshot();
        Assert.That(snap2.StepStates[0].EstimatedRemaining, Is.Not.Null, "ETA must be calculated after multiple samples.");
        // 80 remaining at 10 units/sec = 8.0 seconds
        Assert.That(snap2.StepStates[0].EstimatedRemaining!.Value.TotalSeconds, Is.EqualTo(8.0).Within(0.5));
    }

    [Test]
    public void ProgressReporter_UnknownTotalUnits_ReportsIndeterminateFraction()
    {
        var reporter = new PipelineProgressReporter();

        reporter.RegisterSteps(new[]
        {
            new PlanStep("step_unknown", "stage_unknown", PipelineLayer.L0Inventory, Array.Empty<StepId>())
        });

        // 10 units done, but total is 0 or negative (unknown)
        reporter.ReportProgress(new RunProgressSnapshot("step_unknown", 10, 0, "Discovering files"));

        var snapshot = reporter.GetCurrentSnapshot();
        Assert.That(snapshot.OverallFraction, Is.Null, "Fraction must be null (indeterminate) when total is unknown (FR-PRG-01).");
        Assert.That(snapshot.TotalKnownCompletedUnits, Is.EqualTo(10));
        Assert.That(snapshot.TotalKnownUnits, Is.Null);
    }

    [Test]
    public void ProgressReporter_SnapshotCoalescing_ThrottlesRapidEvents()
    {
        var clock = new FakeTimeProvider();
        var reporter = new PipelineProgressReporter(clock);

        int emittedCount = 0;
        reporter.SnapshotEmitted += (sender, args) => emittedCount++;

        reporter.RegisterSteps(new[]
        {
            new PlanStep("s1", "st1", PipelineLayer.L1FactExtraction, Array.Empty<StepId>())
        });

        // Fire 10 rapid progress reports without advancing clock
        for (int i = 1; i <= 10; i++)
        {
            reporter.ReportProgress(new RunProgressSnapshot("s1", i, 100, $"Item {i}"));
        }

        // Only 1 snapshot should be emitted due to 100ms throttle
        Assert.That(emittedCount, Is.EqualTo(1), "Rapid events without elapsed time must be coalesced.");

        // Advance clock past 100ms
        clock.Advance(TimeSpan.FromMilliseconds(150));
        reporter.ReportProgress(new RunProgressSnapshot("s1", 11, 100, "Item 11"));

        Assert.That(emittedCount, Is.EqualTo(2), "Snapshot must be emitted once minimum interval elapsed.");
    }

    [Test]
    public async Task RunLogger_FiltersByStageAndSeverity_AndRendersPlainTextForCopy()
    {
        var tempLogsDir = Path.Combine(Path.GetTempPath(), "AppBrief_LogsTest_" + Guid.NewGuid().ToString("N"));
        try
        {
            await using var logger = new RunLogger(tempLogsDir, "test-run");

            await logger.LogAsync("StageA", LogSeverity.Debug, "Debug message from A");
            await logger.LogAsync("StageA", LogSeverity.Information, "Info message from A");
            await logger.LogAsync("StageB", LogSeverity.Warning, "Warning message from B");
            await logger.LogAsync("StageB", LogSeverity.Error, "Error message from B");

            // Filter by stage
            var stageAEntries = await logger.QueryEntriesAsync(stageFilter: "StageA");
            Assert.That(stageAEntries.Count, Is.EqualTo(2));
            Assert.That(stageAEntries.All(e => e.Stage == "StageA"), Is.True);

            // Filter by minimum severity Warning
            var warningPlusEntries = await logger.QueryEntriesAsync(minimumSeverity: LogSeverity.Warning);
            Assert.That(warningPlusEntries.Count, Is.EqualTo(2));
            Assert.That(warningPlusEntries.All(e => e.Severity >= LogSeverity.Warning), Is.True);

            // Render plain text
            var plainText = await logger.RenderPlainTextAsync(minimumSeverity: LogSeverity.Warning);
            Assert.That(plainText, Does.Contain("[Warning] [StageB] Warning message from B"));
            Assert.That(plainText, Does.Contain("[Error] [StageB] Error message from B"));
            Assert.That(plainText, Does.Not.Contain("Debug message"));
        }
        finally
        {
            if (Directory.Exists(tempLogsDir))
            {
                try { Directory.Delete(tempLogsDir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }

    [Test]
    public async Task RunLogger_SecretMasking_PlantedSecretsNeverAppearInLogFile_FR_SEC_05()
    {
        var tempLogsDir = Path.Combine(Path.GetTempPath(), "AppBrief_SecretLogTest_" + Guid.NewGuid().ToString("N"));
        try
        {
            string logFilePath;
            await using (var logger = new RunLogger(tempLogsDir, "secret-run"))
            {
                logFilePath = logger.LogFilePath;

                await logger.LogAsync("ExtractionStage", LogSeverity.Information, "Connecting with password=SuperSecretPassword123!; to database");
                await logger.LogAsync("ExtractionStage", LogSeverity.Warning, "{\"apiKey\": \"secret-api-token-xyz\"}");
                await logger.LogAsync("SecurityStage", LogSeverity.Error, "Bearer token: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9");
            }

            var rawFileText = await File.ReadAllTextAsync(logFilePath);

            // Assert secrets are masked
            Assert.That(rawFileText, Does.Not.Contain("SuperSecretPassword123!"));
            Assert.That(rawFileText, Does.Not.Contain("secret-api-token-xyz"));
            Assert.That(rawFileText, Does.Not.Contain("eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9"));
            Assert.That(rawFileText, Does.Contain("***MASKED***"));

            // Read log file back from disk
            var loadedEntries = await RunLogger.ReadLogFileAsync(logFilePath);
            Assert.That(loadedEntries.Count, Is.EqualTo(3));
            Assert.That(loadedEntries[0].Message, Does.Contain("password=***MASKED***;"));
            Assert.That(loadedEntries[1].Message, Does.Contain("\"apiKey\": \"***MASKED***\""));
        }
        finally
        {
            if (Directory.Exists(tempLogsDir))
            {
                try { Directory.Delete(tempLogsDir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }
}
