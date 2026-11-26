using System.Text.Json;
using AppBrief.Contracts.Generation;
using AppBrief.Core.Contracts;

namespace AppBrief.Core.Providers;

internal static class ProviderSchemaValidation
{
    private static readonly ContractSchemaValidator Validator = new();

    public static IReadOnlyList<string> GetErrors(GenerationRequest request, string? outputJson)
    {
        if (string.IsNullOrWhiteSpace(request.JsonSchemaName) ||
            !string.Equals(request.JsonSchemaName, "AISectionOutput", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(request.JsonSchemaName, "ai-section-output.schema.json", StringComparison.OrdinalIgnoreCase))
        {
            return Array.Empty<string>();
        }

        if (outputJson is null)
        {
            return new[] { "Response content was empty." };
        }

        var result = Validator.ValidateJson(ContractSchema.AISectionOutput, outputJson);
        return result.IsValid ? Array.Empty<string>() : result.Errors;
    }
}
