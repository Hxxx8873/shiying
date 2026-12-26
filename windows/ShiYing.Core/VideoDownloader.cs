using System.Net;

namespace ShiYing.Core;

public sealed class VideoDownloader
{
    public const long MinimumFileSize = 2048;

    public string UserAgent { get; }
    public string Referer { get; }

    public VideoDownloader(string? userAgent = null, string? referer = null)
    {
        UserAgent = userAgent ?? DouyinClient.UserAgent;
        Referer = referer ?? "https://www.douyin.com/";
    }

    public async Task<string> DownloadAsync(VideoStream stream, string destination, Action<double>? onProgress = null, CancellationToken ct = default)
    {
        string fullDestination = Path.GetFullPath(destination);
        string? directory = Path.GetDirectoryName(fullDestination);
        try
        {
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        }
        catch (Exception ex)
        {
            throw ShiYingException.DownloadFailed($"无法创建保存目录：{ex.Message}");
        }

        Exception lastError = ShiYingException.DownloadFailed("没有可用的下载地址");
        foreach (string url in stream.Urls)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                return await DownloadAttemptAsync(url, fullDestination, directory ?? ".", onProgress, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;
            }
        }
        throw lastError;
    }

    private async Task<string> DownloadAttemptAsync(string url, string destination, string directory, Action<double>? onProgress, CancellationToken ct)
    {
        using var handler = new SocketsHttpHandler
        {
            UseCookies = false,
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 10,
            ConnectTimeout = TimeSpan.FromSeconds(30),
            AutomaticDecompression = DecompressionMethods.None,
        };
        using var http = new HttpClient(handler, disposeHandler: false) { Timeout = TimeSpan.FromMinutes(15) };
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        request.Headers.TryAddWithoutValidation("Referer", Referer);

        onProgress?.Invoke(0);
        string tempPath = Path.Combine(directory, $".shiying-{Guid.NewGuid():N}.part");
        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            int status = (int)response.StatusCode;
            if (status < 200 || status >= 300) throw ShiYingException.DownloadFailed($"服务器返回 HTTP {status}");

            long? total = response.Content.Headers.ContentLength;
            long written = 0;
            int lastPercent = -1;

            await using (var source = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
            await using (var target = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                var buffer = new byte[81920];
                int read;
                while ((read = await source.ReadAsync(buffer.AsMemory(0, buffer.Length), ct).ConfigureAwait(false)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                    written += read;
                    if (total is > 0)
                    {
                        int percent = (int)Math.Min(99, written * 100 / total.Value);
                        if (percent != lastPercent)
                        {
                            lastPercent = percent;
                            onProgress?.Invoke(percent / 100.0);
                        }
                    }
                }
                await target.FlushAsync(ct).ConfigureAwait(false);
            }

            if (written < MinimumFileSize) throw ShiYingException.EmptyFile();
            if (File.Exists(destination)) throw ShiYingException.DownloadFailed("同名文件已存在");
            try
            {
                File.Move(tempPath, destination, overwrite: false);
            }
            catch (IOException moveError)
            {
                if (File.Exists(destination)) throw ShiYingException.DownloadFailed("同名文件已存在");
                throw ShiYingException.DownloadFailed(moveError.Message);
            }
            TrySetUnixPermissions(destination);
            onProgress?.Invoke(1);
            return destination;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (ShiYingException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw ShiYingException.DownloadFailed(ex.Message);
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch
            {
            }
        }
    }

    private static void TrySetUnixPermissions(string path)
    {
        if (OperatingSystem.IsWindows()) return;
        try
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        }
        catch
        {
        }
    }
}
