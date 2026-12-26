using System.Drawing;
using ShiYing.Core;

namespace ShiYing.Windows;

internal sealed class AboutForm : Form
{
    public AboutForm()
    {
        Text = "关于拾影";
        ClientSize = new Size(380, 372);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.BackgroundBottom;
        ForeColor = Theme.TextPrimary;
        Font = Theme.Font(9.5f);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);

        var logo = new RoundedPanel
        {
            Bounds = new Rectangle(158, 28, 64, 64),
            Radius = 18,
            FillColor = Theme.Accent,
            BorderWidth = 0,
            Backdrop = Theme.BackgroundBottom,
            BackColor = Theme.Accent,
        };
        logo.Controls.Add(new Label
        {
            Text = "影",
            Font = Theme.Font(24f, FontStyle.Bold),
            ForeColor = Theme.AccentInk,
            BackColor = Theme.Accent,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(0, 0, 64, 64),
        });
        Controls.Add(logo);

        Controls.Add(MakeLabel("拾影", 18f, Theme.TextPrimary, FontStyle.Bold, new Rectangle(0, 104, 380, 34), ContentAlignment.MiddleCenter));
        Controls.Add(MakeLabel("抖音视频下载器", 9.5f, Theme.TextMuted, FontStyle.Regular, new Rectangle(0, 138, 380, 22), ContentAlignment.MiddleCenter));
        Controls.Add(MakeLabel($"版本 {ShiYingInfo.Version}", 10f, Theme.Accent, FontStyle.Bold, new Rectangle(0, 168, 380, 24), ContentAlignment.MiddleCenter));

        var divider = new Panel { Bounds = new Rectangle(40, 204, 300, 1), BackColor = Theme.CardBorder };
        Controls.Add(divider);

        Controls.Add(MakeLabel($"开发者：{ShiYingInfo.Author}", 9.5f, Theme.TextPrimary, FontStyle.Regular, new Rectangle(0, 218, 380, 24), ContentAlignment.MiddleCenter));
        Controls.Add(MakeLabel($"开源许可：{ShiYingInfo.License}", 9.5f, Theme.TextPrimary, FontStyle.Regular, new Rectangle(0, 242, 380, 24), ContentAlignment.MiddleCenter));
        Controls.Add(MakeLabel("复制抖音分享链接，选择分辨率，一键下载高清视频。", 9f, Theme.TextMuted, FontStyle.Regular, new Rectangle(0, 276, 380, 22), ContentAlignment.MiddleCenter));

        var ok = new RoundedButton
        {
            Text = "确定",
            Bounds = new Rectangle(140, 316, 100, 36),
            Radius = 10,
            BackColor = Theme.BackgroundBottom,
            DialogResult = DialogResult.OK,
        };
        ok.StylePrimary(9.5f);
        ok.BackColor = Theme.BackgroundBottom;
        Controls.Add(ok);
        AcceptButton = ok;
        CancelButton = ok;
    }

    private static Label MakeLabel(string text, float size, Color color, FontStyle style, Rectangle bounds, ContentAlignment align) => new()
    {
        Text = text,
        Font = Theme.Font(size, style),
        ForeColor = color,
        BackColor = Theme.BackgroundBottom,
        AutoSize = false,
        TextAlign = align,
        Bounds = bounds,
        UseMnemonic = false,
    };
}
