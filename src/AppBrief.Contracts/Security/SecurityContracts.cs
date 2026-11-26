namespace AppBrief.Contracts.Security;

/// <summary>
/// Operational mode indicating connectivity rules for analysis and authoring.
/// </summary>
public enum ProcessingMode
{
    /// <summary>
    /// Strict offline mode: zero outbound network calls, local models or deterministic only.
    /// </summary>
    OfflineLocal,

    /// <summary>
    /// Cloud allowed: external AI endpoints permitted if explicitly opted in per project.
    /// </summary>
    CloudAllowed
}

/// <summary>
/// Enforces cloud-restriction rules and project-level isolation (FR-SEC-01, FR-SEC-02, AT-18).
/// </summary>
public interface ICloudGuard
{
    /// <summary>
    /// Gets the global active processing mode.
    /// </summary>
    ProcessingMode ActiveMode { get; }

    /// <summary>
    /// Determines whether cloud AI transmission is permitted for the given project.
    /// </summary>
    /// <param name="projectId">Unique project identifier.</param>
    /// <returns>True if explicitly opted in; false by default.</returns>
    bool IsCloudAllowed(string projectId);
}

/// <summary>
/// Service responsible for masking sensitive values (passwords, tokens, connection strings) (FR-QG-05, FR-SET-03).
/// </summary>
public interface ISecretMasker
{
    /// <summary>
    /// Replaces detected credentials, keys, and tokens with masked placeholder representations.
    /// </summary>
    /// <param name="input">Raw text content.</param>
    /// <returns>Sanitized text safe for logs, prompts, or export.</returns>
    string MaskSecrets(string input);
}

/// <summary>Stores named secrets encrypted for the current Windows user.</summary>
public interface ISecureSecretStore
{
    /// <summary>Encrypts and persists a secret under a stable application key.</summary>
    void Save(string key, string secret);

    /// <summary>Reads and decrypts a secret, returning false when no value is stored.</summary>
    bool TryGet(string key, out string? secret);

    /// <summary>Removes a stored secret when present.</summary>
    void Remove(string key);
}
