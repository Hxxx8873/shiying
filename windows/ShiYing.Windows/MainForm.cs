using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ShiYing.Core;

namespace ShiYing.Windows;

internal sealed class MainForm : Form
{
    private enum UiState { Idle, Working, Done, Failed }

    private const int SheetWidth = 940;

    private readonly MediaClient _client = new();
    private readonly AppSettings _settings;
    private readonly RecentStore _recent;
    private readonly ToolTip _tips = new();

    private readonly Panel _scroll;
    private readonly Panel _content;
    private readonly InputSheet _input;
    private readonly Panel _phaseHost;
    private readonly FooterBar _footer;

    private readonly SealMark _seal;
    private readonly Label _wordmark;
    private readonly Label _subtitle;
    private readonly ActionButton _aboutButton;
    private readonly IconButton _folderButton;

    private UiState _state = UiState.Idle;
    private VideoQuality _quality;
    private CancellationTokenSource? _cts;
    private string _lastSubmitted = "";
    private string? _lastFile;
    private ResolvingPanelView? _resolvingView;
    private DownloadingPanelView? _downloadingView;

    public MainForm()
    {
        _settings = SettingsStore.Load();
        _recent = RecentStore.Load();
        _quality = ParseQuality(_settings.Quality);

        Text = "拾影";
        Font = Theme.Font(9.5f);
        BackColor = Theme.Canvas;
        ForeColor = Theme.Ink;
        ClientSize = new Size(1000, 660);
        MinimumSize = new Size(1000, 660);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        KeyPreview = true;
        DoubleBuffered = true;

        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        // —— 头：印章、字标、关于、保存目录 ——
        _seal = new SealMark(30) { Location = new Point(96, 39) };
        _wordmark = MakeLabel("拾影", Theme.Serif(16f, true), Theme.Ink);
        _subtitle = MakeLabel("抖音、哔哩哔哩视频解析", Theme.Font(7.5f), Theme.InkTertiary);

        int titleH = _wordmark.PreferredSize.Height;
        int subH = _subtitle.PreferredSize.Height;
        int blockTop = 55 - (titleH + subH) / 2;
        _wordmark.Location = new Point(136, blockTop);
        _subtitle.Location = new Point(138, blockTop + titleH - 2);

        _aboutButton = new ActionButton("关于", ButtonKind.Text) { Surface = Theme.Canvas };
        _folderButton = new IconButton(Icons.Folder, "打开保存文件夹") { Surface = Theme.Canvas };
        _aboutButton.Location = new Point(1000 - 26 - 28 - 10 - _aboutButton.Width, 55 - _aboutButton.Height / 2);
        _folderButton.Location = new Point(1000 - 26 - 28, 55 - 14);
        _aboutButton.Click += (_, _) => ShowAbout();
        _folderButton.Click += (_, _) => OpenDestinationFolder();
        _tips.SetToolTip(_folderButton, "打开保存文件夹");

        // —— 中部滚动区：输入条 + 阶段面板 ——
        _scroll = new Panel
        {
            Location = new Point(0, 96),
            Size = new Size(1000, 536),
            AutoScroll = true,
            BackColor = Theme.Canvas,
        };
        _content = new Panel
        {
            Location = new Point(0, 0),
            Size = new Size(1000, 10),
            BackColor = Theme.Canvas,
        };
        _input = new InputSheet { Location = new Point(30, 6), Width = SheetWidth };
        _phaseHost = new Panel { Location = new Point(30, 132), Size = new Size(SheetWidth, 10), BackColor = Theme.Canvas };
        _content.Controls.Add(_input);
        _content.Controls.Add(_phaseHost);
        _scroll.Controls.Add(_content);
        _scroll.ClientSizeChanged += (_, _) => OnScrollClientSizeChanged();

        _input.SubmitRequested += (_, _) => _ = StartDownloadAsync();
        _input.PasteRequested += (_, _) => PasteFromClipboard();
        _input.DestinationRequested += (_, _) => ChooseDirectory();
        _input.QualityRequested += (_, _) => ShowQualityMenu();
        _input.HeightChanged += (_, _) => RelayoutContent();

        _footer = new FooterBar { Location = new Point(0, 632), Size = new Size(1000, 28) };

        Controls.Add(_scroll);
        Controls.Add(_footer);
        Controls.Add(_seal);
        Controls.Add(_wordmark);
        Controls.Add(_subtitle);
        Controls.Add(_aboutButton);
        Controls.Add(_folderButton);

        _input.SetDestination(DisplayFolderName(EffectiveDirectory()), AbbreviatePath(EffectiveDirectory()));
        _input.SetQuality(_quality.Title());

        ShowIdle();
        RelayoutContent();

        Shown += (_, _) => _input.FocusInput();
    }

    private static Label MakeLabel(string text, Font font, Color color) => new()
    {
        Text = text,
        Font = font,
        ForeColor = color,
        BackColor = Theme.Canvas,
        AutoSize = true,
        UseMnemonic = false,
    };

    private static VideoQuality ParseQuality(string? raw) =>
        VideoQualities.TryParse(raw, out VideoQuality quality) ? quality : VideoQuality.Best;

    // ———————————————————————————— 布局 ————————————————————————————

    private void OnScrollClientSizeChanged()
    {
        if (_scroll.ClientSize.Width < 300) return;
        if (_content.Width == _scroll.ClientSize.Width) return;
        _content.Width = _scroll.ClientSize.Width;
        RelayoutContent();
    }

    private void RelayoutContent()
    {
        if (_content is null || _input is null || _phaseHost is null) return;

        int width = _content.Width;
        int left = Math.Max(30, (width - SheetWidth) / 2);
        int inputHeight = _input.PreferredHeight;

        _input.SetBounds(left, 6, SheetWidth, inputHeight);
        int y = 6 + inputHeight + 24;
        _phaseHost.SetBounds(left, y, SheetWidth, _phaseHost.Height);
        y += _phaseHost.Height + 30;
        _content.Height = y;
        _scroll.AutoScrollMinSize = new Size(0, y);
    }

    private void ShowPhase(Control view)
    {
        _resolvingView = null;
        _downloadingView = null;

        Control[] old = _phaseHost.Controls.Cast<Control>().ToArray();
        _phaseHost.Controls.Clear();
        view.Location = new Point(0, 0);
        view.Width = SheetWidth;
        _phaseHost.Controls.Add(view);
        _phaseHost.Height = view.Height;
        foreach (Control control in old) control.Dispose();
        RelayoutContent();
    }

    private void ShowIdle()
    {
        var view = new RecentPanelView(
            _recent.Items,
            ClearRecent,
            record => OpenFile(record.File),
            record => RevealInExplorer(record.File));
        ShowPhase(view);
    }

    private void ResetToIdle(bool clearInput)
    {
        _state = UiState.Idle;
        _lastFile = null;
        _input.SetBusy(false);
        if (clearInput) _input.InputText = "";
        ShowIdle();
        _input.FocusInput();
    }

    // ———————————————————————————— 设置 ————————————————————————————

    private string EffectiveDirectory()
    {
        string dir = _settings.SaveDirectory;
        if (string.IsNullOrWhiteSpace(dir)) dir = AppPaths.DefaultSaveDirectory();
        return dir;
    }

    private static string DisplayFolderName(string path)
    {
        string trimmed = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string name = Path.GetFileName(trimmed);
        return string.IsNullOrEmpty(name) ? trimmed : name;
    }

    private static string AbbreviatePath(string path)
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(home) && path.Length >= home.Length &&
            path.StartsWith(home, StringComparison.OrdinalIgnoreCase))
            return "~" + path.Substring(home.Length);
        return path;
    }

    private void RefreshDestination()
    {
        _input.SetDestination(DisplayFolderName(EffectiveDirectory()), AbbreviatePath(EffectiveDirectory()));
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
        RefreshDestination();
        _input.FocusInput();
    }

    private void ApplyQuality(VideoQuality quality)
    {
        _quality = quality;
        _settings.Quality = quality.RawValue();
        SettingsStore.Save(_settings);
        _input.SetQuality(quality.Title());
    }

    private void ShowQualityMenu()
    {
        if (_state == UiState.Working) return;
        Rectangle anchor = _input.QualityScreenBounds;
        if (anchor.Width <= 0) return;

        var popup = new QualityPopup(_quality) { StartPosition = FormStartPosition.Manual };
        popup.Location = new Point(
            Math.Max(8, anchor.Right - popup.Width),
            Math.Min(anchor.Bottom + 6, Screen.FromControl(this).WorkingArea.Bottom - popup.Height - 8));
        popup.QualityChosen += ApplyQuality;
        popup.Show(this);
    }

    private void ShowAbout()
    {
        using var about = new AboutForm();
        about.ShowDialog(this);
    }

    // ———————————————————————————— 剪贴板 / 文件 ————————————————————————————

    private bool PasteFromClipboard()
    {
        try
        {
            if (!Clipboard.ContainsText()) return false;
            _input.InputText = Clipboard.GetText();
            _input.FocusInput();
            return true;
        }
        catch (ExternalException ex)
        {
            MessageBox.Show(this, "读取剪贴板失败，请用 Ctrl+V 手动粘贴。\n" + ex.Message, "拾影",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private void OpenDestinationFolder()
    {
        string directory = EffectiveDirectory();
        try
        {
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + directory + "\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法打开文件夹：\n" + ex.Message, "拾影",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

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

    private void ClearRecent()
    {
        if (_state == UiState.Working) return;
        if (_recent.Items.Count == 0) return;
        _recent.Clear();
        ShowIdle();
    }

    // ———————————————————————————— 下载流程 ————————————————————————————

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

    private async Task StartDownloadAsync()
    {
        if (_state == UiState.Working) return;

        string text = _input.InputText.Trim();
        if (text.Length == 0)
        {
            _input.SetError("先粘贴抖音或哔哩哔哩的分享链接或文案");
            _input.FocusInput();
            return;
        }
        if (VideoSources.Detect(text) is null)
        {
            _input.SetError("没有识别到链接。支持抖音分享文案、v.douyin.com 短链，以及 bilibili.com/video/BV… 或 b23.tv 短链");
            _input.FocusInput();
            return;
        }
        _input.SetError(null);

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

        _lastSubmitted = text;
        _lastFile = null;
        _state = UiState.Working;
        _input.SetBusy(true);

        using var cts = new CancellationTokenSource();
        _cts = cts;
        CancellationToken token = cts.Token;

        var resolving = new ResolvingPanelView("正在读取分享链接…");
        ShowPhase(resolving);
        _resolvingView = resolving;

        try
        {
            DouyinVideo video = await _client.FetchVideoAsync(text, message =>
            {
                OnUi(() => _resolvingView?.SetMessage(message));
            }, token);

            VideoStream stream = video.StreamFor(_quality);

            var downloading = new DownloadingPanelView(video, stream);
            downloading.CancelRequested += (_, _) => CancelDownload();
            ShowPhase(downloading);
            _downloadingView = downloading;

            string path = await _client.DownloadAsync(video, _quality, directory, fraction =>
            {
                OnUi(() => _downloadingView?.SetProgress(fraction));
            }, token);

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
                Quality = _quality.RawValue(),
                CoverURL = video.CoverURL ?? "",
                DurationText = video.DurationText,
            };

            _recent.Add(record);
            _lastFile = path;
            _state = UiState.Done;
            _cts = null;

            var success = new SuccessPanelView(record);
            success.RevealRequested += (_, _) => RevealInExplorer(record.File);
            success.OpenRequested += (_, _) => OpenFile(record.File);
            success.NextRequested += (_, _) => ResetToIdle(clearInput: true);
            _input.SetBusy(false);
            ShowPhase(success);
        }
        catch (OperationCanceledException)
        {
            if (ReferenceEquals(_cts, cts)) _cts = null;
            if (_state == UiState.Working) ResetToIdle(clearInput: false);
        }
        catch (ShiYingException ex)
        {
            if (_state == UiState.Working) ShowFailure(ex.Message);
        }
        catch (Exception ex)
        {
            if (_state == UiState.Working) ShowFailure("下载失败：" + ex.Message);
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
        _cts = null;
        _input.SetBusy(false);

        var view = new FailurePanelView(message);
        view.RetryRequested += (_, _) => _ = StartDownloadAsync();
        view.ChangeRequested += (_, _) => ResetToIdle(clearInput: true);
        ShowPhase(view);
    }

    private void CancelDownload()
    {
        if (_state != UiState.Working) return;
        try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Shift | Keys.V))
        {
            if (_state != UiState.Working && PasteFromClipboard()) _ = StartDownloadAsync();
            return true;
        }
        if (keyData == (Keys.Control | Keys.Enter))
        {
            if (_state != UiState.Working) _ = StartDownloadAsync();
            return true;
        }
        if (keyData == Keys.Escape && _state == UiState.Working)
        {
            CancelDownload();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_state == UiState.Working && e.CloseReason == CloseReason.UserClosing)
        {
            var answer = MessageBox.Show(this, "正在下载视频，确定取消并退出吗？", "拾影", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            CancelDownload();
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
