#!/usr/bin/env bash
# Downloads the latest yt-dlp and deno release binaries from GitHub into a binaries directory.
# Usage: Packaging/macOS/fetch-binaries.sh <osx-arm64|osx-x64> <binaries-dir>
set -euo pipefail

RID="${1:?usage: fetch-binaries.sh <rid> <binaries-dir>}"
DEST="${2:?usage: fetch-binaries.sh <rid> <binaries-dir>}"

case "$RID" in
    osx-arm64) DENO_TARGET="aarch64-apple-darwin" ;;
    osx-x64) DENO_TARGET="x86_64-apple-darwin" ;;
    *) echo "Unsupported RID: $RID" >&2; exit 1 ;;
esac

mkdir -p "$DEST"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT
CURL=(curl -fsSL --retry 3)

# yt-dlp_macos is a universal binary (arm64 + x86_64)
"${CURL[@]}" -o "$DEST/yt-dlp" "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp_macos"
chmod +x "$DEST/yt-dlp"

"${CURL[@]}" -o "$TMP/deno.zip" "https://github.com/denoland/deno/releases/latest/download/deno-$DENO_TARGET.zip"
unzip -qo "$TMP/deno.zip" deno -d "$DEST"
chmod +x "$DEST/deno"

echo "yt-dlp $("$DEST/yt-dlp" --version), deno $("$DEST/deno" --version | head -n1)"
