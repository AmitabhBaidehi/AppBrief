using AppBrief.Contracts.Configuration;

namespace AppBrief.Core.Identity;

/// <summary>
/// Canonical source of truth for the product identity.
/// </summary>
public sealed class ProductIdentity : IProductIdentity
{
    /// <summary>
    /// Singleton instance of the canonical product identity.
    /// </summary>
    public static readonly ProductIdentity Instance = new();

    private ProductIdentity()
    {
    }

    /// <inheritdoc />
    public string Name => "AppBrief";

    /// <inheritdoc />
    public string Tagline => "Discover. Understand. Document.";
}
