using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using ShiYing.Core;

namespace ShiYing.Windows;

internal sealed class GradientPanel : Panel
{
    public Color TopColor { get; set; } = Theme.BackgroundTop;
    public Color BottomColor { get; set; } = Theme.BackgroundBottom;

    public GradientPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (ClientRectangle.Width <= 0 || ClientRectangle.Height <= 0) return;
        using var brush = new LinearGradientBrush(ClientRectangle, TopColor, BottomColor, LinearGradientMode.Vertical);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }
}

internal class RoundedPanel : Panel
{
    public int Radius { get; set; } = 14;
    public Color FillColor { get; set; } = Theme.Card;
    public Color BorderColor { get; set; } = Theme.CardBorder;
    public float BorderWidth { get; set; } = 1f;
    public Color Backdrop { get; set; } = Theme.Backdrop;

    public RoundedPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Card;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        if (Width <= 0 || Height <= 0) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Backdrop);
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Theme.RoundedRect(rect, Radius);
        using (var fill = new SolidBrush(FillColor)) g.FillPath(fill, path);
        if (BorderWidth > 0f && BorderColor.A > 0)
        {
            using var pen = new Pen(BorderColor, BorderWidth);
            g.DrawPath(pen, path);
        }
    }
}

internal sealed class RoundedButton : Button
{
    private bool _hover;
    private bool _pressed;

    public int Radius { get; set; } = 10;
    public Color FillColor { get; set; } = Theme.Accent;
    public Color HoverColor { get; set; } = Theme.AccentHover;
    public Color PressedColor { get; set; } = Theme.AccentPressed;
    public Color TextColor { get; set; } = Theme.AccentInk;
    public Color OutlineColor { get; set; } = Color.Empty;
    public float OutlineWidth { get; set; } = 1f;

    public RoundedButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
        Font = Theme.Font(9.5f);
        BackColor = Theme.Card;
        ForeColor = Theme.TextPrimary;
        TabStop = true;
    }

    public void StylePrimary(float fontSize = 10.5f)
    {
        FillColor = Theme.Accent;
        HoverColor = Theme.AccentHover;
        PressedColor = Theme.AccentPressed;
        TextColor = Theme.AccentInk;
        OutlineColor = Color.Empty;
        Font = Theme.Font(fontSize, FontStyle.Bold);
    }

    public void StyleGhost()
    {
        FillColor = Theme.Chip;
        HoverColor = Theme.RowHover;
        PressedColor = Theme.CardBorder;
        TextColor = Theme.TextPrimary;
        OutlineColor = Theme.FieldBorder;
        Font = Theme.Font(9.5f);
    }

    public void StyleOutline()
    {
        FillColor = BackColor;
        HoverColor = Theme.RowHover;
        PressedColor = Theme.CardBorder;
        TextColor = Theme.Accent;
        OutlineColor = Theme.AccentOutline;
        Font = Theme.Font(9.5f);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        _pressed = true;
        Invalidate();
        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        if (Width <= 0 || Height <= 0) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Theme.RoundedRect(rect, Radius);
        Color fill = !Enabled ? Theme.Chip : _pressed ? PressedColor : _hover ? HoverColor : FillColor;
        using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
        if (OutlineColor != Color.Empty)
        {
            using var pen = new Pen(Enabled ? OutlineColor : Theme.CardBorder, OutlineWidth);
            g.DrawPath(pen, path);
        }
        Color text = Enabled ? TextColor : Theme.TextFaint;
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height), text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        if (Focused && ShowFocusCues)
        {
            using var focusPath = Theme.RoundedRect(new RectangleF(2.5f, 2.5f, Width - 5f, Height - 5f), Math.Max(2f, Radius - 2f));
            using var focusPen = new Pen(Color.FromArgb(140, Theme.Accent), 1f) { DashStyle = DashStyle.Dot };
            g.DrawPath(focusPen, focusPath);
        }
    }
}

internal sealed class AccentProgressBar : Control
{
    private int _value;
    private bool _indeterminate;
    private int _offset;
    private readonly System.Windows.Forms.Timer _timer;

    public Color BarColor { get; set; } = Theme.Accent;
    public Color TrackColor { get; set; } = Theme.Track;

    public int Value
    {
        get => _value;
        set
        {
            int v = Math.Clamp(value, 0, 100);
            if (_value == v) return;
            _value = v;
            Invalidate();
        }
    }

    public bool Indeterminate
    {
        get => _indeterminate;
        set
        {
            if (_indeterminate == value) return;
            _indeterminate = value;
            if (value)
            {
                _offset = 0;
                _timer.Start();
            }
            else
            {
                _timer.Stop();
            }
            Invalidate();
        }
    }

    public AccentProgressBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Card;
        _timer = new System.Windows.Forms.Timer { Interval = 30 };
        _timer.Tick += (_, _) =>
        {
            _offset = (_offset + 4) % 100;
            Invalidate();
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        if (Width <= 0 || Height <= 0) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        var track = new RectangleF(0, 0, Width, Height);
        using var trackPath = Theme.RoundedRect(track, Height / 2f);
        using (var trackBrush = new SolidBrush(TrackColor)) g.FillPath(trackBrush, trackPath);
        if (_indeterminate)
        {
            float chunkWidth = Math.Max(Height * 3f, Width * 0.3f);
            float travel = Width + chunkWidth;
            float x = -chunkWidth + travel * (_offset / 100f);
            var state = g.Save();
            g.SetClip(trackPath);
            using (var chunk = new SolidBrush(BarColor))
                g.FillRectangle(chunk, x, 0, chunkWidth, Height);
            g.Restore(state);
        }
        else if (_value > 0)
        {
            float fillWidth = Math.Max(Height, Width * Math.Clamp(_value, 0, 100) / 100f);
            var state = g.Save();
            g.SetClip(trackPath);
            using var fillBrush = new SolidBrush(BarColor);
            g.FillRectangle(fillBrush, 0, 0, fillWidth, Height);
            g.Restore(state);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class RecentRow : Panel
{
    private readonly Label _title;
    private readonly Label _sub;
    private readonly Label _open;
    private readonly Label _reveal;
    private bool _hover;

    public RecentRecord Record { get; }

    public RecentRow(RecentRecord record, Action<RecentRecord> onOpen, Action<RecentRecord> onReveal)
    {
        Record = record;
        Size = new Size(260, 54);
        Margin = new Padding(2, 0, 2, 2);
        BackColor = Theme.Card;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

        _title = new Label
        {
            Text = string.IsNullOrWhiteSpace(record.Title) ? Path.GetFileName(record.File) : record.Title,
            Font = Theme.Font(9.5f, FontStyle.Bold),
            ForeColor = Theme.TextPrimary,
            BackColor = Theme.Card,
            AutoSize = false,
            AutoEllipsis = true,
            Bounds = new Rectangle(12, 7, 150, 20),
            Cursor = Cursors.Hand,
            UseMnemonic = false,
        };
        _sub = new Label
        {
            Text = BuildSubtitle(record),
            Font = Theme.Font(8f),
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Card,
            AutoSize = false,
            AutoEllipsis = true,
            Bounds = new Rectangle(12, 28, 150, 18),
            UseMnemonic = false,
        };
        _open = new Label
        {
            Text = "打开",
            Font = Theme.Font(8.5f, FontStyle.Bold),
            ForeColor = Theme.Accent,
            BackColor = Theme.Card,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(174, 15, 36, 24),
            Cursor = Cursors.Hand,
            UseMnemonic = false,
        };
        _reveal = new Label
        {
            Text = "定位",
            Font = Theme.Font(8.5f, FontStyle.Bold),
            ForeColor = Theme.Accent,
            BackColor = Theme.Card,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(214, 15, 36, 24),
            Cursor = Cursors.Hand,
            UseMnemonic = false,
        };

        _title.Click += (_, _) => onOpen(record);
        _open.Click += (_, _) => onOpen(record);
        _reveal.Click += (_, _) => onReveal(record);

        Controls.AddRange(new Control[] { _title, _sub, _open, _reveal });
        MouseEnter += (_, _) => SetHover(true);
        MouseLeave += (_, _) => SetHover(false);
        foreach (Control child in Controls)
        {
            child.MouseEnter += (_, _) => SetHover(true);
            child.MouseLeave += (_, _) => SetHover(false);
        }
    }

    private void SetHover(bool on)
    {
        if (_hover == on) return;
        _hover = on;
        Color back = on ? Theme.RowHover : Theme.Card;
        foreach (Control child in Controls) child.BackColor = back;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        if (Width <= 0 || Height <= 0) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Card);
        var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using var path = Theme.RoundedRect(rect, 10);
        if (_hover)
        {
            using var fill = new SolidBrush(Theme.RowHover);
            g.FillPath(fill, path);
            using var pen = new Pen(Theme.FieldBorder, 1f);
            g.DrawPath(pen, path);
        }
    }

    private static string BuildSubtitle(RecentRecord record)
    {
        string when = "";
        if (DateTimeOffset.TryParse(record.DownloadedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var stamp))
            when = stamp.ToLocalTime().ToString("MM-dd HH:mm", CultureInfo.InvariantCulture) + " · ";
        string resolution = string.IsNullOrEmpty(record.Resolution)
            ? (record.Width > 0 ? $"{record.Width}×{record.Height}" : "")
            : record.Resolution;
        string size = record.SizeBytes > 0 ? Formatting.Bytes(record.SizeBytes) : "";
        return $"{when}{resolution} · {size}";
    }
}
