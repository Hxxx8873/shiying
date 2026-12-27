using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using ShiYing.Core;

namespace ShiYing.Cli;

internal static class Program
{
    private const int ExitOk = 0;
    private const int ExitFailure = 1;
    private const int ExitUsage = 2;
    private const int ExitInterrupted = 130;

    private static readonly string Usage = $"""
        拾影 ShiYing {ShiYingInfo.Version} — 抖音 / 哔哩哔哩视频下载器

        用法：
          shiying [download] <链接或整段分享文案> [--out <目录>] [--resolution <画质>] [--json]
          shiying info <链接或整段分享文案> [--resolution <画质>] [--json]
          shiying --version | --help

        选项：
          -o, --out <目录>         保存目录，默认桌面
          -r, --resolution <画质>  最佳画质(默认) | 2160p | 1440p | 1080p | 720p | 540p | 480p | 360p（也接受 1080 等纯数字）
          --json                   以 JSON 输出结果
          -h, --help               显示帮助
          -v, --version            显示版本

        示例：
          shiying "3.51 uFu:/ ... https://v.douyin.com/xxxx/"
          shiying info https://www.douyin.com/video/7719467160490555456
          shiying "https://www.bilibili.com/video/BV1xx411c7mD"
          shiying info https://b23.tv/xxxx -r 720p
          shiying https://v.douyin.com/xxxx/ -r 720p -o D:\Videos
        """;

    private static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (args.Length == 0)
        {
            Console.WriteLine(Usage);
            return ExitUsage;
        }
        if (args.Contains("--help") || args.Contains("-h"))
        {
            Console.WriteLine(Usage);
            return ExitOk;
        }
        if (args[0] == "--version" || args[0] == "-v")
        {
            Console.WriteLine($"shiying {ShiYingInfo.Version}");
            return ExitOk;
        }

        var work = new List<string>(args);
        string command = "download";
        if (work[0] == "download" || work[0] == "info")
        {
            command = work[0];
            work.RemoveAt(0);
        }

        string outputDirectory = DefaultOutputDirectory();
        VideoQuality quality = VideoQuality.Best;
        bool jsonOutput = false;
        var inputParts = new List<string>();
        for (int index = 0; index < work.Count;)
        {
            switch (work[index])
            {
                case "-o":
                case "--out":
                    if (index + 1 >= work.Count) return Fail("--out 需要一个目录参数", ExitUsage);
                    outputDirectory = work[index + 1];
                    index += 2;
                    break;
                case "-r":
                case "--resolution":
                    if (index + 1 >= work.Count) return Fail("--resolution 需要一个画质参数", ExitUsage);
                    string raw = work[index + 1];
                    if (!VideoQualities.TryParse(raw, out quality))
                        return Fail($"不支持的画质：{raw}（可选 best/2160p/1440p/1080p/720p/540p/480p/360p）", ExitUsage);
                    index += 2;
                    break;
                case "--json":
                    jsonOutput = true;
                    index += 1;
                    break;
                default:
                    inputParts.Add(work[index]);
                    index += 1;
                    break;
            }
        }

        string input = string.Join(" ", inputParts);
        if (input.Trim().Length == 0) return Fail("缺少视频链接或分享文案", ExitUsage);
        if (VideoSources.Detect(input) is null) return Fail(ShiYingException.InvalidLink().Message, ExitFailure);

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        try
        {
            using var client = new MediaClient();
            var video = await client.FetchVideoAsync(input, status =>
            {
                if (!jsonOutput) Console.Error.WriteLine(status);
            }, cts.Token);

            var selected = video.StreamFor(quality);
            if (command == "info")
            {
                if (jsonOutput) Console.WriteLine(BuildJson(video, quality, null, null));
                else PrintInfo(video, quality);
                return ExitOk;
            }

            string directory = ResolveDirectory(outputDirectory);
            int lastPercent = -1;
            string file = await client.DownloadAsync(video, quality, directory, progress =>
            {
                if (jsonOutput) return;
                int percent = Math.Min(100, (int)Math.Floor(progress * 100));
                if (percent == lastPercent) return;
                lastPercent = percent;
                Console.Error.Write($"\r下载中 {percent}%");
            }, cts.Token);
            if (!jsonOutput) Console.Error.Write("\r");

            long actualSize = new FileInfo(file).Length;
            if (jsonOutput)
            {
                Console.WriteLine(BuildJson(video, quality, file, actualSize));
            }
            else
            {
                Console.WriteLine();
                Console.WriteLine($"已保存：{file}");
                Console.WriteLine($"画质：{StreamSummary(selected)} · 时长 {video.DurationText}");
                Console.WriteLine($"分辨率：{selected.Width}×{selected.Height}");
                Console.WriteLine($"作者：{(video.Author.Length == 0 ? "未知" : video.Author)}");
                Console.WriteLine($"标题：{FileNaming.CleanTitle(video.Description)}");
            }
            return ExitOk;
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            return Fail("已取消", ExitInterrupted);
        }
        catch (ShiYingException ex)
        {
            return Fail(ex.Message, ExitFailure);
        }
        catch (Exception ex)
        {
            return Fail(ex.Message, ExitFailure);
        }
    }

    private static string DefaultOutputDirectory() =>
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    private static string ResolveDirectory(string raw)
    {
        string path = raw.Trim();
        if (path == "~" || path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal))
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            path = path.Length == 1 ? home : Path.Combine(home, path[2..]);
        }
        return Path.GetFullPath(path);
    }

    private static void PrintInfo(DouyinVideo video, VideoQuality quality)
    {
        string title = FileNaming.CleanTitle(video.Description);
        Console.WriteLine($"标题：{(title.Length == 0 ? "（无）" : title)}");
        Console.WriteLine($"作者：{(video.Author.Length == 0 ? "未知" : video.Author)}");
        Console.WriteLine($"来源：{video.Source.DisplayName()}");
        Console.WriteLine($"时长：{video.DurationText}");
        Console.WriteLine($"视频 ID：{video.AwemeID}");
        Console.WriteLine($"最佳画质：{StreamSummary(video.BestStream)}（{video.BestStream.GearName}）");
        var selected = video.StreamFor(quality);
        Console.WriteLine($"所选画质：{quality.Title()} → {selected.Width}×{selected.Height}（{selected.GearName}）");
        Console.WriteLine($"候选流：{video.Streams.Count} 个");
        for (int offset = 0; offset < video.Streams.Count; offset++)
        {
            var stream = video.Streams[offset];
            string marker = offset == 0 ? "★" : " ";
            Console.WriteLine($"  {marker} {StreamSummary(stream)}  {stream.Codec.ToUpperInvariant()}  {stream.GearName}  镜像 {stream.Urls.Count}");
        }
    }

    private static string StreamSummary(VideoStream stream)
    {
        string mbps = stream.Bitrate > 0 ? Formatting.Mbps(stream.Bitrate) : "码率未知";
        return $"{stream.Width}×{stream.Height} {mbps} {Formatting.Bytes(stream.SizeBytes)}";
    }

    private static JsonObject StreamObject(VideoStream s) => new()
    {
        ["width"] = s.Width,
        ["height"] = s.Height,
        ["codec"] = s.Codec,
        ["bitrate"] = s.Bitrate,
        ["sizeBytes"] = s.SizeBytes,
        ["gearName"] = s.GearName,
    };

    private static string BuildJson(DouyinVideo video, VideoQuality quality, string? file, long? fileSize)
    {
        var best = video.BestStream;
        var selected = video.StreamFor(quality);
        var bestObject = StreamObject(best);
        bestObject["urls"] = new JsonArray(best.Urls.Select(u => (JsonNode)JsonValue.Create(u)!).ToArray());
        var obj = new JsonObject
        {
            ["source"] = video.Source.RawValue(),
            ["id"] = video.AwemeID,
            ["awemeId"] = video.AwemeID,
            ["title"] = FileNaming.CleanTitle(video.Description),
            ["description"] = video.Description,
            ["author"] = video.Author,
            ["durationMs"] = video.DurationMS,
            ["durationText"] = video.DurationText,
            ["bestStream"] = bestObject,
            ["streamCount"] = video.Streams.Count,
            ["requestedQuality"] = quality.RawValue(),
            ["selectedStream"] = StreamObject(selected),
            ["width"] = selected.Width,
            ["height"] = selected.Height,
            ["resolution"] = $"{selected.Width}×{selected.Height}",
            ["shortSide"] = selected.ShortSide,
            ["longSide"] = selected.LongSide,
            ["codec"] = selected.Codec,
            ["gearName"] = selected.GearName,
            ["bitrate"] = selected.Bitrate,
            ["sizeBytes"] = selected.SizeBytes,
        };
        if (file is not null) obj["file"] = file;
        if (fileSize is not null) obj["fileSizeBytes"] = fileSize.Value;
        var options = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        return obj.ToJsonString(options);
    }

    private static int Fail(string message, int code)
    {
        Console.Error.WriteLine($"错误：{message}");
        return code;
    }
}
