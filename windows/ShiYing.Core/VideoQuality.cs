namespace ShiYing.Core;

public enum VideoQuality
{
    Best,
    Uhd2160,
    Qhd1440,
    Fhd1080,
    Hd720,
    Sd540,
    Sd480,
    Sd360,
}

public static class VideoQualities
{
    public static readonly VideoQuality[] All =
    {
        VideoQuality.Best,
        VideoQuality.Uhd2160,
        VideoQuality.Qhd1440,
        VideoQuality.Fhd1080,
        VideoQuality.Hd720,
        VideoQuality.Sd540,
        VideoQuality.Sd480,
        VideoQuality.Sd360,
    };

    public static string RawValue(this VideoQuality quality) => quality switch
    {
        VideoQuality.Best => "best",
        VideoQuality.Uhd2160 => "2160p",
        VideoQuality.Qhd1440 => "1440p",
        VideoQuality.Fhd1080 => "1080p",
        VideoQuality.Hd720 => "720p",
        VideoQuality.Sd540 => "540p",
        VideoQuality.Sd480 => "480p",
        VideoQuality.Sd360 => "360p",
        _ => "best",
    };

    public static string Title(this VideoQuality quality) => quality switch
    {
        VideoQuality.Best => "最佳画质",
        VideoQuality.Uhd2160 => "4K（2160p）",
        VideoQuality.Qhd1440 => "2K（1440p）",
        VideoQuality.Fhd1080 => "1080p",
        VideoQuality.Hd720 => "720p",
        VideoQuality.Sd540 => "540p",
        VideoQuality.Sd480 => "480p",
        VideoQuality.Sd360 => "360p",
        _ => "最佳画质",
    };

    public static int? ShortSide(this VideoQuality quality) => quality switch
    {
        VideoQuality.Best => null,
        VideoQuality.Uhd2160 => 2160,
        VideoQuality.Qhd1440 => 1440,
        VideoQuality.Fhd1080 => 1080,
        VideoQuality.Hd720 => 720,
        VideoQuality.Sd540 => 540,
        VideoQuality.Sd480 => 480,
        VideoQuality.Sd360 => 360,
        _ => null,
    };

    public static bool TryParse(string? argument, out VideoQuality quality)
    {
        string raw = (argument ?? "").Trim().ToLowerInvariant();
        switch (raw)
        {
            case "best":
            case "auto":
            case "max":
                quality = VideoQuality.Best;
                return true;
            case "2160":
            case "2160p":
            case "4k":
            case "uhd":
                quality = VideoQuality.Uhd2160;
                return true;
            case "1440":
            case "1440p":
            case "2k":
            case "qhd":
                quality = VideoQuality.Qhd1440;
                return true;
            case "1080":
            case "1080p":
            case "fhd":
                quality = VideoQuality.Fhd1080;
                return true;
            case "720":
            case "720p":
            case "hd":
                quality = VideoQuality.Hd720;
                return true;
            case "540":
            case "540p":
                quality = VideoQuality.Sd540;
                return true;
            case "480":
            case "480p":
                quality = VideoQuality.Sd480;
                return true;
            case "360":
            case "360p":
                quality = VideoQuality.Sd360;
                return true;
            default:
                quality = VideoQuality.Best;
                return false;
        }
    }
}
