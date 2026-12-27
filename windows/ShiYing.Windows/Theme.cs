using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Microsoft.Win32;

namespace ShiYing.Windows;

/// <summary>
/// 纸面 / 暗房两套色板，随 Windows 的浅色 / 深色模式切换（启动时读取）。
/// 朱砂只用在印章、进度与主按钮上。
/// </summary>
internal static class Theme
{
    public static bool IsDark { get; private set; }

    private static Color C(uint hex) => Color.FromArgb(
        (int)((hex >> 16) & 0xFF), (int)((hex >> 8) & 0xFF), (int)(hex & 0xFF));

    private static Color Pick(uint light, uint dark) => C(IsDark ? dark : light);

    // 纸面 / 暗房
    public static Color Canvas => Pick(0xF2EEE4, 0x151310);
    public static Color Sheet => Pick(0xFCFAF4, 0x1D1A16);
    public static Color Tint => Pick(0xEFE7D6, 0x27231C);

    // 墨色
    public static Color Ink => Pick(0x1F1C17, 0xEDE6D8);
    public static Color InkSecondary => Pick(0x6B6558, 0xA69D8B);
    public static Color InkTertiary => Pick(0x817967, 0x8C8372);

    // 线
    public static Color Hairline => Pick(0xE1DACA, 0x2C2822);
    public static Color LineStrong => Pick(0xCFC5B1, 0x3B352C);

    // 朱砂
    public static Color Accent => Pick(0xC0452A, 0xE2603C);
    public static Color AccentHover => Pick(0xAB371F, 0xEF7752);
    public static Color OnAccent => Pick(0xFFF9F0, 0x1B100B);
    public static Color Danger => Pick(0xB23A22, 0xF08D72);

    /// <summary>印章上的字始终用米白，不受深色主题的 onAccent 影响。</summary>
    public static readonly Color SealInk = Color.FromArgb(0xFF, 0xF6, 0xEC);

    public static readonly string UiFamily = ResolveFamily(
        "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI", "SimSun");

    public static readonly string SerifFamily = ResolveFamily(
        "Source Han Serif SC", "Noto Serif CJK SC", "STZhongsong", "STSong",
        "Songti SC", "SimSun", "Microsoft YaHei UI");

    public static readonly string MonoFamily = ResolveFamily(
        "Cascadia Mono", "Consolas", "Lucida Console", "Courier New");

    public static readonly string GlyphFamily = ResolveFamily(
        "Segoe MDL2 Assets", "Segoe Fluent Icons", "Segoe UI Symbol", "Segoe UI");

    private static readonly HashSet<string> FontCheck = new(StringComparer.OrdinalIgnoreCase);

    private static string ResolveFamily(params string[] candidates)
    {
        try
        {
            using var collection = new InstalledFontCollection();
            foreach (var family in collection.Families) FontCheck.Add(family.Name);
            foreach (string candidate in candidates)
                if (FontCheck.Contains(candidate)) return candidate;
        }
        catch
        {
        }
        return FontFamily.GenericSansSerif.Name;
    }

    /// <summary>读取当前系统浅/深色偏好；在创建任何窗体之前调用。</summary>
    public static void DetectSystemAppearance()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int value) IsDark = value == 0;
        }
        catch
        {
            IsDark = false;
        }
    }

    public static Font Font(float size, FontStyle style = FontStyle.Regular) =>
        new(UiFamily, size, style, GraphicsUnit.Point);

    /// <summary>宋体标题：只用于少量强调，其余界面仍用系统字体。</summary>
    public static Font Serif(float size, bool black = false) =>
        new(SerifFamily, size, black ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);

    public static Font Mono(float size, FontStyle style = FontStyle.Regular) =>
        new(MonoFamily, size, style, GraphicsUnit.Point);

    public static Font Glyph(float size) => new(GlyphFamily, size, FontStyle.Regular, GraphicsUnit.Point);

    public static Color Alpha(Color color, double opacity) =>
        Color.FromArgb((int)Math.Round(Math.Clamp(opacity, 0, 1) * 255), color.R, color.G, color.B);

    public static Color Blend(Color from, Color to, double amount)
    {
        double t = Math.Clamp(amount, 0, 1);
        return Color.FromArgb(
            (int)Math.Round(from.A + (to.A - from.A) * t),
            (int)Math.Round(from.R + (to.R - from.R) * t),
            (int)Math.Round(from.G + (to.G - from.G) * t),
            (int)Math.Round(from.B + (to.B - from.B) * t));
    }

    public static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0f || rect.Width <= 0f || rect.Height <= 0f)
        {
            path.AddRectangle(rect);
            return path;
        }
        float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

/// <summary>Segoe MDL2 图标字形（Windows 10/11 自带）。</summary>
internal static class Icons
{
    public const string Folder = "\uE8B7";
    public const string Play = "\uE768";
    public const string Clear = "\uE711";
    public const string ChevronDown = "\uE70D";
    public const string Check = "\uE73E";
}
