using System.Text;
using System.Text.RegularExpressions;

namespace ShiYing.Core;

public static class DouyinLink
{
    private const string TrailingPunctuation = ".,;:!?、。，）)】]}>\"'`";

    private static readonly Regex UrlRegex = new(@"https?://[A-Za-z0-9._~:/?#@!$&'*+,;=%-]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex[] IdPatterns =
    {
        new(@"/video/([0-9]{10,25})", RegexOptions.Compiled | RegexOptions.CultureInvariant),
        new(@"/note/([0-9]{10,25})", RegexOptions.Compiled | RegexOptions.CultureInvariant),
        new(@"/share/video/([0-9]{10,25})", RegexOptions.Compiled | RegexOptions.CultureInvariant),
        new(@"/share/note/([0-9]{10,25})", RegexOptions.Compiled | RegexOptions.CultureInvariant),
        new(@"/share/forward/([0-9]{10,25})", RegexOptions.Compiled | RegexOptions.CultureInvariant),
        new(@"modal_id=([0-9]{10,25})", RegexOptions.Compiled | RegexOptions.CultureInvariant),
        new(@"item_ids=([0-9]{10,25})", RegexOptions.Compiled | RegexOptions.CultureInvariant),
        new(@"aweme_id=([0-9]{10,25})", RegexOptions.Compiled | RegexOptions.CultureInvariant),
        new("\"aweme_id\"\\s*:\\s*\"([0-9]{10,25})\"", RegexOptions.Compiled | RegexOptions.CultureInvariant),
        new("\"itemId\"\\s*:\\s*\"([0-9]{10,25})\"", RegexOptions.Compiled | RegexOptions.CultureInvariant),
        new("\"item_id\"\\s*:\\s*\"([0-9]{10,25})\"", RegexOptions.Compiled | RegexOptions.CultureInvariant),
    };

    private static readonly Regex FallbackId = new(@"/([0-9]{15,25})(?:[/?#""']|$)", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static List<string> ExtractLinks(string text)
    {
        var links = new List<string>();
        foreach (Match match in UrlRegex.Matches(text))
        {
            string link = match.Value;
            int end = link.Length;
            while (end > 0 && TrailingPunctuation.Contains(link[end - 1])) end--;
            link = link[..end];
            if (link.Length > 0 && !links.Contains(link)) links.Add(link);
        }
        return links;
    }

    public static bool IsDouyin(string link)
    {
        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
        string host = uri.Host.ToLowerInvariant();
        foreach (string domain in new[] { "douyin.com", "iesdouyin.com" })
        {
            if (host == domain || host.EndsWith("." + domain, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    public static string? AwemeId(string text)
    {
        foreach (var pattern in IdPatterns)
        {
            var match = pattern.Match(text);
            if (match.Success) return match.Groups[1].Value;
        }
        if (text.Contains("douyin.com", StringComparison.Ordinal) || text.Contains("iesdouyin.com", StringComparison.Ordinal))
        {
            var fallback = FallbackId.Match(text);
            if (fallback.Success) return fallback.Groups[1].Value;
        }
        if (text.Length is >= 15 and <= 25 && text.All(c => c is >= '0' and <= '9')) return text;
        return null;
    }

    public static List<string> ExtractInputs(string text)
    {
        var links = ExtractLinks(text).Where(IsDouyin).ToList();
        if (links.Count > 0) return links;
        string trimmed = text.Trim();
        string? id = AwemeId(trimmed);
        if (id is not null && id == trimmed) return new List<string> { id };
        return new List<string>();
    }
}
