using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Pipeline;
using AppBrief.Contracts.Serialization;
using AppBrief.Core.Contracts;
using AppBrief.Core.Providers;
using AppBrief.Core.Security;
using AppBrief.Documents.Catalog;
using AppBrief.Documents.Context;
using AppBrief.Documents.Diagrams;
using AppBrief.Documents.Model;
using AppBrief.Documents.Naming;
using AppBrief.Documents.Writers;

namespace AppBrief.Documents.Stages;

/// <summary>D01 thin slice: deterministic Fact Store evidence, gated generation, cache/replay and editable exports.</summary>
public sealed class ProjectOverviewDocumentProducer : IDocumentProducer, IProgressDocumentProducer
{
    public const string PromptTemplateVersion = "ProjectSummary.v1";
    private const string EstimateBundleId = "bundle-000000000000000000000000";
    private static readonly SectionPlan Plan = RecoveryAiDocumentPlans.ForDocument(16).Single();
    private static string SectionId => Plan.SectionId;
    private static readonly string[] MetadataHeaders = { "Field", "Value" };
    private static readonly string[] ValidationHeaders = { "Statements checked", "Structurally valid", "Anchor-valid", "Accepted", "Downgraded", "Rejected", "Facts omitted by input budget", "Input tokens", "Output tokens", "Elapsed seconds" };
    private static readonly string[] TraceHeaders = { "Statement ID", "Label", "FactIds", "ClaimIds", "Source locations" };
    private readonly IFactStore _factStore;
    private readonly string _projectName;
    private readonly string _projectId;
    private readonly string _workspaceRoot;
    private readonly ProviderRuntime _runtime;
    private readonly string _modelTag;
    private readonly bool _replayOnly;
    private readonly bool _useWarmCache;
    private readonly TimeProvider _timeProvider;
    private readonly IDiagramArtifactService? _diagramArtifacts;

    public ProjectOverviewDocumentProducer(
        IFactStore factStore,
        string projectName,
        string projectId,
        string workspaceRoot,
        ProviderRuntime runtime,
        string? modelTag = null,
        bool replayOnly = false,
        TimeProvider? timeProvider = null,
        IDiagramArtifactService? diagramArtifacts = null,
        bool useWarmCache = false)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _projectName = projectName;
        _projectId = projectId;
        _workspaceRoot = workspaceRoot;
        _runtime = runtime;
        _modelTag = modelTag ?? runtime.Status.ModelTag;
        _replayOnly = replayOnly;
        _useWarmCache = useWarmCache;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _diagramArtifacts = diagramArtifacts;
    }

    public int DocumentNumber => 16;
    public string Title => "Project Overview";
    public DocumentInputRequirement Requirement => DocumentInputRequirement.None;

    public ValueTask<IReadOnlyList<string>> ProduceAsync(string outputDirectory, CancellationToken cancellationToken) =>
        ProduceAsync(outputDirectory, null, cancellationToken);

    public async ValueTask<IReadOnlyList<string>> ProduceAsync(string outputDirectory, IRunProgressReporter? progress, CancellationToken cancellationToken)
    {
        progress?.ReportProgress(new RunProgressSnapshot(DocumentWritingStage.StageName, 0, 1, "Project Overview: section 1 of 1"));
        var started = _timeProvider.GetTimestamp();
        var facts = await ReadFactsAsync(cancellationToken).ConfigureAwait(false);
        var now = _timeProvider.GetUtcNow();
        var bundle = BuildBundle(facts, _projectId, _runtime.Status.MaxInputTokens, now);
        var cacheDirectory = Path.Combine(_workspaceRoot, "outputs", "ai-cache");
        Directory.CreateDirectory(cacheDirectory);
        if (facts.Count > bundle.Facts.Count)
        {
            var overflowClaims = await ChunkedContextSummarizer.SummarizeOverflowAsync(
                facts, bundle, _runtime, _projectId, _modelTag, cacheDirectory, _replayOnly, progress, cancellationToken)
                .ConfigureAwait(false);
            if (overflowClaims.Count > 0)
            {
                var trimmedFacts = bundle.Facts.ToList();
                var trimmedClaims = overflowClaims.ToList();
                var candidate = bundle with
                {
                    Claims = trimmedClaims,
                    AllowedClaimIds = trimmedClaims.Select(c => c.ClaimId).ToArray()
                };
                while (trimmedFacts.Count > 1 && EstimateBundleTokens(candidate) > _runtime.Status.MaxInputTokens)
                {
                    trimmedFacts.RemoveAt(trimmedFacts.Count - 1);
                    candidate = candidate with
                    {
                        Facts = trimmedFacts,
                        AllowedFactIds = trimmedFacts.Select(f => f.FactId).ToArray()
                    };
                }
                while (trimmedClaims.Count > 0 && EstimateBundleTokens(candidate) > _runtime.Status.MaxInputTokens)
                {
                    trimmedClaims.RemoveAt(trimmedClaims.Count - 1);
                    candidate = candidate with
                    {
                        Claims = trimmedClaims,
                        AllowedClaimIds = trimmedClaims.Select(c => c.ClaimId).ToArray()
                    };
                }
                bundle = candidate;
            }
        }
        var key = ComputeCacheKey(_modelTag, bundle);
        var cachePath = Path.Combine(cacheDirectory, key + ".json");
        var source = "Live";
        var cachedAt = _timeProvider.GetUtcNow();
        var generationStarted = _timeProvider.GetTimestamp();
        if (!_replayOnly && !File.Exists(cachePath))
        {
            progress?.ReportProgress(new RunProgressSnapshot(
                DocumentWritingStage.StageName,
                0,
                1,
                $"Project Overview: writing the executive summary with AI ({_modelTag}); this can take a few minutes"));
        }
        AISectionOutput? output = null;
        GenerationResult? generation = null;
        CitationValidationResult? citationResult = null;
        string? unavailableReason = null;

        if (_replayOnly)
        {
            if (File.Exists(cachePath))
            {
                try
                {
                    var entry = ContractJsonSerializer.Deserialize<CacheEntry>(await File.ReadAllTextAsync(cachePath, cancellationToken).ConfigureAwait(false));
                    output = ContractJsonSerializer.Deserialize<AISectionOutput>(entry.OutputJson);
                    generation = new GenerationResult(true, entry.OutputJson, null, null, entry.InputTokens, entry.OutputTokens, null, entry.Provider, entry.Model, "cached");
                    cachedAt = entry.Timestamp;
                    source = "Cached";
                }
                catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException)
                {
                    unavailableReason = "replay cache is unreadable";
                }
            }
            else unavailableReason = "replay cache miss";
        }
        else if (_runtime.Provider is AiProviderRouter router && router.GetTelemetry() is { SucceededRequests: 0, FailedRequests: >= 2 } && !File.Exists(cachePath))
        {
            source = "Fallback";
            unavailableReason = "AI providers unavailable after repeated failures; deterministic facts used.";
        }
        else
        {
            if (_useWarmCache && File.Exists(cachePath))
            {
                try
                {
                    var entry = ContractJsonSerializer.Deserialize<CacheEntry>(await File.ReadAllTextAsync(cachePath, cancellationToken).ConfigureAwait(false));
                    var citations = new CitationValidator(new ContractSchemaValidator());
                    var records = facts.ToDictionary(f => f.Id.Value, f => new AppBrief.Contracts.Generation.FactRecord(f.Id.Value, f.Type.ToString(), SecretMasker.Mask(f.Name), SecretMasker.Mask(f.Name + " " + f.NaturalKey + " " + (f.DisplayDataJson ?? ""))), StringComparer.Ordinal);
                    var claims = bundle.Claims.ToDictionary(c => c.ClaimId, c => new ClaimRecord(c.ClaimId, SecretMasker.Mask(c.Text)), StringComparer.Ordinal);
                    var valid = citations.ValidateJson(entry.OutputJson, bundle, records, claims, out var normalized);
                    if (normalized is not null && !valid.Issues.Any(issue => issue.Code == CitationIssueCodes.SchemaInvalid))
                    {
                        output = normalized;
                        citationResult = valid;
                        generation = new GenerationResult(true, entry.OutputJson, null, null, entry.InputTokens, entry.OutputTokens, null, entry.Provider, entry.Model, "cached");
                        cachedAt = entry.Timestamp;
                        source = "Cached";
                    }
                }
                catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException)
                {
                    // Cache miss or corrupt entry: fall through to live generation.
                }
            }

            if (output is null)
            {
                var prompt = BuildPrompt(bundle);
                var request = new GenerationRequest(_projectId, bundle.BundleId, SectionId, prompt, 4096, "AISectionOutput", _modelTag);
                try
                {
                    generation = await _runtime.Provider.GenerateAsync(request, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException and not AccessViolationException)
                {
                    unavailableReason = "provider request failed";
                }
                if (unavailableReason is null && (generation is null || !generation.Success || string.IsNullOrWhiteSpace(generation.OutputJson)))
                    unavailableReason = generation is null
                        ? "provider unavailable"
                        : string.IsNullOrWhiteSpace(generation.ErrorMessage)
                            ? (generation.ErrorCode ?? "provider unavailable")
                            : $"{generation.ErrorCode ?? "ERROR"}: {generation.ErrorMessage}";
                else if (unavailableReason is null && generation is not null)
                {
                    var citations = new CitationValidator(new ContractSchemaValidator());
                    var records = facts.ToDictionary(f => f.Id.Value, f => new AppBrief.Contracts.Generation.FactRecord(f.Id.Value, f.Type.ToString(), SecretMasker.Mask(f.Name), SecretMasker.Mask(f.Name + " " + f.NaturalKey + " " + (f.DisplayDataJson ?? ""))), StringComparer.Ordinal);
                    var claims = bundle.Claims.ToDictionary(c => c.ClaimId, c => new ClaimRecord(c.ClaimId, SecretMasker.Mask(c.Text)), StringComparer.Ordinal);
                    var valid = citations.ValidateJson(generation.OutputJson!, bundle, records, claims, out var normalized);
                    citationResult = valid;
                    if (normalized is null || valid.Issues.Any(issue => issue.Code == CitationIssueCodes.SchemaInvalid))
                        unavailableReason = "provider output was rejected";
                    else
                    {
                        output = normalized;
                        cachedAt = _timeProvider.GetUtcNow();
                        var entry = new CacheEntry(generation.ProviderName, generation.ModelTag, cachedAt, generation.InputTokens, generation.OutputTokens, source, SecretMasker.Mask(generation.OutputJson!));
                        await File.WriteAllTextAsync(cachePath, ContractJsonSerializer.Serialize(entry), cancellationToken).ConfigureAwait(false);
                    }
                }
            }
        }

        if (output is not null && citationResult is null)
        {
            var records = facts.ToDictionary(f => f.Id.Value, f => new AppBrief.Contracts.Generation.FactRecord(f.Id.Value, f.Type.ToString(), SecretMasker.Mask(f.Name), SecretMasker.Mask(f.Name + " " + f.NaturalKey + " " + (f.DisplayDataJson ?? ""))), StringComparer.Ordinal);
            var claims = bundle.Claims.ToDictionary(c => c.ClaimId, c => new ClaimRecord(c.ClaimId, SecretMasker.Mask(c.Text)), StringComparer.Ordinal);
            citationResult = new CitationValidator(new ContractSchemaValidator()).Validate(output, bundle, records, claims);
        }
        var generationElapsed = _timeProvider.GetElapsedTime(generationStarted).TotalSeconds;
        var document = BuildDocument(bundle, facts, output, generation, citationResult, source, cachedAt, unavailableReason, generationElapsed);
        if (_diagramArtifacts is not null)
        {
            var diagramSection = await BuildArchitectureDiagramSectionAsync(progress, cancellationToken).ConfigureAwait(false);
            if (diagramSection is not null)
            {
                document = document with { Sections = document.Sections.Append(diagramSection).ToArray() };
            }
        }
        var wire = DocumentModelContractAdapter.ToContract(document, _projectId);
        var validation = new ContractSchemaValidator().Validate(ContractSchema.DocumentModel, wire);
        if (!validation.IsValid) throw new InvalidDataException("D01 DocumentModel did not satisfy its schema.");
        Directory.CreateDirectory(outputDirectory);
        var fileName = DocumentFileNaming.GenerateFileName(_projectName, Title, document.Metadata.CreatedAtUtc, "1.0", "docx");
        var path = Path.Combine(outputDirectory, fileName);
        var mdPath = Path.ChangeExtension(path, ".md");
        var pdfPath = Path.ChangeExtension(path, ".pdf");
        var tempDocx = path + ".tmp";
        var tempMd = mdPath + ".tmp";
        var tempPdf = pdfPath + ".tmp";
        try
        {
            await using (var stream = new FileStream(tempDocx, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                DocxDocumentWriter.Write(document, stream);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(tempDocx, path, true);

            await using (var mdStream = new FileStream(tempMd, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                await MarkdownDocumentWriter.WriteAsync(document, mdStream, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(tempMd, mdPath, true);

            await using (var pdfStream = new FileStream(tempPdf, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                PdfDocumentWriter.Write(document, pdfStream);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(tempPdf, pdfPath, true);
        }
        finally
        {
            if (File.Exists(tempDocx)) File.Delete(tempDocx);
            if (File.Exists(tempMd)) File.Delete(tempMd);
            if (File.Exists(tempPdf)) File.Delete(tempPdf);
        }
        var outcomeSeconds = _timeProvider.GetElapsedTime(started).TotalSeconds.ToString("N1", CultureInfo.InvariantCulture);
        var outcome = unavailableReason is null
            ? $"{source} in {outcomeSeconds}s"
            : $"facts-only fallback: {SecretMasker.Mask(unavailableReason)}";
        progress?.ReportProgress(new RunProgressSnapshot(DocumentWritingStage.StageName, 1, 1, $"Project Overview: complete ({outcome})"));
        return new[] { path };
    }

    private async Task<DocumentSection?> BuildArchitectureDiagramSectionAsync(IRunProgressReporter? progress, CancellationToken cancellationToken)
    {
        if (_diagramArtifacts is null) return null;
        var elements = new List<DocumentElement>();

        progress?.ReportProgress(new RunProgressSnapshot(DocumentWritingStage.StageName, 1, 1, "Project Overview: drawing the System Context diagram"));
        var contextGraph = await RecoveryDiagramBuilder.BuildSystemContextAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false);
        if (contextGraph.Nodes.Count > 0)
        {
            try
            {
                var artifact = await _diagramArtifacts.RenderAsync(contextGraph, cancellationToken).ConfigureAwait(false);
                elements.Add(new HeadingElement("System Context", 2));
                elements.Add(new DiagramImageElement(artifact, $"{_projectName} System Context"));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
            {
                // Keep producing Project Overview even if a diagram fails to render.
            }
        }

        progress?.ReportProgress(new RunProgressSnapshot(DocumentWritingStage.StageName, 1, 1, "Project Overview: drawing the Component Dependencies diagram"));
        var depGraph = await RecoveryDiagramBuilder.BuildComponentDependencyAsync(_factStore, _projectName, cancellationToken).ConfigureAwait(false);
        if (depGraph.Nodes.Count > 0)
        {
            try
            {
                var artifact = await _diagramArtifacts.RenderAsync(depGraph, cancellationToken).ConfigureAwait(false);
                elements.Add(new HeadingElement("Component Dependencies", 2));
                elements.Add(new DiagramImageElement(artifact, $"{_projectName} Component Dependency"));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
            {
                // Keep producing Project Overview even if a diagram fails to render.
            }
        }

        return elements.Count > 0 ? new DocumentSection("Architecture Diagrams", elements) : null;
    }

    public static EvidenceBundle BuildBundle(IReadOnlyList<Fact> facts, string projectId, int maxInputTokens, DateTimeOffset createdAt)
    {
        var candidates = ContextPackBuilder.PrioritizeFacts(facts);
        var included = new List<EvidenceFact>();
        var consecutiveOverBudget = 0;
        foreach (var fact in candidates)
        {
            var evidence = ContextPackBuilder.ToEvidenceFact(fact);
            included.Add(evidence);
            if (EstimatePromptTokens(included, projectId, maxInputTokens, createdAt) > maxInputTokens)
            {
                included.RemoveAt(included.Count - 1);
                if (included.Count > 0 && ++consecutiveOverBudget >= 20)
                {
                    break;
                }
            }
            else
            {
                consecutiveOverBudget = 0;
            }
        }
        var hash = ContextPackBuilder.ComputeCanonicalHash(PromptTemplateVersion, included);
        return new EvidenceBundle("bundle-" + hash[..24], projectId, "ProjectSummary", included, Array.Empty<EvidenceClaim>(),
            included.Select(f => f.FactId).ToArray(), Array.Empty<string>(), maxInputTokens, PromptTemplateVersion, createdAt);
    }

    private async Task<List<Fact>> ReadFactsAsync(CancellationToken cancellationToken)
    {
        var facts = new List<Fact>();
        foreach (var type in Enum.GetValues<EntityType>())
        {
            await foreach (var fact in _factStore.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false)) facts.Add(fact);
        }
        return facts.OrderBy(f => f.Type).ThenBy(f => f.Name, StringComparer.Ordinal).ThenBy(f => f.Id.Value, StringComparer.Ordinal).ToList();
    }

    private static int EstimateBundleTokens(EvidenceBundle bundle) =>
        (Encoding.UTF8.GetByteCount(BuildPrompt(bundle)) + 3) / 4;

    private static string BuildPrompt(EvidenceBundle bundle) =>
        $"You are a principal software architect writing a comprehensive Project Overview. Synthesize clear, structured statements covering: (1) System Purpose & Executive Summary, (2) Layered Architecture & Technology Stack, (3) Core Modules, Entry Points & Workflows, (4) Database & Key Integrations, and (5) Security Posture, Risks & Open Items. Use ONLY supplied facts and claims. Cite FactIds from allowedFactIds. Classify each statement EvidenceBased, AIInference, or Unknown. Never invent IDs. Write 'Not found in analysed inputs' when evidence is absent. Return AISectionOutput JSON only. Prompt template: {PromptTemplateVersion}. Bundle: {ContractJsonSerializer.Serialize(bundle)}";

    private static int EstimatePromptTokens(IReadOnlyList<EvidenceFact> facts, string projectId, int maxInputTokens, DateTimeOffset createdAt)
    {
        var json = ContractJsonSerializer.Serialize(new EvidenceBundle(EstimateBundleId, projectId, "ProjectSummary", facts,
            Array.Empty<EvidenceClaim>(), facts.Select(f => f.FactId).ToArray(), Array.Empty<string>(), maxInputTokens, PromptTemplateVersion, createdAt));
        var promptPrefixLength = BuildPromptPrefixLength();
        return (json.Length + promptPrefixLength + 3) / 4;
    }

    private static int BuildPromptPrefixLength() =>
        $"You are writing a deterministic project overview. Use ONLY supplied facts. Cite FactIds from allowedFactIds. Classify each statement EvidenceBased, AIInference, or Unknown. Never invent IDs. Write 'Not found in analysed inputs' when evidence is absent. Return AISectionOutput JSON only. Prompt template: {PromptTemplateVersion}. Bundle: ".Length;

    private DocumentModel BuildDocument(EvidenceBundle bundle, IReadOnlyList<Fact> facts, AISectionOutput? output, GenerationResult? generation, CitationValidationResult? citationResult, string source, DateTimeOffset timestamp, string? unavailable, double elapsedSeconds)
    {
        var created = _timeProvider.GetUtcNow();
        var elements = new List<DocumentElement>();
        var status = _runtime.Status.Mode.ToString();
        elements.Add(new HeadingElement("Generation information", 2));
        elements.Add(new TableElement(MetadataHeaders, new[]
        {
            Row("Project", _projectName), Row("Processing mode", status), Row("Provider", generation?.ProviderName ?? _runtime.Status.ProviderId),
            Row("Model", generation?.ModelTag ?? _modelTag), Row("Source", source), Row("Timestamp", timestamp.ToString("O")),
            Row("Bundle hash", bundle.BundleId), Row("Prompt template", PromptTemplateVersion),
            Row("Facts omitted by input budget", Math.Max(0, facts.Count - bundle.Facts.Count).ToString(CultureInfo.InvariantCulture))
        }, "Generation metadata", DocumentElementConfidence.Confirmed));
        if (unavailable is not null) elements.Add(new ParagraphElement("AI section unavailable: " + SecretMasker.Mask(unavailable), DocumentElementConfidence.Skipped));
        var validationCounts = new int[6];
        var traceRows = new List<TableRow>();
        if (output is not null)
        {
            validationCounts[0] = citationResult?.CheckedStatementCount ?? output.Statements.Count;
            validationCounts[1] = citationResult?.StructurallyValidStatementCount ?? 0;
            validationCounts[2] = citationResult?.AnchorValidStatementCount ?? 0;
            validationCounts[3] = citationResult?.AcceptedStatementCount ?? 0;
            validationCounts[4] = output.Statements.Count(s => s.ReviewRequired);
            validationCounts[5] = Math.Max(0, validationCounts[0] - validationCounts[1]);
            foreach (var statement in output.Statements)
            {
                var ids = statement.FactIds.Where(bundle.AllowedFactIds.Contains).ToArray();
                if (ids.Length == 0 && statement.Classification != "Unknown") { validationCounts[5]++; continue; }
                var label = statement.ReviewRequired ? "Unknown / NeedsReview" : statement.Classification;
                var wireClassification = statement.ReviewRequired || statement.Classification == "Unknown"
                    ? "Unknown"
                    : statement.Classification == "EvidenceBased" ? "Extracted" : "AIInference";
                elements.Add(new ClassifiedParagraphElement(SecretMasker.Mask(statement.Text), label, wireClassification));
                foreach (var id in ids)
                {
                    var fact = facts.FirstOrDefault(f => f.Id.Value == id);
                    traceRows.Add(new TableRow(new[] { Cell(statement.StatementId), Cell(label), Cell(id), Cell(string.Join(",", statement.ClaimIds)), Cell(fact?.Location.FilePath ?? fact?.Location.DatabaseObject ?? "Not recorded") }));
                }
            }
            if (citationResult is not null)
            {
                foreach (var issue in citationResult.Issues)
                    elements.Add(new ClassifiedParagraphElement($"{issue.Code}: statement {issue.StatementId}", "NeedsReview", "Unknown"));
            }
            foreach (var item in output.OpenQuestions) elements.Add(new ParagraphElement("[AIInference] Open question: " + SecretMasker.Mask(item), DocumentElementConfidence.Inferred));
            foreach (var item in output.Limitations) elements.Add(new ParagraphElement("[AIInference] Limitation: " + SecretMasker.Mask(item), DocumentElementConfidence.Inferred));
        }
        else
        {
            if (citationResult is not null)
            {
                validationCounts[0] = citationResult.CheckedStatementCount;
                validationCounts[1] = citationResult.StructurallyValidStatementCount;
                validationCounts[2] = citationResult.AnchorValidStatementCount;
                validationCounts[3] = citationResult.AcceptedStatementCount;
                validationCounts[4] = citationResult.CheckedStatementCount - citationResult.AcceptedStatementCount;
                validationCounts[5] = citationResult.CheckedStatementCount - citationResult.StructurallyValidStatementCount;
            }
            foreach (var fact in bundle.Facts)
            {
                elements.Add(new ClassifiedParagraphElement($"{fact.FactType}: {fact.Summary}", "Extracted"));
                traceRows.Add(new TableRow(new[] { Cell(fact.FactId), Cell("Extracted"), Cell(fact.FactId), Cell(""), Cell(fact.SourceRefs.Count > 0 ? fact.SourceRefs[0].Location.FilePath ?? "Not recorded" : "Not recorded") }));
            }
            if (bundle.Facts.Count == 0) elements.Add(new ClassifiedParagraphElement("Not found in analysed inputs.", "Extracted"));
        }
        elements.Add(new HeadingElement("Validation summary", 2));
        elements.Add(new TableElement(ValidationHeaders,
            new[] { new TableRow(validationCounts.Select(x => Cell(x.ToString(CultureInfo.InvariantCulture)))
                .Append(Cell(Math.Max(0, facts.Count - bundle.Facts.Count).ToString(CultureInfo.InvariantCulture)))
                .Append(Cell(generation?.InputTokens?.ToString(CultureInfo.InvariantCulture) ?? "Not reported"))
                .Append(Cell(generation?.OutputTokens?.ToString(CultureInfo.InvariantCulture) ?? "Not reported"))
                .Append(Cell(elapsedSeconds.ToString("F2", CultureInfo.InvariantCulture))).ToArray()) }, "Validation summary", DocumentElementConfidence.Confirmed));
        elements.Add(new HeadingElement("Traceability", 2));
        elements.Add(new TableElement(TraceHeaders, traceRows, "Traceability appendix", DocumentElementConfidence.Confirmed));
        elements.Add(new HeadingElement("Open questions / limitations", 2));
        if (unavailable is not null) elements.Add(new ClassifiedParagraphElement("AI unavailable; this document contains deterministic extracted facts only.", "Extracted"));
        if (facts.Count == 0) elements.Add(new ClassifiedParagraphElement("Not found in analysed inputs.", "Extracted"));
        var metadata = new DocumentMetadata(Title, _projectName, "D01", "1.0", created, Status: "Draft");
        return new DocumentModel(metadata, new[] { new DocumentSection("Project Overview", elements, bundle.Facts.Select(f => f.FactId).ToArray()) });
    }

    private static string ComputeCacheKey(string model, EvidenceBundle bundle)
    {
        var claimsFingerprint = bundle.Claims.Count == 0
            ? "noclaims"
            : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("|", bundle.Claims.Select(c => $"{c.ClaimId}:{c.Status}:{c.Text}")))))[..16];
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{PromptTemplateVersion}|{model}|{bundle.BundleId}|{claimsFingerprint}|{bundle.MaxInputTokens}|{SectionId}")));
    }
    private static TableRow Row(string a, string b) => new(new[] { Cell(a), Cell(SecretMasker.Mask(b)) });
    private static TableCell Cell(string value) => new(SecretMasker.Mask(value));
    private sealed record CacheEntry(string Provider, string Model, DateTimeOffset Timestamp, int? InputTokens, int? OutputTokens, string Source, string OutputJson);
}
