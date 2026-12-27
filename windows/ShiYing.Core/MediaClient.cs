namespace ShiYing.Core;

/// <summary>面向界面与命令行的统一入口：自动识别抖音 / 哔哩哔哩链接并分派。</summary>
public sealed class MediaClient : IDisposable
{
    private readonly DouyinClient _douyin = new();
    private readonly BilibiliClient _bilibili = new();

    public static VideoSource? DetectSource(string text) => VideoSources.Detect(text);

    public async Task<DouyinVideo> FetchVideoAsync(string link, Action<string>? onStatus = null, CancellationToken ct = default)
    {
        string trimmed = link.Trim();
        VideoSource source = VideoSources.Detect(trimmed) ?? throw ShiYingException.InvalidLink();
        return source == VideoSource.Bilibili
            ? await _bilibili.FetchVideoAsync(trimmed, onStatus, ct).ConfigureAwait(false)
            : await _douyin.FetchVideoAsync(trimmed, onStatus, ct).ConfigureAwait(false);
    }

    public async Task<string> DownloadAsync(DouyinVideo video, VideoQuality quality, string directory,
        Action<double>? onProgress = null, CancellationToken ct = default)
    {
        return video.Source == VideoSource.Bilibili
            ? await _bilibili.DownloadAsync(video, quality, directory, onProgress, ct).ConfigureAwait(false)
            : await _douyin.DownloadAsync(video, quality, directory, onProgress, ct).ConfigureAwait(false);
    }

    public void Dispose()
    {
        _douyin.Dispose();
        _bilibili.Dispose();
    }
}
