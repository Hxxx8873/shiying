using System.Globalization;

namespace ShiYing.Core;

public static class Formatting
{
    public static string Duration(double milliseconds)
    {
        long total = Math.Max(0, (long)(milliseconds / 1000));
        long seconds = total % 60;
        long minutes = (total / 60) % 60;
        long hours = total / 3600;
        if (hours > 0)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{hours}:{minutes:D2}:{seconds:D2}");
        }
        return string.Create(CultureInfo.InvariantCulture, $"{minutes}:{seconds:D2}");
    }

    public static string Bytes(long amount)
    {
        if (amount >= 1_000_000_000) return (amount / 1_000_000_000.0).ToString("F2", CultureInfo.InvariantCulture) + " GB";
        if (amount >= 1_000_000) return (amount / 1_000_000.0).ToString("F1", CultureInfo.InvariantCulture) + " MB";
        if (amount >= 1_000) return (amount / 1_000.0).ToString("F0", CultureInfo.InvariantCulture) + " KB";
        return amount.ToString(CultureInfo.InvariantCulture) + " B";
    }

    public static string Mbps(long bitrate) => (bitrate / 1_000_000.0).ToString("F2", CultureInfo.InvariantCulture) + " Mbps";
}
