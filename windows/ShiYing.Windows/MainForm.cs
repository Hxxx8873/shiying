using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using ShiYing.Core;

namespace ShiYing.Windows;

internal sealed class MainForm : Form
{
    private enum UiState { Idle, Working, Done, Failed }

    private readonly DouyinClient _client = new();
    private readonly AppSettings _settings;
    private readonly RecentStore _recent;

    private readonly TextBox _input;
    private readonly RoundedButton _pasteButton;
    private readonly ComboBox _qualityBox;
    private readonly Label _dirLabel;
    private readonly RoundedButton _chooseDirButton;
    private readonly RoundedButton _downloadButton;
    private readonly Label _statusTitle;
    private readonly Label _percentLabel;
    private readonly Label _statusDetail;
    private readonly AccentProgressBar _progress;
    private readonly RoundedButton _cancelButton;
    private readonly RoundedButton _retryButton;
    private readonly RoundedButton _openVideoButton;
    private readonly RoundedButton _revealButton;
    private readonly FlowLayoutPanel _recentList;
    private readonly ToolTip _tips = new();

    private UiState _state = UiState.Idle;
    private CancellationTokenSource? _cts;
    private string? _lastFile;
    private long _totalBytes;

    public MainForm()
    {
        _settings = SettingsStore.Load();
        _recent = RecentStore.Load();
        if (!VideoQualities.TryParse(_settings.Quality, out _)) _settings.Quality = VideoQuality.Best.RawValue();

        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(940, 640);
        BackColor = Theme.BackgroundBottom;
        ForeColor = Theme.TextPrimary;
        Font = Theme.Font(9.5f);
        DoubleBuffered = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Text = ShiYingInfo.Name;

        var root = new GradientPanel { Dock = DockStyle.Fill, BackColor = Theme.BackgroundTop };
        Controls.Add(root);

        var header = new Panel { Bounds = new Rectangle(0, 0, 940, 70), BackColor = Theme.BackgroundTop };
        root.Controls.Add(header);

        var logo = new RoundedPanel
        {
            Bounds = new Rectangle(24, 16, 40, 40),
            Radius = 12,
            FillColor = Theme.Accent,
            BorderWidth = 0,
            Backdrop = Theme.BackgroundTop,
            BackColor = Theme.BackgroundTop,
        };
        logo.Controls.Add(new Label
        {
            Text = "影",
            Font = Theme.Font(15f, FontStyle.Bold),
            ForeColor = Theme.AccentInk,
            BackColor = Theme.Accent,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(0, 0, 40, 40),
        });
        header.Controls.Add(logo);
        header.Controls.Add(MakeLabel("拾影", 17f, Theme.TextPrimary, FontStyle.Bold, new Rectangle(76, 12, 200, 30), Theme.BackgroundTop));
        header.Controls.Add(MakeLabel(ShiYingInfo.Tagline + " · 支持分辨率选择", 8.5f, Theme.TextMuted, FontStyle.Regular, new Rectangle(77, 41, 420, 18), Theme.BackgroundTop));

        var aboutButton = new RoundedButton
        {
            Text = "关于",
            Bounds = new Rectangle(836, 20, 80, 32),
            Radius = 10,
            BackColor = Theme.BackgroundTop,
        };
        aboutButton.StyleGhost();
        aboutButton.Click += (_, _) => { using var form = new AboutForm(); form.ShowDialog(this); };
        header.Controls.Add(aboutButton);

        var inputCard = MakeCard(new Rectangle(24, 84, 560, 152), Theme.Backdrop);
        root.Controls.Add(inputCard);
        inputCard.Controls.Add(MakeLabel("视频链接", 9f, Theme.TextMuted, FontStyle.Bold, new Rectangle(20, 12, 200, 20), Theme.Card));
        _pasteButton = new RoundedButton
        {
            Text = "粘贴",
            Bounds = new Rectangle(460, 10, 80, 26),
            Radius = 8,
            BackColor = Theme.Card,
        };
        _pasteButton.StyleGhost();
        _pasteButton.Font = Theme.Font(9f);
        _pasteButton.Click += (_, _) => PasteFromClipboard();
        inputCard.Controls.Add(_pasteButton);

        var field = new RoundedPanel
        {
            Bounds = new Rectangle(20, 40, 520, 76),
            Radius = 10,
            FillColor = Theme.Field,
            BorderColor = Theme.FieldBorder,
            Backdrop = Theme.Card,
            BackColor = Theme.Field,
        };
        _input = new TextBox
        {
            Multiline = true,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Field,
            ForeColor = Theme.TextPrimary,
            Font = Theme.Font(10f),
            PlaceholderText = "粘贴抖音分享链接或整段分享文案，例如 https://v.douyin.com/…",
            AcceptsReturn = false,
            ScrollBars = ScrollBars.None,
            Bounds = new Rectangle(12, 10, 496, 56),
            TabIndex = 0,
        };
        field.Controls.Add(_input);
        inputCard.Controls.Add(field);
        inputCard.Controls.Add(MakeLabel("支持整段分享文案，自动识别其中的抖音链接。", 8.5f, Theme.TextFaint, FontStyle.Regular, new Rectangle(20, 124, 460, 18), Theme.Card));

        var optionsCard = MakeCard(new Rectangle(24, 248, 560, 116), Theme.Backdrop);
        root.Controls.Add(optionsCard);
        optionsCard.Controls.Add(MakeLabel("分辨率", 9f, Theme.TextMuted, FontStyle.Bold, new Rectangle(20, 14, 120, 20), Theme.Card));
        optionsCard.Controls.Add(MakeLabel("保存位置", 9f, Theme.TextMuted, FontStyle.Bold, new Rectangle(290, 14, 120, 20), Theme.Card));

        _qualityBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            DrawMode = DrawMode.OwnerDrawFixed,
            FlatStyle = FlatStyle.Flat,
            BackColor = Theme.Field,
            ForeColor = Theme.TextPrimary,
            Font = Theme.Font(10f),
            ItemHeight = 26,
            IntegralHeight = false,
            MaxDropDownItems = 8,
            Bounds = new Rectangle(20, 40, 250, 32),
            TabIndex = 1,
        };
        foreach (var quality in VideoQualities.All) _qualityBox.Items.Add(QualityLabel(quality));
        _qualityBox.SelectedIndex = Array.IndexOf(VideoQualities.All, ParseQuality(_settings.Quality));
        _qualityBox.DrawItem += QualityBox_DrawItem;
        _qualityBox.SelectedIndexChanged += (_, _) =>
        {
            _settings.Quality = SelectedQuality.RawValue();
            SettingsStore.Save(_settings);
        };
        optionsCard.Controls.Add(_qualityBox);

        var dirField = new RoundedPanel
        {
            Bounds = new Rectangle(290, 42, 188, 32),
            Radius = 8,
            FillColor = Theme.Field,
            BorderColor = Theme.FieldBorder,
            Backdrop = Theme.Card,
            BackColor = Theme.Field,
        };
        _dirLabel = new Label
        {
            AutoSize = false,
            AutoEllipsis = true,
            BackColor = Theme.Field,
            ForeColor = Theme.TextPrimary,
            Font = Theme.Font(9f),
            TextAlign = ContentAlignment.MiddleLeft,
            Bounds = new Rectangle(10, 0, 168, 30),
            UseMnemonic = false,
        };
        dirField.Controls.Add(_dirLabel);
        optionsCard.Controls.Add(dirField);

        _chooseDirButton = new RoundedButton
        {
            Text = "选择…",
            Bounds = new Rectangle(484, 41, 56, 32),
            Radius = 8,
            BackColor = Theme.Card,
        };
        _chooseDirButton.StyleGhost();
        _chooseDirButton.Font = Theme.Font(9f);
        _chooseDirButton.Click += (_, _) => ChooseDirectory();
        optionsCard.Controls.Add(_chooseDirButton);
        optionsCard.Controls.Add(MakeLabel("按短边匹配所选档位；没有更小档位时自动取最小的可用画质。", 8.5f, Theme.TextFaint, FontStyle.Regular, new Rectangle(20, 86, 520, 18), Theme.Card));

        _downloadButton = new RoundedButton
        {
            Text = "开始下载",
            Bounds = new Rectangle(24, 378, 560, 44),
            Radius = 12,
            BackColor = Theme.Backdrop,
            TabIndex = 2,
        };
        _downloadButton.StylePrimary(11f);
        _downloadButton.Click += async (_, _) => await StartDownloadAsync();
        root.Controls.Add(_downloadButton);
        AcceptButton = _downloadButton;

        var statusCard = MakeCard(new Rectangle(24, 436, 560, 164), Theme.Backdrop);
        root.Controls.Add(statusCard);
        _statusTitle = MakeLabel("准备就绪", 10.5f, Theme.TextPrimary, FontStyle.Bold, new Rectangle(20, 14, 360, 24), Theme.Card);
        statusCard.Controls.Add(_statusTitle);
        _percentLabel = MakeLabel("", 10f, Theme.Accent, FontStyle.Bold, new Rectangle(380, 14, 160, 24), Theme.Card);
        _percentLabel.TextAlign = ContentAlignment.MiddleRight;
        statusCard.Controls.Add(_percentLabel);
        _statusDetail = new Label
        {
            Text = "粘贴抖音分享链接，选择分辨率和保存位置后开始下载。",
            Font = Theme.Font(9f),
            ForeColor = Theme.TextMuted,
            BackColor = Theme.Card,
            AutoSize = false,
            AutoEllipsis = true,
            Bounds = new Rectangle(20, 40, 520, 36),
            UseMnemonic = false,
        };
        statusCard.Controls.Add(_statusDetail);

        _progress = new AccentProgressBar
        {
            Bounds = new Rectangle(20, 82, 520, 8),
            BackColor = Theme.Card,
            TabStop = false,
        };
        statusCard.Controls.Add(_progress);

        _cancelButton = MakeActionButton("取消", new Rectangle(20, 112, 88, 34), statusCard, false);
        _cancelButton.Click += (_, _) => CancelDownload();
        _retryButton = MakeActionButton("重试", new Rectangle(116, 112, 88, 34), statusCard, false);
        _retryButton.Visible = false;
        _retryButton.Click += async (_, _) => await StartDownloadAsync();
        _revealButton = MakeActionButton("在文件夹中显示", new Rectangle(312, 112, 120, 34), statusCard, false);
        _revealButton.Click += (_, _) => { if (_lastFile is not null) RevealInExplorer(_lastFile); };
        _openVideoButton = MakeActionButton("打开视频", new Rectangle(440, 112, 100, 34), statusCard, false);
        _openVideoButton.Click += (_, _) => { if (_lastFile is not null) OpenFile(_lastFile); };
        _openVideoButton.Enabled = false;

        var recentCard = MakeCard(new Rectangle(608, 84, 308, 516), Theme.Backdrop);
        root.Controls.Add(recentCard);
        recentCard.Controls.Add(MakeLabel("最近下载", 10.5f, Theme.TextPrimary, FontStyle.Bold, new Rectangle(18, 16, 160, 22), Theme.Card));
        var clear = new Label
        {
            Text = "清空",
            Font = Theme.Font(8.5f),
            ForeColor = Theme.Accent,
            BackColor = Theme.Card,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleRight,
            Bounds = new Rectangle(230, 16, 60, 22),
            Cursor = Cursors.Hand,
            UseMnemonic = false,
        };
        clear.Click += (_, _) => ClearRecent();
        recentCard.Controls.Add(clear);
        recentCard.Controls.Add(MakeLabel("最多保留最近 8 条，可打开或定位文件。", 8.5f, Theme.TextFaint, FontStyle.Regular, new Rectangle(18, 40, 280, 18), Theme.Card));

        _recentList = new FlowLayoutPanel
        {
            Bounds = new Rectangle(10, 68, 288, 436),
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Theme.Card,
            Padding = new Padding(0),
        };
        recentCard.Controls.Add(_recentList);

        _dirLabel.Text = _settings.SaveDirectory;
        _tips.SetToolTip(_dirLabel, _settings.SaveDirectory);
        RefreshRecent();
        UpdateButtons();

        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape && _state == UiState.Working)
            {
                CancelDownload();
                e.Handled = true;
            }
        };
    }

    private VideoQuality SelectedQuality
    {
        get
        {
            int index = _qualityBox.SelectedIndex;
            if (index < 0 || index >= VideoQualities.All.Length) return VideoQuality.Best;
            return VideoQualities.All[index];
        }
    }

    private static string QualityLabel(VideoQuality quality) => quality switch
    {
        VideoQuality.Best => "最佳画质（默认）",
        VideoQuality.Uhd2160 => "4K 2160p",
        VideoQuality.Qhd1440 => "2K 1440p",
        VideoQuality.Fhd1080 => "1080p",
        VideoQuality.Hd720 => "720p",
        VideoQuality.Sd540 => "540p",
        VideoQuality.Sd480 => "480p",
        VideoQuality.Sd360 => "360p",
        _ => "最佳画质（默认）",
    };

    private static VideoQuality ParseQuality(string? raw)
    {
        if (VideoQualities.TryParse(raw, out var quality)) return quality;
        return VideoQuality.Best;
    }

    private static RoundedPanel MakeCard(Rectangle bounds, Color backdrop) => new()
    {
        Bounds = bounds,
        Radius = 14,
        FillColor = Theme.Card,
        BorderColor = Theme.CardBorder,
        BorderWidth = 1f,
        Backdrop = backdrop,
        BackColor = Theme.Card,
    };

    private static Label MakeLabel(string text, float size, Color color, FontStyle style, Rectangle bounds, Color back)
    {
        return new Label
        {
            Text = text,
            Font = Theme.Font(size, style),
            ForeColor = color,
            BackColor = back,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleLeft,
            Bounds = bounds,
            UseMnemonic = false,
        };
    }

    private static RoundedButton MakeActionButton(string text, Rectangle bounds, Control parent, bool primary)
    {
        var button = new RoundedButton
        {
            Text = text,
            Bounds = bounds,
            Radius = 9,
            BackColor = Theme.Card,
        };
        button.StyleOutline();
        button.Font = Theme.Font(9f, primary ? FontStyle.Bold : FontStyle.Regular);
        parent.Controls.Add(button);
        return button;
    }

    private void QualityBox_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _qualityBox.Items.Count) return;
        bool highlighted = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
        Color back = highlighted ? Theme.Chip : Theme.Field;
        Color fore = highlighted ? Theme.Accent : Theme.TextPrimary;
        using (var brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, e.Bounds);
        string text = _qualityBox.Items[e.Index]?.ToString() ?? "";
        TextRenderer.DrawText(e.Graphics, text, _qualityBox.Font, new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 6, e.Bounds.Height), fore,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if ((keyData & Keys.KeyCode) == Keys.Enter && _state != UiState.Working && ActiveControl == _input)
        {
            _ = StartDownloadAsync();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void PasteFromClipboard()
    {
        try
        {
            if (Clipboard.ContainsText())
            {
                _input.Text = Clipboard.GetText();
                _input.SelectionStart = _input.TextLength;
            }
        }
        catch (ExternalException)
        {
            ShowFailure("读取剪贴板失败，请用 Ctrl+V 手动粘贴。");
        }
        _input.Focus();
    }

    private void ChooseDirectory()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "选择视频保存位置",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
        };
        string current = EffectiveDirectory();
        if (Directory.Exists(current)) dialog.SelectedPath = current;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        string selected = dialog.SelectedPath;
        if (string.IsNullOrWhiteSpace(selected)) return;
        _settings.SaveDirectory = selected;
        SettingsStore.Save(_settings);
        _dirLabel.Text = selected;
        _tips.SetToolTip(_dirLabel, selected);
    }

    private string EffectiveDirectory()
    {
        string dir = _settings.SaveDirectory;
        if (string.IsNullOrWhiteSpace(dir)) dir = AppPaths.DefaultSaveDirectory();
        return dir;
    }

    private void UpdateButtons()
    {
        bool working = _state == UiState.Working;
        bool done = _state == UiState.Done && _lastFile is not null;
        _input.ReadOnly = working;
        _pasteButton.Enabled = !working;
        _qualityBox.Enabled = !working;
        _chooseDirButton.Enabled = !working;
        _downloadButton.Enabled = !working;
        _downloadButton.Text = working ? "下载中…" : "开始下载";
        _cancelButton.Enabled = working;
        _cancelButton.Visible = working;
        _retryButton.Visible = _state == UiState.Failed;
        _retryButton.Enabled = _state == UiState.Failed;
        _openVideoButton.Enabled = done;
        _revealButton.Enabled = done;
    }

    private void OnUi(Action action)
    {
        if (IsDisposed) return;
        try
        {
            if (InvokeRequired)
            {
                if (!IsHandleCreated) return;
                BeginInvoke(action);
            }
            else
            {
                action();
            }
        }
        catch (InvalidOperationException)
        {
        }
    }

    private void ReportStatus(string message)
    {
        OnUi(() =>
        {
            if (_state != UiState.Working) return;
            _statusTitle.ForeColor = Theme.TextPrimary;
            _statusTitle.Text = "正在解析视频…";
            _statusDetail.ForeColor = Theme.TextMuted;
            _statusDetail.Text = message;
            _progress.Indeterminate = true;
            _percentLabel.Text = "";
        });
    }

    private void ReportProgress(double fraction)
    {
        if (double.IsNaN(fraction) || double.IsInfinity(fraction)) return;
        double clamped = Math.Clamp(fraction, 0.0, 1.0);
        long total = _totalBytes;
        OnUi(() =>
        {
            if (_state != UiState.Working) return;
            _statusTitle.ForeColor = Theme.TextPrimary;
            _statusTitle.Text = "正在下载视频…";
            _statusDetail.ForeColor = Theme.TextMuted;
            _statusDetail.Text = total > 0
                ? $"已下载 {Formatting.Bytes((long)(total * clamped))} / 总大小 {Formatting.Bytes(total)}"
                : "正在接收视频数据…";
            _progress.Indeterminate = false;
            _progress.Value = (int)Math.Round(clamped * 100.0);
            _percentLabel.Text = ((int)Math.Round(clamped * 100.0)).ToString(CultureInfo.InvariantCulture) + "%";
        });
    }

    private async Task StartDownloadAsync()
    {
        if (_state == UiState.Working) return;
        string input = _input.Text.Trim();
        if (input.Length == 0)
        {
            ShowFailure("请先粘贴抖音分享链接或整段分享文案。");
            _input.Focus();
            return;
        }
        VideoQuality quality = SelectedQuality;
        string directory = EffectiveDirectory();
        try
        {
            Directory.CreateDirectory(directory);
        }
        catch (Exception ex)
        {
            ShowFailure("无法使用保存位置：" + directory + "\n" + ex.Message);
            return;
        }

        using var cts = new CancellationTokenSource();
        _cts = cts;
        _lastFile = null;
        _totalBytes = 0;
        _state = UiState.Working;
        _statusTitle.ForeColor = Theme.TextPrimary;
        _statusTitle.Text = "正在解析视频…";
        _statusDetail.ForeColor = Theme.TextMuted;
        _statusDetail.Text = "正在读取分享链接…";
        _percentLabel.Text = "";
        _progress.Indeterminate = false;
        _progress.Value = 0;
        UpdateButtons();
        _input.Focus();
        var token = cts.Token;

        try
        {
            var video = await _client.FetchVideoAsync(input, ReportStatus, token);
            var stream = video.StreamFor(quality);
            _totalBytes = stream.SizeBytes;
            OnUi(() =>
            {
                if (_state != UiState.Working) return;
                _statusTitle.Text = "正在下载视频…";
                _statusDetail.Text = $"{video.DisplayAuthor} · 目标 {stream.ResolutionText} · {Formatting.Mbps(stream.Bitrate)}";
                _progress.Indeterminate = false;
                _progress.Value = 0;
                _percentLabel.Text = "0%";
            });
            string path = await _client.DownloadAsync(video, quality, directory, ReportProgress, token);
            long size = 0;
            try { size = new FileInfo(path).Length; } catch { }
            var record = new RecentRecord
            {
                File = path,
                Title = video.DisplayTitle,
                Author = video.DisplayAuthor,
                AwemeId = video.AwemeID,
                Width = stream.Width,
                Height = stream.Height,
                Resolution = stream.ResolutionText,
                Codec = stream.Codec.ToUpperInvariant(),
                GearName = stream.GearName,
                SizeBytes = size,
                DownloadedAt = DateTimeOffset.Now.ToString("o", CultureInfo.InvariantCulture),
                Quality = quality.RawValue(),
            };
            _lastFile = path;
            _recent.Add(record);
            _state = UiState.Done;
            _cts = null;
            OnUi(() =>
            {
                _statusTitle.ForeColor = Theme.Accent;
                _statusTitle.Text = $"下载完成 · 实际分辨率 {stream.ResolutionText}";
                _percentLabel.Text = "100%";
                _statusDetail.ForeColor = Theme.TextMuted;
                _statusDetail.Text = $"{record.Author} · {stream.ResolutionText} · {Formatting.Mbps(stream.Bitrate)} · {Formatting.Bytes(size)} · {record.Codec}";
                _progress.Indeterminate = false;
                _progress.Value = 100;
                UpdateButtons();
                RefreshRecent();
            });
        }
        catch (OperationCanceledException)
        {
            _cts = null;
            if (_state == UiState.Working)
            {
                _state = UiState.Idle;
                _lastFile = null;
                OnUi(() =>
                {
                    _statusTitle.ForeColor = Theme.TextPrimary;
                    _statusTitle.Text = "已取消";
                    _percentLabel.Text = "";
                    _statusDetail.ForeColor = Theme.TextMuted;
                    _statusDetail.Text = "已取消下载，未完成的文件不会保留。";
                    _progress.Indeterminate = false;
                    _progress.Value = 0;
                    UpdateButtons();
                });
            }
        }
        catch (ShiYingException ex)
        {
            _cts = null;
            _lastFile = null;
            _state = UiState.Failed;
            OnUi(() => ApplyFailure(ex.Message));
        }
        catch (Exception ex)
        {
            _cts = null;
            _lastFile = null;
            _state = UiState.Failed;
            OnUi(() => ApplyFailure("下载失败：" + ex.Message));
        }
        finally
        {
            if (ReferenceEquals(_cts, cts)) _cts = null;
        }
    }

    private void ShowFailure(string message)
    {
        _state = UiState.Failed;
        _lastFile = null;
        ApplyFailure(message);
    }

    private void ApplyFailure(string message)
    {
        _statusTitle.ForeColor = Theme.Danger;
        _statusTitle.Text = "下载失败";
        _percentLabel.Text = "";
        _statusDetail.ForeColor = Theme.Danger;
        _statusDetail.Text = message;
        _progress.Indeterminate = false;
        _progress.Value = 0;
        UpdateButtons();
    }

    private void CancelDownload()
    {
        if (_state != UiState.Working) return;
        _statusDetail.Text = "正在取消…";
        try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
    }

    private void ClearRecent()
    {
        if (_state == UiState.Working) return;
        if (_recent.Items.Count == 0) return;
        var answer = MessageBox.Show(this, "确定清空全部下载记录吗？\n已下载的视频文件不会被删除。", "拾影", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) return;
        _recent.Clear();
        RefreshRecent();
    }

    private void RefreshRecent()
    {
        _recentList.SuspendLayout();
        var old = _recentList.Controls.Cast<Control>().ToList();
        _recentList.Controls.Clear();
        foreach (var control in old) control.Dispose();
        if (_recent.Items.Count == 0)
        {
            _recentList.Controls.Add(new Label
            {
                Text = "还没有下载记录\n下载完成的视频会显示在这里",
                Font = Theme.Font(9f),
                ForeColor = Theme.TextFaint,
                BackColor = Theme.Card,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Width = 252,
                Height = 80,
                Margin = new Padding(0, 150, 0, 0),
                UseMnemonic = false,
            });
        }
        else
        {
            foreach (var entry in _recent.Items) _recentList.Controls.Add(new RecentRow(entry, OpenRecent, RevealRecent));
        }
        _recentList.ResumeLayout();
    }

    private void OpenRecent(RecentRecord entry) => OpenFile(entry.File);

    private void RevealRecent(RecentRecord entry) => RevealInExplorer(entry.File);

    private void OpenFile(string path)
    {
        if (!File.Exists(path))
        {
            MessageBox.Show(this, "文件已不存在：\n" + path, "拾影", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法打开视频：\n" + ex.Message, "拾影", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RevealInExplorer(string path)
    {
        if (!File.Exists(path))
        {
            MessageBox.Show(this, "文件已不存在：\n" + path, "拾影", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法打开文件夹：\n" + ex.Message, "拾影", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_state == UiState.Working && e.CloseReason == CloseReason.UserClosing)
        {
            var answer = MessageBox.Show(this, "正在下载视频，确定取消并退出吗？", "拾影", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
        }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _client.Dispose();
        _tips.Dispose();
        base.OnFormClosed(e);
    }
}
