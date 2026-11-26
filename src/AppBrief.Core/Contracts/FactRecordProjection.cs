using AppBrief.Contracts.Facts;
using ContractFactRecord = AppBrief.Contracts.Generation.FactRecord;

namespace AppBrief.Core.Contracts;

/// <summary>Creates a read-only search projection without changing the persisted Fact Store model.</summary>
public static class FactRecordProjection
{
    public static ContractFactRecord FromFact(Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);

        var searchText = string.IsNullOrWhiteSpace(fact.DisplayDataJson)
            ? fact.Name
            : $"{fact.Name} {fact.DisplayDataJson}";

        return new ContractFactRecord(
            fact.Id.Value,
            fact.Type.ToString(),
            fact.Name,
            searchText);
    }
}
