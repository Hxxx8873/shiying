using System.Text.Json;
using ShiYing.Core;

namespace ShiYing.Tests;

internal static class BilibiliLinkTests
{
    public static void Run()
    {
        string text = "【2027春晚小品《心病》- 烂梗篇】 https://www.bilibili.com/video/BV1ZfSszkEgj/?share_source=copy_web&vd_source=abc";
        Check.SeqEqual(new[] { "https://www.bilibili.com/video/BV1ZfSszkEgj/?share_source=copy_web&vd_source=abc" },
            BilibiliLink.ExtractInputs(text), "提取 B 站分享文案里的链接");
        var target = BilibiliLink.TargetFrom(text);
        Check.True(target?.Reference is { Bvid: "BV1ZfSszkEgj", Page: 1 }, "分享文案解析出 BV 引用");

        var paged = BilibiliLink.TargetFrom("https://www.bilibili.com/video/BV1ZfSszkEgj/?p=3&share_source=copy_web");
        Check.True(paged?.Reference is { Page: 3 }, "保留 p 分 P 参数");
        var av = BilibiliLink.TargetFrom("https://www.bilibili.com/video/av170001?p=2");
        Check.True(av?.Reference is { Aid: 170001, Page: 2, Bvid: null }, "解析 av 引用");

        var shortLink = BilibiliLink.TargetFrom("看这个 https://b23.tv/abcDEF123 哈哈");
        Check.Equal("https://b23.tv/abcDEF123", shortLink?.ShortLink?.AbsoluteUri, "识别 b23 短链");
        Check.SeqEqual(new[] { "https://b23.tv/abcDEF123" },
            BilibiliLink.ExtractInputs("看这个 https://b23.tv/abcDEF123 哈哈"), "提取短链输入");

        Check.SeqEqual(new[] { "BV1ZfSszkEgj" }, BilibiliLink.ExtractInputs("BV1ZfSszkEgj"), "裸 BV 号输入");
        Check.SeqEqual(new[] { "av170001" }, BilibiliLink.ExtractInputs("  av170001 "), "裸 av 号输入");
        Check.True(BilibiliLink.TargetFrom("BV1ZfSszkEgj")?.Reference is { Bvid: "BV1ZfSszkEgj", Page: 1 }, "裸 BV 号引用");

        Check.True(BilibiliLink.IsBilibili("https://www.bilibili.com/video/BV1ZfSszkEgj"), "识别 bilibili.com");
        Check.True(BilibiliLink.IsBilibili("https://m.bilibili.com/video/BV1ZfSszkEgj"), "识别子域名");
        Check.True(BilibiliLink.IsBilibili("https://b23.tv/abc"), "识别 b23.tv");
        Check.True(!BilibiliLink.IsBilibili("https://notbilibili.com/video/BV1ZfSszkEgj"), "拒绝仿冒域名");
        Check.True(!BilibiliLink.IsBilibili("https://example.com/bilibili.com/video/BV1ZfSszkEgj"), "拒绝路径里出现域名");
        Check.True(!BilibiliLink.IsBilibili("https://evilbilibili.com/video/BV1ZfSszkEgj"), "拒绝后缀仿冒");
        Check.SeqEqual(Array.Empty<string>(),
            BilibiliLink.ExtractInputs("https://example.com/video/BV1ZfSszkEgj"), "非 B 站链接无输入");

        Check.True(BilibiliLink.TargetFrom("https://www.bilibili.com/bangumi/play/ep123") is null, "番剧页无视频目标");
        Check.True(BilibiliLink.ExtractInputs("https://www.bilibili.com/read/cv123").Count > 0, "专栏链接仍被视作 B 站输入");

        Check.Equal<VideoSource?>(VideoSource.Douyin, VideoSources.Detect("https://v.douyin.com/jxER-xM398Y/"), "检测抖音");
        Check.Equal<VideoSource?>(VideoSource.Bilibili, VideoSources.Detect("https://www.bilibili.com/video/BV1ZfSszkEgj"), "检测 B 站");
        Check.Equal<VideoSource?>(VideoSource.Bilibili, VideoSources.Detect("BV1ZfSszkEgj"), "检测裸 BV 号");
        Check.True(VideoSources.Detect("没有链接的普通文字") is null, "普通文字不误判");
        Check.True(VideoSources.Detect("https://example.com/x") is null, "无关链接不误判");

        Check.Equal("哔哩哔哩用户 - 哔哩哔哩视频-BV1ZfSszkEgj",
            FileNaming.BaseName("", "", "BV1ZfSszkEgj", VideoSource.Bilibili), "B 站兜底命名");
        Check.Equal("影视飓风 - 标题",
            FileNaming.BaseName("影视飓风", "标题", "BV1ZfSszkEgj", VideoSource.Bilibili), "B 站正常命名");
    }
}

internal static class BilibiliParsingTests
{
    private static JsonElement Data(string json) => JsonDocument.Parse(json).RootElement.Clone();

    private static JsonElement ViewData(int pageCount = 2, int rotate = 0)
    {
        var pages = new List<object>();
        for (int index = 1; index <= pageCount; index++)
        {
            pages.Add(new Dictionary<string, object?>
            {
                ["cid"] = 44722291897L + index - 1,
                ["page"] = index,
                ["part"] = index == 1 ? "和Links徒步三天，拍出了影视飓风最长的一期" : $"番外 {index}",
                ["duration"] = index == 1 ? 3857 : 120,
                ["dimension"] = new Dictionary<string, object?> { ["width"] = 3840, ["height"] = 2160, ["rotate"] = rotate },
            });
        }
        var data = new Dictionary<string, object?>
        {
            ["title"] = "和Links徒步三天，拍出了影视飓风最长的一期",
            ["bvid"] = "BV1knSMzvEic",
            ["aid"] = 117839121875959L,
            ["cid"] = 44722291897L,
            ["owner"] = new Dictionary<string, object?> { ["name"] = "影视飓风" },
            ["duration"] = 3857,
            ["pic"] = "http://i0.hdslb.com/bfs/archive/0e65.jpg",
            ["dimension"] = new Dictionary<string, object?> { ["width"] = 3840, ["height"] = 2160, ["rotate"] = rotate },
            ["pages"] = pages,
        };
        return Data(JsonSerializer.Serialize(data));
    }

    public static void Run()
    {
        var parsed = BilibiliVideoParser.ParseView(ViewData());
        Check.Equal("BV1knSMzvEic", parsed.Bvid, "view bvid");
        Check.Equal(117839121875959L, parsed.Aid, "view aid（64 位）");
        Check.Equal(44722291897L, parsed.Cid, "view cid（64 位）");
        Check.Equal("和Links徒步三天，拍出了影视飓风最长的一期", parsed.Title, "view 标题");
        Check.Equal("影视飓风", parsed.Author, "view 作者");
        Check.Equal(3_857_000d, parsed.DurationMS, "view 时长");
        Check.Equal(3840, parsed.Width, "view 宽");
        Check.Equal(2160, parsed.Height, "view 高");
        Check.Equal(1, parsed.Page, "view page");
        Check.Equal(2, parsed.PageCount, "view pageCount");
        Check.True(parsed.CoverURL?.StartsWith("https://i0.hdslb.com", StringComparison.Ordinal) == true, "封面升级 https");

        var second = BilibiliVideoParser.ParseView(ViewData(), 2);
        Check.Equal(44722291898L, second.Cid, "page2 cid");
        Check.Equal(120_000d, second.DurationMS, "page2 时长");
        Check.Equal("和Links徒步三天，拍出了影视飓风最长的一期 · P2 番外 2", second.Title, "page2 标题");
        Check.Equal(2, second.Page, "page2 page");

        try
        {
            BilibiliVideoParser.ParseView(ViewData(pageCount: 1), 2);
            Check.True(false, "分 P 越界应该抛错");
        }
        catch (ShiYingException error)
        {
            Check.Equal(ShiYingErrorKind.BadResponse, error.Kind, "分 P 越界错误类型");
            Check.True(error.Message.Contains("只有 1 个分P"), "分 P 越界提示");
        }

        var rotated = BilibiliVideoParser.ParseView(ViewData(pageCount: 1, rotate: 90));
        Check.Equal(2160, rotated.Width, "旋转后宽");
        Check.Equal(3840, rotated.Height, "旋转后高");

        var progressive = Data("""
        {
          "quality": 64,
          "accept_quality": [64, 16],
          "video_codecid": 7,
          "durl": [{
            "order": 1, "length": 299515, "size": 31547719,
            "url": "https://upos-sz-mirrorcosov.bilivideo.com/upgcxcode/a.mp4?e=1",
            "backup_url": ["https://upos-hz-mirrorakam.akamaized.net/a.mp4?e=2"]
          }],
          "support_formats": [
            {"quality": 64, "new_description": "720P 准高清", "display_desc": "720P"},
            {"quality": 16, "new_description": "360P 流畅", "display_desc": "360P"}
          ]
        }
        """);
        var info = BilibiliVideoParser.ParsePlayInfo(progressive, 1426, 1080);
        Check.Equal(64, info.Quality, "playurl quality");
        Check.SeqEqual(new[] { 64, 16 }, info.AcceptedQualities, "playurl accept_quality");
        Check.True(!info.HasMultipleSegments, "playurl 单段");
        var stream = info.Stream!;
        Check.Equal(2, stream.Urls.Count, "playurl 主备地址");
        Check.True(stream.Urls[0].StartsWith("https://upos-sz-mirrorcosov", StringComparison.Ordinal), "playurl 主地址");
        Check.Equal(31_547_719L, stream.SizeBytes, "playurl size");
        Check.Equal("h264", stream.Codec, "playurl codec");
        Check.Equal("720P", stream.GearName, "playurl gearName");
        Check.Equal(720, stream.ShortSide, "playurl 短边");
        Check.Equal(950, stream.Width, "playurl 缩放后宽");
        Check.Equal(720, stream.Height, "playurl 缩放后高");
        Check.Equal(842_634L, stream.Bitrate, "playurl bitrate");

        var landscape = BilibiliVideoParser.ParsePlayInfo(Data(
            """{"quality":64,"accept_quality":[64],"video_codecid":7,"durl":[{"order":1,"length":1000,"size":1000,"url":"https://cdn.example.com/v.mp4"}]}"""),
            3840, 2160);
        Check.Equal(1280, landscape.Stream?.Width, "横屏缩放宽");
        Check.Equal(720, landscape.Stream?.Height, "横屏缩放高");

        var portrait = BilibiliVideoParser.ParsePlayInfo(Data(
            """{"quality":16,"accept_quality":[16],"video_codecid":7,"durl":[{"order":1,"length":1000,"size":1000,"url":"https://cdn.example.com/v.mp4"}]}"""),
            1080, 1920);
        Check.Equal(360, portrait.Stream?.Width, "竖屏缩放宽");
        Check.Equal(640, portrait.Stream?.Height, "竖屏缩放高");

        var multiple = BilibiliVideoParser.ParsePlayInfo(Data("""
        {"quality": 64, "accept_quality": [64], "video_codecid": 7,
         "durl": [
           {"order": 1, "length": 1000, "size": 1000, "url": "https://cdn.example.com/1.mp4"},
           {"order": 2, "length": 1000, "size": 1000, "url": "https://cdn.example.com/2.mp4"}
         ]}
        """), 1280, 720);
        Check.True(multiple.HasMultipleSegments, "多段被标记");
        Check.True(multiple.Stream is null, "多段不产流");

        var nominal = BilibiliVideoParser.ParsePlayInfo(Data(
            """{"quality":16,"accept_quality":[16],"durl":[{"order":1,"length":1000,"size":1000,"url":"https://cdn.example.com/v.mp4"}]}"""),
            1280, 720);
        Check.Equal("360P", nominal.Stream?.GearName, "无 support_formats 时用标称画质");
        Check.Equal(720, BilibiliVideoParser.NominalShortSide(64), "nominal 720");
        Check.Equal(1080, BilibiliVideoParser.NominalShortSide(80), "nominal 1080");
        Check.True(BilibiliVideoParser.NominalShortSide(999) is null, "nominal 未知档位为 null");

        var streams = new[]
        {
            new VideoStream(new[] { "https://cdn.example.com/720.mp4" }, 1280, 720, 0, 0, "h264", "720P"),
            new VideoStream(new[] { "https://cdn.example.com/360.mp4" }, 640, 360, 0, 0, "h264", "360P"),
        };
        var video = new DouyinVideo("BV1knSMzvEic", "标题", "作者", 1000, streams, VideoSource.Bilibili);
        Check.Equal(720, video.StreamFor(VideoQuality.Best).ShortSide, "B 站选 best");
        Check.Equal(720, video.StreamFor(VideoQuality.Fhd1080).ShortSide, "B 站 1080 档回退 720");
        Check.Equal(360, video.StreamFor(VideoQuality.Sd360).ShortSide, "B 站选 360");
        Check.Equal("作者 - 标题", video.BaseName, "B 站 baseName");
        Check.Equal("作者", video.DisplayAuthor, "B 站 displayAuthor");
    }
}
