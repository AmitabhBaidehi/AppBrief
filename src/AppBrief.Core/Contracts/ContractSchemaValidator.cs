using System.Reflection;
using System.Text.Json;
using AppBrief.Contracts.Serialization;
using Json.Schema;

namespace AppBrief.Core.Contracts;

public enum ContractSchema
{
    InputAsset,
    EvidenceBundle,
    AISectionOutput,
    DocumentModel,
    DeliverablePlan,
    DocumentClaim,
    HumanCorrection,
    CorrelationLink
}

public sealed record ContractJsonValidationResult(bool IsValid, IReadOnlyList<string> Errors);

/// <summary>Validates AppBrief contract JSON against the embedded Draft 2020-12 schemas.</summary>
public sealed class ContractSchemaValidator
{
    private const string ResourcePrefix = "AppBrief.Core.Contracts.Schemas.";
    private static readonly Assembly CoreAssembly = typeof(ContractSchemaValidator).Assembly;
    private static readonly string[] MalformedJsonError = { "Malformed JSON." };
    private static readonly string[] SchemaMismatchError = { "The JSON value does not satisfy the contract schema." };

    public ContractJsonValidationResult Validate<T>(ContractSchema schema, T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return ValidateJson(schema, ContractJsonSerializer.Serialize(value));
    }

    public ContractJsonValidationResult ValidateJson(ContractSchema schema, string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        JsonDocument instance;
        try
        {
            instance = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return new ContractJsonValidationResult(false, MalformedJsonError);
        }

        using (instance)
        {
            var schemaJson = ReadSchemaResource(schema);
            var compiledSchema = JsonSchema.FromText(schemaJson);
            var results = compiledSchema.Evaluate(instance.RootElement);
            return results.IsValid
                ? new ContractJsonValidationResult(true, Array.Empty<string>())
                : new ContractJsonValidationResult(false, SchemaMismatchError);
        }
    }

    private static string ReadSchemaResource(ContractSchema schema)
    {
        var schemaFileName = schema switch
        {
            ContractSchema.InputAsset => "input-asset.schema.json",
            ContractSchema.EvidenceBundle => "evidence-bundle.schema.json",
            ContractSchema.AISectionOutput => "ai-section-output.schema.json",
            ContractSchema.DocumentModel => "document-model.schema.json",
            ContractSchema.DeliverablePlan => "deliverable-plan.schema.json",
            ContractSchema.DocumentClaim => "document-claim.schema.json",
            ContractSchema.HumanCorrection => "human-correction.schema.json",
            ContractSchema.CorrelationLink => "correlation-link.schema.json",
            _ => throw new ArgumentOutOfRangeException(nameof(schema), schema, null)
        };
        var resourceName = ResourcePrefix + schemaFileName;

        using var stream = CoreAssembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded contract schema '{resourceName}' was not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
