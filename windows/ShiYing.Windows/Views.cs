using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using ShiYing.Core;

namespace ShiYing.Windows;

/// <summary>输入条：链接、粘贴、画质、保存位置，以及识别不出链接时的提示。</summary>
internal sealed class InputSheet : Panel
{
    private readonly TextBox _input;
    private readonly ActionButton _download;
    private readonly ActionButton _paste;
    private readonly IconButton _clear;
    private readonly DestinationButton _destination;
    private readonly QualityButton _quality;
    private string? _error;
    private bool _busy;
    private bool _focused;

    public event EventHandler? SubmitRequested;
    public event EventHandler? PasteRequested;
    public event EventHandler? DestinationRequested;
    public event EventHandler? QualityRequested;
    public event EventHandler? InputChanged;
    public event EventHandler? HeightChanged;

    public InputSheet()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Canvas;
        Font = Theme.Font(9.5f);
        Height = PreferredHeight;

        _input = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Font = Theme.Font(13.5f),
            BackColor = Theme.Sheet,
            ForeColor = Theme.Ink,
            PlaceholderText = "粘贴抖音或哔哩哔哩的分享链接",
            AccessibleName = "视频链接或分享文案",
            TabIndex = 0,
        };
        _input.TextChanged += OnInputTextChanged;
        _input.GotFocus += (_, _) => { _focused = true; Invalidate(); };
        _input.LostFocus += (_, _) => { _focused = false; Invalidate(); };
        _input.KeyDown += OnInputKeyDown;
        _input.MouseDown += (_, _) => Invalidate();

        _clear = new IconButton(Icons.Clear, "清空输入") { Surface = Theme.Sheet, Visible = false };
        _clear.Click += (_, _) => { InputText = ""; _input.Focus(); };

        _paste = new ActionButton("粘贴", ButtonKind.Secondary, true) { Surface = Theme.Sheet };
        _paste.Click += (_, _) => PasteRequested?.Invoke(this, EventArgs.Empty);

        _download = new ActionButton("下载", ButtonKind.Primary, true) { Surface = Theme.Sheet };
        _download.Click += (_, _) => SubmitRequested?.Invoke(this, EventArgs.Empty);

        _destination = new DestinationButton();
        _destination.Click += (_, _) => DestinationRequested?.Invoke(this, EventArgs.Empty);

        _quality = new QualityButton();
        _quality.Click += (_, _) => QualityRequested?.Invoke(this, EventArgs.Empty);

        Controls.Add(_input);
        Controls.Add(_clear);
        Controls.Add(_paste);
        Controls.Add(_download);
        Controls.Add(_destination);
        Controls.Add(_quality);

        UpdateEnabledState();
    }

    public string InputText
    {
        get => _input.Text;
        set { _input.Text = value ?? ""; }
    }

    public bool Busy => _busy;

    public int PreferredHeight
    {
        get
        {
            if (string.IsNullOrEmpty(_error)) return 102;
            using var font = Theme.Font(9f);
            return 102 + 10 + DrawKit.WrapHeight(_error, font, Math.Max(200, Width - 36)) + 6;
        }
    }

    public void FocusInput()
    {
        if (!_busy) _input.Focus();
    }

    public void SetBusy(bool busy)
    {
        _busy = busy;
        _input.ReadOnly = busy;
        _input.BackColor = Theme.Sheet;
        _input.ForeColor = busy ? Theme.InkSecondary : Theme.Ink;
        _download.Text = busy ? "处理中" : "下载";
        _download.FitWidth();
        _paste.Enabled = !busy;
        _destination.Enabled = !busy;
        _quality.Enabled = !busy;
        UpdateEnabledState();
        LayoutChildren();
        Invalidate();
    }

    public void SetError(string? message)
    {
        if (_error == message) return;
        _error = message;
        RefreshHeight();
        Invalidate();
    }

    public void SetDestination(string folderName, string pathText)
    {
        _destination.SetDestination(folderName, pathText);
        LayoutChildren();
    }

    public void SetQuality(string title)
    {
        _quality.SetTitle(title);
        LayoutChildren();
    }

    public Rectangle QualityScreenBounds =>
        IsHandleCreated ? _quality.RectangleToScreen(_quality.ClientRectangle) : Rectangle.Empty;

    private void RefreshHeight()
    {
        int next = PreferredHeight;
        if (Height == next) return;
        Height = next;
        HeightChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !e.Control && !e.Shift)
        {
            e.SuppressKeyPress = true;
            SubmitRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnInputTextChanged(object? sender, EventArgs e)
    {
        if (!_busy)
        {
            if (_error != null)
            {
                _error = null;
                RefreshHeight();
                Invalidate();
            }
            UpdateEnabledState();
        }
        InputChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateEnabledState()
    {
        _clear.Visible = !_busy && _input.TextLength > 0;
        _download.Enabled = !_busy && VideoSources.Detect(_input.Text.Trim()) != null;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_input != null) LayoutChildren();
    }

    private void LayoutChildren()
    {
        if (_input == null) return;

        const int topRow = 62;
        _download.Top = (topRow - _download.Height) / 2;
        _download.Left = Width - 12 - _download.Width;
        _paste.Top = (topRow - _paste.Height) / 2;
        _paste.Left = _download.Left - 8 - _paste.Width;
        _clear.Top = (topRow - _clear.Height) / 2;
        _clear.Left = _paste.Left - 4 - _clear.Width;

        _input.Left = 20;
        _input.Width = Math.Max(80, _clear.Left - 8 - _input.Left);
        _input.Top = Math.Max(2, (topRow - _input.Height) / 2);

        _quality.Top = 62;
        _quality.Left = Width - 4 - _quality.Width;
        _destination.Top = 62;
        _destination.Left = 2;
        int allowed = Math.Max(120, _quality.Left - 12 - _destination.Left);
        if (_destination.Width > allowed) _destination.Width = allowed;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Canvas);

        var sheet = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        DrawKit.Fill(g, sheet, 12f, Theme.Sheet);
        DrawKit.Stroke(g, sheet, 12f, _focused ? Theme.Alpha(Theme.Accent, 0.6) : Theme.Hairline);

        using (var line = new Pen(Theme.Hairline, 1f))
            g.DrawLine(line, 1, 62, Width - 1, 62);

        if (!string.IsNullOrEmpty(_error))
        {
            using var font = Theme.Font(9f);
            TextRenderer.DrawText(g, _error, font,
                new Rectangle(18, 104, Width - 36, Height - 106), Theme.Danger,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }
}

/// <summary>空态 / 最近下载列表，全部一块画，鼠标命中的是行尾的两个按钮。</summary>
internal sealed class RecentPanelView : Control
{
    private const int HeaderH = 22;
    private const int Gap = 10;
    private const int RowH = 54;

    private readonly IReadOnlyList<RecentRecord> _records;
    private readonly Action? _clearRequested;
    private readonly Action<RecentRecord>? _openRequested;
    private readonly Action<RecentRecord>? _revealRequested;

    private int _hoverRow = -1;
    private int _hoverButton; // 1 播放, 2 在文件夹中显示
    private bool _clearHover;
    private Rectangle _clearRect;

    public RecentPanelView(
        IReadOnlyList<RecentRecord> records,
        Action? clearRequested,
        Action<RecentRecord>? openRequested,
        Action<RecentRecord>? revealRequested)
    {
        _records = records;
        _clearRequested = clearRequested;
        _openRequested = openRequested;
        _revealRequested = revealRequested;

        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Canvas;
        TabStop = false;
        Width = 940;
        Height = HeaderH + Gap + (records.Count == 0 ? 88 : RowH * records.Count + 2);

        using var font = Theme.Font(8.6f);
        int clearW = DrawKit.TextWidth("清空记录", font) + 16;
        _clearRect = new Rectangle(Width - 4 - clearW, 0, clearW, HeaderH);
    }

    private int ListTop => HeaderH + Gap;
    private int ListHeight => _records.Count == 0 ? 88 : RowH * _records.Count + 2;

    private Rectangle PlayRect(int row)
    {
        int top = ListTop + 1 + row * RowH;
        int folderLeft = Width - 14 - 28;
        int playLeft = folderLeft - 28 - 2;
        return new Rectangle(playLeft, top + 13, 28, 28);
    }

    private Rectangle FolderRect(int row)
    {
        int top = ListTop + 1 + row * RowH;
        return new Rectangle(Width - 14 - 28, top + 13, 28, 28);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool overClear = _records.Count > 0 && _clearRect.Contains(e.Location);
        int row = -1, button = 0;
        if (e.Y >= ListTop + 1 && e.Y < ListTop + 1 + RowH * _records.Count)
        {
            int candidate = (e.Y - ListTop - 1) / RowH;
            if (candidate < _records.Count)
            {
                row = candidate;
                if (PlayRect(row).Contains(e.Location)) button = 1;
                else if (FolderRect(row).Contains(e.Location)) button = 2;
            }
        }
        if (overClear) row = -1;

        if (overClear != _clearHover || row != _hoverRow || button != _hoverButton)
        {
            _clearHover = overClear;
            _hoverRow = row;
            _hoverButton = button;
            Cursor = overClear || button != 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _clearHover = false;
        _hoverRow = -1;
        _hoverButton = 0;
        Cursor = Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left) return;
        if (_clearHover) { _clearRequested?.Invoke(); return; }
        if (_hoverRow >= 0 && _hoverRow < _records.Count)
        {
            RecentRecord record = _records[_hoverRow];
            if (_hoverButton == 1) _openRequested?.Invoke(record);
            else if (_hoverButton == 2) _revealRequested?.Invoke(record);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Canvas);

        using (var header = Theme.Font(9.8f, FontStyle.Bold))
        using (var countFont = Theme.Mono(7.9f))
        {
            TextRenderer.DrawText(g, "最近下载", header, new Point(4, 1), Theme.Ink,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            int x = 4 + DrawKit.TextWidth("最近下载", header) + 8;
            TextRenderer.DrawText(g, _records.Count.ToString("00"), countFont, new Point(x, 3),
                Theme.InkTertiary, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        if (_records.Count > 0)
        {
            using var clearFont = Theme.Font(8.6f);
            if (_clearHover)
                DrawKit.Fill(g, _clearRect, 6f, Theme.Blend(Theme.Canvas, Theme.Tint, 0.8));
            TextRenderer.DrawText(g, "清空记录", clearFont, _clearRect,
                _clearHover ? Theme.Ink : Theme.InkSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        var listBox = new RectangleF(0.5f, ListTop + 0.5f, Width - 1f, ListHeight - 1f);
        DrawKit.Fill(g, listBox, 12f, Theme.Sheet);
        DrawKit.Stroke(g, listBox, 12f, Theme.Hairline);

        if (_records.Count == 0)
        {
            using var number = Theme.Mono(7.9f);
            using var title = Theme.Serif(15f, true);
            using var hint = Theme.Font(9.2f);
            TextRenderer.DrawText(g, "00", number, new Rectangle(16, ListTop, 24, 88),
                Theme.InkTertiary, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "还没有下载记录", title, new Point(44, ListTop + 15), Theme.Ink,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "复制抖音或哔哩哔哩的分享链接，贴到上面就能开始。", hint,
                new Point(44, ListTop + 44), Theme.InkSecondary,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            return;
        }

        using var clip = Theme.RoundedRect(listBox, 12f);
        GraphicsState state = g.Save();
        g.SetClip(clip, CombineMode.Intersect);

        for (int i = 0; i < _records.Count; i++)
        {
            int top = ListTop + 1 + i * RowH;
            RecentRecord record = _records[i];

            if (_hoverRow == i)
                using (var brush = new SolidBrush(Theme.Blend(Theme.Sheet, Theme.Tint, 0.55)))
                    g.FillRectangle(brush, 2, top, Width - 4, RowH);

            if (i < _records.Count - 1)
            {
                using var sep = new Pen(Theme.Hairline, 1f);
                g.DrawLine(sep, 48, top + RowH - 1, Width - 16, top + RowH - 1);
            }

            using (var indexFont = Theme.Mono(8.1f))
            using (var titleFont = Theme.Font(9.9f))
            using (var metaFont = Theme.Font(8.6f))
            {
                TextRenderer.DrawText(g, (i + 1).ToString("00"), indexFont,
                    new Rectangle(16, top + 4, 24, RowH - 8),
                    _hoverRow == i ? Theme.Accent : Theme.InkTertiary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

                TextRenderer.DrawText(g, record.Title, titleFont,
                    new Rectangle(48, top + 4, Width - 48 - 80, 24), Theme.Ink,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

                string meta = RecentMeta(record);
                TextRenderer.DrawText(g, meta, metaFont,
                    new Rectangle(48, top + 26, Width - 48 - 80, 20), Theme.InkTertiary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }

            using var glyph = Theme.Glyph(9.4f);
            DrawGlyph(g, Icons.Play, glyph, PlayRect(i), _hoverRow == i && _hoverButton == 1);
            DrawGlyph(g, Icons.Folder, glyph, FolderRect(i), _hoverRow == i && _hoverButton == 2);
        }

        g.Restore(state);
    }

    private static void DrawGlyph(Graphics g, string glyph, Font font, Rectangle rect, bool hover)
    {
        TextRenderer.DrawText(g, glyph, font, rect,
            hover ? Theme.Ink : Theme.Alpha(Theme.Ink, 0.6),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    private static string RecentMeta(RecentRecord record)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(record.Author)) parts.Add(record.Author);
        if (!string.IsNullOrWhiteSpace(record.DurationText)) parts.Add(record.DurationText);
        if (!string.IsNullOrWhiteSpace(record.Resolution)) parts.Add(record.Resolution);
        parts.Add(Formatting.Bytes(record.SizeBytes));
        parts.Add(RelativeTime(record.DownloadedAt));
        return string.Join(" · ", parts);
    }

    private static string RelativeTime(string downloadedAt)
    {
        if (!DateTimeOffset.TryParse(downloadedAt, out DateTimeOffset when)) return "";
        TimeSpan delta = DateTimeOffset.Now - when;
        if (delta.TotalSeconds < 60) return "刚刚";
        if (delta.TotalMinutes < 60) return $"{(int)delta.TotalMinutes}分钟前";
        if (delta.TotalHours < 24) return $"{(int)delta.TotalHours}小时前";
        if (delta.TotalDays < 30) return $"{(int)delta.TotalDays}天前";
        return when.LocalDateTime.ToString("yyyy-MM-dd");
    }
}

/// <summary>解析链接时的窄条。</summary>
internal sealed class ResolvingPanelView : Control
{
    private readonly System.Windows.Forms.Timer _timer;
    private float _angle;
    private string _message;

    public ResolvingPanelView(string message)
    {
        _message = message;
        Height = 64;
        Width = 940;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Canvas;
        TabStop = false;

        _timer = new System.Windows.Forms.Timer { Interval = 16 };
        _timer.Tick += (_, _) =>
        {
            _angle = (_angle + 9f) % 360f;
            if (Visible) Invalidate();
        };
        _timer.Start();
    }

    public void SetMessage(string message)
    {
        _message = message;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Canvas);

        var sheet = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        DrawKit.Fill(g, sheet, 12f, Theme.Sheet);
        DrawKit.Stroke(g, sheet, 12f, Theme.Hairline);

        using (var pen = new Pen(Theme.Accent, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(pen, 18, 22, 18, 18, _angle, 250);

        using (var messageFont = Theme.Font(10.2f, FontStyle.Bold))
        using (var subFont = Theme.Font(8.7f))
        using (var small = Theme.Mono(7.8f))
        {
            TextRenderer.DrawText(g, _message, messageFont, new Point(52, 12), Theme.Ink,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "正在读取视频信息与可选画质", subFont, new Point(52, 34),
                Theme.InkTertiary, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "读取中", small, new Rectangle(Width - 70, 0, 54, Height),
                Theme.InkTertiary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>下载进行中：封面、标题、进度数字与进度轨。</summary>
internal sealed class DownloadingPanelView : Control
{
    private readonly CoverThumb _cover;
    private readonly ActionButton _cancel;
    private readonly DouyinVideo _video;
    private readonly VideoStream _stream;
    private double _progress;

    public event EventHandler? CancelRequested;

    public DownloadingPanelView(DouyinVideo video, VideoStream stream)
    {
        _video = video;
        _stream = stream;
        Width = 940;
        Height = 138;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Canvas;
        TabStop = false;

        _cover = new CoverThumb { Location = new Point(16, 16) };
        _cover.SetSource(video.CoverURL, video.DurationText);
        Controls.Add(_cover);

        _cancel = new ActionButton("取消", ButtonKind.Text) { Surface = Theme.Sheet };
        _cancel.Click += (_, _) => CancelRequested?.Invoke(this, EventArgs.Empty);
        Controls.Add(_cancel);
        LayoutChildren();
    }

    public void SetProgress(double progress)
    {
        _progress = Math.Clamp(progress, 0, 1);
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_cancel != null) LayoutChildren();
    }

    private void LayoutChildren()
    {
        _cancel.Left = Width - 16 - _cancel.Width;
        _cancel.Top = Height - 14 - 26;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Canvas);

        var sheet = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        DrawKit.Fill(g, sheet, 12f, Theme.Sheet);
        DrawKit.Stroke(g, sheet, 12f, Theme.Hairline);

        const int x = 192;
        int textW = Width - x - 16;

        using (var titleFont = Theme.Font(10.9f, FontStyle.Bold))
            TextRenderer.DrawText(g, _video.DisplayTitle, titleFont,
                new Rectangle(x, 12, textW, 38), Theme.Ink,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

        using (var metaFont = Theme.Font(8.6f))
        {
            string meta = _video.DisplayAuthor + " · " + _stream.ResolutionText + " " + _stream.Codec.ToUpperInvariant();
            TextRenderer.DrawText(g, meta, metaFont, new Rectangle(x, 50, textW - 100, 16),
                Theme.InkTertiary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        using (var stateFont = Theme.Font(9f))
        using (var pctFont = Theme.Font(9f))
        using (var numberFont = Theme.Serif(20.25f))
        using (var bytesFont = Theme.Mono(7.9f))
        {
            string label = _progress <= 0 ? "正在连接" : "下载中";
            TextRenderer.DrawText(g, label, stateFont, new Rectangle(x, 68, 200, 24), Theme.InkSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            string number = ((int)Math.Round(_progress * 100)).ToString();
            int numberW = DrawKit.TextWidth(number, numberFont);
            int pctW = DrawKit.TextWidth("%", pctFont);
            int right = Width - 16;
            TextRenderer.DrawText(g, number, numberFont,
                new Rectangle(right - pctW - 2 - numberW - 4, 52, numberW + 8, 44), Theme.Ink,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "%", pctFont,
                new Rectangle(right - pctW, 76, pctW, 18), Theme.InkTertiary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            long done = (long)(_stream.SizeBytes * _progress);
            string bytes = Formatting.Bytes(done) + " / " + Formatting.Bytes(_stream.SizeBytes);
            TextRenderer.DrawText(g, bytes, bytesFont, new Rectangle(x, 104, 300, 24), Theme.InkTertiary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        using (var track = new SolidBrush(Theme.Hairline))
            g.FillRectangle(track, x, 98, textW, 4);
        float fillW = (float)(textW * _progress);
        if (fillW > 0.5f)
            DrawKit.Fill(g, new RectangleF(x, 98, fillW, 4), 2f, Theme.Accent);
    }
}

/// <summary>存好了：标题、文件信息、已存印章与后续动作。</summary>
internal sealed class SuccessPanelView : Control
{
    private readonly ActionButton _reveal;
    private readonly ActionButton _open;
    private readonly ActionButton _next;
    private readonly CoverThumb _cover;
    private readonly RecentRecord _record;

    public event EventHandler? RevealRequested;
    public event EventHandler? OpenRequested;
    public event EventHandler? NextRequested;

    public SuccessPanelView(RecentRecord record)
    {
        _record = record;
        Width = 940;
        Height = 158;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Canvas;
        TabStop = false;

        _cover = new CoverThumb { Location = new Point(Width - 16 - 160, 16) };
        _cover.SetSource(record.CoverURL, record.DurationText);
        Controls.Add(_cover);

        _reveal = new ActionButton("在文件夹中显示", ButtonKind.Primary, true) { Surface = Theme.Sheet };
        _reveal.Click += (_, _) => RevealRequested?.Invoke(this, EventArgs.Empty);
        _open = new ActionButton("打开视频", ButtonKind.Secondary, true) { Surface = Theme.Sheet };
        _open.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        _next = new ActionButton("继续下载下一个", ButtonKind.Text) { Surface = Theme.Sheet };
        _next.Click += (_, _) => NextRequested?.Invoke(this, EventArgs.Empty);
        Controls.Add(_reveal);
        Controls.Add(_open);
        Controls.Add(_next);

        int left = 16;
        int top = 110;
        _reveal.Location = new Point(left, top);
        _open.Location = new Point(left + _reveal.Width + 8, top);
        _next.Location = new Point(748 - _next.Width, top + 3);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Theme.Canvas);

        var sheet = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        DrawKit.Fill(g, sheet, 12f, Theme.Sheet);
        DrawKit.Stroke(g, sheet, 12f, Theme.Hairline);

        const int left = 16;
        int leftRight = Width - 16 - 160 - 16;

        using (var titleFont = Theme.Serif(15.75f, true))
            TextRenderer.DrawText(g, "存好了", titleFont, new Point(left, 12), Theme.Ink,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

        DrawStamp(g, leftRight - 36, 30);
        DrawFileText(g, left, leftRight);

        using (var folderFont = Theme.Glyph(8.2f))
        using (var pathFont = Theme.Mono(7.9f))
        {
            TextRenderer.DrawText(g, Icons.Folder, folderFont,
                new Rectangle(left, 84, 16, 16), Theme.InkTertiary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, _record?.File ?? "", pathFont,
                new Rectangle(left + 18, 82, leftRight - left - 18, 20), Theme.InkTertiary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
    }

    private void DrawFileText(Graphics g, int left, int leftRight)
    {
        using var fileFont = Theme.Font(9.4f);
        using var metaFont = Theme.Font(8.6f);

        TextRenderer.DrawText(g, Path.GetFileName(_record?.File ?? ""), fileFont,
            new Rectangle(left, 41, leftRight - left, 22), Theme.InkSecondary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

        string meta = string.Join(" · ", new[]
        {
            _record?.Author ?? "",
            _record?.DurationText ?? "",
            _record?.Resolution ?? "",
            _record?.Codec.ToUpperInvariant() ?? "",
            Formatting.Bytes(_record?.SizeBytes ?? 0),
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        TextRenderer.DrawText(g, meta, metaFont,
            new Rectangle(left, 65, leftRight - left, 18), Theme.InkTertiary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    private static void DrawStamp(Graphics g, float cx, float cy)
    {
        GraphicsState state = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(-5f);

        var box = new RectangleF(-26, -13, 52, 26);
        using (var border = new Pen(Theme.Alpha(Theme.Accent, 0.9), 1.4f))
        using (var path = Theme.RoundedRect(box, 3f))
            g.DrawPath(border, path);

        using var font = Theme.Serif(9f, true);
        using var brush = new SolidBrush(Theme.Alpha(Theme.Accent, 0.9));
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString("已存", font, brush, box, format);
        g.Restore(state);
    }
}

internal sealed class FailurePanelView : Control
{
    private readonly ActionButton _retry;
    private readonly ActionButton _change;
    private readonly string _message;

    public event EventHandler? RetryRequested;
    public event EventHandler? ChangeRequested;

    public FailurePanelView(string message)
    {
        _message = message;
        Width = 940;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Canvas;
        TabStop = false;

        using var font = Theme.Font(9.2f);
        int messageHeight = Math.Max(20, DrawKit.WrapHeight(message, font, Width - 48));
        Height = 16 + 32 + 4 + messageHeight + 12 + 32 + 16;

        _retry = new ActionButton("重试", ButtonKind.Primary, true) { Surface = Theme.Sheet };
        _retry.Click += (_, _) => RetryRequested?.Invoke(this, EventArgs.Empty);
        _change = new ActionButton("换个链接", ButtonKind.Secondary, true) { Surface = Theme.Sheet };
        _change.Click += (_, _) => ChangeRequested?.Invoke(this, EventArgs.Empty);
        Controls.Add(_retry);
        Controls.Add(_change);

        int top = Height - 16 - 32;
        _retry.Location = new Point(16, top);
        _change.Location = new Point(16 + _retry.Width + 8, top);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Canvas);

        var sheet = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        DrawKit.Fill(g, sheet, 12f, Theme.Sheet);

        GraphicsState state = g.Save();
        using (var clip = Theme.RoundedRect(sheet, 12f)) g.SetClip(clip, CombineMode.Intersect);
        using (var bar = new SolidBrush(Theme.Accent)) g.FillRectangle(bar, 0, 0, 3, Height);
        g.Restore(state);
        DrawKit.Stroke(g, sheet, 12f, Theme.Hairline);

        using (var title = Theme.Serif(15.75f, true))
            TextRenderer.DrawText(g, "没存下来", title, new Point(16, 12), Theme.Ink,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

        using (var font = Theme.Font(9.2f))
            TextRenderer.DrawText(g, _message, font,
                new Rectangle(16, 16 + 32 + 4, Width - 48, Height), Theme.InkSecondary,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }
}

/// <summary>下载画质浮层。</summary>
internal sealed class QualityPopup : Form
{
    private readonly int _hoverHeight;
    private readonly List<Rectangle> _optionRects = new();
    private readonly VideoQuality _current;
    private int _hoverIndex = -1;
    private int _noteHeight;

    public event Action<VideoQuality>? QualityChosen;

    public QualityPopup(VideoQuality current)
    {
        _current = current;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Theme.Canvas;
        DoubleBuffered = true;
        Width = 252;
        KeyPreview = true;

        using var titleFont = Theme.Font(8.5f, FontStyle.Bold);
        using var noteFont = Theme.Font(7.9f);
        _noteHeight = DrawKit.WrapHeight(
            "没有所选档位时，自动取不高于它的最高画质。\n哔哩哔哩游客态最高 720p。", noteFont, Width - 28);

        int y = 34;
        foreach (VideoQuality quality in VideoQualities.All)
        {
            _optionRects.Add(new Rectangle(6, y, Width - 12, 26));
            y += 26;
        }
        int listBottom = y;
        _hoverHeight = listBottom + 10;
        Height = _hoverHeight + 1 + 10 + _noteHeight + 12;

        Region = new Region(Theme.RoundedRect(new RectangleF(0, 0, Width, Height), 8f));
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
            return cp;
        }
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Close();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int next = _optionRects.FindIndex(r => r.Contains(e.Location));
        if (next != _hoverIndex)
        {
            _hoverIndex = next;
            Cursor = next >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left) return;
        int index = _optionRects.FindIndex(r => r.Contains(e.Location));
        if (index < 0 || index >= VideoQualities.All.Length) return;
        QualityChosen?.Invoke(VideoQualities.All[index]);
        Close();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Canvas);

        using (var border = new Pen(Theme.Hairline, 1f) { Alignment = PenAlignment.Inset })
        using (var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 8f))
            g.DrawPath(border, path);

        using (var titleFont = Theme.Font(8.5f, FontStyle.Bold))
            TextRenderer.DrawText(g, "下载画质", titleFont, new Point(14, 12), Theme.InkTertiary,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

        using var glyph = Theme.Glyph(9f);
        using var optionFont = Theme.Font(9.4f);
        using var selectedFont = Theme.Font(9.4f, FontStyle.Bold);
        for (int i = 0; i < VideoQualities.All.Length && i < _optionRects.Count; i++)
        {
            VideoQuality quality = VideoQualities.All[i];
            Rectangle rect = _optionRects[i];
            bool selected = quality == _current;

            if (i == _hoverIndex)
                DrawKit.Fill(g, new RectangleF(rect.X + 2, rect.Y, rect.Width - 4, rect.Height), 5f,
                    Theme.Alpha(Theme.Tint, 0.85));

            if (selected)
                TextRenderer.DrawText(g, Icons.Check, glyph,
                    new Rectangle(rect.X + 6, rect.Y, 18, rect.Height), Theme.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, quality.Title(), selected ? selectedFont : optionFont,
                new Rectangle(rect.X + 26, rect.Y, rect.Width - 30, rect.Height),
                selected ? Theme.Ink : Theme.InkSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        using (var sep = new Pen(Theme.Hairline, 1f))
            g.DrawLine(sep, 1, _hoverHeight, Width - 1, _hoverHeight);

        using var noteFont = Theme.Font(7.9f);
        TextRenderer.DrawText(g, "没有所选档位时，自动取不高于它的最高画质。\n哔哩哔哩游客态最高 720p。",
            noteFont, new Rectangle(14, _hoverHeight + 8, Width - 28, _noteHeight + 4), Theme.InkTertiary,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak |
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }
}

/// <summary>窗口底部三句说明。</summary>
internal sealed class FooterBar : Control
{
    public FooterBar()
    {
        Height = 28;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Canvas;
        TabStop = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Theme.Canvas);

        using var text = Theme.Font(8.25f);
        using var keys = Theme.Mono(7.9f);
        TextRenderer.DrawText(g, "链接只在本机解析，不会上传", text,
            new Rectangle(34, 0, 300, Height), Theme.InkTertiary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

        TextRenderer.DrawText(g, "Ctrl+Shift+V 粘贴并下载    Ctrl+Enter 开始", keys,
            new Rectangle(0, 0, Width, Height), Theme.InkTertiary,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

        TextRenderer.DrawText(g, "请仅保存你有权使用的视频", text,
            new Rectangle(Width - 34 - 300, 0, 300, Height), Theme.InkTertiary,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }
}
