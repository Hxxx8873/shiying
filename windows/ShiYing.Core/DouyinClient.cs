using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ShiYing.Core;

public sealed class DouyinClient : IDisposable
{
    public const string UserAgent =
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 "
        + "(KHTML, like Gecko) Chrome/122.0.0.0 Safari/537.36";

    public const string BaseParams =
        "device_platform=webapp&aid=6383&channel=channel_pc_web&pc_client_type=1"
        + "&version_code=170400&version_name=17.4.0&cookie_enabled=true"
        + "&screen_width=1512&screen_height=982&browser_language=zh-CN"
        + "&browser_platform=MacIntel&browser_name=Chrome&browser_version=122.0.0.0"
        + "&browser_online=true&engine_name=Blink&engine_version=122.0.0.0"
        + "&os_name=Mac+OS&os_version=10.15.7&platform=PC";

    private const string TtwidUrl = "https://ttwid.bytedance.com/ttwid/union/register/";
    private const string TtwidBody =
        "{\"region\":\"cn\",\"aid\":1768,\"needFid\":false,\"service\":\"www.ixigua.com\",\"migrate_info\":{\"ticket\":\"\",\"source\":\"node\"},\"cbUrlProtocol\":\"https\",\"union\":true}";

    private const int MaxRedirects = 5;

    private static readonly string[] VisitorCookieNames = { "uifid", "uifid_temp", "uifidtemp", "UIFID", "UIFID_TEMP", "UIFIDTEMP" };
    private static readonly HashSet<string> CookieAttributes = new(StringComparer.Ordinal)
    {
        "path", "domain", "max-age", "expires", "samesite", "secure", "httponly", "comment", "version",
    };
    private static readonly Regex SetCookieSplit = new(@",\s*(?=[A-Za-z0-9_\-\.]+\s*=)", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly HttpClient _http;
    private readonly ABogus _abogus;
    private readonly Dictionary<string, string> _cookies = new(StringComparer.Ordinal);

    public DouyinClient()
    {
        var handler = new SocketsHttpHandler
        {
            UseCookies = false,
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.None,
            ConnectTimeout = TimeSpan.FromSeconds(15),
            PooledConnectionLifetime = TimeSpan.FromMinutes(10),
        };
        _http = new HttpClient(handler, disposeHandler: true) { Timeout = TimeSpan.FromSeconds(30) };
        _abogus = new ABogus(UserAgent, ABogus.GenerateFingerprint("MacIntel"));
    }

    public IReadOnlyDictionary<string, string> Cookies => _cookies;

    private string CookieHeader => string.Join("; ", _cookies.Select(kv => $"{kv.Key}={kv.Value}"));

    private string? VisitorID
    {
        get
        {
            foreach (string name in VisitorCookieNames)
            {
                if (_cookies.TryGetValue(name, out string? value) && !string.IsNullOrEmpty(value)) return value;
            }
            return null;
        }
    }

    private void Absorb(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values)) return;
        foreach (string raw in values)
        {
            foreach (string piece in SetCookieSplit.Replace(raw, "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                int semi = piece.IndexOf(';');
                string pair = semi >= 0 ? piece[..semi] : piece;
                int eq = pair.IndexOf('=');
                if (eq <= 0) continue;
                string name = pair[..eq].Trim();
                if (name.Length == 0 || CookieAttributes.Contains(name.ToLowerInvariant())) continue;
                string value = pair[(eq + 1)..].Trim();
                _cookies[name] = value;
            }
        }
    }

    private Dictionary<string, string> BaseHeaders(string referer) => new()
    {
        ["User-Agent"] = UserAgent,
        ["Referer"] = referer,
        ["Accept"] = "application/json, text/plain, */*",
        ["Accept-Language"] = "zh-CN,zh;q=0.9",
        ["Cookie"] = CookieHeader,
    };

    private static bool IsRedirect(int status) => status is 301 or 302 or 303 or 307 or 308;

    private sealed record HttpResult(int Status, Uri FinalUri, byte[] Data);

    private async Task<HttpResult> SendCoreAsync(HttpMethod method, string urlString, IReadOnlyDictionary<string, string> headers,
        byte[]? body, string? contentType, CancellationToken ct)
    {
        if (!Uri.TryCreate(urlString, UriKind.Absolute, out Uri? current))
            throw ShiYingException.Network("请求地址无效");
        bool sendCookie = headers.ContainsKey("Cookie");
        int hop = 0;

        while (true)
        {
            ct.ThrowIfCancellationRequested();
            using var request = new HttpRequestMessage(method, current);
            request.Version = HttpVersion.Version20;
            request.VersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
            foreach (var kv in headers)
            {
                if (kv.Key == "Cookie") continue;
                request.Headers.TryAddWithoutValidation(kv.Key, kv.Value);
            }
            if (sendCookie)
            {
                string cookie = CookieHeader;
                if (cookie.Length > 0) request.Headers.TryAddWithoutValidation("Cookie", cookie);
            }
            if (body is not null)
            {
                var content = new ByteArrayContent(body);
                if (contentType is not null) content.Headers.TryAddWithoutValidation("Content-Type", contentType);
                request.Content = content;
            }

            HttpResponseMessage response;
            try
            {
                response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException)
            {
                throw ShiYingException.Network(ex.Message);
            }

            using (response)
            {
                Absorb(response);
                int status = (int)response.StatusCode;
                Uri? location = response.Headers.Location;
                if (IsRedirect(status) && location is not null && hop < MaxRedirects)
                {
                    Uri next = location.IsAbsoluteUri ? location : new Uri(current, location);
                    if (status == 303 || ((status == 301 || status == 302) && method == HttpMethod.Post))
                    {
                        method = HttpMethod.Get;
                        body = null;
                        contentType = null;
                    }
                    current = next;
                    hop++;
                    continue;
                }

                byte[] data;
                try
                {
                    data = await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException)
                {
                    throw ShiYingException.Network(ex.Message);
                }
                return new HttpResult(status, current, data);
            }
        }
    }

    private static string EncodeAlphanumerics(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var sb = new StringBuilder(bytes.Length * 3);
        foreach (byte b in bytes)
        {
            if ((b >= 'A' && b <= 'Z') || (b >= 'a' && b <= 'z') || (b >= '0' && b <= '9'))
                sb.Append((char)b);
            else
                sb.Append('%').Append("0123456789ABCDEF"[b >> 4]).Append("0123456789ABCDEF"[b & 0x0F]);
        }
        return sb.ToString();
    }

    private async Task<JsonElement> SendJsonAsync(string url, Dictionary<string, string> headers, Dictionary<string, string>? extraHeaders, CancellationToken ct)
    {
        var merged = new Dictionary<string, string>(headers);
        if (extraHeaders is not null)
        {
            foreach (var kv in extraHeaders) merged[kv.Key] = kv.Value;
        }
        var result = await SendCoreAsync(HttpMethod.Get, url, merged, null, null, ct).ConfigureAwait(false);
        if (result.Status == 403) throw ShiYingException.Blocked();
        if (result.Status != 200) throw ShiYingException.Http(result.Status);
        try
        {
            using var doc = JsonDocument.Parse(result.Data);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) throw ShiYingException.BadResponse("接口数据解析失败");
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            throw ShiYingException.BadResponse("接口数据解析失败");
        }
    }

    private async Task<JsonElement> SignedJsonAsync(string path, string parms, string referer, CancellationToken ct)
    {
        string signature = _abogus.Sign(parms);
        string encoded = EncodeAlphanumerics(signature);
        string url = $"https://www.douyin.com{path}?{parms}&a_bogus={encoded}";
        return await SendJsonAsync(url, BaseHeaders(referer), null, ct).ConfigureAwait(false);
    }

    private async Task EnsureSessionAsync(bool force, CancellationToken ct)
    {
        if (!force && _cookies.ContainsKey("UIFID_TEMP")) return;
        if (force) _cookies.Clear();

        if (!_cookies.ContainsKey("ttwid"))
        {
            var headers = new Dictionary<string, string> { ["User-Agent"] = UserAgent };
            var result = await SendCoreAsync(HttpMethod.Post, TtwidUrl, headers, Encoding.UTF8.GetBytes(TtwidBody), "application/json", ct).ConfigureAwait(false);
            if (!_cookies.ContainsKey("ttwid"))
            {
                string text = Encoding.UTF8.GetString(result.Data);
                throw ShiYingException.BadResponse("获取临时凭证失败：" + TruncateRunes(text, 120));
            }
        }

        await WarmUpHomeAsync(ct).ConfigureAwait(false);
        await SignedJsonAsync(
            "/aweme/v1/web/tab/feed/",
            BaseParams + "&count=2&refresh_index=1&tag_id=&type=0&is_auto_play=0&downlink=10&effective_type=4g&round_trip_time=50",
            "https://www.douyin.com/",
            ct).ConfigureAwait(false);
    }

    private async Task WarmUpHomeAsync(CancellationToken ct)
    {
        var headers = new Dictionary<string, string>
        {
            ["User-Agent"] = UserAgent,
            ["Cookie"] = CookieHeader,
            ["Accept"] = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
            ["Accept-Language"] = "zh-CN,zh;q=0.9",
        };
        try
        {
            await SendCoreAsync(HttpMethod.Get, "https://www.douyin.com/?recommend=1", headers, null, null, ct).ConfigureAwait(false);
        }
        catch (ShiYingException)
        {
        }
    }

    private static string TruncateRunes(string text, int count)
    {
        int taken = 0;
        int index = 0;
        while (index < text.Length && taken < count)
        {
            index += char.IsHighSurrogate(text[index]) && index + 1 < text.Length ? 2 : 1;
            taken++;
        }
        return text[..index];
    }

    public async Task<string> ResolveAwemeIDAsync(string link, CancellationToken ct = default)
    {
        string trimmed = link.Trim();
        var inputs = DouyinLink.ExtractInputs(trimmed);
        if (inputs.Count == 0) throw ShiYingException.InvalidLink();
        string normalized = inputs[0];
        if (!normalized.Contains("v.douyin.com", StringComparison.Ordinal) && DouyinLink.AwemeId(normalized) is { } direct) return direct;
        if (!Uri.TryCreate(normalized, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw ShiYingException.InvalidLink();

        var headers = new Dictionary<string, string>
        {
            ["User-Agent"] = UserAgent,
            ["Accept-Language"] = "zh-CN,zh;q=0.9",
        };
        var result = await SendCoreAsync(HttpMethod.Get, normalized, headers, null, null, ct).ConfigureAwait(false);
        if (DouyinLink.AwemeId(result.FinalUri.AbsoluteUri) is { } finalId) return finalId;
        string html = Encoding.UTF8.GetString(result.Data);
        if (DouyinLink.AwemeId(html) is { } htmlId) return htmlId;
        throw ShiYingException.InvalidLink();
    }

    public async Task<DouyinVideo> FetchVideoAsync(string link, Action<string>? onStatus = null, CancellationToken ct = default)
    {
        string awemeID;
        try
        {
            awemeID = await ResolveAwemeIDAsync(link, ct).ConfigureAwait(false);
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
                onStatus?.Invoke(attempt == 1 ? "正在解析链接…" : $"解析失败，正在重试（第 {attempt} 次）…");
                if (attempt == 1)
                {
                    await EnsureSessionAsync(false, ct).ConfigureAwait(false);
                }
                else
                {
                    await Task.Delay((attempt - 1) * 1200, ct).ConfigureAwait(false);
                    await EnsureSessionAsync(true, ct).ConfigureAwait(false);
                }
                var json = await RequestDetailAsync(awemeID, ct).ConfigureAwait(false);
                if (!json.TryGetProperty("aweme_detail", out var detail) || detail.ValueKind != JsonValueKind.Object)
                    throw ShiYingException.VideoUnavailable();
                return DouyinVideoParser.Parse(detail, awemeID);
            }
            catch (ShiYingException error)
            {
                lastError = error;
                if ((error.Kind is ShiYingErrorKind.Blocked or ShiYingErrorKind.Network or ShiYingErrorKind.Http) && attempt < 3)
                    continue;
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

    private async Task<JsonElement> RequestDetailAsync(string awemeID, CancellationToken ct)
    {
        string uifid = VisitorID ?? throw ShiYingException.Blocked();
        string parms = $"aweme_id={awemeID}&{BaseParams}";
        long stamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var signed = SecSdkWebSign.Sign(parms, uifid, stamp);
        string url = "https://www.douyin.com/aweme/v1/web/aweme/detail/"
            + $"?{signed.Query}&{SecSdkWebSign.SignatureParam}={signed.Signature}";
        var extra = new Dictionary<string, string>
        {
            ["uifid"] = uifid,
            [SecSdkWebSign.SignatureParam] = signed.Signature,
            [SecSdkWebSign.ExpireHeader] = stamp.ToString(CultureInfo.InvariantCulture),
        };
        return await SendJsonAsync(url, BaseHeaders($"https://www.douyin.com/video/{awemeID}"), extra, ct).ConfigureAwait(false);
    }

    public async Task<string> DownloadAsync(DouyinVideo video, VideoQuality quality, string directory,
        Action<double>? onProgress = null, CancellationToken ct = default)
    {
        string destination = FileNaming.UniqueDestination(directory, video.BaseName, "mp4");
        return await new VideoDownloader(UserAgent, video.Source.Referer())
            .DownloadAsync(video.StreamFor(quality), destination, onProgress, ct).ConfigureAwait(false);
    }

    public void Dispose() => _http.Dispose();
}
