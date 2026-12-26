using System.Text;
using System.Text.Json;
using ShiYing.Core;

namespace ShiYing.Tests;

internal static class VectorTests
{
    public const string UserAgent =
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/122.0.0.0 Safari/537.36";

    public const string KnownSignature =
        "DfmhQDgdkVEkDE6Y56KLfY3q6lB3Y20j0SVkMD2fUxfeey39HMPj9exoIhiv0H8jFs/jIeSjy4hbT3KkrQCb0Hwf9Wvx/2CZsLU0t-P2so0j53inCLRQE0wP-wsAtFemsvH1E/i8ow5GSY8sAVAJ5kIlO62kFobyifELtA8=";

    private static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();

    public static void Run()
    {
        Check.Equal("66c7f0f462eeedd9d1f2d46bdc10e4e24167c4875cf2f7a2297da02b8f4ba8e0",
            Hex(SM3.Hash(Encoding.UTF8.GetBytes("abc"))), "SM3(abc)");
        Check.Equal("debe9ff92275b8a138604889c18e5a4d6fdb70e5387e5765293dcba39c0c5732",
            Hex(SM3.Hash(Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("abcd", 16))))), "SM3(abcd x16)");
        Check.Equal(32, SM3.Hash(Array.Empty<byte>()).Length, "SM3 输出 32 字节");

        var bogus = new ABogus(UserAgent, "1512|982|1540|1064|0|0|0|0|1512|982|1512|982|1512|982|24|24|MacIntel");
        string signature = bogus.Sign(
            "device_platform=webapp&aid=6383&aweme_id=7663731398989204762",
            timestamp: 1790179478000,
            randomOverride: new[] { 1, 2, 5, 40, 1, 2, 5, 40, 1, 2, 5, 40 });
        Check.Equal(KnownSignature, signature, "a_bogus 已知向量");

        string randomSig1 = bogus.Sign("device_platform=webapp&aid=6383");
        string randomSig2 = bogus.Sign("device_platform=webapp&aid=6383");
        Check.True(randomSig1.Length > 60 && randomSig1 != randomSig2, "a_bogus 随机签名非确定且长度合理");

        Check.Equal("Mac%20OS", SecSdkWebSign.Encode("Mac OS"), "secsdk encode 空格");
        Check.Equal("a*b-_.~%21%27%28%29", SecSdkWebSign.Encode("a*b-_.~!'()"), "secsdk encode 保留字符");
        Check.Equal("a%20b*c-d.e_f~g%21h%27i%28j%29k", SecSdkWebSign.Encode("a b*c-d.e_f~g!h'i(j)k"), "secsdk encode 混合");
        Check.Equal("%E5%BD%B1", SecSdkWebSign.Encode("影"), "secsdk encode UTF-8");

        var signed = SecSdkWebSign.Sign(
            "aweme_id=7719467160490555456&device_platform=webapp&aid=6383", "uifid_test_123", 1790179478);
        Check.Equal("aweme_id=7719467160490555456&device_platform=webapp&aid=6383&uifid=uifid_test_123&timestamp=1790179478",
            signed.Query, "secsdk 已知向量 query");
        Check.Equal("a0fe5c0188428175ab611da3039b2576", signed.Signature, "secsdk 已知向量 signature");

        var signed2 = SecSdkWebSign.Sign("aweme_id=123&os_name=Mac+OS", "uifid-test", 1700000000);
        Check.Equal("aweme_id=123&os_name=Mac%2BOS&uifid=uifid-test&timestamp=1700000000", signed2.Query, "secsdk 缺 uifid 时追加");
        string expected = SecSdkWebSign.Md5Hex("uifid-test_1700000000_A96D855A08C0A9707F8BEF0D9A527E4E_" + signed2.Query);
        Check.Equal(expected, signed2.Signature, "secsdk 签名算法自洽");
        Check.True(signed2.Signature.Length == 32 && signed2.Signature.All(Uri.IsHexDigit), "secsdk 签名 32 位十六进制");

        var withUifid = SecSdkWebSign.Sign("aweme_id=123&uifid=keepme", "other", 1700000000);
        Check.Equal("aweme_id=123&uifid=keepme&timestamp=1700000000", withUifid.Query, "secsdk 已有 uifid 不重复追加");
    }
}

internal static class LinkAndNamingTests
{
    public static void Run()
    {
        string text = "3.51 uFu:/ 04/06 F@U.Ym :3pm 复制打开抖音极速版，看看【楠楠跳舞小号的作品】# ... https://v.douyin.com/jxER-xM398Y/";
        Check.SeqEqual(new[] { "https://v.douyin.com/jxER-xM398Y/" }, DouyinLink.ExtractLinks(text), "从分享文案抽取短链");
        Check.SeqEqual(new[] { "https://v.douyin.com/jxER-xM398Y/" }, DouyinLink.ExtractInputs(text), "从分享文案抽取输入");

        string punct = "看这个（https://v.douyin.com/abc/）。还有 https://v.douyin.com/abc/ 和 https://www.douyin.com/video/7719467160490555456! ";
        Check.SeqEqual(new[] { "https://v.douyin.com/abc/", "https://www.douyin.com/video/7719467160490555456" },
            DouyinLink.ExtractLinks(punct), "去尾部标点并去重");

        Check.Equal("7719467160490555456", DouyinLink.AwemeId("https://www.douyin.com/video/7719467160490555456"), "awemeID video");
        Check.Equal("7719467160490555456", DouyinLink.AwemeId("https://www.douyin.com/video/7719467160490555456?previous_page=app_code_link"), "awemeID video 查询串");
        Check.Equal("7719467160490555456", DouyinLink.AwemeId("https://www.douyin.com/note/7719467160490555456"), "awemeID note");
        Check.Equal("7719467160490555456", DouyinLink.AwemeId("https://www.douyin.com/discover?modal_id=7719467160490555456"), "awemeID modal_id");
        Check.Equal("7719467160490555456", DouyinLink.AwemeId("https://www.iesdouyin.com/share/video/7719467160490555456/?region=CN"), "awemeID share/video");
        Check.Equal("7719467160490555456", DouyinLink.AwemeId("7719467160490555456"), "awemeID 裸数字");
        Check.True(DouyinLink.AwemeId("https://www.douyin.com/") is null, "awemeID 首页为 null");

        Check.True(DouyinLink.IsDouyin("https://v.douyin.com/jxER-xM398Y/"), "isDouyin 短链");
        Check.True(DouyinLink.IsDouyin("https://www.douyin.com/video/123"), "isDouyin www");
        Check.True(DouyinLink.IsDouyin("https://www.iesdouyin.com/share/video/123"), "isDouyin iesdouyin");
        Check.True(!DouyinLink.IsDouyin("https://notdouyin.com/video/123"), "isDouyin 拒绝仿冒前缀");
        Check.True(!DouyinLink.IsDouyin("https://example.com/douyin.com/video/123"), "isDouyin 拒绝路径中含 douyin");

        string mixed = "https://example.com/x https://www.douyin.com/video/7719467160490555456";
        Check.SeqEqual(new[] { "https://www.douyin.com/video/7719467160490555456" }, DouyinLink.ExtractInputs(mixed), "过滤非抖音链接");
        Check.SeqEqual(new[] { "7719467160490555456" }, DouyinLink.ExtractInputs("  7719467160490555456 \n"), "裸 aweme id 输入");
        Check.SeqEqual(Array.Empty<string>(), DouyinLink.ExtractInputs("没有链接的普通文字"), "普通文字无输入");
        Check.SeqEqual(Array.Empty<string>(), DouyinLink.ExtractInputs("https://example.com/video/7719467160490555456"), "非抖音链接无输入");

        string desc = "#冬天都来了你还不来 背面超长完整版来了哈😊#广场舞dou起来 #真实生活分享计划 #抖音玩法合伙人计划 @DOU+小助手 @抖音小助手";
        Check.Equal("冬天都来了你还不来 背面超长完整版来了哈😊", FileNaming.CleanTitle(desc), "cleanTitle 去话题与提及");
        Check.Equal("普通标题", FileNaming.CleanTitle("@某人 普通标题 #日常"), "cleanTitle 去 @ 与 #");
        Check.Equal("第一行 第二行", FileNaming.CleanTitle("第一行\n\n第二行  #话题"), "cleanTitle 折叠换行空白");
        Check.Equal("只有话题", FileNaming.CleanTitle("#只有话题"), "cleanTitle 保留首个话题文字");
        Check.Equal("话题一", FileNaming.CleanTitle("#话题一 #话题二"), "cleanTitle 在第二个 # 截断");

        Check.Equal("A B C D E F G H I J K", FileNaming.Sanitize("A/B:C*D?E\"F<G>H|I\\J\nK"), "sanitize 非法字符");
        Check.Equal("前后空白", FileNaming.Sanitize("  前后空白  "), "sanitize 去首尾空白");

        string emoji = string.Concat(Enumerable.Repeat("😊", 100));
        string cut = FileNaming.TruncateUTF8(emoji, 180);
        Check.Equal(180, Encoding.UTF8.GetByteCount(cut), "truncateUTF8 emoji 字节数");
        Check.Equal(45, cut.Length / 2, "truncateUTF8 emoji 字符数");
        string chinese = new string('影', 100);
        string cutChinese = FileNaming.TruncateUTF8(chinese, 180);
        Check.Equal(180, Encoding.UTF8.GetByteCount(cutChinese), "truncateUTF8 中文字节数");
        Check.Equal(60, cutChinese.Length, "truncateUTF8 中文字符数");

        Check.Equal("楠楠跳舞小号 - 冬天都来了你还不来 背面超长完整版来了哈😊",
            FileNaming.BaseName("楠楠跳舞小号", desc, "7719467160490555456"), "baseName 正常");
        Check.Equal("抖音用户 - 抖音视频-7719467160490555456",
            FileNaming.BaseName("", "", "7719467160490555456"), "baseName 缺作者与标题");
        string longName = FileNaming.BaseName("作者", new string('长', 200), "1");
        Check.True(Encoding.UTF8.GetByteCount(longName) <= FileNaming.MaxBaseNameBytes, "baseName 不超过 180 字节");
        Check.True(longName.StartsWith("作者 - 长", StringComparison.Ordinal), "baseName 保留开头");

        string directory = Path.Combine(Path.GetTempPath(), "shiying-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string first = FileNaming.UniqueDestination(directory, "作者 - 标题");
            Check.Equal("作者 - 标题.mp4", Path.GetFileName(first), "uniqueDestination 首个");
            File.WriteAllBytes(first, new byte[] { 1, 2, 3 });
            string second = FileNaming.UniqueDestination(directory, "作者 - 标题");
            Check.Equal("作者 - 标题 (2).mp4", Path.GetFileName(second), "uniqueDestination 第二个");
            File.WriteAllBytes(second, new byte[] { 1, 2, 3 });
            string third = FileNaming.UniqueDestination(directory, "作者 - 标题");
            Check.Equal("作者 - 标题 (3).mp4", Path.GetFileName(third), "uniqueDestination 第三个");
        }
        finally
        {
            try { Directory.Delete(directory, true); } catch { }
        }

        Check.Equal("2:54", Formatting.Duration(174_634), "duration 2:54");
        Check.Equal("0:00", Formatting.Duration(0), "duration 0:00");
        Check.Equal("0:59", Formatting.Duration(59_999), "duration 0:59");
        Check.Equal("1:01:01", Formatting.Duration(3_661_000), "duration 1:01:01");
        Check.Equal("0 B", Formatting.Bytes(0), "bytes 0");
        Check.Equal("999 B", Formatting.Bytes(999), "bytes 999");
        Check.Equal("45.8 MB", Formatting.Bytes(45_795_702), "bytes 45.8 MB");
        Check.Equal("1.50 GB", Formatting.Bytes(1_500_000_000), "bytes 1.50 GB");
    }
}

internal static class VideoParsingTests
{
    private const string Desc = "#冬天都来了你还不来 背面超长完整版来了哈😊#广场舞dou起来 #真实生活分享计划 #抖音玩法合伙人计划 @DOU+小助手 @抖音小助手";

    private static JsonElement Detail(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    private static void ExpectParseError(string json, ShiYingErrorKind kind, string name) =>
        Check.Throws(kind, () => DouyinVideoParser.Parse(Detail(json), "1"), name);

    private static string TopLevelPlayAddr(bool include) => include
        ? "\"play_addr\": {\"url_list\": [\"https://cdn.example.com/play-1080.mp4\", \"https://cdn2.example.com/play-1080.mp4\"], \"data_size\": 45795702, \"width\": 1080, \"height\": 1920},"
        : "";

    private static string RealisticDetail(bool includeTopLevelPlayAddr = true) => $$"""
        {
          "aweme_id": "7719467160490555456",
          "desc": "{{Desc}}",
          "author": {"nickname": "楠楠跳舞小号"},
          "duration": 174634,
          "images": null,
          "video": {
            "has_watermark": true,
            "width": 1080,
            "height": 1920,
            "format": "dash",
            {{TopLevelPlayAddr(includeTopLevelPlayAddr)}}
            "download_addr": {"url_list": ["https://cdn.example.com/watermarked-720.mp4"], "data_size": 61157355, "width": 720, "height": 720},
            "bit_rate": [
              {
                "gear_name": "normal_1080_0", "format": "mp4", "bit_rate": 2097905,
                "is_h265": 0, "is_bytevc1": 0, "quality_type": 1,
                "play_addr": {"url_list": ["https://cdn.example.com/normal_1080_0.mp4", "https://cdn2.example.com/normal_1080_0.mp4"], "data_size": 45795702, "width": 1080, "height": 1920}
              },
              {
                "gear_name": "1080_1_1", "format": "mp4", "bit_rate": 1010000,
                "is_h265": 1, "quality_type": 1,
                "play_addr": {"url_list": ["https://cdn.example.com/1080_1_1.mp4"], "data_size": 21970000, "width": 1080, "height": 1920}
              },
              {
                "gear_name": "dash_1080", "format": "dash", "bit_rate": 2100000,
                "is_h265": 1, "quality_type": 1,
                "play_addr": {"url_list": ["https://cdn.example.com/media-video-hvc1.mp4"], "data_size": 21970000, "width": 1080, "height": 1920}
              },
              {
                "gear_name": "normal_720_0", "format": "mp4", "bit_rate": 1560000,
                "is_h265": 0, "quality_type": 10,
                "play_addr": {"url_list": ["https://cdn.example.com/normal_720_0.mp4"], "data_size": 34000000, "width": 720, "height": 1280}
              }
            ]
          }
        }
        """;

    public static void Run()
    {
        var parsed = DouyinVideoParser.Parse(Detail(RealisticDetail()), "7719467160490555456");
        Check.Equal(3, parsed.Streams.Count, "候选流数量");
        var best = parsed.BestStream;
        Check.Equal("normal_1080_0", best.GearName, "最佳流 gearName");
        Check.Equal(1080, best.Width, "最佳流 width");
        Check.Equal(1920, best.Height, "最佳流 height");
        Check.Equal("h264", best.Codec, "最佳流 codec");
        Check.Equal(2_097_905L, best.Bitrate, "最佳流 bitrate");
        Check.Equal(45_795_702L, best.SizeBytes, "最佳流 sizeBytes");
        Check.Equal(2, best.Urls.Count, "最佳流 urls");
        Check.Equal("https://cdn.example.com/normal_1080_0.mp4", best.Url, "最佳流首地址");

        var allUrls = parsed.Streams.SelectMany(s => s.Urls).ToList();
        Check.True(!allUrls.Contains("https://cdn.example.com/watermarked-720.mp4"), "不选带水印下载地址");
        Check.True(!allUrls.Contains("https://cdn.example.com/media-video-hvc1.mp4"), "不选 DASH 流");
        Check.SeqEqual(new[] { "normal_1080_0", "1080_1_1", "normal_720_0" }, parsed.Streams.Select(s => s.GearName), "候选流顺序");
        Check.Equal("h265", parsed.Streams[1].Codec, "第二路为 h265");

        Check.Equal("楠楠跳舞小号", parsed.Author, "作者");
        Check.Equal(174_634d, parsed.DurationMS, "时长毫秒");
        Check.Equal("2:54", parsed.DurationText, "时长文本");
        Check.Equal("楠楠跳舞小号 - 冬天都来了你还不来 背面超长完整版来了哈😊", parsed.BaseName, "baseName");
        Check.Equal("冬天都来了你还不来 背面超长完整版来了哈😊", parsed.CleanTitle, "标题清洗");

        string fallbackJson = System.Text.RegularExpressions.Regex.Replace(
            RealisticDetail(), "\"bit_rate\": \\[[\\s\\S]*?\\]\\s*\\}\\s*\\}", "\"bit_rate\": []}}");
        var fallback = DouyinVideoParser.Parse(Detail(fallbackJson), "7719467160490555456");
        Check.Equal(1, fallback.Streams.Count, "空 bit_rate 回退顶层 play_addr 流数量");
        Check.Equal("play_addr", fallback.BestStream.GearName, "回退流 gearName");
        Check.Equal(1080, fallback.BestStream.Width, "回退流 width");
        Check.Equal(1920, fallback.BestStream.Height, "回退流 height");
        Check.Equal(45_795_702L, fallback.BestStream.SizeBytes, "回退流 sizeBytes");

        string higher = """
        {
          "desc": "4K", "author": {"nickname": "作者"}, "duration": 10000,
          "video": {
            "width": 1080, "height": 1920,
            "play_addr": {"url_list": ["https://cdn.example.com/top.mp4"], "data_size": 1000, "width": 1080, "height": 1920},
            "bit_rate": [
              {"gear_name": "h264_1080", "format": "mp4", "bit_rate": 8000000, "is_h265": 0,
               "play_addr": {"url_list": ["https://cdn.example.com/h264_1080.mp4"], "data_size": 1000, "width": 1080, "height": 1920}},
              {"gear_name": "h265_4k", "format": "mp4", "bit_rate": 6000000, "is_h265": 1,
               "play_addr": {"url_list": ["https://cdn.example.com/h265_4k.mp4"], "data_size": 2000, "width": 2160, "height": 3840}}
            ]
          }
        }
        """;
        var fourK = DouyinVideoParser.Parse(Detail(higher), "1");
        Check.Equal("h265_4k", fourK.BestStream.GearName, "更高分辨率 HEVC 胜出");
        Check.Equal("h265", fourK.BestStream.Codec, "更高分辨率 codec h265");
        Check.Equal(2160L * 3840L, fourK.BestStream.PixelCount, "4K 像素数");

        string tie = """
        {
          "desc": "同分辨率", "author": {"nickname": "作者"}, "duration": 10000,
          "video": {
            "width": 1080, "height": 1920,
            "bit_rate": [
              {"gear_name": "h265_big", "format": "mp4", "bit_rate": 4000000, "is_h265": 1,
               "play_addr": {"url_list": ["https://cdn.example.com/h265.mp4"], "data_size": 2000, "width": 1080, "height": 1920}},
              {"gear_name": "h264_standard", "format": "mp4", "bit_rate": 2000000, "is_h265": 0,
               "play_addr": {"url_list": ["https://cdn.example.com/h264.mp4"], "data_size": 1000, "width": 1080, "height": 1920}},
              {"gear_name": "h264_low", "format": "mp4", "bit_rate": 1000000, "is_h265": 0,
               "play_addr": {"url_list": ["https://cdn.example.com/h264_low.mp4"], "data_size": 500, "width": 1080, "height": 1920}}
            ]
          }
        }
        """;
        var sameRes = DouyinVideoParser.Parse(Detail(tie), "1");
        Check.SeqEqual(new[] { "h264_standard", "h264_low", "h265_big" }, sameRes.Streams.Select(s => s.GearName), "同分辨率 H.264 优先并按码率降序");
        Check.Equal("h264_standard", sameRes.BestStream.GearName, "同分辨率最佳流");

        string onlyDash = """
        {
          "desc": "只有 DASH", "author": {"nickname": "作者"}, "duration": 10000,
          "video": {
            "width": 1080, "height": 1920,
            "bit_rate": [
              {"gear_name": "dash", "format": "dash", "bit_rate": 2000000, "is_h265": 1,
               "play_addr": {"url_list": ["https://cdn.example.com/media-video.mp4"], "data_size": 1000, "width": 1080, "height": 1920}}
            ]
          }
        }
        """;
        ExpectParseError(onlyDash, ShiYingErrorKind.NoVideoStream, "仅 DASH 报 noVideoStream");

        ExpectParseError("""{"desc": "图文", "author": {"nickname": "作者"}, "duration": 0, "images": [{"url_list": ["https://cdn.example.com/a.jpg"]}]}""", ShiYingErrorKind.NotAVideo, "纯图文报 notAVideo");
        ExpectParseError("""{"desc": "混合", "author": {"nickname": "作者"}, "images": [{"url_list": ["https://cdn.example.com/a.jpg"]}], "video": {"play_addr": {"url_list": []}}}""", ShiYingErrorKind.NotAVideo, "图文含空 video 报 notAVideo");
        ExpectParseError("""{"desc": "空", "author": {"nickname": "作者"}}""", ShiYingErrorKind.NoVideoStream, "无 video 字段报 noVideoStream");

        string videoDuration = """
        {
          "desc": "时长", "author": {"nickname": "作者"},
          "music": {"duration": 174.634},
          "video": {
            "duration": 174634, "width": 1080, "height": 1920,
            "play_addr": {"url_list": ["https://cdn.example.com/a.mp4"], "data_size": 3000, "width": 1080, "height": 1920}
          }
        }
        """;
        var timed = DouyinVideoParser.Parse(Detail(videoDuration), "1");
        Check.Equal(174_634d, timed.DurationMS, "video.duration 回退毫秒");
        Check.Equal("2:54", timed.DurationText, "video.duration 回退文本");

        string badUrls = """
        {
          "video": {
            "width": 1080, "height": 1920,
            "bit_rate": [
              {"gear_name": "only_bad", "format": "mp4", "bit_rate": 1000, "is_h265": 0,
               "play_addr": {"url_list": ["ftp://cdn.example.com/a.mp4", ""], "data_size": 3000, "width": 1080, "height": 1920}},
              {"gear_name": "good", "format": "mp4", "bit_rate": 2000, "is_h265": 0,
               "play_addr": {"url_list": ["ftp://bad.example.com/x.mp4", "http://cdn.example.com/good.mp4?token=1&sig=%20"], "data_size": 3000, "width": 1080, "height": 1920}}
            ]
          }
        }
        """;
        var filtered = DouyinVideoParser.Parse(Detail(badUrls), "7719467160490555456");
        Check.Equal(1, filtered.Streams.Count, "过滤非 HTTP 地址后流数量");
        Check.SeqEqual(new[] { "http://cdn.example.com/good.mp4?token=1&sig=%20" }, filtered.BestStream.Urls, "过滤非 HTTP 地址后 urls");
        Check.Equal("", filtered.Author, "缺作者为空串");
        Check.Equal("抖音用户 - 抖音视频-7719467160490555456", filtered.BaseName, "缺作者标题时 baseName");
        Check.Equal(0d, filtered.DurationMS, "缺时长为 0");
        Check.Equal("0:00", filtered.DurationText, "缺时长文本");
        Check.Equal("抖音用户", filtered.DisplayAuthor, "DisplayAuthor 回退");
        Check.Equal("抖音视频-7719467160490555456", filtered.DisplayTitle, "DisplayTitle 回退");
    }
}
