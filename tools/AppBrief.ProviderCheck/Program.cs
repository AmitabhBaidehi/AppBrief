using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Serialization;
using AppBrief.Core.Contracts;
using AppBrief.Core.Providers;

return await ProviderCheckProgram.RunAsync(args);

internal static class ProviderCheckProgram
{
    private static readonly JsonSerializerOptions OutputJsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private static readonly MockHttpScenario[] ValidMockScenario = { MockHttpScenario.ValidOutput };
    private static readonly string[] MissingOutputError = { "No provider output was available." };

    public static async Task<int> RunAsync(string[] args)
    {
        if (!TryParseArguments(args, out var options, out var parseError))
        {
            await Console.Error.WriteLineAsync(parseError).ConfigureAwait(false);
            await Console.Error.WriteLineAsync("Usage: ProviderCheck --profile <id> [--model <tag>] [--baseurl <url>] [--synthetic]").ConfigureAwait(false);
            return 2;
        }

        var profilePath = Path.Combine(AppContext.BaseDirectory, ProviderProfileCatalog.DefaultFileName);
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "fixtures", "ai", "sample-evidence-bundle.json");
        ProviderProfileCatalog catalog;
        EvidenceBundle bundle;
        try
        {
            catalog = ProviderProfileCatalog.Load(profilePath);
            bundle = ContractJsonSerializer.Deserialize<EvidenceBundle>(await File.ReadAllTextAsync(fixturePath).ConfigureAwait(false));
            var fixtureValidation = new ContractSchemaValidator().Validate(ContractSchema.EvidenceBundle, bundle);
            if (!fixtureValidation.IsValid)
            {
                await Console.Error.WriteLineAsync("The bundled synthetic evidence fixture does not satisfy its contract schema.").ConfigureAwait(false);
                return 2;
            }
        }
        catch (Exception exception) when (exception is IOException or JsonException or InvalidDataException or ArgumentException)
        {
            await Console.Error.WriteLineAsync("Provider profiles or the synthetic evidence fixture could not be loaded.").ConfigureAwait(false);
            return 2;
        }

        ProviderProfile profile;
        try
        {
            profile = catalog.Get(options.ProfileId);
            if (options.BaseUrl is not null)
            {
                profile = profile with { BaseUrl = options.BaseUrl };
            }

            if (!string.IsNullOrWhiteSpace(options.ModelTag))
            {
                profile = profile with { ModelId = options.ModelTag };
            }

            profile.Validate();
        }
        catch (Exception exception) when (exception is KeyNotFoundException or ArgumentException)
        {
            await Console.Error.WriteLineAsync(SecretSafeMessage(exception)).ConfigureAwait(false);
            return 2;
        }

        if (profile.IsCloud && !options.Synthetic)
        {
            await Console.Error.WriteLineAsync("Cloud profiles require --synthetic; no request was sent.").ConfigureAwait(false);
            return 2;
        }

        var policy = new ProjectProcessingPolicy(
            Classification: options.Synthetic ? DataClassification.Synthetic : DataClassification.Confidential);
        if (profile.IsCloud || (options.Synthetic && !profile.BaseUrl.IsLoopback && !string.Equals(profile.Kind, "mock", StringComparison.OrdinalIgnoreCase)))
        {
            policy = policy.GrantCloudAccess(TimeProvider.System,
                "ProviderCheck may send this explicitly synthetic fixture to the selected endpoint.");
        }

        using var mockHandler = string.Equals(profile.Kind, "mock", StringComparison.OrdinalIgnoreCase)
            ? new ScriptedMockHttpMessageHandler(ValidMockScenario, validOutputJson: BuildMockOutput(bundle))
            : null;
        using var httpClient = mockHandler is null
            ? new HttpClient { Timeout = TimeSpan.FromMinutes(6) }
            : new HttpClient(mockHandler, disposeHandler: false) { Timeout = TimeSpan.FromMinutes(6) };
        var runtime = ProviderAccessGate.Create(profile, policy, httpClient);
        if (string.Equals(profile.Kind, "ollama", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(profile.ModelId))
        {
            try
            {
                var capabilities = await runtime.DiscoverCapabilitiesAsync(CancellationToken.None).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(capabilities.ModelTag))
                {
                    await Console.Error.WriteLineAsync("No installed Ollama model was discovered; pass --model <tag>.").ConfigureAwait(false);
                    return 2;
                }

                profile = profile with { ModelId = capabilities.ModelTag };
                runtime = ProviderAccessGate.Create(profile, policy, httpClient);
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ProviderAccessDeniedException)
            {
                await Console.Error.WriteLineAsync("Ollama model discovery failed; check the configured local endpoint and pass --model if needed.").ConfigureAwait(false);
                return 2;
            }
        }

        var provider = runtime.Provider;

        var prompt = BuildPrompt(bundle);
        var request = new GenerationRequest(
            bundle.ProjectId,
            bundle.BundleId,
            "SYNTH-PROJECT-SUMMARY",
            prompt,
            1800,
            "AISectionOutput",
            profile.ModelId,
            0.2);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(6));
        GenerationResult generation;
        long? peakVramMiB = null;
        try
        {
            if (string.Equals(profile.Kind, "ollama", StringComparison.OrdinalIgnoreCase))
            {
                (generation, peakVramMiB) = await NvidiaSmiSampler.RunAsync(
                    () => provider.GenerateAsync(request, cancellation.Token)).ConfigureAwait(false);
            }
            else
            {
                generation = await provider.GenerateAsync(request, cancellation.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            generation = new GenerationResult(false, null, "TIMEOUT", "ProviderCheck stopped after the six-minute time limit.", null, null, TimeSpan.FromMinutes(6), profile.Id, request.ModelTag ?? profile.ModelId);
        }

        var schemaValidator = new ContractSchemaValidator();
        var citationValidator = new CitationValidator(schemaValidator);
        var schemaResult = generation.Success && generation.OutputJson is not null
            ? schemaValidator.ValidateJson(ContractSchema.AISectionOutput, generation.OutputJson)
            : new ContractJsonValidationResult(false, MissingOutputError);
        var facts = bundle.Facts.ToDictionary(
            fact => fact.FactId,
            fact => new FactRecord(fact.FactId, fact.FactType, fact.Name, fact.Name + " " + fact.Summary),
            StringComparer.Ordinal);
        var claims = bundle.Claims.ToDictionary(claim => claim.ClaimId, claim => new ClaimRecord(claim.ClaimId, claim.Text), StringComparer.Ordinal);
        CitationValidationResult citationResult;
        AISectionOutput? normalizedOutput = null;
        if (generation.Success && generation.OutputJson is not null)
        {
            citationResult = citationValidator.ValidateJson(generation.OutputJson, bundle, facts, claims, out normalizedOutput);
        }
        else
        {
            citationResult = new CitationValidationResult(false,
                new[] { new CitationIssue(string.Empty, generation.ErrorCode ?? "GENERATION_FAILED", generation.ErrorMessage ?? "Generation failed.", null) },
                0, 0, 0, 0);
        }

        var fakeIdRejected = false;
        var wrongAnchorFlagged = false;
        if (schemaResult.IsValid && generation.OutputJson is not null)
        {
            var original = ContractJsonSerializer.Deserialize<AISectionOutput>(generation.OutputJson);
            if (original.Statements.Count > 0 && bundle.Facts.Count > 0)
            {
                var source = original.Statements[0];
                var fakeOutput = CopyWithFirstStatement(original, source with
                {
                    Classification = "EvidenceBased",
                    FactIds = new List<string> { "FAKE-PROVIDER-CHECK-ID" },
                    ClaimIds = new List<string>(),
                    ReviewRequired = false
                });
                var fakeResult = citationValidator.Validate(fakeOutput, bundle, facts, claims);
                fakeIdRejected = fakeResult.Issues.Any(issue => issue.Code == CitationIssueCodes.UnknownId) &&
                    fakeOutput.Statements[0].Classification == "Unknown" &&
                    fakeResult.AcceptedStatementCount < fakeResult.CheckedStatementCount;

                var citedFactId = bundle.Facts[0].FactId;
                var wrongAnchorOutput = CopyWithFirstStatement(original, source with
                {
                    Text = "The ProbeUnknownEntity table stores ProbeUnknownIdentifier column.",
                    Classification = "EvidenceBased",
                    FactIds = new List<string> { citedFactId },
                    ClaimIds = new List<string>(),
                    ReviewRequired = false
                });
                var wrongAnchorResult = citationValidator.Validate(wrongAnchorOutput, bundle, facts, claims);
                wrongAnchorFlagged = wrongAnchorResult.Issues.Any(issue => issue.Code == CitationIssueCodes.AnchorMismatch) &&
                    wrongAnchorOutput.Statements[0].Classification == "Unknown" &&
                    wrongAnchorResult.AcceptedStatementCount < wrongAnchorResult.CheckedStatementCount;
            }
        }

        var outputTokensPerSecond = generation.OutputTokens is > 0 && generation.Elapsed is { TotalSeconds: > 0 }
            ? generation.OutputTokens.Value / generation.Elapsed.Value.TotalSeconds
            : (double?)null;
        var wordCount = normalizedOutput?.Statements.Sum(statement => CountWords(statement.Text)) ?? 0;
        var artifact = new ProviderCheckArtifact(
            profile.Id,
            generation.ModelTag,
            generation.Success,
            generation.ErrorCode,
            generation.ErrorMessage,
            generation.Elapsed?.TotalSeconds,
            generation.InputTokens,
            generation.OutputTokens,
            outputTokensPerSecond,
            schemaResult.IsValid,
            citationResult.CheckedStatementCount,
            citationResult.StructurallyValidStatementCount,
            citationResult.AnchorValidStatementCount,
            wordCount,
            wordCount is >= 500 and <= 800,
            fakeIdRejected,
            wrongAnchorFlagged,
            peakVramMiB,
            normalizedOutput);
        var artifactName = $"verify-{SafeFilePart(profile.Id)}-{TimeProvider.System.GetLocalNow():yyyyMMdd-HHmm}.json";
        try
        {
            await using var file = new FileStream(artifactName, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await JsonSerializer.SerializeAsync(file, artifact, OutputJsonOptions).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await Console.Error.WriteLineAsync($"Output file '{artifactName}' already exists or cannot be written.").ConfigureAwait(false);
            return 2;
        }

        await PrintSummaryAsync(artifact, artifactName).ConfigureAwait(false);
        return generation.Success && schemaResult.IsValid && citationResult.IsValid && wordCount is >= 500 and <= 800 && fakeIdRejected && wrongAnchorFlagged ? 0 : 1;
    }

    private static string BuildPrompt(EvidenceBundle bundle)
    {
        var factsJson = JsonSerializer.Serialize(bundle.Facts, OutputJsonOptions);
        return "Write one 500-800 word project summary section using only the synthetic evidence below. " +
               "Return exactly one AISectionOutput JSON object with bundleId='" + bundle.BundleId + "', sectionId='SYNTH-PROJECT-SUMMARY', title='Project Summary'. " +
               "Use 5-8 statements. Every factual statement must be EvidenceBased and cite one or more exact FactIds from the evidence. " +
               "Keep named identifiers next to the supporting fact citation. Do not add unknown identifiers, markdown fences, claims, or extra JSON fields. " +
               "If evidence is insufficient, add a limitation rather than inventing details. Evidence facts: " + factsJson;
    }

    private static string BuildMockOutput(EvidenceBundle bundle)
    {
        const string filler = "This paragraph describes only the supplied synthetic record and its stated purpose. It does not infer deployment topology, user permissions, performance, retention, billing, or security controls. Readers should treat the observation as a traceable summary and confirm any additional behavior directly in source evidence before relying on it. The application description remains limited to identified records, and every such record stays attached to its fixed evidence identifier for review.";
        var statements = bundle.Facts.Select((fact, index) => new AISectionStatement(
            $"MOCK-STMT-{index + 1:00}",
            $"{fact.Name} {fact.Summary} {filler}",
            "EvidenceBased",
            new List<string> { fact.FactId },
            new List<string>(),
            0.9,
            false)).ToList();
        return ContractJsonSerializer.Serialize(new AISectionOutput(
            bundle.BundleId,
            "SYNTH-PROJECT-SUMMARY",
            "Synthetic Project Summary",
            statements,
            new List<string>(),
            new List<string>()));
    }

    private static AISectionOutput CopyWithFirstStatement(AISectionOutput source, AISectionStatement first) =>
        source with { Statements = new List<AISectionStatement> { first }.Concat(source.Statements.Skip(1)).ToList() };

    private static int CountWords(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    private static bool TryParseArguments(string[] args, out ParsedOptions options, out string error)
    {
        string? profileId = null;
        string? model = null;
        Uri? baseUrl = null;
        var synthetic = false;
        for (var index = 0; index < args.Length; index++)
        {
            var argument = args[index];
            if (argument == "--synthetic")
            {
                synthetic = true;
                continue;
            }

            if (argument is not ("--profile" or "--model" or "--baseurl") || index + 1 >= args.Length)
            {
                options = default!;
                error = $"Invalid or incomplete option '{argument}'.";
                return false;
            }

            var value = args[++index];
            if (string.IsNullOrWhiteSpace(value))
            {
                options = default!;
                error = $"Option '{argument}' requires a value.";
                return false;
            }

            switch (argument)
            {
                case "--profile":
                    profileId = value;
                    break;
                case "--model":
                    model = value;
                    break;
                case "--baseurl":
                    if (!Uri.TryCreate(value, UriKind.Absolute, out baseUrl))
                    {
                        options = default!;
                        error = "--baseurl must be an absolute URL.";
                        return false;
                    }

                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(profileId))
        {
            options = default!;
            error = "--profile is required.";
            return false;
        }

        options = new ParsedOptions(profileId, model, baseUrl, synthetic);
        error = string.Empty;
        return true;
    }

    private static string SafeFilePart(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(value.Select(character => invalid.Contains(character) ? '_' : character).ToArray());
    }

    private static string SecretSafeMessage(Exception exception) =>
        exception is KeyNotFoundException ? "The selected provider profile was not found." : "The selected provider profile is invalid.";

    private static async Task PrintSummaryAsync(ProviderCheckArtifact artifact, string fileName)
    {
        await Console.Out.WriteLineAsync($"Output: {fileName}").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Model: {artifact.ModelTag}").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Elapsed seconds: {artifact.ElapsedSeconds?.ToString("F2", CultureInfo.InvariantCulture) ?? "N/A"}").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Input tokens: {artifact.InputTokens?.ToString(CultureInfo.InvariantCulture) ?? "N/A"}").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Output tokens: {artifact.OutputTokens?.ToString(CultureInfo.InvariantCulture) ?? "N/A"}").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Tokens/sec: {artifact.OutputTokensPerSecond?.ToString("F2", CultureInfo.InvariantCulture) ?? "N/A"}").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Schema valid: {YesNo(artifact.SchemaValid)}").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Citation structural valid: {artifact.StructurallyValidCount}/{artifact.CheckedStatementCount}").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Citation anchor valid: {artifact.AnchorValidCount}/{artifact.CheckedStatementCount}").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Word count: {artifact.WordCount} (500-800: {YesNo(artifact.WordCountWithinRequestedRange)})").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Fake-ID rejected: {YesNo(artifact.FakeIdRejected)}").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Wrong-anchor flagged: {YesNo(artifact.WrongAnchorFlagged)}").ConfigureAwait(false);
        await Console.Out.WriteLineAsync($"Peak VRAM MiB: {artifact.PeakVramMiB?.ToString(CultureInfo.InvariantCulture) ?? "N/A"}").ConfigureAwait(false);
    }

    private static string YesNo(bool value) => value ? "Y" : "N";

    private sealed record ParsedOptions(string ProfileId, string? ModelTag, Uri? BaseUrl, bool Synthetic);

    private sealed record ProviderCheckArtifact(
        string ProfileId,
        string ModelTag,
        bool GenerationSuccess,
        string? ErrorCode,
        string? ErrorMessage,
        double? ElapsedSeconds,
        int? InputTokens,
        int? OutputTokens,
        double? OutputTokensPerSecond,
        bool SchemaValid,
        int CheckedStatementCount,
        int StructurallyValidCount,
        int AnchorValidCount,
        int WordCount,
        bool WordCountWithinRequestedRange,
        bool FakeIdRejected,
        bool WrongAnchorFlagged,
        long? PeakVramMiB,
        AISectionOutput? Output);
}

internal static class NvidiaSmiSampler
{
    private static readonly char[] LineBreaks = { '\r', '\n' };

    public static async Task<(GenerationResult Result, long? PeakVramMiB)> RunAsync(Func<Task<GenerationResult>> runGeneration)
    {
        ArgumentNullException.ThrowIfNull(runGeneration);
        using var cancellation = new CancellationTokenSource();
        long peak = 0;
        var monitor = MonitorAsync(value => InterlockedExtensions.Max(ref peak, value), cancellation.Token);
        try
        {
            var result = await runGeneration().ConfigureAwait(false);
            return (result, peak == 0 ? null : peak);
        }
        finally
        {
            await cancellation.CancelAsync().ConfigureAwait(false);
            await monitor.ConfigureAwait(false);
        }
    }

    private static async Task MonitorAsync(Action<long> recordPeak, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    using var process = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "nvidia-smi",
                            ArgumentList = { "--query-gpu=memory.used", "--format=csv,noheader,nounits" },
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            CreateNoWindow = true
                        }
                    };
                    if (!process.Start())
                    {
                        return;
                    }

                    try
                    {
                        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        if (!process.HasExited)
                        {
                            process.Kill(entireProcessTree: true);
                        }

                        return;
                    }

                    if (process.ExitCode == 0)
                    {
                        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
                        var memoryValues = output.Split(LineBreaks, StringSplitOptions.RemoveEmptyEntries)
                            .Select(value => long.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0)
                            .ToArray();
                        var total = memoryValues.Sum();
                        if (total > 0)
                        {
                            recordPeak(total);
                        }
                    }
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    return;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(250), TimeProvider.System, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
    }
}

internal static class InterlockedExtensions
{
    public static void Max(ref long location, long value)
    {
        var current = Interlocked.Read(ref location);
        while (value > current)
        {
            var observed = Interlocked.CompareExchange(ref location, value, current);
            if (observed == current)
            {
                return;
            }

            current = observed;
        }
    }
}
