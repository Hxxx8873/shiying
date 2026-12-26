using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ShiYing.Core;

public static class SecSdkWebSign
{
    public const string Salt = "A96D855A08C0A9707F8BEF0D9A527E4E";
    public const string SignatureParam = "x-secsdk-web-signature";
    public const string ExpireHeader = "x-secsdk-web-expire";

    private const string HexDigits = "0123456789ABCDEF";

    public static string Encode(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        var sb = new StringBuilder(bytes.Length * 3);
        foreach (byte b in bytes)
        {
            if ((b >= 'A' && b <= 'Z') || (b >= 'a' && b <= 'z') || (b >= '0' && b <= '9') ||
                b == '*' || b == '-' || b == '.' || b == '_' || b == '~')
            {
                sb.Append((char)b);
            }
            else
            {
                sb.Append('%').Append(HexDigits[b >> 4]).Append(HexDigits[b & 0x0F]);
            }
        }
        return sb.ToString();
    }

    public static string Md5Hex(string text) =>
        Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    public static (string Query, string Signature) Sign(string parms, string uifid, long timestamp)
    {
        var pairs = new List<(string Key, string Value)>();
        foreach (var pair in parms.Split('&'))
        {
            int eq = pair.IndexOf('=');
            if (eq < 0) pairs.Add((pair, ""));
            else pairs.Add((pair[..eq], pair[(eq + 1)..]));
        }
        if (!pairs.Any(p => p.Key == "uifid")) pairs.Add(("uifid", uifid));
        string stamp = timestamp.ToString(CultureInfo.InvariantCulture);
        pairs.Add(("timestamp", stamp));
        string query = string.Join("&", pairs.Select(p => $"{Encode(p.Key)}={Encode(p.Value)}"));
        string signature = Md5Hex($"{uifid}_{stamp}_{Salt}_{query}");
        return (query, signature);
    }
}
