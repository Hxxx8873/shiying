using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Net.Http;
using System.Windows.Forms;

namespace ShiYing.Windows;

/// <summary>GDI / GDI+ 的少量公共画法，保持各处文字基线一致。</summary>
internal static class DrawKit
{
    public const TextFormatFlags Line =
        TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    public static int TextWidth(string text, Font font) =>
        TextRenderer.MeasureText(text, font, new Size(4096, 512), Line).Width;

    public static int WrapHeight(string text, Font font, int width)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        return TextRenderer.MeasureText(text, font, new Size(width, 4096),
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak).Height;
    }

    public static void Fill(Graphics g, RectangleF rect, float radius, Color fill)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        using var path = Theme.RoundedRect(rect, radius);
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
    }

    public static void Stroke(Graphics g, RectangleF rect, float radius, Color color, float width = 1f)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        using var path = Theme.RoundedRect(rect, radius);
        using var pen = new Pen(color, width) { Alignment = PenAlignment.Inset };
        g.DrawPath(pen, path);
    }
}

internal enum ButtonKind { Primary, Secondary, Text }

/// <summary>朱砂实心 / 纸面描边 / 只是文字，三种按钮。</summary>
internal sealed class ActionButton : Button
{
    private bool _hover;
    private bool _pressed;
    private Color _surface = Theme.Sheet;

    public ButtonKind Kind { get; }
    public bool Compact { get; }
    private int PadX { get; }

    public Color Surface
    {
        get => _surface;
        set { _surface = value; BackColor = value; Invalidate(); }
    }

    public ActionButton(string text, ButtonKind kind, bool compact = true)
    {
        Kind = kind;
        Compact = compact;
        Text = text;
        switch (kind)
        {
            case ButtonKind.Primary:
                Font = Theme.Font(10.1f, FontStyle.Bold);
                PadX = 20;
                Height = compact ? 32 : 36;
                break;
            case ButtonKind.Secondary:
                Font = Theme.Font(10f);
                PadX = 14;
                Height = compact ? 32 : 36;
                break;
            default:
                Font = Theme.Font(9.4f);
                PadX = 10;
                Height = 26;
                break;
        }
        Width = PreferredWidth;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        BackColor = _surface;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    public int PreferredWidth => DrawKit.TextWidth(Text, Font) + PadX * 2;

    public void FitWidth() => Width = PreferredWidth;

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(_surface);

        var box = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        Color fg;

        if (Kind == ButtonKind.Primary)
        {
            Color fill = !Enabled
                ? Theme.Blend(_surface, Theme.Accent, 0.32)
                : (_hover || _pressed ? Theme.AccentHover : Theme.Accent);
            DrawKit.Fill(g, box, Compact ? 8f : 9f, fill);
            fg = !Enabled ? Theme.Blend(_surface, Theme.OnAccent, 0.55) : Theme.OnAccent;
        }
        else if (Kind == ButtonKind.Secondary)
        {
            if (Enabled && (_hover || _pressed))
                DrawKit.Fill(g, box, 8f, Theme.Blend(_surface, Theme.Tint, _pressed ? 1 : 0.55));
            Color border = Enabled ? Theme.LineStrong : Theme.Blend(_surface, Theme.LineStrong, 0.45);
            DrawKit.Stroke(g, box, 8f, border);
            fg = Enabled ? Theme.Ink : Theme.Blend(_surface, Theme.Ink, 0.38);
        }
        else
        {
            if (Enabled && _hover)
                DrawKit.Fill(g, box, 7f, Theme.Blend(_surface, Theme.Ink, 0.06));
            fg = Enabled ? Theme.InkSecondary : Theme.Blend(_surface, Theme.Ink, 0.38);
        }

        TextRenderer.DrawText(g, Text, Font, Rectangle.Round(new RectangleF(0, 0, Width, Height)), fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

        if (Focused && ShowFocusCues)
            DrawKit.Stroke(g, box, 8f, Theme.Alpha(Theme.Accent, 0.65), 1.5f);
    }
}

internal sealed class IconButton : Button
{
    private bool _hover;
    private bool _pressed;
    private Color _surface = Theme.Sheet;

    public string Glyph { get; set; }

    public Color Surface
    {
        get => _surface;
        set { _surface = value; BackColor = value; Invalidate(); }
    }

    public IconButton(string glyph, string accessibleName)
    {
        Glyph = glyph;
        Text = "";
        Size = new Size(28, 28);
        AccessibleName = accessibleName;
        Font = Theme.Glyph(9.4f);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        BackColor = _surface;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { _hover = false; Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(_surface);
        if (Enabled && (_hover || _pressed))
            DrawKit.Fill(g, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 7f,
                Theme.Blend(_surface, Theme.Ink, _pressed ? 0.1 : 0.06));

        Color fg = !Enabled ? Theme.Blend(_surface, Theme.Ink, 0.3)
            : (_hover || _pressed ? Theme.Ink : Theme.InkSecondary);

        using var glyphFont = Theme.Glyph(9.4f);
        TextRenderer.DrawText(g, Glyph, glyphFont, ClientRectangle, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }
}

internal sealed class SealMark : Control
{
    public SealMark(int size = 30)
    {
        Size = new Size(size, size);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Parent?.BackColor ?? Theme.Canvas);

        var box = new RectangleF(0, 0, Width, Height);
        using (var path = Theme.RoundedRect(box, Width * 0.17f))
        using (var brush = new SolidBrush(Theme.Accent))
            g.FillPath(brush, path);

        using var font = Theme.Serif(Width * 0.56f * 0.75f, true);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoClip,
        };
        using var brushInk = new SolidBrush(Theme.SealInk);
        g.DrawString("影", font, brushInk, new RectangleF(0, Width * 0.015f, Width, Height), format);
    }
}

internal sealed class ProgressRail : Control
{
    private double _value;

    public double Value
    {
        get => _value;
        set
        {
            double next = Math.Clamp(value, 0, 1);
            if (Math.Abs(next - _value) < 0.0001) return;
            _value = next;
            Invalidate();
        }
    }

    public ProgressRail()
    {
        Height = 4;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Sheet);
        float radius = Height / 2f;
        DrawKit.Fill(g, new RectangleF(0, 0, Width, Height), radius, Theme.Hairline);
        float fw = (float)(Width * _value);
        if (fw > 0.5f)
            DrawKit.Fill(g, new RectangleF(0, 0, fw, Height), radius, Theme.Accent);
    }
}

/// <summary>封面缩略图，异步从 CDN 读取；失败时保留占位，不打扰下载。</summary>
internal sealed class CoverThumb : Control
{
    private static readonly HttpClient Http = NewHttp();
    private Image? _image;
    private string _duration = "";
    private int _generation;
    private bool _disposed;

    private static HttpClient NewHttp()
    {
        var client = new HttpClient(new SocketsHttpHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.All,
            ConnectTimeout = TimeSpan.FromSeconds(8),
        })
        { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("ShiYing/1.5");
        return client;
    }

    public CoverThumb()
    {
        Size = new Size(160, 90);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
    }

    public void SetSource(string? url, string? duration)
    {
        _duration = duration ?? "";
        _generation++;
        int generation = _generation;
        _image?.Dispose();
        _image = null;
        Invalidate();

        if (string.IsNullOrWhiteSpace(url)) return;
        string? absolute = url.Trim();
        if (absolute.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            absolute = "https://" + absolute[7..];
        if (!Uri.TryCreate(absolute, UriKind.Absolute, out Uri? uri)) return;
        _ = LoadAsync(uri, generation);
    }

    private async Task LoadAsync(Uri uri, int generation)
    {
        try
        {
            using HttpResponseMessage response = await Http.GetAsync(uri).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return;
            byte[] bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            using var stream = new MemoryStream(bytes);
            using Image decoded = Image.FromStream(stream);
            var copy = new Bitmap(decoded);
            if (_disposed || generation != _generation || !IsHandleCreated)
            {
                copy.Dispose();
                return;
            }
            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (_disposed || generation != _generation) { copy.Dispose(); return; }
                    _image?.Dispose();
                    _image = copy;
                    Invalidate();
                }));
            }
            catch (InvalidOperationException)
            {
                copy.Dispose();
            }
        }
        catch
        {
            // 封面只是点缀，读取失败就留占位。
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Sheet);

        var box = new RectangleF(0, 0, Width, Height);
        using var clip = Theme.RoundedRect(box, 6f);
        GraphicsState state = g.Save();
        g.SetClip(clip);

        if (_image != null)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float scale = Math.Max(Width / (float)_image.Width, Height / (float)_image.Height);
            float w = _image.Width * scale, h = _image.Height * scale;
            g.DrawImage(_image, (Width - w) / 2f, (Height - h) / 2f, w, h);
        }
        else
        {
            using var brush = new SolidBrush(Theme.Tint);
            g.FillRectangle(brush, box);
            using var font = Theme.Serif(15f);
            using var ink = new SolidBrush(Theme.Alpha(Theme.Ink, 0.18));
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
            };
            g.DrawString("影", font, ink, new RectangleF(0, 0, Width, Height), format);
        }
        g.Restore(state);

        DrawKit.Stroke(g, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 6f,
            Theme.Alpha(Theme.Ink, 0.08));

        if (!string.IsNullOrEmpty(_duration))
        {
            using var font = Theme.Mono(7.5f);
            int textW = DrawKit.TextWidth(_duration, font);
            var badge = new RectangleF(Width - 6 - textW - 8, Height - 6 - 18, textW + 8, 18);
            DrawKit.Fill(g, badge, 3f, Color.FromArgb(168, 0, 0, 0));
            TextRenderer.DrawText(g, _duration, font, Rectangle.Round(badge), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }

    protected override void Dispose(bool disposing)
    {
        _disposed = true;
        _generation++;
        if (disposing) _image?.Dispose();
        _image = null;
        base.Dispose(disposing);
    }
}

/// <summary>输入框底部左侧：存入位置（浏览文件夹）。</summary>
internal sealed class DestinationButton : Control
{
    private bool _hover;
    private string _folderName = "Desktop";
    private string _pathText = "~/Desktop";

    public DestinationButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
        Cursor = Cursors.Hand;
        Height = 38;
        AccessibleName = "选择保存位置";
    }

    public void SetDestination(string folderName, string pathText)
    {
        _folderName = folderName;
        _pathText = pathText;
        Width = PreferredWidth;
        Invalidate();
    }

    public int PreferredWidth
    {
        get
        {
            using var small = Theme.Font(8.6f);
            using var name = Theme.Font(9.1f);
            using var mono = Theme.Mono(7.8f);
            using var glyph = Theme.Glyph(8.5f);
            using var chevron = Theme.Glyph(6.5f);
            int w = 16;
            w += DrawKit.TextWidth(Icons.Folder, glyph) + 6;
            w += DrawKit.TextWidth("存入", small) + 6;
            w += DrawKit.TextWidth(_folderName, name) + 6;
            w += DrawKit.TextWidth(_pathText, mono) + 4;
            w += DrawKit.TextWidth(Icons.ChevronDown, chevron) + 10;
            return w;
        }
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnEnabledChanged(EventArgs e) { _hover = false; Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Sheet);

        var box = new RectangleF(0.5f, 1.5f, Width - 1f, Height - 3f);
        if (Enabled && _hover) DrawKit.Fill(g, box, 7f, Theme.Alpha(Theme.Tint, 0.7));

        Color glyphColor = Enabled ? Theme.InkSecondary : Theme.Blend(Theme.Sheet, Theme.InkSecondary, 0.4);
        Color smallColor = Enabled ? Theme.InkTertiary : Theme.Blend(Theme.Sheet, Theme.InkTertiary, 0.4);
        Color strongColor = Enabled ? Theme.Ink : Theme.Blend(Theme.Sheet, Theme.Ink, 0.35);

        using var small = Theme.Font(8.6f);
        using var name = Theme.Font(9.1f);
        using var mono = Theme.Mono(7.8f);
        using var glyph = Theme.Glyph(8.5f);
        using var chevron = Theme.Glyph(6.5f);

        float x = 16;
        var line = new RectangleF(x, 0, Width, Height);
        x += DrawKit.TextWidth(Icons.Folder, glyph) + 6;
        var texts = new (string text, Font font, Color color)[]
        {
            (Icons.Folder, glyph, glyphColor),
            ("存入", small, smallColor),
            (_folderName, name, strongColor),
            (_pathText, mono, smallColor),
            (Icons.ChevronDown, chevron, smallColor),
        };

        float cursor = 14;
        foreach (var part in texts)
        {
            int w = DrawKit.TextWidth(part.text, part.font);
            var rect = new RectangleF(cursor, 0, w + 2, Height);
            TextRenderer.DrawText(g, part.text, part.font, Rectangle.Round(rect), part.color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            cursor += w + 6;
        }
    }
}

/// <summary>输入框底部右侧：下载画质。</summary>
internal sealed class QualityButton : Control
{
    private bool _hover;
    private string _title = "最佳画质";

    public QualityButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
        Cursor = Cursors.Hand;
        Height = 38;
        Width = PreferredWidth;
        AccessibleName = "下载画质";
    }

    public void SetTitle(string title)
    {
        _title = title;
        Width = PreferredWidth;
        Invalidate();
    }

    public int PreferredWidth
    {
        get
        {
            using var small = Theme.Font(8.6f);
            using var name = Theme.Font(9.1f);
            using var chevron = Theme.Glyph(6.5f);
            return 14 + DrawKit.TextWidth("画质", small) + 6 +
                   DrawKit.TextWidth(_title, name) + 4 +
                   DrawKit.TextWidth(Icons.ChevronDown, chevron) + 12;
        }
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnEnabledChanged(EventArgs e) { _hover = false; Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Sheet);

        var box = new RectangleF(0.5f, 1.5f, Width - 1f, Height - 3f);
        if (Enabled && _hover) DrawKit.Fill(g, box, 7f, Theme.Alpha(Theme.Tint, 0.7));

        using var small = Theme.Font(8.6f);
        using var name = Theme.Font(9.1f);
        using var chevron = Theme.Glyph(6.5f);

        Color smallColor = Enabled ? Theme.InkTertiary : Theme.Blend(Theme.Sheet, Theme.InkTertiary, 0.4);
        Color strongColor = Enabled ? Theme.Ink : Theme.Blend(Theme.Sheet, Theme.Ink, 0.35);

        int wSmall = DrawKit.TextWidth("画质", small);
        int wName = DrawKit.TextWidth(_title, name);
        int wChevron = DrawKit.TextWidth(Icons.ChevronDown, chevron);
        float cursor = Width - 12 - wChevron - 4 - wName - 6 - wSmall;

        var parts = new (string text, Font font, Color color)[]
        {
            ("画质", small, smallColor),
            (_title, name, strongColor),
            (Icons.ChevronDown, chevron, smallColor),
        };
        foreach (var part in parts)
        {
            int w = DrawKit.TextWidth(part.text, part.font);
            TextRenderer.DrawText(g, part.text, part.font,
                Rectangle.Round(new RectangleF(cursor, 0, w + 2, Height)), part.color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            cursor += w + 6;
        }
    }
}
