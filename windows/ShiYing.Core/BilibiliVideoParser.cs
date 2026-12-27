using System.Globalization;
using System.Text.Json;

namespace ShiYing.Core;

public sealed record BilibiliParsedView(
    string Bvid,
    long Aid,
    long Cid,
    string Title,
    string Author,
    double DurationMS,
    string? CoverURL,
    int Width,
    int Height,
    int Page,
    int PageCount);

public sealed record BilibiliPlayInfo(
    int Quality,
    IReadOnlyList<int> AcceptedQualities,
    VideoStream? Stream,
    bool HasMultipleSegments);

public static class BilibiliVideoParser
{
    /// <summary>解析 /x/web-interface/view 的 data。</summary>
    public static BilibiliParsedView ParseView(JsonElement data, int page = 1)
    {
        if (data.ValueKind != JsonValueKind.Object)
            throw ShiYingException.BadResponse("哔哩哔哩返回的数据不完整");

        string? bvid = Str(Get(data, "bvid"));
        if (string.IsNullOrEmpty(bvid)) throw ShiYingException.BadResponse("哔哩哔哩返回的数据不完整");

        string baseTitle = (Str(Get(data, "title")) ?? "").Trim();
        string author = Str(Get(Get(data, "owner"), "name")) ?? "";
        var pages = ObjectArray(Get(data, "pages"));
        int pageCount = Math.Max(pages.Count, 1);
        if (page < 1 || page > pageCount)
            throw ShiYingException.BadResponse($"这个视频只有 {pageCount} 个分P，没有第 {page} P");

        JsonElement? selected = pages.Count == 0 ? null : pages[page - 1];
        long cidValue = Integer(Get(selected, "cid"));
        if (cidValue <= 0) cidValue = Integer(Get(data, "cid"));
        if (cidValue <= 0) throw ShiYingException.BadResponse("没取到哔哩哔哩视频的 cid");

        JsonElement? detail = Get(selected, "dimension") ?? Get(data, "dimension");
        int width = (int)Integer(Get(detail, "width"));
        int height = (int)Integer(Get(detail, "height"));
        int rotate = (int)Integer(Get(detail, "rotate"));
        if (rotate == 90 || rotate == 270) (width, height) = (height, width);

        double durationMS = Number(Get(selected, "duration")) * 1000;
        if (durationMS <= 0) durationMS = Number(Get(data, "duration")) * 1000;

        string title = baseTitle;
        if (page > 1)
        {
            string part = (Str(Get(selected, "part")) ?? "").Trim();
            if (part.Length > 0 && part != baseTitle) title = $"{baseTitle} · P{page} {part}";
        }

        return new BilibiliParsedView(
            bvid,
            (long)Integer(Get(data, "aid")),
            cidValue,
            title,
            author,
            durationMS,
            HttpsURL(Str(Get(data, "pic"))),
            width,
            height,
            page,
            pageCount);
    }

    /// <summary>解析 /x/player/playurl 的 data（fnval=1，返回带音轨的单文件 MP4）。</summary>
    public static BilibiliPlayInfo ParsePlayInfo(JsonElement data, int width, int height)
    {
        int quality = (int)Integer(Get(data, "quality"));
        var accepted = new List<int>();
        if (Get(data, "accept_quality") is JsonElement acceptedElement && acceptedElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var entry in acceptedElement.EnumerateArray())
            {
                int value = (int)Integer(entry);
                if (value > 0) accepted.Add(value);
            }
        }

        var durl = ObjectArray(Get(data, "durl"));
        durl.Sort((left, right) => Integer(Get(left, "order")).CompareTo(Integer(Get(right, "order"))));
        if (durl.Count == 0)
            return new BilibiliPlayInfo(quality, accepted, null, false);
        if (durl.Count != 1)
            return new BilibiliPlayInfo(quality, accepted, null, true);

        JsonElement first = durl[0];
        var urls = new List<string>();
        if (Str(Get(first, "url")) is { } main && IsHttpUrl(main) && !urls.Contains(main)) urls.Add(main);
        if (Get(first, "backup_url") is JsonElement backups && backups.ValueKind == JsonValueKind.Array)
        {
            foreach (var entry in backups.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.String) continue;
                string? raw = entry.GetString();
                if (raw is not null && IsHttpUrl(raw) && !urls.Contains(raw)) urls.Add(raw);
            }
        }
        if (urls.Count == 0)
            return new BilibiliPlayInfo(quality, accepted, null, false);

        long size = Integer(Get(first, "size"));
        double lengthMS = Number(Get(first, "length"));
        long bitrate = lengthMS > 0 ? (long)((double)size * 8 / (lengthMS / 1000.0)) : 0;
        var dimensions = ScaledDimensions(width, height, quality);
        string codec = CodecName((int)Integer(Get(data, "video_codecid")));
        string gear = DisplayName(quality, ObjectArray(Get(data, "support_formats")));

        var stream = new VideoStream(urls, dimensions.width, dimensions.height, bitrate, size, codec, gear);
        return new BilibiliPlayInfo(quality, accepted, stream, false);
    }

    /// <summary>常见 qn 对应的短边像素；未知档位返回 null。</summary>
    public static int? NominalShortSide(int quality) => quality switch
    {
        16 => 360,
        32 => 480,
        64 => 720,
        74 => 720,
        80 or 112 or 116 or 125 or 126 => 1080,
        120 => 2160,
        127 => 4320,
        _ => null,
    };

    private static (int width, int height) ScaledDimensions(int width, int height, int quality)
    {
        int fallbackShort = NominalShortSide(quality) ?? 720;
        if (width <= 0 || height <= 0)
            return (fallbackShort == 360 ? 640 : fallbackShort * 16 / 9, fallbackShort);

        int shortSide = NominalShortSide(quality) ?? Math.Min(width, height);
        if (width >= height)
        {
            int w = (int)Math.Round((double)shortSide * width / height / 2, MidpointRounding.AwayFromZero) * 2;
            return (Math.Max(w, shortSide), shortSide);
        }
        else
        {
            int h = (int)Math.Round((double)shortSide * height / width / 2, MidpointRounding.AwayFromZero) * 2;
            return (shortSide, Math.Max(h, shortSide));
        }
    }

    private static string CodecName(int codecid) => codecid switch
    {
        12 => "h265",
        13 => "av1",
        _ => "h264",
    };

    private static string DisplayName(int quality, List<JsonElement> formats)
    {
        foreach (var format in formats)
        {
            if (Integer(Get(format, "quality")) != quality) continue;
            string text = Str(Get(format, "display_desc")) ?? Str(Get(format, "new_description")) ?? "";
            if (text.Length > 0) return text;
            break;
        }
        int? nominal = NominalShortSide(quality);
        return nominal is null ? $"qn{quality}" : $"{nominal}P";
    }

    private static string? HttpsURL(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        string normalized = raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            ? "https://" + raw[7..]
            : raw;
        if (!Uri.TryCreate(normalized, UriKind.Absolute, out Uri? uri)) return null;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return null;
        return string.IsNullOrEmpty(uri.Host) ? null : normalized;
    }

    private static bool IsHttpUrl(string raw)
    {
        if (!Uri.TryCreate(raw, UriKind.Absolute, out Uri? uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
        return !string.IsNullOrEmpty(uri.Host);
    }

    private static List<JsonElement> ObjectArray(JsonElement? value)
    {
        var items = new List<JsonElement>();
        if (value is JsonElement element && element.ValueKind == JsonValueKind.Array)
        {
            foreach (var entry in element.EnumerateArray())
            {
                if (entry.ValueKind == JsonValueKind.Object) items.Add(entry);
            }
        }
        return items;
    }

    private static JsonElement? Get(JsonElement? obj, string name)
    {
        if (obj is JsonElement element && element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty(name, out JsonElement child))
            return child;
        return null;
    }

    private static string? Str(JsonElement? value)
    {
        if (value is JsonElement element && element.ValueKind == JsonValueKind.String) return element.GetString();
        return null;
    }

    private static double Number(JsonElement? value)
    {
        if (value is not JsonElement element) return 0;
        if (element.ValueKind == JsonValueKind.Number) return element.TryGetDouble(out double number) ? number : 0;
        if (element.ValueKind == JsonValueKind.String &&
            double.TryParse(element.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
            return parsed;
        return 0;
    }

    private static long Integer(JsonElement? value)
    {
        if (value is not JsonElement element) return 0;
        if (element.ValueKind == JsonValueKind.Number)
        {
            if (element.TryGetInt64(out long integer)) return integer;
            return element.TryGetDouble(out double number) ? (long)Math.Truncate(number) : 0;
        }
        if (element.ValueKind == JsonValueKind.String &&
            long.TryParse(element.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
            return parsed;
        return 0;
    }
}
