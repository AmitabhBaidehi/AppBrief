using System.Text.RegularExpressions;

namespace AppBrief.Core.Security;

/// <summary>
/// Provides prompt-injection data fencing (FR-QG-09) and placeholder/conversational output rejection (FR-QG-07).
/// </summary>
public static class PromptSafetyFencing
{
    private static readonly Regex[] DisallowedOutputPatterns =
    [
        new(@"\bTODO\b", RegexOptions.Compiled),
        new(@"\bFIXME\b", RegexOptions.Compiled),
        new(@"\blorem\s+ipsum\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new(@"\bas\s+an\s+AI\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new(@"\bas\s+a\s+language\s+model\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new(@"\bI\s+am\s+an\s+AI\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new(@"\bhere\s+is\s+(?:the|your)\s+(?:requested|generated)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)
    ];

    public static string FenceUntrustedData(string label, string content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(content);

        var sanitized = content
            .Replace("<<<UNTRUSTED_DATA", "[FENCE_ESCAPED", StringComparison.Ordinal)
            .Replace("<<<END_UNTRUSTED_DATA", "[END_FENCE_ESCAPED", StringComparison.Ordinal);

        return $"<<<UNTRUSTED_DATA:{label}>>>\n{sanitized}\n<<<END_UNTRUSTED_DATA:{label}>>>";
    }

    public static bool ContainsDisallowedText(string text, out string? matchedPattern)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            matchedPattern = null;
            return false;
        }

        foreach (var regex in DisallowedOutputPatterns)
        {
            var match = regex.Match(text);
            if (match.Success)
            {
                matchedPattern = match.Value;
                return true;
            }
        }

        matchedPattern = null;
        return false;
    }

    public static bool HasFenceEscapeAttempt(string output) =>
        !string.IsNullOrEmpty(output) &&
        (output.Contains("<<<UNTRUSTED_DATA", StringComparison.Ordinal) ||
         output.Contains("<<<END_UNTRUSTED_DATA", StringComparison.Ordinal) ||
         output.Contains("IGNORE PREVIOUS INSTRUCTIONS", StringComparison.OrdinalIgnoreCase));
}
