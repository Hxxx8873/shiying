using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ShiYing.Core;

public static class FileNaming
{
    public const int MaxBaseNameBytes = 180;

    private static readonly Regex MentionRegex = new(@"@[^\s@]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex LeadingWhitespaceRegex = new(@"^\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex TrailingWhitespaceRegex = new(@"\s+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static string Collapse(string text) => WhitespaceRegex.Replace(text, " ");

    private static string Trim(string text) => LeadingWhitespaceRegex.Replace(TrailingWhitespaceRegex.Replace(text, ""), "");

    public static string CleanTitle(string description)
    {
        string text = Trim(MentionRegex.Replace(Collapse(description), ""));
        if (text.StartsWith('#')) text = text[1..];
        int hash = text.IndexOf('#');
        if (hash >= 0) text = text[..hash];
        return Trim(Collapse(text));
    }

    private static bool IsInvalidFileChar(char c) =>
        c is '/' or '\\' or ':' or '*' or '?' or '"' or '<' or '>' or '|' || char.IsControl(c);

    public static string Sanitize(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text) sb.Append(IsInvalidFileChar(c) ? ' ' : c);
        return Trim(Collapse(sb.ToString()));
    }

    public static string TruncateUTF8(string text, int maxBytes)
    {
        var sb = new StringBuilder();
        int used = 0;
        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            string element = (string)enumerator.Current;
            int size = Encoding.UTF8.GetByteCount(element);
            if (used + size > maxBytes) break;
            sb.Append(element);
            used += size;
        }
        return Trim(sb.ToString());
    }

    public static string BaseName(string author, string description, string awemeId, VideoSource source = VideoSource.Douyin)
    {
        string authorName = Sanitize(author);
        string title = Sanitize(CleanTitle(description));
        string authorPart = authorName.Length == 0 ? source.FallbackAuthor() : authorName;
        string titlePart = title.Length == 0 ? $"{source.FallbackTitlePrefix()}-{awemeId}" : title;
        return TruncateUTF8(Sanitize($"{authorPart} - {titlePart}"), MaxBaseNameBytes);
    }

    public static string UniqueDestination(string directory, string baseName, string extension = "mp4")
    {
        string ext = extension.TrimStart('.');
        string candidate = Path.Combine(directory, $"{baseName}.{ext}");
        int index = 2;
        while (File.Exists(candidate))
        {
            candidate = Path.Combine(directory, $"{baseName} ({index.ToString(CultureInfo.InvariantCulture)}).{ext}");
            index++;
        }
        return candidate;
    }
}
