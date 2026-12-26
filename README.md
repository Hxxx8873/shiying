# 拾影 ShiYing

> 把喜欢的视频，干净地留在本地。

拾影是一款 **Apple Silicon 原生**的抖音视频下载器：把复制来的抖音分享链接（或整段分享文案）粘进去，自动解析作品、挑选最高画质，一键保存为 `作者 - 标题.mp4`。

它来自拾音 1.0 / 2.0 的工程积累——拾音解决的是「抖音原声」，拾影解决的是「抖音视频」。应用本身无第三方依赖、不需要 Python、ffmpeg 或浏览器，下载一切都在本机完成。

![拾影下载成功界面](docs/screenshot-success.jpg)

## 特性

- **粘贴即下**：支持 `v.douyin.com` 短链、`www.douyin.com/video/<id>`、`douyin.com/note/<id>` 以及作品 ID；整段分享文案直接粘也可以（`⌘⇧V` 一步完成读取剪贴板、解析与下载）。
- **自动挑最高画质**：读取作品全部候选视频流，按「分辨率 → 编码偏好（同分辨率优先 H.264，兼容性更好）→ 码率 → 文件大小」挑选，默认拿到 1080p 无水印原片。
- **无水印源**：直接请求抖音下发的无水印播放源，不做画质重编码、不做二次压缩，字节级保留原始视频与音轨。（作品本身自带的字幕、贴纸、作者后加的文字仍然保留，那是作品的一部分。）
- **看得见的进度**：解析中 / 下载中（百分比、已下载 MB / 总大小）/ 完成 / 失败四种状态，可取消、可重试。
- **不丢文件**：写入临时文件完成后原子移动；目标已存在时自动改名 `xxx (2).mp4`，绝不覆盖旧文件；取消或失败不会留下残缺文件。
- **保存位置可选**：默认桌面，可换成任意目录并记住选择；「在访达中显示」直达文件。
- **最近下载**：本地保留最近 8 条记录，可再次打开、定位或清除。
- **界面与 CLI 共用核心**：`ShiYingCore` 是一个可复用的 Swift Package，App 和命令行只是外壳。

界面预览：

![拾影空闲界面](docs/screenshot-idle.jpg)

![拾影下载中界面](docs/screenshot-downloading.jpg)

## 安装与运行

目前只提供 **Apple Silicon（arm64）** 版本，要求 macOS 13 及以上；本仓库在 macOS 15.8.4（arm64）、Swift 6.1.2 命令行工具链下构建与验证。

### 下载预编译版本

在 [GitHub Releases](https://github.com/Hxxx8873/shiying/releases/latest) 下载 `ShiYing-1.0.0-arm64.zip`，解压得到 `拾影.app`，拖入「应用程序」即可。下载的 App 采用 ad-hoc 签名、未经 Apple 公证，首次打开若被 Gatekeeper 拦截，请右键「打开」，或执行：

```bash
xattr -dr com.apple.quarantine /Applications/拾影.app
```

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
open build/拾影.app
```

图标由 `./scripts/make-icon.sh` 生成（纯 AppKit 脚本，不需要设计素材）。

### 命令行

同一个二进制文件同时提供图形界面与命令行：

```bash
BIN=.build/release/shiying

# 查看作品信息与所有候选画质
$BIN info "https://v.douyin.com/jxER-xM398Y/"
$BIN info "<整段分享文案>" --json

# 下载最高画质到指定目录（默认 ~/Desktop）
$BIN "<整段分享文案或链接>" --out ~/Downloads
$BIN download "<链接>" --json

$BIN --help
```

`info` 会列出每个候选流的尺寸、码率、体积、编码、档位名与镜像数。下载进度写到 stderr，最终结果写到 stdout，方便脚本接入。

遇到抖音风控或网络抖动会自动退避重试，最多 3 次。首次解析偶发需要重试属于正常现象，App 与 CLI 都会自动处理，实在失败会给出中文原因。

### 作为库引用

```swift
import ShiYingCore

let client = DouyinClient()
let video = try await client.fetchVideo(link: "https://v.douyin.com/xxxx/")
let file = try await client.download(video: video, to: URL(fileURLWithPath: "~/.Public")) { progress in
    print(progress) // 0...1
}
```

## 画质选择规则

抖音在作品详情里为同一个视频下发多份转码，拾影解析这些候选并排序，默认取第一个：

1. 分辨率（宽 × 高像素数）高者优先；
2. 同分辨率时，H.264 优先于 H.265/HEVC；
3. 码率高者优先；
4. 体积大者优先。

以验证用作品为例，候选流 12 个，最高为 `1080×1920 · 2.10 Mbps · H.264 · 45.8 MB`，最终选择该流，下载文件的 MD5 与服务端下发内容一致。

> 只下载视频本身，不下载背景音乐、封面或歌词。

## 工作原理

1. **抽取链接**：从任意文本中找出抖音链接 / 作品 ID，并校验域名，避免把非抖音地址发给解析接口。
2. **短链解析**：请求 `v.douyin.com` 短链的跳转地址，拿到作品 ID。
3. **获取作品详情**：向抖音 Web 端详情接口发起请求。请求需要一组当次生成的校验参数：`a_bogus`（自研实现）与 `X-Bogus` 等基础参数，再叠加会话预热得到的 `UIFID_TEMP` 与 `x-secsdk-web-signature` 签名（由 `uifid`、时间戳、固定盐值与参数串计算 MD5 得到）。拾影用纯 Swift 实现了 SM3、a_bogus 与这组签名，并把已知签名向量写成离线测试，签名算法变更可以第一时间发现。
4. **解析并选择视频流**：读取 `video.play_addr` 等字段，过滤非法地址后按上面的规则排序；若作品是图文（`images`）或纯音频，会明确提示不是视频。
5. **流式下载**：`URLSession` 下载任务带进度回调与取消，必要时自动依次尝试该流的多个镜像地址；下载完成后原子落盘。

整个过程不依赖任何第三方服务或代理节点，链接只发往抖音自己的域名。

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
│   │   ├── DouyinLink.swift       链接/文案抽取与域名校验
│   │   ├── DouyinClient.swift     请求、重试、镜像回退、下载
│   │   ├── DouyinVideo.swift      作品与视频流模型、候选流排序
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
├── Tests/ShiYingCoreTests/        Swift Testing 离线测试
├── scripts/                       图标生成、App 打包脚本
├── docs/                          README 截图
└── .github/workflows/ci.yml       持续集成
```

## 开发与测试

```bash
swift test                         # 23 个离线测试，不访问网络
swift build -c release --product shiying
./scripts/build-app.sh
```

测试覆盖：SM3 / a_bogus / x-secsdk 签名已知向量、链接抽取与去重、作品文件命名与截断、候选流排序、图文作品拒绝、多版本详情 JSON 解析等。需要真实网络的验证可运行 `info` / `download`（会实际访问抖音）。

## 已知限制与说明

- 解析依赖抖音 Web 端接口与签名参数，属于非公开接口；抖音若调整接口、参数或风控策略，可能导致解析失败，需要更新 `DouyinClient` 与签名实现。
- 只支持 Apple Silicon，仅验证了 macOS 15.8.4；Intel 与旧系统未适配。
- 每次只下载一个作品，暂不支持批量、播放列表、合集、直播回放、图集或纯音乐。
- 当前构建为 ad-hoc 签名，未做 Apple 公证；分发前请自行配置开发者签名与公证。
- 页面为中文，仅深色主题。

## Roadmap

- [ ] 批量粘贴多个链接与并发下载队列
- [ ] 可选仅下载音频（复用拾音经验，导出 mp3）
- [ ] 中英双语界面、浅色主题
- [ ] 开发者签名、公证与 DMG 发布
- [ ] 更多链接形态与作品类型

## 致谢

- 拾音（ShiYin）：抖音原声提取器的解析、签名与交互经验。
- 以及所有让抖音无水印解析变得可行的开源研究。

## 许可证

[GNU General Public License v3.0（GPLv3）](LICENSE) © 2026 拾影 contributors

本项目是自由软件：你可以按自由软件基金会发布的 GNU GPL v3.0 条款自由使用、修改与再分发；再分发衍生作品时须同样以 GPLv3 开源，并保留版权与许可声明。许可文本来自 [GNU 官方](https://www.gnu.org/licenses/gpl-3.0.txt)。
