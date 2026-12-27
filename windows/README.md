# 拾影 · Windows 版（1.5.0）

抖音、哔哩哔哩视频下载器的 Windows 版本：WinForms 桌面界面 + 命令行 + 共享核心库。只依赖 .NET 8 BCL，无第三方 NuGet 包。

## 目录结构

| 目录 | 说明 |
|---|---|
| `ShiYing.Core/` | `net8.0` 类库：抖音签名与解析、哔哩哔哩游客会话与 playurl 解析、链接抽取、流过滤排序、分辨率选择、下载、文件命名与格式化 |
| `ShiYing.Cli/` | `net8.0` 控制台程序，输出 `shiying.exe`，进度写 stderr，`--json` 写 stdout |
| `ShiYing.Windows/` | `net8.0-windows` WinForms 桌面程序（`UseWindowsForms=true`、`EnableWindowsTargeting=true`），输出 `ShiYing.exe` |
| `ShiYing.Tests/` | `net8.0` 离线断言测试（223 项：已知向量、链接与命名、抖音 / 哔哩哔哩解析、分辨率选择） |

## 构建与测试

需要 .NET 8 SDK（任意平台；macOS/Linux 可直接交叉编译 WinForms）。

```bash
dotnet build windows/ShiYing.Core -c Release
dotnet build windows/ShiYing.Cli -c Release
dotnet build windows/ShiYing.Windows -c Release
dotnet run --project windows/ShiYing.Tests -c Release
```

## 发布（Windows 单文件、自包含、win-x64）

```bash
dotnet publish windows/ShiYing.Windows -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false \
  -o windows/publish

dotnet publish windows/ShiYing.Cli -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false \
  -o windows/publish/cli
```

不要开启 `PublishTrimmed`（WinForms 与裁剪不兼容）。GUI（`ShiYing.exe`）与 CLI（`shiying.exe`）文件名仅大小写不同，Windows 文件系统不区分大小写，所以放在 `publish/` 和 `publish/cli/` 两个目录。Windows 10/11 x64 无需安装 .NET 运行时。CI 的 `release.yml` 会用同样的命令打包 `ShiYing-<版本>-windows-x64.zip`。

## 命令行用法

```
shiying [download] <链接或整段分享文案> [-o|--out <目录>] [-r|--resolution <档位>] [--json]
shiying info <链接或整段分享文案> [--resolution <档位>] [--json]
shiying --version | --help
```

- 支持抖音分享文案、`v.douyin.com` 短链、`www.douyin.com/video/<id>`，以及哔哩哔哩的 `bilibili.com/video/BV…`、`av` 号、`b23.tv` / `bili2233.cn` 短链、`BV…` 号；哔哩哔哩链接里的 `?p=N` 可定位分 P。
- 档位：`best`（默认）、`2160p`、`1440p`、`1080p`、`720p`、`540p`、`480p`、`360p`，也接受纯数字（如 `1080`、`720`）以及 `4k`、`2k`。
- 下载默认存到桌面，文件名 `作者 - 标题.mp4`（自动清理非法字符、180 字节截断、同名追加 ` (2)`）。
- 下载进度输出到 stderr；`--json` 时 stdout 只输出一条 JSON，下载完成字段含 `file`、`width`、`height`、`resolution`、`requestedQuality`、`gearName`、`sizeBytes` 等。
- 退出码：0 成功，1 失败，2 参数错误，130 已取消。

## 分辨率选择语义

`VideoQuality`：`Best、2160p、1440p、1080p、720p、540p、480p、360p`。`VideoStream.LongSide = max(width, height)`、`ShortSide = min(width, height)`。`DouyinVideo.StreamFor(quality)`：`Best` 取排序后的第一条；其余档位取第一条 `ShortSide ≤ 目标` 的流，若全部大于目标则取最后一条（最小可用档位）。GUI 下拉框与 CLI `-r` 共用该逻辑。哔哩哔哩游客态通常最高 720p。

## 界面

- 两套主题（宣纸 / 暗房）随 Windows 的「应用使用浅色模式」设置切换；宋体字标与朱砂「影」印章，等宽小字副信息。
- 一个输入框同时接受抖音与哔哩哔哩的分享文案 / 链接：粘贴、`Ctrl+Shift+V` 直接粘贴并下载、`Ctrl+Enter` 开始。
- 状态：读取中 → 下载中（封面、时长、百分比、已下载 / 总大小、取消）→ 存好了（文件名、大小、分辨率、已存印章；「在文件夹中显示」「打开视频」「继续下载下一个」）→ 没存下来（重试 / 换个链接）。
- 保存目录选择（默认桌面）、画质弹出菜单（最佳画质 / 4K 2160p / 2K 1440p / 1080p / 720p / 540p / 480p / 360p），并记住选择。
- 最近下载 8 条（序号 01–08），可打开、在文件夹中显示、清空记录。
- 窗口 1000×660，固定大小；标题栏「拾影」，关于对话框显示 1.5.0 版本、开发者 Hxxx 与 GPLv3。

## 设置与记录

- `%APPDATA%\ShiYing\settings.json`：保存目录、分辨率档位。
- `%APPDATA%\ShiYing\recent.json`：最近 8 条下载记录。

## 网络说明

`HttpClient` 手动处理重定向（最多 5 跳）并逐跳吸收 `Set-Cookie`。抖音流程为 ttwid 注册 → 首页预热 → feed 预热取 `UIFID_TEMP` → secsdk 签名请求详情 → 403 时换干净会话重试 3 次。哔哩哔哩流程为 `/x/frontend/finger/spi` 取 `buvid3` / `buvid4` cookie → `/x/web-interface/view` → `/x/player/playurl`（`fnval=1`，durl 单文件 MP4）→ 带 Referer 下载。下载支持镜像回退、临时文件原子落盘、≥2048 字节校验。secsdk 百分号编码仅保留 `A-Za-z0-9*-._~`，其余按 UTF-8 字节编码为大写 `%XX`。

## 说明

Windows 版的离线测试与命令行已在真实网络上验证；WinForms 界面完成编译与发布产物检查，尚未在真实 Windows 桌面上人工目视检查。
