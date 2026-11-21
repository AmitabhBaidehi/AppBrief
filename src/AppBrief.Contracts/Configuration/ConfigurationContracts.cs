namespace AppBrief.Contracts.Configuration;

/// <summary>
/// Centralized product identity definition (FR-CUS-01, Section 17.1).
/// </summary>
public interface IProductIdentity
{
    /// <summary>
    /// The official product brand name.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// The official product tagline.
    /// </summary>
    string Tagline { get; }
}
