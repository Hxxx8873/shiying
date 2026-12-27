using System.Globalization;
using System.Text.Json;

namespace ShiYing.Core;

public sealed class VideoStream : IEquatable<VideoStream>
{
    public IReadOnlyList<string> Urls { get; }
    public int Width { get; }
    public int Height { get; }
    public long Bitrate { get; }
    public long SizeBytes { get; }
    public string Codec { get; }
    public string GearName { get; }

    public VideoStream(IReadOnlyList<string> urls, int width, int height, long bitrate, long sizeBytes, string codec, string gearName)
    {
        Urls = urls;
        Width = width;
        Height = height;
        Bitrate = bitrate;
        SizeBytes = sizeBytes;
        Codec = codec;
        GearName = gearName;
    }

    public string Url => Urls[0];

    public long PixelCount => (long)Width * Height;

    public int LongSide => Math.Max(Width, Height);

    public int ShortSide => Math.Min(Width, Height);

    public bool IsHEVC => Codec == "h265";

    public string ResolutionText => Width.ToString(CultureInfo.InvariantCulture) + "×" + Height.ToString(CultureInfo.InvariantCulture);

    public string Summary
    {
        get
        {
            string rate = Bitrate > 0 ? Formatting.Mbps(Bitrate) : "码率未知";
            string size = SizeBytes > 0 ? Formatting.Bytes(SizeBytes) : "大小未知";
            return $"{ResolutionText} {rate} {size}";
        }
    }

    public bool Equals(VideoStream? other) =>
        other is not null && Width == other.Width && Height == other.Height && Bitrate == other.Bitrate &&
        SizeBytes == other.SizeBytes && Codec == other.Codec && GearName == other.GearName && Url == other.Url;

    public override bool Equals(object? obj) => Equals(obj as VideoStream);

    public override int GetHashCode() => HashCode.Combine(Width, Height, Bitrate, SizeBytes, Codec, GearName, Url);
}

public sealed class DouyinVideo
{
    public string AwemeID { get; }
    public string Description { get; }
    public string Author { get; }
    public double DurationMS { get; }
    public IReadOnlyList<VideoStream> Streams { get; }
    public VideoSource Source { get; }
    public string? CoverURL { get; }

    public DouyinVideo(string awemeID, string description, string author, double durationMS,
        IReadOnlyList<VideoStream> streams, VideoSource source = VideoSource.Douyin, string? coverURL = null)
    {
        AwemeID = awemeID;
        Description = description;
        Author = author;
        DurationMS = durationMS;
        Streams = streams;
        Source = source;
        CoverURL = coverURL;
    }

    public VideoStream BestStream => Streams[0];

    public string DurationText => Formatting.Duration(DurationMS);

    public string BaseName => FileNaming.BaseName(Author, Description, AwemeID, Source);

    public string CleanTitle => FileNaming.CleanTitle(Description);

    public string DisplayTitle
    {
        get
        {
            string title = CleanTitle;
            return title.Length == 0 ? $"{Source.FallbackTitlePrefix()}-{AwemeID}" : title;
        }
    }

    public string DisplayAuthor => string.IsNullOrEmpty(Author) ? Source.FallbackAuthor() : Author;

    public VideoStream StreamFor(VideoQuality quality)
    {
        int? target = quality.ShortSide();
        if (target is null) return BestStream;
        foreach (var stream in Streams)
        {
            if (stream.ShortSide <= target.Value) return stream;
        }
        return Streams[^1];
    }
}

public static class DouyinVideoParser
{
    public static DouyinVideo Parse(JsonElement detail, string awemeID)
    {
        if (detail.ValueKind != JsonValueKind.Object)
            throw ShiYingException.VideoUnavailable();

        bool hasImages = detail.TryGetProperty("images", out var images) &&
                         images.ValueKind == JsonValueKind.Array && images.GetArrayLength() > 0;

        if (!detail.TryGetProperty("video", out var video) || video.ValueKind != JsonValueKind.Object)
            throw hasImages ? ShiYingException.NotAVideo() : ShiYingException.NoVideoStream();

        var streams = CollectStreams(video);
        if (streams.Count == 0)
            throw hasImages ? ShiYingException.NotAVideo() : ShiYingException.NoVideoStream();

        string description = Str(Prop(detail, "desc")) ?? "";
        string author = Str(Prop(Prop(detail, "author"), "nickname")) ?? "";
        double durationMs = Number(Prop(detail, "duration"));
        if (durationMs <= 0) durationMs = Number(Prop(video, "duration"));
        return new DouyinVideo(awemeID, description, author, durationMs, streams,
            VideoSource.Douyin, CoverURL(video));
    }

    private static string? CoverURL(JsonElement video)
    {
        foreach (string key in new[] { "origin_cover", "cover", "dynamic_cover" })
        {
            if (Prop(video, key) is not JsonElement entry || entry.ValueKind != JsonValueKind.Object) continue;
            if (Prop(entry, "url_list") is not JsonElement list || list.ValueKind != JsonValueKind.Array) continue;
            foreach (var item in list.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String) continue;
                string? raw = item.GetString();
                if (raw is not null && IsHttpUrl(raw)) return raw;
            }
        }
        return null;
    }

    public static List<VideoStream> CollectStreams(JsonElement video)
    {
        int videoWidth = (int)Integer(Prop(video, "width"));
        int videoHeight = (int)Integer(Prop(video, "height"));
        var raw = new List<VideoStream>();

        if (Prop(video, "bit_rate") is { ValueKind: JsonValueKind.Array } br &&
            br.EnumerateArray().All(x => x.ValueKind == JsonValueKind.Object))
        {
            foreach (var entry in br.EnumerateArray())
            {
                if (Str(Prop(entry, "format"))?.ToLowerInvariant() != "mp4") continue;
                int width = (int)Integer(Prop(entry, "width"));
                int height = (int)Integer(Prop(entry, "height"));
                bool hevc = Flag(Prop(entry, "is_h265")) || Flag(Prop(entry, "is_bytevc1"));
                string gearName = Str(Prop(entry, "gear_name")) ?? "";
                long bitrate = Integer(Prop(entry, "bit_rate"));

                if (MakeStream(Prop(entry, "play_addr"), width > 0 ? width : videoWidth, height > 0 ? height : videoHeight, bitrate, hevc, gearName) is { } stream)
                    raw.Add(stream);

                if (Prop(entry, "play_addr_265") is { ValueKind: JsonValueKind.Object } play265)
                {
                    long bitrate265 = Integer(Prop(entry, "bit_rate_265"));
                    if (MakeStream(play265, width > 0 ? width : videoWidth, height > 0 ? height : videoHeight,
                            bitrate265 > 0 ? bitrate265 : bitrate, true, gearName) is { } stream265)
                        raw.Add(stream265);
                }
            }
        }

        if (Prop(video, "play_addr") is { ValueKind: JsonValueKind.Object })
        {
            bool hevc = Flag(Prop(video, "is_h265")) || Flag(Prop(video, "is_bytevc1"));
            if (MakeStream(Prop(video, "play_addr"), videoWidth, videoHeight, 0, hevc, "play_addr") is { } fallback)
                raw.Add(fallback);
        }

        var seen = new HashSet<string>();
        var unique = new List<VideoStream>();
        foreach (var stream in raw)
        {
            string key = stream.SizeBytes > 0
                ? $"{stream.Width}x{stream.Height}-{stream.SizeBytes}-{stream.Codec}"
                : $"{stream.Width}x{stream.Height}-{stream.Bitrate}-{stream.Codec}";
            if (seen.Add(key)) unique.Add(stream);
        }

        return unique
            .OrderByDescending(s => s.PixelCount)
            .ThenBy(s => s.IsHEVC ? 1 : 0)
            .ThenByDescending(s => s.Bitrate)
            .ThenByDescending(s => s.SizeBytes)
            .ToList();
    }

    private static VideoStream? MakeStream(JsonElement? playOpt, int videoWidth, int videoHeight, long bitrate, bool hevc, string gearName)
    {
        if (playOpt is null || playOpt.Value.ValueKind != JsonValueKind.Object) return null;
        var play = playOpt.Value;
        var urls = UrlList(Prop(play, "url_list"));
        if (urls.Count == 0) return null;
        int width = (int)Integer(Prop(play, "width"));
        int height = (int)Integer(Prop(play, "height"));
        long size = Integer(Prop(play, "data_size"));
        return new VideoStream(
            urls,
            width > 0 ? width : videoWidth,
            height > 0 ? height : videoHeight,
            bitrate,
            size,
            hevc ? "h265" : "h264",
            gearName);
    }

    private static List<string> UrlList(JsonElement? urlList)
    {
        if (urlList is null || urlList.Value.ValueKind != JsonValueKind.Array) return new List<string>();
        var urls = new List<string>();
        foreach (var item in urlList.Value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String) return new List<string>();
            string? url = item.GetString();
            if (url is not null && IsHttpUrl(url)) urls.Add(url);
        }
        return urls;
    }

    private static bool IsHttpUrl(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) return false;
        return (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && !string.IsNullOrEmpty(uri.Host);
    }

    private static JsonElement? Prop(JsonElement? obj, string name)
    {
        if (obj is null || obj.Value.ValueKind != JsonValueKind.Object) return null;
        return obj.Value.TryGetProperty(name, out var value) ? value : null;
    }

    private static string? Str(JsonElement? value) =>
        value is { ValueKind: JsonValueKind.String } ? value.Value.GetString() : null;

    private static long Integer(JsonElement? value)
    {
        if (value is null) return 0;
        var v = value.Value;
        if (v.ValueKind == JsonValueKind.Number)
        {
            if (v.TryGetInt64(out long l)) return l;
            return (long)v.GetDouble();
        }
        if (v.ValueKind == JsonValueKind.String)
        {
            string? s = v.GetString();
            return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l) ? l : 0;
        }
        return 0;
    }

    private static double Number(JsonElement? value)
    {
        if (value is null) return 0;
        var v = value.Value;
        if (v.ValueKind == JsonValueKind.Number) return v.GetDouble();
        if (v.ValueKind == JsonValueKind.String)
        {
            return double.TryParse(v.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 0;
        }
        return 0;
    }

    private static bool Flag(JsonElement? value)
    {
        if (value is null) return false;
        var v = value.Value;
        if (v.ValueKind == JsonValueKind.True) return true;
        if (v.ValueKind == JsonValueKind.False) return false;
        if (v.ValueKind == JsonValueKind.Number) return v.GetDouble() != 0;
        if (v.ValueKind == JsonValueKind.String)
        {
            string s = (v.GetString() ?? "").ToLowerInvariant();
            return s == "true" || s == "1";
        }
        return false;
    }
}
