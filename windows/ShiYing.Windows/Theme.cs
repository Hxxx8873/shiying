using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace ShiYing.Windows;

internal static class Theme
{
    public static readonly Color BackgroundTop = Color.FromArgb(0x19, 0x1E, 0x1D);
    public static readonly Color BackgroundBottom = Color.FromArgb(0x14, 0x18, 0x17);
    public static readonly Color Card = Color.FromArgb(0x1D, 0x23, 0x22);
    public static readonly Color CardBorder = Color.FromArgb(0x2A, 0x33, 0x31);
    public static readonly Color Backdrop = Color.FromArgb(0x17, 0x1C, 0x1B);
    public static readonly Color Field = Color.FromArgb(0x12, 0x17, 0x16);
    public static readonly Color FieldBorder = Color.FromArgb(0x2E, 0x3A, 0x38);
    public static readonly Color Accent = Color.FromArgb(0x39, 0xC5, 0xBB);
    public static readonly Color AccentHover = Color.FromArgb(0x4F, 0xD2, 0xC9);
    public static readonly Color AccentPressed = Color.FromArgb(0x2E, 0xAE, 0xA4);
    public static readonly Color AccentInk = Color.FromArgb(0x0D, 0x1B, 0x1A);
    public static readonly Color AccentOutline = Color.FromArgb(0x2F, 0x7E, 0x77);
    public static readonly Color TextPrimary = Color.FromArgb(0xEC, 0xF2, 0xF0);
    public static readonly Color TextMuted = Color.FromArgb(0x8B, 0x9C, 0x99);
    public static readonly Color TextFaint = Color.FromArgb(0x66, 0x78, 0x74);
    public static readonly Color Danger = Color.FromArgb(0xF2, 0x8B, 0x7F);
    public static readonly Color RowHover = Color.FromArgb(0x23, 0x2B, 0x2A);
    public static readonly Color Track = Color.FromArgb(0x13, 0x19, 0x18);
    public static readonly Color Chip = Color.FromArgb(0x26, 0x30, 0x2E);

    public static readonly string UiFamily = ResolveFamily("Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI", "SimSun");

    public static Font Font(float size, FontStyle style = FontStyle.Regular) =>
        new(UiFamily, size, style, GraphicsUnit.Point);

    private static string ResolveFamily(params string[] candidates)
    {
        try
        {
            var installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var collection = new InstalledFontCollection())
            {
                foreach (var family in collection.Families) installed.Add(family.Name);
            }
            foreach (string candidate in candidates)
            {
                if (installed.Contains(candidate)) return candidate;
            }
        }
        catch
        {
        }
        return FontFamily.GenericSansSerif.Name;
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
