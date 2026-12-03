using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Generation;
using AppBrief.Contracts.Serialization;
using AppBrief.Core.Contracts;
using AppBrief.Documents.Validation;
using NUnit.Framework;
using GenFactRecord = AppBrief.Contracts.Generation.FactRecord;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class Phase1RisksSecurityRelevanceTests
{
    private static readonly string[] Fact1Array = ["F1"];
    private static readonly string[] Fact2Array = ["F2"];
    private static readonly string[] Fact1CapArray = ["FACT-1"];
    private static readonly string[] OtherBundleFactArray = ["FACT-OTHER-BUNDLE"];
    private static readonly string[] BundleFactIds = ["FACT-1", "FACT-2", "FACT-3"];
    private static readonly string[] ExpectedSt2 = ["ST-2"];
    private static readonly string[] ExpectedSt1St2 = ["ST-1", "ST-2"];

    [Test]
    public void SectionRelevanceGate_AllowsTargetFrameworkOnceInArchitecture_RejectsElsewhere()
    {
        var statements = new[]
        {
            new AISectionStatement("ST-1", "ITM.Business targets .NET Framework 4.8 (csproj).", "EvidenceBased", Fact1Array, Array.Empty<string>(), 0.9, false),
            new AISectionStatement("ST-2", "ITM.Web targets .NET Framework 4.8 (csproj).", "EvidenceBased", Fact2Array, Array.Empty<string>(), 0.9, false)
        };

        var archIssues = SectionRelevanceGate.Check("architecture", statements);
        var riskIssues = SectionRelevanceGate.Check("risks-decisions", statements);
        var errorIssues = SectionRelevanceGate.Check("error-security", statements);

        Assert.Multiple(() =>
        {
            Assert.That(archIssues.Select(i => i.StatementId), Is.EqualTo(ExpectedSt2));
            Assert.That(archIssues[0].Rule, Is.EqualTo("duplicate-target-framework"));
            Assert.That(riskIssues.Select(i => i.StatementId), Is.EqualTo(ExpectedSt1St2));
            Assert.That(errorIssues.Select(i => i.StatementId), Is.EqualTo(ExpectedSt1St2));
        });
    }

    [Test]
    public void SectionRelevanceGate_RejectsOffTopicStatementsInRisksAndErrorSecurity()
    {
        var offTopic = new[]
        {
            new AISectionStatement("ST-1", "OrdersHelper defines three public string properties.", "EvidenceBased", Fact1Array, Array.Empty<string>(), 0.9, false)
        };

        Assert.Multiple(() =>
        {
            Assert.That(SectionRelevanceGate.Check("risks-decisions", offTopic), Has.Count.EqualTo(1));
            Assert.That(SectionRelevanceGate.Check("error-security", offTopic), Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void CitationValidator_DoesNotDowngradeToUnknown_WhenAnchorIsSupportedInSameBundle()
    {
        var f1 = new EvidenceFact("FACT-1", "Project", "ITM.Business", "ITM.Business project (.csproj)", Array.Empty<EvidenceSourceReference>());
        var f2 = new EvidenceFact("FACT-2", "Project", "ITM.Web", "ITM.Web project (.csproj)", Array.Empty<EvidenceSourceReference>());
        var f3 = new EvidenceFact("FACT-3", "ServiceOperation", "ChatBotService.Ask", "ASMX ChatBotService Ask operation", Array.Empty<EvidenceSourceReference>());

        var bundle = new EvidenceBundle(
            "bundle-1",
            "proj-1",
            "Architecture",
            new[] { f1, f2, f3 },
            Array.Empty<EvidenceClaim>(),
            BundleFactIds,
            Array.Empty<string>(),
            4000,
            "Hld.architecture.v2",
            DateTimeOffset.UnixEpoch);

        var factStore = new Dictionary<string, GenFactRecord>(StringComparer.Ordinal)
        {
            ["FACT-1"] = new("FACT-1", "Project", "ITM.Business", "ITM.Business"),
            ["FACT-2"] = new("FACT-2", "Project", "ITM.Web", "ITM.Web"),
            ["FACT-3"] = new("FACT-3", "ServiceOperation", "ChatBotService.Ask", "ASMX ChatBotService Ask")
        };

        var output = new AISectionOutput(
            "bundle-1",
            "architecture",
            "Architecture overview",
            new List<AISectionStatement>
            {
                new("ST-1", "The solution includes `ITM.Business`, `ITM.Web`, and ASMX `ChatBotService` operations.", "EvidenceBased", Fact1CapArray, Array.Empty<string>(), 0.9, false)
            },
            new List<string>(),
            new List<string>());

        var validator = new CitationValidator(new ContractSchemaValidator());
        var result = validator.Validate(output, bundle, factStore, new Dictionary<string, ClaimRecord>());

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.AcceptedStatementCount, Is.EqualTo(1));
            Assert.That(output.Statements[0].Classification, Is.EqualTo("EvidenceBased"));
            Assert.That(output.Statements[0].ReviewRequired, Is.False);
        });
    }

    [Test]
    public void CitationValidator_RejectsAndDowngrades_WhenAnchorHasNoSupportingFactInBundle()
    {
        var f1 = new EvidenceFact("FACT-1", "Project", "ITM.Business", "ITM.Business project (.csproj)", Array.Empty<EvidenceSourceReference>());
        var bundle = new EvidenceBundle(
            "bundle-1",
            "proj-1",
            "Architecture",
            new[] { f1 },
            Array.Empty<EvidenceClaim>(),
            Fact1CapArray,
            Array.Empty<string>(),
            4000,
            "Hld.architecture.v2",
            DateTimeOffset.UnixEpoch);

        var factStore = new Dictionary<string, GenFactRecord>(StringComparer.Ordinal)
        {
            ["FACT-1"] = new("FACT-1", "Project", "ITM.Business", "ITM.Business")
        };

        var output = new AISectionOutput(
            "bundle-1",
            "architecture",
            "Architecture overview",
            new List<AISectionStatement>
            {
                new("ST-1", "The solution integrates with `UnrelatedGhostService`.", "EvidenceBased", Fact1CapArray, Array.Empty<string>(), 0.9, false)
            },
            new List<string>(),
            new List<string>());

        var validator = new CitationValidator(new ContractSchemaValidator());
        var result = validator.Validate(output, bundle, factStore, new Dictionary<string, ClaimRecord>());

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Issues.Any(i => i.Code == CitationIssueCodes.AnchorMismatch), Is.True);
            Assert.That(output.Statements[0].Classification, Is.EqualTo("Unknown"));
            Assert.That(output.Statements[0].ReviewRequired, Is.True);
        });
    }

    [Test]
    public void CitationValidator_RejectsAndDowngradesOutOfBundle_WhenCitingFactFromDifferentBundle()
    {
        var f1 = new EvidenceFact("FACT-1", "Project", "ITM.Business", "ITM.Business project (.csproj)", Array.Empty<EvidenceSourceReference>());
        var bundle = new EvidenceBundle(
            "bundle-1",
            "proj-1",
            "Architecture",
            new[] { f1 },
            Array.Empty<EvidenceClaim>(),
            Fact1CapArray,
            Array.Empty<string>(),
            4000,
            "Hld.architecture.v2",
            DateTimeOffset.UnixEpoch);

        var factStore = new Dictionary<string, GenFactRecord>(StringComparer.Ordinal)
        {
            ["FACT-1"] = new("FACT-1", "Project", "ITM.Business", "ITM.Business"),
            ["FACT-OTHER-BUNDLE"] = new("FACT-OTHER-BUNDLE", "ServiceOperation", "ChatBotService.Ask", "ChatBotService.Ask")
        };

        var output = new AISectionOutput(
            "bundle-1",
            "architecture",
            "Architecture overview",
            new List<AISectionStatement>
            {
                new("ST-1", "The system exposes `ChatBotService.Ask`.", "EvidenceBased", OtherBundleFactArray, Array.Empty<string>(), 0.9, false)
            },
            new List<string>(),
            new List<string>());

        var validator = new CitationValidator(new ContractSchemaValidator());
        var result = validator.Validate(output, bundle, factStore, new Dictionary<string, ClaimRecord>());

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Issues.Any(i => i.Code == CitationIssueCodes.OutOfBundle), Is.True);
            Assert.That(output.Statements[0].Classification, Is.EqualTo("Unknown"));
            Assert.That(output.Statements[0].ReviewRequired, Is.True);
        });
    }

    [Test]
    public void DeterministicRules_SecretConfig_ListsKeyNamesOnly_NeverSecretValues()
    {
        const string canarySecret = "CANARY_SECRET_VALUE_999123";
        var fact = new Fact(
            EntityIdGenerator.Compute(EntityType.ConfigurationSetting, "ITM.Web:appSettings:ApiSecret"),
            EntityType.ConfigurationSetting,
            "ITM.Web:appSettings:ApiSecret",
            "ApiSecret",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "ITM.Web/Web.config", LineNumber: 14),
            "ConfigFileParser",
            "1.0",
            "h",
            $"{{\"Section\":\"appSettings\",\"Key\":\"ApiSecret\",\"Value\":\"{canarySecret}\"}}");

        var findings = DeterministicRiskSecurityRules.Evaluate("risks-decisions", new[] { fact });

        Assert.Multiple(() =>
        {
            Assert.That(findings, Has.Count.EqualTo(1));
            Assert.That(findings[0].Text, Does.Contain("ApiSecret"));
            Assert.That(findings[0].Text, Does.Contain("ITM.Web/Web.config:14"));
            Assert.That(findings[0].Text, Does.Contain("to verify"));
            Assert.That(findings[0].Text, Does.Not.Contain("vulnerable").IgnoreCase);
            Assert.That(findings[0].Text, Does.Not.Contain(canarySecret));
        });
    }

    [Test]
    public void DeterministicRules_PresentationSql_DetectsLayeringRisk()
    {
        var fact = new Fact(
            EntityIdGenerator.Compute(EntityType.Integration, "ITM.Web:data:Default.aspx.cs:42:Orders"),
            EntityType.Integration,
            "ITM.Web:data:ITM.Web/Default.aspx.cs:42:Orders",
            "SqlCommand:SELECT * FROM Orders",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "ITM.Web/Default.aspx.cs", LineNumber: 42),
            "Roslyn",
            "1.0",
            "h");

        var findings = DeterministicRiskSecurityRules.Evaluate("risks-decisions", new[] { fact });

        Assert.Multiple(() =>
        {
            Assert.That(findings, Has.Count.EqualTo(1));
            Assert.That(findings[0].Text, Does.Contain("Data access from presentation layer (layering)"));
            Assert.That(findings[0].Text, Does.Contain("ITM.Web/Default.aspx.cs:42"));
            Assert.That(findings[0].Text, Does.Contain("to verify"));
        });
    }

    [Test]
    public void DeterministicRules_FileUploadInWeb_FlagsUploadValidation()
    {
        var fact = new Fact(
            EntityIdGenerator.Compute(EntityType.Member, "ITM.Web:Upload.aspx.cs:UploadButton_Click"),
            EntityType.Member,
            "ITM.Web:Upload.aspx.cs:FileUpload.SaveAs",
            "FileUpload.SaveAs",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "ITM.Web/Upload.aspx.cs", LineNumber: 27),
            "Roslyn",
            "1.0",
            "h");

        var findings = DeterministicRiskSecurityRules.Evaluate("risks-decisions", new[] { fact });

        Assert.Multiple(() =>
        {
            Assert.That(findings, Has.Count.EqualTo(1));
            Assert.That(findings[0].Text, Does.Contain("upload validation and storage location"));
            Assert.That(findings[0].Text, Does.Contain("ITM.Web/Upload.aspx.cs:27"));
            Assert.That(findings[0].Text, Does.Contain("to verify"));
        });
    }

    [Test]
    public void DeterministicRules_DiagnosticPage_FlagsProductionExclusion()
    {
        var fact = new Fact(
            EntityIdGenerator.Compute(EntityType.Page, "ITM.Web/diag.aspx"),
            EntityType.Page,
            "ITM.Web/diag.aspx",
            "diag.aspx",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "ITM.Web/diag.aspx", LineNumber: 1),
            "WebFormsMarkup",
            "1.0",
            "h");

        var findings = DeterministicRiskSecurityRules.Evaluate("risks-decisions", new[] { fact });

        Assert.Multiple(() =>
        {
            Assert.That(findings, Has.Count.EqualTo(1));
            Assert.That(findings[0].Text, Does.Contain("confirm excluded from production"));
            Assert.That(findings[0].Text, Does.Contain("ITM.Web/diag.aspx:1"));
        });
    }

    [Test]
    public void DeterministicRules_AsmxEndpoint_LabelsSoapOnlyWithEvidence()
    {
        var plainAsmx = new Fact(
            EntityIdGenerator.Compute(EntityType.ServiceOperation, "ChatBotService.asmx:Ask"),
            EntityType.ServiceOperation,
            "ChatBotService.asmx:Ask",
            "ChatBotService.Ask",
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: "ITM.Web/ChatBotService.asmx.cs", LineNumber: 19),
            "WebServices",
            "1.0",
            "h");

        var soapAsmx = plainAsmx with
        {
            DisplayDataJson = "{\"Binding\":\"SOAP\",\"Attribute\":\"WebMethod\"}"
        };

        var plainFindings = DeterministicRiskSecurityRules.Evaluate("risks-decisions", new[] { plainAsmx });
        var soapFindings = DeterministicRiskSecurityRules.Evaluate("risks-decisions", new[] { soapAsmx });

        Assert.Multiple(() =>
        {
            Assert.That(plainFindings[0].Text, Does.Contain("ASMX web service"));
            Assert.That(plainFindings[0].Text, Does.Not.Contain("SOAP"));
            Assert.That(plainFindings[0].Text, Does.Contain("to verify authentication/authorization"));
            Assert.That(soapFindings[0].Text, Does.Contain("SOAP"));
        });
    }

    [Test]
    public void DeterministicRules_SecurityAndLoggerTypes_ListedInErrorSecurityWithLocations()
    {
        var facts = new[]
        {
            new Fact(EntityIdGenerator.Compute(EntityType.Type, "ITM.Web.CsrfTokenValidator"), EntityType.Type, "ITM.Web.CsrfTokenValidator", "CsrfTokenValidator", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(FilePath: "ITM.Web/Security/CsrfTokenValidator.cs", LineNumber: 10), "Roslyn", "1.0", "h"),
            new Fact(EntityIdGenerator.Compute(EntityType.Type, "ITM.Business.AuthorizationService"), EntityType.Type, "ITM.Business.AuthorizationService", "AuthorizationService", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(FilePath: "ITM.Business/AuthorizationService.cs", LineNumber: 15), "Roslyn", "1.0", "h"),
            new Fact(EntityIdGenerator.Compute(EntityType.Type, "ITM.Business.PagePermissionGuard"), EntityType.Type, "ITM.Business.PagePermissionGuard", "PagePermissionGuard", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(FilePath: "ITM.Business/PagePermissionGuard.cs", LineNumber: 22), "Roslyn", "1.0", "h"),
            new Fact(EntityIdGenerator.Compute(EntityType.Type, "ITM.Core.AppLogger"), EntityType.Type, "ITM.Core.AppLogger", "AppLogger", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(FilePath: "ITM.Core/AppLogger.cs", LineNumber: 8), "Roslyn", "1.0", "h")
        };

        var findings = DeterministicRiskSecurityRules.Evaluate("error-security", facts);

        Assert.Multiple(() =>
        {
            Assert.That(findings, Has.Count.EqualTo(4));
            Assert.That(findings.Any(f => f.Text.Contains("CsrfTokenValidator", StringComparison.Ordinal) && f.Text.Contains("ITM.Web/Security/CsrfTokenValidator.cs:10", StringComparison.Ordinal)), Is.True);
            Assert.That(findings.Any(f => f.Text.Contains("AuthorizationService", StringComparison.Ordinal) && f.Text.Contains("ITM.Business/AuthorizationService.cs:15", StringComparison.Ordinal)), Is.True);
            Assert.That(findings.Any(f => f.Text.Contains("PagePermissionGuard", StringComparison.Ordinal) && f.Text.Contains("ITM.Business/PagePermissionGuard.cs:22", StringComparison.Ordinal)), Is.True);
            Assert.That(findings.Any(f => f.Text.Contains("AppLogger", StringComparison.Ordinal) && f.Text.Contains("ITM.Core/AppLogger.cs:8", StringComparison.Ordinal)), Is.True);
        });
    }
}
