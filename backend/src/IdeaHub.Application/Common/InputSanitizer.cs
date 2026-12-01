using System.Text.RegularExpressions;

namespace IdeaHub.Application.Common;

/// <summary>
/// Sanitizes plain-text user inputs against script injection, dangerous HTML tags, and control characters.
/// </summary>
public static partial class InputSanitizer
{
    public static string SanitizePlainText(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var withoutScripts = ScriptOrStyleBlockRegex().Replace(input, " ");
        var withoutTags = HtmlTagRegex().Replace(withoutScripts, " ");
        var withoutProtocols = DangerousProtocolRegex().Replace(withoutTags, string.Empty);
        var withoutControlChars = ControlCharsRegex().Replace(withoutProtocols, string.Empty);

        return MultiWhitespaceRegex().Replace(withoutControlChars.Trim(), " ");
    }

    public static bool ContainsDangerousMarkup(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        return ScriptOrStyleBlockRegex().IsMatch(input) ||
               DangerousProtocolRegex().IsMatch(input) ||
               InlineEventHandlerRegex().IsMatch(input);
    }

    [GeneratedRegex(@"<\s*(script|style|iframe|object|embed)[^>]*>[\s\S]*?<\s*/\s*\1\s*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ScriptOrStyleBlockRegex();

    [GeneratedRegex(@"<[^>]+>", RegexOptions.CultureInvariant)]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"(javascript|vbscript|data\s*:\s*text/html)\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DangerousProtocolRegex();

    [GeneratedRegex(@"\bon[a-z]{2,20}\s*=", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InlineEventHandlerRegex();

    [GeneratedRegex(@"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]", RegexOptions.CultureInvariant)]
    private static partial Regex ControlCharsRegex();

    [GeneratedRegex(@"[ \t\r\n]+", RegexOptions.CultureInvariant)]
    private static partial Regex MultiWhitespaceRegex();
}
