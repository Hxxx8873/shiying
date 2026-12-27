using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ShiYing.Core;

namespace ShiYing.Windows;

/// <summary>关于：像一张小卡片，和主窗口一样是纸与朱砂。</summary>
internal sealed class AboutForm : Form
{
    private readonly ActionButton _ok;
    private readonly SealMark _seal;

    public AboutForm()
    {
        Text = "关于拾影";
        ClientSize = new Size(340, 392);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Theme.Sheet;
        ForeColor = Theme.Ink;
        Font = Theme.Font(9.5f);
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        KeyPreview = true;

        Region = new Region(Theme.RoundedRect(new RectangleF(0, 0, Width, Height), 10f));

        _seal = new SealMark(34) { Location = new Point((Width - 34) / 2, 28) };
        Controls.Add(_seal);

        _ok = new ActionButton("好", ButtonKind.Primary, true) { Surface = Theme.Sheet };
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point((Width - _ok.Width) / 2, Height - 16 - _ok.Height);
        Controls.Add(_ok);
        AcceptButton = _ok;
        CancelButton = _ok;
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

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Sheet);

        using (var border = new Pen(Theme.Hairline, 1f))
        using (var path = Theme.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 10f))
            g.DrawPath(border, path);

        const TextFormatFlags centered = TextFormatFlags.HorizontalCenter | TextFormatFlags.Top |
                                         TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix |
                                         TextFormatFlags.NoPadding;

        using (var title = Theme.Serif(20.25f, true))
            TextRenderer.DrawText(g, "拾影", title, new Rectangle(0, 64, Width, 38), Theme.Ink, centered);

        using (var version = Theme.Mono(8.25f))
            TextRenderer.DrawText(g, "版本 " + ShiYingInfo.Version, version,
                new Rectangle(0, 103, Width, 18), Theme.InkTertiary, centered);

        using (var body = Theme.Font(9f))
            TextRenderer.DrawText(g, "把喜欢的视频，干净地留在本地。\n抖音、哔哩哔哩的分享链接都可以。", body,
                new Rectangle(18, 126, Width - 36, 42), Theme.InkSecondary, centered);

        using (var line = new Pen(Theme.Hairline, 1f))
            g.DrawLine(line, 24, 176, Width - 24, 176);

        using (var info = Theme.Font(8.4f))
        {
            TextRenderer.DrawText(g, "开发者：" + ShiYingInfo.Author, info,
                new Rectangle(24, 188, Width - 48, 20), Theme.InkSecondary,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, ShiYingInfo.License, info,
                new Rectangle(24, 188, Width - 48, 20), Theme.InkSecondary,
                TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, "© 2026 拾影 contributors", info,
                new Rectangle(0, 212, Width, 20), Theme.InkTertiary, centered);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        ReleaseCapture();
        SendMessage(Handle, 0xA1, 0x2, 0); // WM_NCLBUTTONDOWN · HTCAPTION
    }

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
}
