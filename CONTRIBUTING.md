# 参与拾影

## 分支模型

| 分支 | 作用 |
|---|---|
| `main` | 发布分支。只放已经审批的发布版本，受分支保护；只接受 `develop → main` 的发布 PR。 |
| `develop` | 集成分支。日常开发从这里切分支，也合回这里。 |
| `feat/<主题>`、`fix/<主题>`、`docs/<主题>` | 短命的工作分支，从 `develop` 切出；合回 `develop` 后删掉。 |

`main` 与 `develop` 都受保护：不能直接推送或强推，改动要经过 PR 且 CI 通过（`swift test` + release build + Windows 离线测试与 WinForms 构建）。

### 日常改动

```bash
git switch develop && git pull
git switch -c feat/some-topic
# … 改代码、写测试 …
swift test
swift build -c release
git commit -m "feat: …"
git push -u origin feat/some-topic
gh pr create --base develop --fill
```

PR 通过 CI 后合入 `develop`。热修复可以从 `main` 切 `fix/<主题>`，但要同时合回 `main` 与 `develop`。

### 发布

1. 版本号在 `develop` 上同步修改到一致：
   - `Sources/ShiYingCore/ShiYingInfo.swift` 的 `version`
   - `App/Info.plist` 的 `CFBundleShortVersionString`，并把 `CFBundleVersion` 递增
2. 开 `develop → main` 的 PR。**这一步需要维护者审批**。
3. 合入 `main` 后，`.github/workflows/release.yml` 会跑离线测试与 release 构建，交叉编译 arm64、打包并校验 DMG，同时测 Windows 核心库、发布 win-x64 的 GUI + CLI 并打成 `ShiYing-<版本>-windows-x64.zip`；最后用 `GITHUB_TOKEN` 创建 GitHub Release，上传 DMG、`.sha256` 与 Windows zip。如果同版本号的 Release 已存在，会直接跳过（不会覆盖已发布资产）。

## 提交信息

沿用仓库现有风格，用中文说明，前缀表示类型：

- `feat:` 新功能
- `fix:` 修复
- `docs:` 文档与截图
- `ci:` CI / 发布流程
- `refactor:` 重构
- `chore:` 杂项

## 本地检查

```bash
swift test
swift build -c release --product shiying
./scripts/build-app.sh          # 产物在 build/拾影.app
./scripts/make-dmg.sh           # 可选
```

Windows 版的代码与测试仍在 `windows/`：

```bash
dotnet run --project windows/ShiYing.Tests/ShiYing.Tests.csproj -c Release
dotnet build windows/ShiYing.Windows/ShiYing.Windows.csproj -c Release
```

## 界面改动

界面是手写的 SwiftUI（没有第三方 UI 库）。改配色、字体或层级之前先读一下 [docs/design-notes.md](docs/design-notes.md)：宣纸（浅色）与暗房（深色）两套都要确认，重点是不要退回「深色渐变 + 霓虹强调色 + 处处圆角卡片」的通用 AI 生成界面。改完截图更新 `docs/screenshot-*.jpg`。Windows 的 WinForms 界面在 `windows/ShiYing.Windows/Theme.cs` 里镜像同一套配色，请同步修改。
