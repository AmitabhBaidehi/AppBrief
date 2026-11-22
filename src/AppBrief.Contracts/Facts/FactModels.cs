using System.Security.Cryptography;
using System.Text;
using AppBrief.Contracts.Facts;

namespace AppBrief.Contracts.Facts;

/// <summary>
/// Precedence ordering layers for facts per FR-FAC-09 and FR-FAC-10.
/// Precedence resolution: HumanApproved (4) > UserCorrection (3) > Extracted (2) > AiInference (1).
/// </summary>
public enum FactLayer
{
    /// <summary>
    /// Default unset layer.
    /// </summary>
    None = 0,

    /// <summary>
    /// Synthesized via AI reasoning or semantic heuristics (precedence level 1).
    /// </summary>
    AiInference = 1,

    /// <summary>
    /// Deterministically extracted from source code or database schema (precedence level 2).
    /// </summary>
    Extracted = 2,

    /// <summary>
    /// Manual override or correction supplied by the user (precedence level 3).
    /// </summary>
    UserCorrection = 3,

    /// <summary>
    /// Validated and approved by an architect or human reviewer (precedence level 4 - highest).
    /// </summary>
    HumanApproved = 4
}

/// <summary>
/// Natural key specification for deterministic Entity ID computation (FR-FACT-01, FR-FACT-03).
/// </summary>
public static class EntityIdGenerator
{
    /// <summary>
    /// Computes a stable, deterministic SHA-256 identifier for an entity based on its entity type and natural key.
    /// The scheme is invariant across runs, platforms, insertion order, and cultures.
    /// Format: "{entityType}_{sha256Hex(entityType.Trim().ToUpperInvariant() + ':' + naturalKey.Trim())[..24]}"
    /// </summary>
    public static EntityId Compute(string entityType, string naturalKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        ArgumentException.ThrowIfNullOrWhiteSpace(naturalKey);

        var canonicalType = entityType.Trim().ToUpperInvariant();
        var canonicalKey = naturalKey.Trim();
        var payload = $"{canonicalType}:{canonicalKey}";

        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        var hex = Convert.ToHexStringLower(hashBytes);
        return new EntityId($"{canonicalType}_{hex[..24]}");
    }

    /// <summary>
    /// Computes a stable, deterministic SHA-256 identifier for an entity based on its strongly-typed EntityType enum and natural key.
    /// </summary>
    public static EntityId Compute(EntityType entityType, string naturalKey)
    {
        return Compute(entityType.ToString(), naturalKey);
    }
}

/// <summary>
/// Represents an entity record persisted in the Fact Store.
/// Configuration settings must never contain raw secrets (FR-QG-05).
/// </summary>
public sealed record EntityRecord(
    EntityId Id,
    string EntityType,
    string NaturalKey,
    string Name,
    string? DisplayDataJson = null);

/// <summary>
/// Represents a directed relationship connecting two entities.
/// </summary>
public sealed record RelationshipRecord(
    EntityId SourceId,
    EntityId TargetId,
    string RelationshipType,
    string? MetadataJson = null);

/// <summary>
/// Represents the complete provenance metadata for an entity or fact.
/// </summary>
public sealed record ProvenanceRecord(
    EntityId EntityId,
    FactLayer Layer,
    ConfidenceLabel Confidence,
    string ExtractionMethod,
    string RunVersion,
    string SourceHash,
    SourceLocation Location);
