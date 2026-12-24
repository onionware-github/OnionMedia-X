#!/usr/bin/env bash
# Builds a NativeAOT "OnionMedia X.app" and zips it.
# Usage: Packaging/macOS/build-app.sh <version> [osx-arm64|osx-x64] [output-dir]
# Optional: MACOS_SIGN_IDENTITY="Developer ID Application: ..." signs with a real identity instead of ad-hoc.
set -euo pipefail

VERSION="${1:?usage: build-app.sh <version> [rid] [output-dir]}"
VERSION="${VERSION#v}"
RID="${2:-osx-arm64}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="${3:-$ROOT/dist}"
ARCH="${RID#osx-}"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

APP="$WORK/OnionMedia X.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources" "$OUT"

dotnet publish "$ROOT/OnionMedia.Avalonia" -c Release -r "$RID" \
    -p:AotBuild=true -p:IlcOptimizationPreference=Size -p:Version="$VERSION" -o "$WORK/publish"

find "$WORK/publish" \( -name '*.pdb' -o -name '*.dSYM' \) -prune -exec rm -rf {} +
cp -R "$WORK/publish/." "$APP/Contents/MacOS/"
"$ROOT/Packaging/macOS/fetch-binaries.sh" "$RID" "$APP/Contents/MacOS/ExternalBinaries/ffmpeg+yt-dlp/binaries"
sed "s/__VERSION__/$VERSION/g" "$ROOT/Packaging/macOS/Info.plist" > "$APP/Contents/Info.plist"

ICONSET="$WORK/OnionMedia.iconset"
SOURCE_ICON="$ROOT/OnionMedia.Avalonia/Assets/OnionMedia_Icon.png"
mkdir "$ICONSET"
for size in 16 32 128 256 512; do
    sips -z $size $size "$SOURCE_ICON" --out "$ICONSET/icon_${size}x${size}.png" > /dev/null
    sips -z $((size * 2)) $((size * 2)) "$SOURCE_ICON" --out "$ICONSET/icon_${size}x${size}@2x.png" > /dev/null
done
iconutil -c icns "$ICONSET" -o "$APP/Contents/Resources/OnionMedia.icns"

VELOPACK_INPUT_DIR="$OUT/velopack-input"
VELOPACK_INPUT_ZIP="$VELOPACK_INPUT_DIR/OnionMedia-X-$VERSION-macos-$ARCH-velopack-input.zip"
mkdir -p "$VELOPACK_INPUT_DIR"
rm -f "$VELOPACK_INPUT_ZIP"
ditto -c -k --keepParent "$APP" "$VELOPACK_INPUT_ZIP"

codesign --force --deep --sign "${MACOS_SIGN_IDENTITY:--}" "$APP"

ZIP="$OUT/OnionMedia-X-$VERSION-macos-$ARCH.zip"
rm -f "$ZIP"
ditto -c -k --keepParent "$APP" "$ZIP"
echo "Created $ZIP"
