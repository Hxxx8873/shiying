using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

namespace ShiYing.Core;

/// <summary>
/// 哔哩哔哩视频解析与下载。
/// 游客态通过 playurl 的 durl（单文件 MP4，带音轨）取流，最高 720P。
/// </summary>
public sealed class BilibiliClient : IDisposable
{
    public const string UserAgent = DouyinClient.UserAgent;

    private readonly HttpClient _http;
    private string? _buvid3;
    private string? _buvid4;

    public BilibiliClient()
    {
        var handler = new SocketsHttpHandler
        {
            UseCookies = false,
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 10,
            AutomaticDecompression = DecompressionMethods.All,
            ConnectTimeout = TimeSpan.FromSeconds(15),
            PooledConnectionLifetime = TimeSpan.FromMinutes(10),
        };
        _http = new HttpClient(handler, disposeHandler: true) { Timeout = TimeSpan.FromSeconds(30) };
    }

    private string? CookieHeader
    {
        get
        {
            var parts = new List<string>();
            if (_buvid3 is not null) parts.Add($"buvid3={_buvid3}");
            if (_buvid4 is not null) parts.Add($"buvid4={_buvid4}");
            return parts.Count == 0 ? null : string.Join("; ", parts);
        }
    }

    private sealed record Reply(int Status, Uri? FinalUri, byte[] Data);

    private async Task<Reply> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            byte[] data = await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
            return new Reply((int)response.StatusCode, response.RequestMessage?.RequestUri, data);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException)
        {
            throw ShiYingException.Network(ex.Message);
        }
    }

    private HttpRequestMessage NewRequest(string url, string referer, bool cookies)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        request.Headers.TryAddWithoutValidation("Referer", referer);
        request.Headers.TryAddWithoutValidation("Origin", "https://www.bilibili.com");
        request.Headers.TryAddWithoutValidation("Accept", "application/json, text/plain, */*");
        request.Headers.TryAddWithoutValidation("Accept-Language", "zh-CN,zh;q=0.9");
        if (cookies)
        {
            string? cookie = CookieHeader;
            if (cookie is not null) request.Headers.TryAddWithoutValidation("Cookie", cookie);
        }
        return request;
    }

    /// <summary>游客态也要带 buvid，否则 view / playurl 会被 412 风控拦截。</summary>
    private async Task EnsureSessionAsync(bool force, CancellationToken ct)
    {
        if (force)
        {
            _buvid3 = null;
            _buvid4 = null;
        }
        if (_buvid3 is not null) return;

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.bilibili.com/x/frontend/finger/spi");
        request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        request.Headers.TryAddWithoutValidation("Referer", "https://www.bilibili.com/");
        request.Headers.TryAddWithoutValidation("Accept", "application/json, text/plain, */*");
        var reply = await SendAsync(request, ct).ConfigureAwait(false);
        if (reply.Status == 412) throw ShiYingException.Blocked();
        if (reply.Status != 200) throw ShiYingException.Http(reply.Status);

        try
        {
            using var document = JsonDocument.Parse(reply.Data);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object &&
                root.TryGetProperty("data", out var payload) &&
                payload.ValueKind == JsonValueKind.Object &&
                payload.TryGetProperty("b_3", out var b3) && b3.ValueKind == JsonValueKind.String &&
                payload.TryGetProperty("b_4", out var b4) && b4.ValueKind == JsonValueKind.String)
            {
                string? first = b3.GetString();
                string? second = b4.GetString();
                if (!string.IsNullOrEmpty(first) && !string.IsNullOrEmpty(second))
                {
                    _buvid3 = first;
                    _buvid4 = second;
                    return;
                }
            }
        }
        catch (JsonException)
        {
        }
        throw ShiYingException.BadResponse("获取哔哩哔哩临时凭证失败");
    }

    private static string Query(params (string Name, string Value)[] items) =>
        string.Join("&", items.Select(item =>
            Uri.EscapeDataString(item.Name) + "=" + Uri.EscapeDataString(item.Value)));

    private async Task<JsonElement> ApiDataAsync(string path, string query, string referer, CancellationToken ct)
    {
        string url = "https://api.bilibili.com" + path + (query.Length > 0 ? "?" + query : "");
        using var request = NewRequest(url, referer, cookies: true);
        var reply = await SendAsync(request, ct).ConfigureAwait(false);
        if (reply.Status == 412) throw ShiYingException.Blocked();
        if (reply.Status != 200) throw ShiYingException.Http(reply.Status);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(reply.Data);
        }
        catch (JsonException)
        {
            throw ShiYingException.BadResponse("接口数据解析失败");
        }
        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw ShiYingException.BadResponse("接口数据解析失败");
            int code = root.TryGetProperty("code", out var codeElement) ? (int)Integer(codeElement) : 0;
            if (code != 0)
            {
                string message = root.TryGetProperty("message", out var messageElement) &&
                                 messageElement.ValueKind == JsonValueKind.String
                    ? messageElement.GetString() ?? ""
                    : "";
                throw ErrorFor(code, message);
            }
            if (!root.TryGetProperty("data", out var payload) || payload.ValueKind != JsonValueKind.Object)
                throw ShiYingException.VideoUnavailable();
            return payload.Clone();
        }
    }

    private static ShiYingException ErrorFor(int code, string message) => code switch
    {
        -404 or 62002 or 62012 => ShiYingException.VideoUnavailable(),
        -412 or -352 or -799 or -509 => ShiYingException.Blocked(),
        62004 => ShiYingException.BadResponse("稿件审核中，暂时无法保存"),
        -10403 or -4043 => ShiYingException.BadResponse("该视频有地区限制，无法保存"),
        -400 => ShiYingException.BadResponse("哔哩哔哩接口参数有误，可能视频地址已失效"),
        _ => ShiYingException.BadResponse(
            message.Length == 0
                ? $"哔哩哔哩接口返回错误：错误码 {code}"
                : $"哔哩哔哩接口返回错误：{message}（错误码 {code}）"),
    };

    private static bool IsRetryable(ShiYingException error) => error.Kind switch
    {
        ShiYingErrorKind.Blocked or ShiYingErrorKind.Network => true,
        ShiYingErrorKind.Http => error.StatusCode >= 500,
        _ => false,
    };

    private async Task<BilibiliReference> ResolveAsync(BilibiliTarget target, CancellationToken ct)
    {
        if (target.Reference is not null) return target.Reference;
        if (target.ShortLink is null) throw ShiYingException.InvalidLink();

        using var request = new HttpRequestMessage(HttpMethod.Get, target.ShortLink);
        request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        request.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        request.Headers.TryAddWithoutValidation("Accept-Language", "zh-CN,zh;q=0.9");
        var reply = await SendAsync(request, ct).ConfigureAwait(false);
        if (reply.FinalUri is not null)
        {
            var fromFinal = BilibiliLink.TargetFromUrl(reply.FinalUri, reply.FinalUri.AbsoluteUri);
            if (fromFinal?.Reference is not null) return fromFinal.Reference;
        }

        string html = Encoding.UTF8.GetString(reply.Data);
        var fromHtml = BilibiliLink.TargetFrom(html);
        if (fromHtml?.Reference is not null) return fromHtml.Reference;
        throw ShiYingException.InvalidLink();
    }

    public async Task<DouyinVideo> FetchVideoAsync(string link, Action<string>? onStatus = null, CancellationToken ct = default)
    {
        var target = BilibiliLink.TargetFrom(link) ?? throw ShiYingException.InvalidLink();

        BilibiliReference reference;
        try
        {
            onStatus?.Invoke("正在解析链接…");
            reference = await ResolveAsync(target, ct).ConfigureAwait(false);
        }
        catch (ShiYingException)
        {
            throw;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw ShiYingException.Network(ex.Message);
        }

        ShiYingException lastError = ShiYingException.Blocked();
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                onStatus?.Invoke(attempt == 1 ? "正在获取哔哩哔哩视频信息…" : $"解析失败，正在重试（第 {attempt} 次）…");
                if (attempt > 1)
                {
                    await Task.Delay((attempt - 1) * 1200, ct).ConfigureAwait(false);
                    await EnsureSessionAsync(true, ct).ConfigureAwait(false);
                }
                else
                {
                    await EnsureSessionAsync(false, ct).ConfigureAwait(false);
                }
                return await FetchAsync(reference, ct).ConfigureAwait(false);
            }
            catch (ShiYingException error)
            {
                lastError = error;
                if (attempt < 3 && IsRetryable(error)) continue;
                throw;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ShiYingException.Network(ex.Message);
                if (attempt < 3) continue;
            }
        }
        throw lastError;
    }

    private async Task<DouyinVideo> FetchAsync(BilibiliReference reference, CancellationToken ct)
    {
        string viewQuery;
        string referer;
        if (reference.Bvid is { Length: > 0 } bvid)
        {
            viewQuery = Query(("bvid", bvid));
            referer = $"https://www.bilibili.com/video/{bvid}";
        }
        else if (reference.Aid is > 0)
        {
            viewQuery = Query(("aid", reference.Aid.Value.ToString(CultureInfo.InvariantCulture)));
            referer = $"https://www.bilibili.com/video/av{reference.Aid.Value}";
        }
        else
        {
            throw ShiYingException.InvalidLink();
        }

        var viewData = await ApiDataAsync("/x/web-interface/view", viewQuery, referer, ct).ConfigureAwait(false);
        var parsed = BilibiliVideoParser.ParseView(viewData, reference.Page);

        var byQuality = new Dictionary<int, VideoStream>();
        bool sawMultipleSegments = false;

        var first = await PlayUrlAsync(parsed, 127, ct).ConfigureAwait(false);
        if (first.Stream is not null) byQuality[first.Quality] = first.Stream;
        sawMultipleSegments = first.HasMultipleSegments;

        foreach (int qn in first.AcceptedQualities)
        {
            if (qn == first.Quality) continue;
            BilibiliPlayInfo info;
            try
            {
                info = await PlayUrlAsync(parsed, qn, ct).ConfigureAwait(false);
            }
            catch (ShiYingException)
            {
                continue;
            }
            if (info.HasMultipleSegments) sawMultipleSegments = true;
            if (info.Stream is not null) byQuality[info.Quality] = info.Stream;
        }

        if (byQuality.Count == 0)
        {
            if (sawMultipleSegments)
                throw ShiYingException.BadResponse("这个视频由多个分段组成，暂时无法直接保存");
            throw ShiYingException.NoVideoStream();
        }

        var streams = byQuality.Values
            .OrderByDescending(stream => stream.PixelCount)
            .ThenByDescending(stream => stream.Bitrate)
            .ThenByDescending(stream => stream.SizeBytes)
            .ToList();

        return new DouyinVideo(parsed.Bvid, parsed.Title, parsed.Author, parsed.DurationMS, streams,
            VideoSource.Bilibili, parsed.CoverURL);
    }

    private async Task<BilibiliPlayInfo> PlayUrlAsync(BilibiliParsedView video, int qn, CancellationToken ct)
    {
        string query = Query(
            ("bvid", video.Bvid),
            ("cid", video.Cid.ToString(CultureInfo.InvariantCulture)),
            ("qn", qn.ToString(CultureInfo.InvariantCulture)),
            ("fnval", "1"),
            ("fnver", "0"),
            ("fourk", "1"));
        var data = await ApiDataAsync("/x/player/playurl", query, $"https://www.bilibili.com/video/{video.Bvid}", ct)
            .ConfigureAwait(false);
        return BilibiliVideoParser.ParsePlayInfo(data, video.Width, video.Height);
    }

    public async Task<string> DownloadAsync(DouyinVideo video, VideoQuality quality, string directory,
        Action<double>? onProgress = null, CancellationToken ct = default)
    {
        string destination = FileNaming.UniqueDestination(directory, video.BaseName, "mp4");
        return await new VideoDownloader(UserAgent, VideoSource.Bilibili.Referer())
            .DownloadAsync(video.StreamFor(quality), destination, onProgress, ct)
            .ConfigureAwait(false);
    }

    public void Dispose() => _http.Dispose();

    private static long Integer(JsonElement element)
    {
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
