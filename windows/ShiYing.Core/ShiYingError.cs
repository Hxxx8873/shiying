using System.Globalization;

namespace ShiYing.Core;

public enum ShiYingErrorKind
{
    InvalidLink,
    Blocked,
    VideoUnavailable,
    NotAVideo,
    NoVideoStream,
    Http,
    BadResponse,
    Network,
    DownloadFailed,
    EmptyFile,
}

public sealed class ShiYingException : Exception
{
    public ShiYingErrorKind Kind { get; }
    public int StatusCode { get; }
    public string Detail { get; }

    public ShiYingException(ShiYingErrorKind kind, string detail = "", int statusCode = 0)
        : base(Describe(kind, detail, statusCode))
    {
        Kind = kind;
        Detail = detail;
        StatusCode = statusCode;
    }

    public static ShiYingException InvalidLink() => new(ShiYingErrorKind.InvalidLink);

    public static ShiYingException Blocked() => new(ShiYingErrorKind.Blocked);

    public static ShiYingException VideoUnavailable() => new(ShiYingErrorKind.VideoUnavailable);

    public static ShiYingException NotAVideo() => new(ShiYingErrorKind.NotAVideo);

    public static ShiYingException NoVideoStream() => new(ShiYingErrorKind.NoVideoStream);

    public static ShiYingException Http(int status) => new(ShiYingErrorKind.Http, "", status);

    public static ShiYingException BadResponse(string message) => new(ShiYingErrorKind.BadResponse, message);

    public static ShiYingException Network(string message) => new(ShiYingErrorKind.Network, message);

    public static ShiYingException DownloadFailed(string message) => new(ShiYingErrorKind.DownloadFailed, message);

    public static ShiYingException EmptyFile() => new(ShiYingErrorKind.EmptyFile);

    private static string Describe(ShiYingErrorKind kind, string detail, int status) => kind switch
    {
        ShiYingErrorKind.InvalidLink => "没找到有效的抖音视频链接，请重新复制分享链接",
        ShiYingErrorKind.Blocked => "抖音风控拦截（403），自动重试 3 次仍未通过，等 1–2 分钟再试一次",
        ShiYingErrorKind.VideoUnavailable => "未取到视频数据，可能视频已删除、设为私密或需要登录",
        ShiYingErrorKind.NotAVideo => "这是图文作品，拾影目前只下载视频",
        ShiYingErrorKind.NoVideoStream => "该作品没有可用的 MP4 视频流",
        ShiYingErrorKind.Http => $"接口返回异常（HTTP {status.ToString(CultureInfo.InvariantCulture)}）",
        ShiYingErrorKind.BadResponse => detail,
        ShiYingErrorKind.Network => $"网络请求失败：{detail}",
        ShiYingErrorKind.DownloadFailed => $"下载失败：{detail}",
        ShiYingErrorKind.EmptyFile => "下载文件异常（体积过小，可能被风控拦截）",
        _ => detail,
    };
}
