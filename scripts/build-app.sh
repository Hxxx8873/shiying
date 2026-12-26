#!/bin/bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"

APP_NAME="拾影"
APP_DIR="${1:-$ROOT/build/$APP_NAME.app}"
CONFIG="release"

ARCH_FLAGS=()
if [ -n "${SHIYING_ARCH:-}" ]; then
    ARCH_FLAGS=(--arch "$SHIYING_ARCH")
fi

echo "==> 编译 App（${CONFIG}，${SHIYING_ARCH:-本机架构}）"
swift build -c "$CONFIG" "${ARCH_FLAGS[@]}" --product ShiYingApp

BIN_DIR="$(swift build -c "$CONFIG" "${ARCH_FLAGS[@]}" --product ShiYingApp --show-bin-path)"

echo "==> 组装 $APP_DIR"
rm -rf "$APP_DIR"
mkdir -p "$APP_DIR/Contents/MacOS" "$APP_DIR/Contents/Resources"
cp "$BIN_DIR/ShiYingApp" "$APP_DIR/Contents/MacOS/ShiYing"
chmod +x "$APP_DIR/Contents/MacOS/ShiYing"
cp "$ROOT/App/Info.plist" "$APP_DIR/Contents/Info.plist"
printf 'APPL????' > "$APP_DIR/Contents/PkgInfo"

if [ -f "$ROOT/App/Resources/AppIcon.icns" ]; then
    cp "$ROOT/App/Resources/AppIcon.icns" "$APP_DIR/Contents/Resources/AppIcon.icns"
else
    echo "警告：缺少 App/Resources/AppIcon.icns，先运行 scripts/make-icon.sh" >&2
fi

echo "==> Ad-hoc 签名"
codesign --force --sign - --timestamp=none "$APP_DIR" >/dev/null

echo "==> 完成：$APP_DIR"
lipo -archs "$APP_DIR/Contents/MacOS/ShiYing" | sed 's/^/    架构：/'
