# 拾影 ShiYing

> 把喜欢的视频，干净地留在本地。

拾影是一款抖音、哔哩哔哩视频下载器，提供 **macOS（Apple Silicon 原生）** 与 **Windows（x64，WinForms；仍在 1.1.0）** 版本：把复制来的分享链接（或整段分享文案）粘进去，自动识别平台、解析作品，自选分辨率后一键保存为 `作者 - 标题.mp4`。

应用本身无第三方依赖、不需要 Python、ffmpeg 或浏览器，下载一切都在本机完成。

![拾影下载成功界面](docs/screenshot-success.jpg)

## 1.5.0 更新

- **哔哩哔哩视频解析**：支持 `bilibili.com/video/BV…`、`av` 号、`b23.tv` / `bili2233.cn` 短链和 `BV…` 号，链接里的 `?p=N` 可定位分 P；与抖音共用一个输入框。
- **界面重做**：宣纸 / 暗房双主题随系统浅色与深色切换；宋体字标、朱砂印章、留白和校对式进度条，下载面板带封面与时长角标（详见 [界面设计说明](docs/design-notes.md)）。
- **分支模型**：`main` 只接受经过审批的发布 PR；功能开发在 `feat/*` 分支完成，合入 `develop` 集成。
- 本版为 **macOS 更新**；Windows 版仍是 1.1.0（仅抖音、旧界面），下一次发布同步。

## 特性

- **两个平台，一个输入框**：支持抖音的 `v.douyin.com` 短链、`www.douyin.com/video/<id>`、`douyin.com/note/<id>`、作品 ID，以及哔哩哔哩的 `bilibili.com/video/BV…`、`av` 号、`b23.tv` / `bili2233.cn` 短链、`BV…` 号；整段分享文案直接粘也可以（`⌘⇧V` 一步完成读取剪贴板、解析与下载）。同时含两种链接时，按先出现的平台处理。
- **哔哩哔哩**：未登录的游客态即可解析并保存（playurl 的 durl 单文件 MP4，带音轨），最高 720p；支持用 `?p=N` 选择分 P。需要登录、大会员或付费的内容不在支持范围内。
- **自选保存分辨率**：默认「最佳画质」，也可在保存前选择 `4K（2160p）/ 2K（1440p）/ 1080p / 720p / 540p / 480p / 360p`。按竖屏/横屏的短边对齐档位（1080×1920 与 1920×1080 都算 1080p），取不高于所选档位的最高画质；作品没有更低档位时自动取最低可用档位，不会强行放大或转码。App 会记住上次选择，命令行用 `-r` 指定。
- **无水印源（抖音）**：直接请求抖音下发的无水印播放源，不做画质重编码、不做二次压缩，字节级保留原始视频与音轨。（作品本身自带的字幕、贴纸、作者后加的文字仍然保留，那是作品的一部分。）
- **看得见的进度**：解析中 / 下载中（百分比、已下载 MB / 总大小）/ 完成 / 失败四种状态，可取消、可重试。
- **不丢文件**：写入临时文件完成后原子移动；目标已存在时自动改名 `xxx (2).mp4`，绝不覆盖旧文件；取消或失败不会留下残缺文件。
- **保存位置可选**：默认桌面，可换成任意目录并记住选择；「在访达中显示」直达文件。
- **最近下载**：本地保留最近 8 条记录，可再次打开、定位或清除。
- **界面与 CLI 共用核心**：`ShiYingCore` 是一个可复用的 Swift Package，App 和命令行只是外壳；Windows 版以同名 C# 工程镜像同一套算法与测试向量（当前停在 1.1.0 的抖音版本）。
- **安装包即拖即用**：macOS 发行版是带定制背景与拖拽引导的 DMG，打开后把「拾影.app」拖进「应用程序」即可。

界面预览：

![拾影空闲界面](docs/screenshot-idle.jpg)

![拾影下载中界面](docs/screenshot-downloading.jpg)

## 安装与运行

当前 macOS 版本 **1.5.0**，只提供 **Apple Silicon（arm64）**，要求 macOS 13 及以上；Windows 版仍为 **1.1.0**（x64，Windows 10/11，自带 .NET 8 运行时，只支持抖音）。macOS 部分在本机 macOS 15.8.4（arm64）、Swift 6.1.2 下构建与验证。

### 下载预编译版本

macOS 请在 [GitHub Releases](https://github.com/Hxxx8873/shiying/releases/latest) 下载 1.5.0；Windows 1.1.0 请到 [v1.1.0 Release](https://github.com/Hxxx8873/shiying/releases/tag/v1.1.0)。

| 平台 | 资产 | 用法 |
|---|---|---|
| macOS | `ShiYing-1.5.0-macOS.dmg` | 双击打开，把「拾影.app」拖进右侧「Applications（应用程序）」文件夹，再从启动台或应用程序文件夹打开 |
| macOS | `ShiYing-1.5.0-macOS.dmg.sha256` | DMG 的 SHA-256 校验值 |
| Windows（1.1.0） | `ShiYing-1.1.0-windows-x64.zip` | 解压后运行根目录 `ShiYing.exe`（图形界面）；命令行版在 `cli\shiying.exe` |

![DMG 安装窗口](docs/dmg-window.png)

macOS 版为 ad-hoc 签名、未经 Apple 公证，从网络下载后首次打开若被 Gatekeeper 拦截，请右键「打开」，或执行：

```bash
xattr -dr com.apple.quarantine /Applications/拾影.app
```

Windows 版未做代码签名，SmartScreen 可能提示未知发布者，点「更多信息 → 仍要运行」即可。

### 直接使用本地构建产物

```bash
open build/拾影.app
```

`build/拾影.app` 采用 ad-hoc 签名，首次从网络下载或拷贝到其他机器后，如果被 Gatekeeper 拦截，可右键「打开」，或执行：

```bash
xattr -dr com.apple.quarantine build/拾影.app
```

### 从源码构建

只需要 Xcode 或 Command Line Tools（Swift 5.9+）：

```bash
swift build -c release            # 编译核心、CLI 与 App
./scripts/build-app.sh            # 组装并签名 build/拾影.app（含图标）
./scripts/make-dmg.sh             # 生成带背景与拖拽布局的 build/ShiYing-<版本>-macOS.dmg
open build/拾影.app
```

图标由 `./scripts/make-icon.sh` 生成（纯 AppKit 脚本，不需要设计素材）；DMG 的 660×420 安装窗口背景由 `scripts/make-dmg-bg.swift` 纯 AppKit 绘制（同时输出 `@2x` 视网膜版本），`scripts/make-dmg.sh` 负责组装、用访达摆放图标位置并压缩为 UDZO 镜像。

Windows 版构建与测试（需要 .NET 8 SDK，macOS/Linux 也能交叉编译）：

```powershell
dotnet run --project windows/ShiYing.Tests/ShiYing.Tests.csproj -c Release
dotnet publish windows/ShiYing.Windows/ShiYing.Windows.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o windows/publish
dotnet publish windows/ShiYing.Cli/ShiYing.Cli.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o windows/publish/cli
```

更多 Windows 细节见 [windows/README.md](windows/README.md)。

### 分支与发布流程

开发约定（也见 [CONTRIBUTING.md](CONTRIBUTING.md)）：

- `main`：只放已审批的发布版本（受分支保护）。日常开发不会直接提交到这里，只接受从 `develop` 开来的发布 PR；推送 `main` 会触发正式发布。
- `develop`：集成分支。功能、修复、文档都从 `develop` 切分支，经 PR 合回。
- `feat/<主题>`、`fix/<主题>`、`docs/<主题>`：短命工作分支，合回 `develop` 后删除。
- 热修复：从 `main` 切 `fix/<主题>`，需同时合回 `main` 与 `develop`。

CI（`.github/workflows/ci.yml`）在 PR 以及推送到 `main`、`develop` 时运行 `swift test` 与 `swift build -c release`。分支保护要求合并到 `main` / `develop` 的 PR 先通过 CI。

准备一次发布：

1. 在 `develop` 上把版本号改到一致：`Sources/ShiYingCore/ShiYingInfo.swift` 的 `version`、`App/Info.plist` 的 `CFBundleShortVersionString` 与 `CFBundleVersion`（递增）；
2. 开 `develop → main` 的 PR，**等维护者审批**；
3. 合入 `main` 后 `.github/workflows/release.yml` 自动运行：review（离线测试、release 构建、脚本语法检查）→ macOS 交叉编译 arm64 打包 DMG 并校验（App、版本号、`Applications` 链接、背景图、签名）→ 用 `GITHUB_TOKEN` 建 GitHub Release，上传 DMG 与 `.sha256`。版本号取自 `ShiYingInfo.swift`；同一版本号已存在 Release 时跳过，不覆盖已发布资产。

1.5.0 的发布线只构建 macOS：Windows 版仍停在 1.1.0，待同步后再恢复 Windows 打包。`windows/` 的代码与 C# 测试仍保留，可照常从源码构建。

### 命令行

同一个二进制文件同时提供图形界面与命令行：

```bash
BIN=.build/release/shiying

# 查看作品信息与所有候选画质
$BIN info "https://v.douyin.com/jxER-xM398Y/"
$BIN info "<整段分享文案>" --json
$BIN info "https://www.bilibili.com/video/BV1ZfSszkEgj" --json
$BIN info "https://b23.tv/xxxx" -r 720p       # 哔哩哔哩短链、分 P 链接（?p=2）同样支持

# 下载最高画质到指定目录（默认 ~/Desktop）
$BIN "<整段分享文案或链接>" --out ~/Downloads
$BIN download "<链接>" --json

# 自选分辨率保存（-r / --resolution，可选 best、2160p、1440p、1080p、720p、540p、480p、360p，也接受 4k/2k/纯数字）
$BIN "<链接>" -r 720p --out ~/Downloads
$BIN info "<链接>" -r 720p --json     # JSON 里 requestedQuality 与 selectedStream 给出实际落点

$BIN --help
```

`info` 会列出每个候选流的尺寸、码率、体积、编码、档位名与镜像数。下载进度写到 stderr，最终结果写到 stdout，方便脚本接入。

遇到风控或网络抖动会自动退避重试，最多 3 次。首次解析偶发需要重试属于正常现象，App 与 CLI 都会自动处理，实在失败会给出中文原因。

### 作为库引用

```swift
import ShiYingCore

let client = MediaClient()   // 自动识别抖音 / 哔哩哔哩
let video = try await client.fetchVideo(link: "https://www.bilibili.com/video/BV…")
let file = try await client.download(video: video, quality: .hd720, to: URL(fileURLWithPath: "~/Downloads")) { progress in
    print(progress) // 0...1
}
```

## 画质选择规则

抖音在作品详情里为同一个视频下发多份转码，拾影解析这些候选并按以下优先级排序（`bestStream` 即第一条）；哔哩哔哩通过 playurl 拿到的 durl 候选同样适用（游客态实际只有 720P / 360P 等低档位）：

1. 分辨率（宽 × 高像素数）高者优先；
2. 同分辨率时，H.264 优先于 H.265/HEVC；
3. 码率高者优先；
4. 体积大者优先。

**用户自选分辨率**（v1.1.0 起）在此基础上按档位筛选：

- 档位以视频的**短边**对齐：`2160p / 1440p / 1080p / 720p / 540p / 480p / 360p`。竖屏 1080×1920 与横屏 1920×1080 都算 1080p，竖屏 2160×3840 是 2160p（4K）。
- 「最佳画质」直接取排序后的第一条。
- 选了具体档位时，取排序中第一条短边**不高于**目标档位的流——例如作品有 4K、1080p、720p，选 1440p 会得到 1080p。
- 若作品所有流都大于目标（例如只有 1080p 和 720p 却选了 360p），取最低可用档位（720p）。
- 只做流选择，不重编码、不裁剪、不放大。

以验证用作品（12 个候选流，最高为 `1080×1920 · 2.10 Mbps · H.264 · 45.8 MB`）为例：`best`/`1080p` 选到 `normal_1080_0`，`720p` 选到 `normal_720_0`（`720×1280 · H.264 · 约 33.99 MB`），`360p` 因没有更低档位回退到 `normal_720_0`。CLI 与 App 走同一份 `ShiYingCore` 逻辑，Windows 版镜像同一实现与测试向量。

> 只下载视频本身，不下载背景音乐、封面或歌词。

## 工作原理

**抖音**

1. **抽取链接**：从任意文本中找出抖音链接 / 作品 ID，并校验域名，避免把非抖音地址发给解析接口。
2. **短链解析**：请求 `v.douyin.com` 短链的跳转地址，拿到作品 ID。
3. **获取作品详情**：向抖音 Web 端详情接口发起请求。请求需要一组当次生成的校验参数：`a_bogus`（自研实现）与 `X-Bogus` 等基础参数，再叠加会话预热得到的 `UIFID_TEMP` 与 `x-secsdk-web-signature` 签名（由 `uifid`、时间戳、固定盐值与参数串计算 MD5 得到）。拾影用纯 Swift 实现了 SM3、a_bogus 与这组签名，并把已知签名向量写成离线测试，签名算法变更可以第一时间发现。
4. **解析并选择视频流**：读取 `video.play_addr` 等字段，过滤非法地址后按上面的规则排序；若作品是图文（`images`）或纯音频，会明确提示不是视频。
5. **流式下载**：`URLSession` 下载任务带进度回调与取消，必要时自动依次尝试该流的多个镜像地址；下载完成后原子落盘。

**哔哩哔哩**

1. **抽取引用**：从链接 / 分享文案里取出 BV 号、`av` 号或短链；带 `?p=N` 时记录分 P。
2. **短链解析**：跟随 `b23.tv` / `bili2233.cn` 的跳转拿到 BV 号。
3. **游客会话**：向 `/x/frontend/finger/spi` 取 `buvid3` / `buvid4` 并带上 Cookie；否则 view 和 playurl 会被 412 风控拦截。
4. **获取详情**：`api.bilibili.com/x/web-interface/view` 给出标题、UP 主、封面与分 P 列表；按 `?p=` 选中对应的 `cid`，标题带上「P2 分 P 名」。
5. **取流**：`/x/player/playurl`（`fnval=1`，durl 单文件 MP4，带音轨）返回当前游客态可用的档位（最高 720P）；多段视频给出明确提示，不会拼出坏文件。
6. **下载**：带哔哩哔哩 Referer 的 `URLSession` 下载，同样支持进度、取消、镜像重试与原子落盘。

整个过程不依赖任何第三方服务或代理节点：链接只发往抖音或哔哩哔哩自己的域名。

## 隐私与版权

- 无统计、无遥测、无账号登录；解析与下载都在本机完成，不会把你粘贴的链接或下载记录上传到任何服务器。
- 下载记录与保存目录只写在本机 `UserDefaults`（`com.gaohaoxiang.shiying`）。
- 拾影只移除平台下载源自带的水印，不修改作品内容；请尊重创作者权益，只保存你有权保存的视频（例如自己的作品、已获授权的内容或法律允许的范围）。使用本工具产生的一切后果由使用者承担。

## 仓库结构

```text
拾影/
├── Package.swift                  Swift Package：ShiYingCore + shiying + ShiYingApp
├── Sources/
│   ├── ShiYingCore/               核心库（可被其他项目复用）
│   │   ├── DouyinLink.swift       抖音链接/文案抽取与域名校验
│   │   ├── DouyinClient.swift     抖音请求、重试、镜像回退、下载
│   │   ├── BilibiliLink.swift     哔哩哔哩链接抽取（BV / av / 短链 / 分 P）
│   │   ├── BilibiliVideoParser.swift  view / playurl JSON 解析
│   │   ├── BilibiliClient.swift   哔哩哔哩游客会话、取流与下载
│   │   ├── VideoSource.swift      平台枚举（抖音 / 哔哩哔哩）
│   │   ├── MediaClient.swift      自动识别平台并分派给对应客户端
│   │   ├── VideoItem.swift        统一的视频与视频流模型、候选流排序、按分辨率取流
│   │   ├── VideoQuality.swift     保存分辨率档位（标题、短边目标、CLI 参数解析）
│   │   ├── ABogus.swift           a_bogus 生成
│   │   ├── SM3.swift              SM3 摘要
│   │   ├── SecSdkWebSign.swift    x-secsdk-web-signature 与 UIFID 处理
│   │   ├── VideoDownloader.swift  URLSession 下载代理
│   │   ├── FileNaming.swift       文件名清洗、截断、同名去重
│   │   ├── Formatting.swift       时长、体积等展示格式
│   │   ├── ShiYingError.swift     中文错误文案
│   │   └── ShiYingInfo.swift      名称与版本
│   └── shiying/                   命令行入口（shiying、shiying info）
├── App/
│   ├── Sources/                   SwiftUI 应用（主题、组件、状态、页面）
│   ├── Resources/AppIcon.icns     应用图标
│   └── Info.plist                 App 包信息
├── Tests/ShiYingCoreTests/        Swift Testing 离线测试（抖音 + 哔哩哔哩）
├── windows/                       Windows 版：Core / Cli / Windows(WinForms) / Tests
├── scripts/                       图标生成、App 打包、DMG 背景绘制与 DMG 打包脚本
├── docs/                          README 截图、界面设计说明与 DMG 安装窗口预览
├── CONTRIBUTING.md                分支模型与提交约定
└── .github/workflows/
    ├── ci.yml                     CI：测试与构建
    └── release.yml                审查通过后自动打包并发布 GitHub Release
```

## 开发与测试

```bash
swift test                         # 47 个离线测试，不访问网络
swift build -c release --product shiying
./scripts/build-app.sh
./scripts/make-dmg.sh              # 可选：生成 DMG

dotnet run --project windows/ShiYing.Tests/ShiYing.Tests.csproj -c Release   # Windows 版离线测试
```

测试覆盖：SM3 / a_bogus / x-secsdk 签名已知向量、抖音链接抽取与去重、哔哩哔哩链接抽取（BV / av / 短链 / 分 P）、view / playurl JSON 解析（含分 P、错误码、多段检测）、作品文件命名与截断、候选流排序、图文作品拒绝、多版本详情 JSON 解析、各分辨率档位取流（竖屏/横屏、缺档回退、全部高于目标）与参数解析等。需要真实网络的验证可运行 `info` / `download`（会实际访问对应平台）。

## 已知限制与说明

- 解析依赖平台的 Web 端接口与签名参数（抖音 `a_bogus` / `x-secsdk-web-signature`，哔哩哔哩游客 `buvid` cookie），属于非公开接口；平台调整接口或风控策略时可能导致解析失败，需要更新对应客户端。
- 哔哩哔哩目前是**游客态**：最高 720p，不支持需要登录 / 大会员 / 付费的内容，也不支持番剧、课程、直播和字幕。多 P 视频默认第 1 P，可用链接里的 `?p=N` 指定；由多个 durl 分段组成的视频暂不支持保存。
- macOS 只支持 Apple Silicon，仅验证了 macOS 15.8.4；Intel 与旧系统未适配。
- Windows 版的核心、命令行与完整解析/下载流程已在本机以 .NET 8 实测；WinForms 界面在本机完成编译与发布产物检查，但尚未在真实 Windows 桌面上人工目视检查。
- Windows 版仍为 1.1.0（仅抖音、旧界面），未同步本版的哔哩哔哩支持与新界面。
- 每次只下载一个作品，暂不支持批量、播放列表、合集、直播回放、图集或纯音乐。
- macOS 构建为 ad-hoc 签名，未做 Apple 公证；Windows 构建未签名。
- 界面为中文，随系统在宣纸（浅色）/ 暗房（深色）主题之间切换。

## 致谢

- 以及所有让抖音无水印解析变得可行的开源研究。

## 许可证

[GNU General Public License v3.0（GPLv3）](LICENSE) © 2026 拾影 contributors

本项目是自由软件：你可以按自由软件基金会发布的 GNU GPL v3.0 条款自由使用、修改与再分发；再分发衍生作品时须同样以 GPLv3 开源，并保留版权与许可声明。许可文本来自 [GNU 官方](https://www.gnu.org/licenses/gpl-3.0.txt)。
