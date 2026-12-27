namespace ShiYing.Core;

/// <summary>拾影支持的视频来源。</summary>
public enum VideoSource
{
    Douyin,
    Bilibili,
}

public static class VideoSources
{
    public static string DisplayName(this VideoSource source) =>
        source == VideoSource.Bilibili ? "哔哩哔哩" : "抖音";

    /// <summary>下载媒体文件时需要携带的 Referer。</summary>
    public static string Referer(this VideoSource source) =>
        source == VideoSource.Bilibili ? "https://www.bilibili.com/" : "https://www.douyin.com/";

    public static string FallbackAuthor(this VideoSource source) =>
        source == VideoSource.Bilibili ? "哔哩哔哩用户" : "抖音用户";

    public static string FallbackTitlePrefix(this VideoSource source) =>
        source == VideoSource.Bilibili ? "哔哩哔哩视频" : "抖音视频";

    public static string RawValue(this VideoSource source) =>
        source == VideoSource.Bilibili ? "bilibili" : "douyin";

    /// <summary>从粘贴的文字里判断平台。同时含两种链接时按先出现的平台处理。</summary>
    public static VideoSource? Detect(string text)
    {
        var bilibiliInputs = BilibiliLink.ExtractInputs(text);
        var douyinInputs = DouyinLink.ExtractInputs(text);
        if (bilibiliInputs.Count == 0 && douyinInputs.Count == 0) return null;
        if (bilibiliInputs.Count == 0) return VideoSource.Douyin;
        if (douyinInputs.Count == 0) return VideoSource.Bilibili;

        int bilibiliAt = text.IndexOf(bilibiliInputs[0], StringComparison.Ordinal);
        int douyinAt = text.IndexOf(douyinInputs[0], StringComparison.Ordinal);
        if (bilibiliAt < 0) bilibiliAt = text.Length;
        if (douyinAt < 0) douyinAt = text.Length;
        return bilibiliAt < douyinAt ? VideoSource.Bilibili : VideoSource.Douyin;
    }
}
