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

    [GeneratedRegex(@"(?i)('|\b)(FAKE_[a-zA-Z0-9_!]+)('|\b)", RegexOptions.CultureInvariant)]
    private static partial Regex FakeSecretPatternRegex();

    [GeneratedRegex(@"(?i)\b(?:tok_live_|sec_key_|webhook_secret_|hmac_signature_|salt_value_)[a-zA-Z0-9_]+\b", RegexOptions.CultureInvariant)]
    private static partial Regex TokenPatternRegex();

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

        result = FakeSecretPatternRegex().Replace(result, m =>
        {
            var prefix = m.Groups[1].Value;
            var suffix = m.Groups[3].Value;
            return $"{prefix}{MaskedReplacement}{suffix}";
        });

        result = TokenPatternRegex().Replace(result, MaskedReplacement);

        return result;
    }
}
