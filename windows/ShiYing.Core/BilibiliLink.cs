using System.Text.RegularExpressions;

namespace ShiYing.Core;

/// <summary>一条哔哩哔哩视频指向某个分 P 的引用。</summary>
public sealed record BilibiliReference(string? Bvid, long? Aid, int Page)
{
    public static BilibiliReference FromBvid(string bvid, int page = 1) => new(bvid, null, Math.Max(page, 1));

    public static BilibiliReference FromAid(long aid, int page = 1) => new(null, aid, Math.Max(page, 1));
}

public sealed record BilibiliTarget
{
    public BilibiliReference? Reference { get; init; }

    /// <summary>b23.tv 之类的短链，需要联网跟随跳转才能得到 BV 号。</summary>
    public Uri? ShortLink { get; init; }

    public static BilibiliTarget Video(BilibiliReference reference) => new() { Reference = reference };

    public static BilibiliTarget Link(Uri url) => new() { ShortLink = url };
}

public static class BilibiliLink
{
    private const string TrailingPunctuation = ".,;:!?、。，）)】]}>\"'`";

    private static readonly Regex UrlRegex = new(@"https?://[A-Za-z0-9._~:/?#@!$&'*+,;=%-]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly string[] Hosts = { "bilibili.com", "b23.tv", "bili2233.cn" };

    private static readonly Regex BvidRegex = new("BV[0-9A-Za-z]{10}", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex AvRegex = new(@"\bav(\d{1,12})\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex PageRegex = new(@"[?&]p=(\d+)", RegexOptions.Compiled | RegexOptions.CultureInvariant);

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

    public static bool IsBilibili(string link)
    {
        if (!Uri.TryCreate(link, UriKind.Absolute, out Uri? uri)) return false;
        string host = uri.Host.ToLowerInvariant();
        foreach (string domain in Hosts)
        {
            if (host == domain || host.EndsWith("." + domain, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    /// <summary>不联网解析：从文本里取出视频引用（短链返回 .ShortLink，由客户端跟随跳转）。</summary>
    public static BilibiliTarget? TargetFrom(string text)
    {
        string trimmed = text.Trim();
        var links = ExtractLinks(trimmed);
        foreach (string link in links)
        {
            if (!IsBilibili(link)) continue;
            if (Uri.TryCreate(link, UriKind.Absolute, out Uri? url)) return TargetFromUrl(url, trimmed);
            break;
        }
        if (links.Count > 0) return null;
        var reference = OfflineReference(trimmed);
        return reference is null ? null : BilibiliTarget.Video(reference);
    }

    public static BilibiliTarget? TargetFromUrl(Uri url, string? text = null)
    {
        string host = url.Host.ToLowerInvariant();
        if (host == "b23.tv" || host.EndsWith(".b23.tv", StringComparison.Ordinal) || host == "bili2233.cn")
            return BilibiliTarget.Link(url);

        string haystack = text ?? url.AbsoluteUri;
        int page = PageNumber(haystack);
        string? bvid = FirstMatch(BvidRegex, url.AbsolutePath) ?? FirstMatch(BvidRegex, haystack);
        if (bvid is not null) return BilibiliTarget.Video(BilibiliReference.FromBvid(bvid, page));

        long? aid = AvId(url.AbsolutePath) ?? AvId(haystack);
        if (aid is not null) return BilibiliTarget.Video(BilibiliReference.FromAid(aid.Value, page));
        return null;
    }

    public static List<string> ExtractInputs(string text)
    {
        var allLinks = ExtractLinks(text);
        var links = allLinks.Where(IsBilibili).ToList();
        if (links.Count > 0) return links;
        if (allLinks.Count > 0) return new List<string>();
        string trimmed = text.Trim();
        return OfflineReference(trimmed) is not null ? new List<string> { trimmed } : new List<string>();
    }

    private static BilibiliReference? OfflineReference(string text)
    {
        string trimmed = text.Trim();
        string? bvid = FirstMatch(BvidRegex, trimmed);
        if (bvid is not null) return BilibiliReference.FromBvid(bvid, PageNumber(trimmed));
        long? aid = AvId(trimmed);
        if (aid is not null) return BilibiliReference.FromAid(aid.Value, PageNumber(trimmed));
        return null;
    }

    private static int PageNumber(string text)
    {
        var match = PageRegex.Match(text);
        if (match.Success && int.TryParse(match.Groups[1].Value, out int value) && value > 0) return value;
        return 1;
    }

    private static long? AvId(string text)
    {
        var match = AvRegex.Match(text);
        if (match.Success && long.TryParse(match.Groups[1].Value, out long value)) return value;
        return null;
    }

    private static string? FirstMatch(Regex regex, string text)
    {
        var match = regex.Match(text);
        return match.Success ? match.Value : null;
    }
}
