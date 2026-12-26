using ShiYing.Core;

namespace ShiYing.Tests;

internal static class QualityTests
{
    private static DouyinVideo Video(params (string Name, int Width, int Height)[] sizes)
    {
        var streams = sizes.Select(size =>
        {
            int units = size.Width / 360;
            return new
            {
                gear_name = size.Name,
                format = "mp4",
                bit_rate = 1_000_000 * units,
                is_h265 = 0,
                play_addr = new
                {
                    url_list = new[] { $"https://cdn.example.com/{size.Name}.mp4" },
                    data_size = 1_000_000 * units,
                    width = size.Width,
                    height = size.Height,
                },
            };
        }).ToArray();
        var detail = new
        {
            desc = "测试",
            author = new { nickname = "作者" },
            duration = 10000,
            video = new { width = 1080, height = 1920, bit_rate = streams },
        };
        using var doc = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(detail));
        return DouyinVideoParser.Parse(doc.RootElement, "1");
    }

    private static string Pick(DouyinVideo video, VideoQuality quality) => video.StreamFor(quality).GearName;

    public static void Run()
    {
        var streams = new[]
        {
            new VideoStream(new[] { "https://cdn.example.com/h.mp4" }, 2560, 1440, 5_000_000, 0, "h264", "h"),
            new VideoStream(new[] { "https://cdn.example.com/p.mp4" }, 1080, 1920, 3_000_000, 0, "h264", "p"),
        };
        Check.Equal(2560, streams[0].LongSide, "LongSide = max(width,height) 横向");
        Check.Equal(1440, streams[0].ShortSide, "ShortSide = min(width,height) 横向");
        Check.Equal(1920, streams[1].LongSide, "LongSide = max(width,height) 纵向");
        Check.Equal(1080, streams[1].ShortSide, "ShortSide = min(width,height) 纵向");

        var mixed = Video(("4k", 2160, 3840), ("1080", 1080, 1920), ("720", 720, 1280));
        Check.Equal("4k", Pick(mixed, VideoQuality.Best), "Best 保留最高画质");
        Check.Equal("4k", Pick(mixed, VideoQuality.Uhd2160), "2160p 命中 2160x3840（短边 2160）");
        Check.Equal("1080", Pick(mixed, VideoQuality.Qhd1440), "1440p 取不超过目标的最高档（1080x1920）");
        Check.Equal("1080", Pick(mixed, VideoQuality.Fhd1080), "1080p 命中 1080x1920");
        Check.Equal("720", Pick(mixed, VideoQuality.Hd720), "720p 命中 720x1280");
        Check.Equal("720", Pick(mixed, VideoQuality.Sd540), "540p 无匹配档位时取最低档 720x1280");
        Check.Equal("720", Pick(mixed, VideoQuality.Sd360), "360p 全部大于目标时取最后一档 720x1280");

        var small = Video(("1080", 1080, 1920), ("720", 720, 1280));
        Check.Equal("720", Pick(small, VideoQuality.Sd360), "全部超过 360 时回退最小档");
        Check.Equal("720", Pick(small, VideoQuality.Sd480), "全部超过 480 时回退最小档");
        Check.Equal("1080", Pick(small, VideoQuality.Fhd1080), "目标 1080 精确命中");

        var gap = Video(("4k", 2160, 3840), ("720", 720, 1280));
        Check.Equal("720", Pick(gap, VideoQuality.Fhd1080), "缺少 1080 档位时降级到 720");
        Check.Equal("720", Pick(gap, VideoQuality.Sd360), "缺档且目标低于全部流时取最小档");

        var horizontal = Video(("uhd", 3840, 2160), ("fhd", 1920, 1080), ("hd", 1280, 720));
        Check.Equal("fhd", Pick(horizontal, VideoQuality.Fhd1080), "横屏 1080p 命中 1920x1080");
        Check.Equal("hd", Pick(horizontal, VideoQuality.Hd720), "横屏 720p 命中 1280x720");
        Check.Equal("fhd", Pick(horizontal, VideoQuality.Qhd1440), "横屏 1440p 命中 1920x1080");
        Check.Equal("uhd", Pick(horizontal, VideoQuality.Uhd2160), "横屏 2160p 命中 3840x2160");

        var single = Video(("only", 720, 1280));
        foreach (var quality in VideoQualities.All) Check.Equal("only", Pick(single, quality), $"单流 {quality.RawValue()} 始终返回该流");

        foreach (var quality in VideoQualities.All)
        {
            Check.True(VideoQualities.TryParse(quality.RawValue(), out var parsed) && parsed == quality, $"TryParse 往返 {quality.RawValue()}");
        }
        Check.True(VideoQualities.TryParse("best", out var best) && best == VideoQuality.Best, "TryParse best");
        Check.True(VideoQualities.TryParse(" 4K ", out var fourK) && fourK == VideoQuality.Uhd2160, "TryParse ' 4K '");
        Check.True(VideoQualities.TryParse("2160", out var n2160) && n2160 == VideoQuality.Uhd2160, "TryParse 2160");
        Check.True(VideoQualities.TryParse("1080", out var n1080) && n1080 == VideoQuality.Fhd1080, "TryParse 1080");
        Check.True(VideoQualities.TryParse("720P", out var n720) && n720 == VideoQuality.Hd720, "TryParse 720P");
        Check.True(VideoQualities.TryParse("540p", out var n540) && n540 == VideoQuality.Sd540, "TryParse 540p");
        Check.True(VideoQualities.TryParse("480", out var n480) && n480 == VideoQuality.Sd480, "TryParse 480");
        Check.True(VideoQualities.TryParse("360p", out var n360) && n360 == VideoQuality.Sd360, "TryParse 360p");
        Check.True(VideoQualities.TryParse("2k", out var twoK) && twoK == VideoQuality.Qhd1440, "TryParse 2k 别名");
        Check.True(VideoQualities.TryParse("auto", out var auto) && auto == VideoQuality.Best, "TryParse auto 别名");
        Check.True(!VideoQualities.TryParse("999", out _), "TryParse 拒绝 999");
        Check.True(!VideoQualities.TryParse("", out _), "TryParse 拒绝空值");
        Check.SeqEqual(new[] { "best", "2160p", "1440p", "1080p", "720p", "540p", "480p", "360p" },
            VideoQualities.All.Select(q => q.RawValue()), "画质 rawValue 顺序");
        Check.SeqEqual(new[] { "最佳画质", "4K（2160p）", "2K（1440p）", "1080p", "720p", "540p", "480p", "360p" },
            VideoQualities.All.Select(q => q.Title()), "画质中文标题");
    }
}
