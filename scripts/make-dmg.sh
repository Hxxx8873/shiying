#!/bin/bash
# 打包 macOS 发行版 DMG：带自定义背景、可把「拾影.app」直接拖进「应用程序」。
# 用法：scripts/make-dmg.sh [输出 .dmg 路径]
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"

APP_NAME="拾影"
VOL_NAME="拾影"
VERSION="$(sed -nE 's/.*static let version = "([^"]+)".*/\1/p' "$ROOT/Sources/ShiYingCore/ShiYingInfo.swift")"
[ -n "$VERSION" ] || { echo "无法从 ShiYingInfo.swift 读取版本号" >&2; exit 1; }

OUTPUT="${1:-$ROOT/build/ShiYing-$VERSION-macOS.dmg}"
OUTPUT="$(cd "$(dirname "$OUTPUT")" 2>/dev/null && pwd || (mkdir -p "$(dirname "$OUTPUT")" && cd "$(dirname "$OUTPUT")" && pwd))/$(basename "$OUTPUT")"
APP_PATH="$ROOT/build/$APP_NAME.app"

echo "==> 版本 $VERSION"
if [ "${SKIP_BUILD:-0}" != "1" ]; then
    "$ROOT/scripts/build-app.sh" "$APP_PATH"
fi
[ -d "$APP_PATH" ] || { echo "缺少 App：$APP_PATH" >&2; exit 1; }

WORK="$(mktemp -d /tmp/shiying-dmg.XXXXXX)"
MOUNT="/Volumes/$VOL_NAME"
detach_volume() {
    for _ in 1 2 3 4 5; do
        hdiutil detach "$MOUNT" -quiet >/dev/null 2>&1 && return 0
        sleep 1
    done
    hdiutil detach "$MOUNT" -quiet -force >/dev/null 2>&1 || true
}
cleanup() {
    detach_volume
    rm -rf "$WORK"
}
trap cleanup EXIT

STAGE="$WORK/stage"
RW="$WORK/rw.dmg"
mkdir -p "$STAGE/.background"
ditto "$APP_PATH" "$STAGE/$APP_NAME.app"
ln -s /Applications "$STAGE/Applications"
cp "$ROOT/App/Resources/AppIcon.icns" "$STAGE/.VolumeIcon.icns"
cp "$ROOT/App/Resources/AppIcon.icns" "$STAGE/.background/AppIcon.icns"

echo "==> 绘制安装窗口背景"
swift "$ROOT/scripts/make-dmg-bg.swift" "$VERSION" "$STAGE/.background"

echo "==> 创建可读写镜像"
hdiutil create -quiet -volname "$VOL_NAME" -srcfolder "$STAGE" -ov -format UDRW -fs HFS+ "$RW"

echo "==> 挂载并布置窗口"
# 必须挂到 /Volumes 下，Finder 才会把可读写镜像当作磁盘显示出来
hdiutil detach "$MOUNT" -quiet -force >/dev/null 2>&1 || true
hdiutil attach -quiet -readwrite -noverify -noautoopen "$RW" >/dev/null
for _ in $(seq 1 20); do
    [ -d "$MOUNT/.background" ] && break
    sleep 1
done
[ -d "$MOUNT/.background" ] || { echo "镜像未挂载到 $MOUNT" >&2; exit 1; }
sleep 1
cp "$ROOT/App/Resources/AppIcon.icns" "$MOUNT/.VolumeIcon.icns"

SETFILE="$(xcode-select -p)/usr/bin/SetFile"
[ -x "$SETFILE" ] || SETFILE="/usr/bin/SetFile"
"$SETFILE" -a C "$MOUNT" >/dev/null 2>&1 || echo "警告：SetFile -a C 失败，继续" >&2

# Finder 对新挂载的卷有延迟：等它真正认出这个磁盘再布置窗口
open "$MOUNT" >/dev/null 2>&1 || true
for _ in $(seq 1 20); do
    if osascript -e "tell application \"Finder\" to exists disk \"$VOL_NAME\"" 2>/dev/null | grep -q true; then
        break
    fi
    sleep 1
done
sleep 1

layout_with_finder() {
    osascript <<EOF
tell application "Finder"
    activate
    tell disk "$VOL_NAME"
        open
        delay 1
        set current view of container window to icon view
        set toolbar visible of container window to false
        set statusbar visible of container window to false
        set the bounds of container window to {180, 110, 840, 558}
        set viewOptions to the icon view options of container window
        set arrangement of viewOptions to not arranged
        set icon size of viewOptions to 128
        set text size of viewOptions to 13
        set label position of viewOptions to bottom
        set background picture of viewOptions to file ".background:background.png"
        delay 1
        set position of item "$APP_NAME.app" of container window to {170, 216}
        set position of item "Applications" of container window to {490, 216}
        update without registering applications
        delay 2
        close
        delay 1
    end tell
end tell
EOF
}

if [ "${SKIP_FINDER:-0}" = "1" ]; then
    echo "跳过 Finder 布局（SKIP_FINDER=1）"
    if [ -f "$ROOT/scripts/dmg-template.DS_Store" ]; then
        cp "$ROOT/scripts/dmg-template.DS_Store" "$MOUNT/.DS_Store"
    fi
else
    LAYOUT_OK=0
    for attempt in 1 2 3; do
        if layout_with_finder; then
            LAYOUT_OK=1
            break
        fi
        echo "Finder 布局第 $attempt 次失败，重试…" >&2
        sleep 2
    done
    if [ "$LAYOUT_OK" != "1" ] && [ -f "$ROOT/scripts/dmg-template.DS_Store" ] && [ ! -s "$MOUNT/.DS_Store" ]; then
        echo "警告：Finder 布局不可用，回退到预置窗口布局" >&2
        cp "$ROOT/scripts/dmg-template.DS_Store" "$MOUNT/.DS_Store"
    fi
fi

sync
sleep 1
detach_volume

echo "==> 压缩为只读 DMG"
mkdir -p "$(dirname "$OUTPUT")"
hdiutil convert "$RW" -format UDZO -imagekey zlib-level=9 -ov -o "$OUTPUT" -quiet
rm -f "$OUTPUT.sha256"
(cd "$(dirname "$OUTPUT")" && shasum -a 256 "$(basename "$OUTPUT")" > "$(basename "$OUTPUT").sha256")

echo "==> 完成：$OUTPUT"
ls -lh "$OUTPUT" | awk '{print "    大小：" $5}'
