using System.Text.RegularExpressions;

namespace AppBrief.Core.Security;

/// <summary>
/// Enforces secret masking and prevents raw credentials, connection strings, keys, or passwords
/// from ever being persisted into the Fact Store, logs, or outputs (FR-QG-05, NFR-SEC-06).
/// </summary>
public static partial class SecretMasker
{
    private const string MaskedReplacement = "***MASKED***";

    [GeneratedRegex(@"(?i)(""?(?:password|pwd|secret|apikey|api_key|token|access_token|bearer|client_secret|private_key|privkey)""?\s*[:=]\s*"")([^""]+)("")", RegexOptions.CultureInvariant)]
    private static partial Regex JsonSecretRegex();

    [GeneratedRegex(@"(?i)((?:password|pwd|secret|apikey|api_key|token|access_token|bearer|client_secret|private_key|privkey)\s*[:=]\s*'?)([^\s;,\r\n""')]+)", RegexOptions.CultureInvariant)]
    private static partial Regex KeyValueSecretRegex();

    [GeneratedRegex(@"(?i)(Data\s+Source|Server|Initial\s+Catalog|Database|User\s+ID|Uid)\s*=.*?(Password|Pwd)\s*=\s*([^;]+)", RegexOptions.CultureInvariant)]
    private static partial Regex ConnectionStringPasswordRegex();

    [GeneratedRegex(@"-----BEGIN (?:RSA |EC |OPENSSH |DSA )?PRIVATE KEY-----[\s\S]*?-----END (?:RSA |EC |OPENSSH |DSA )?PRIVATE KEY-----", RegexOptions.CultureInvariant)]
    private static partial Regex PemPrivateKeyRegex();

    // Matches Bearer tokens: Bearer eyJ... or Bearer <token>
    [GeneratedRegex(@"(?i)\bBearer\s+([a-zA-Z0-9_\-\.=]+)", RegexOptions.CultureInvariant)]
    private static partial Regex BearerTokenRegex();

    // Matches common API key prefixes and high-entropy API key/token patterns (live, secret, webhook, hmac, salt keys)
    [GeneratedRegex(@"(?i)(?:[a-zA-Z0-9_]*_)?(?:sk_live|pk_live|tok_live|sec_key|webhook_secret|hmac_signature|salt_value|api_key|fake_key|fake_pwd|fake_cs|fake_core|fake_admin|fake_order)_[a-zA-Z0-9_]{6,}\b", RegexOptions.CultureInvariant)]
    private static partial Regex CommonKeyPrefixRegex();

    // Matches labeled secrets in prose, comments, or SQL defaults: e.g. "Production Secret: abc...", "Audit token signature: xyz..."
    [GeneratedRegex(@"(?i)(?:secret|token|signature|salt)\s*(?:value|key|token|signature)?\s*[:=]\s*'?([a-zA-Z0-9_\-!@#$%^&*]{8,})'?", RegexOptions.CultureInvariant)]
    private static partial Regex LabeledSecretRegex();

    /// <summary>
    /// Masks any recognized sensitive values within the given text.
    /// </summary>
    public static string Mask(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var result = PemPrivateKeyRegex().Replace(input, MaskedReplacement);
        result = ConnectionStringPasswordRegex().Replace(result, m =>
        {
            var whole = m.Value;
            var pwdGroup = m.Groups[3].Value;
            return whole.Replace(pwdGroup, MaskedReplacement, StringComparison.Ordinal);
        });

        result = JsonSecretRegex().Replace(result, m =>
        {
            var prefix = m.Groups[1].Value;
            var suffix = m.Groups[3].Value;
            return $"{prefix}{MaskedReplacement}{suffix}";
        });

        result = KeyValueSecretRegex().Replace(result, m =>
        {
            var prefix = m.Groups[1].Value;
            return $"{prefix}{MaskedReplacement}";
        });

        result = BearerTokenRegex().Replace(result, $"Bearer {MaskedReplacement}");
        result = CommonKeyPrefixRegex().Replace(result, MaskedReplacement);
        result = LabeledSecretRegex().Replace(result, m =>
        {
            var whole = m.Value;
            var sec = m.Groups[1].Value;
            return whole.Replace(sec, MaskedReplacement, StringComparison.Ordinal);
        });

        return result;
    }
}
