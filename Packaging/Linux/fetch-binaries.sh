#!/usr/bin/env bash
# Downloads the latest ffmpeg/ffprobe (BtbN), yt-dlp and deno release binaries from GitHub into a binaries directory.
# Usage: Packaging/Linux/fetch-binaries.sh <linux-x64|linux-arm64> <binaries-dir>
set -euo pipefail

RID="${1:?usage: fetch-binaries.sh <rid> <binaries-dir>}"
DEST="${2:?usage: fetch-binaries.sh <rid> <binaries-dir>}"

case "$RID" in
    linux-x64) FFMPEG_TARGET="linux64"; YTDLP_ASSET="yt-dlp_linux"; DENO_TARGET="x86_64-unknown-linux-gnu" ;;
    linux-arm64) FFMPEG_TARGET="linuxarm64"; YTDLP_ASSET="yt-dlp_linux_aarch64"; DENO_TARGET="aarch64-unknown-linux-gnu" ;;
    *) echo "Unsupported RID: $RID" >&2; exit 1 ;;
esac

mkdir -p "$DEST"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT
CURL=(curl -fsSL --retry 3)

"${CURL[@]}" -o "$DEST/yt-dlp" "https://github.com/yt-dlp/yt-dlp/releases/latest/download/$YTDLP_ASSET"

"${CURL[@]}" -o "$TMP/deno.zip" "https://github.com/denoland/deno/releases/latest/download/deno-$DENO_TARGET.zip"
unzip -qo "$TMP/deno.zip" deno -d "$DEST"

"${CURL[@]}" -o "$TMP/ffmpeg.tar.xz" "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-$FFMPEG_TARGET-gpl.tar.xz"
tar -xJf "$TMP/ffmpeg.tar.xz" -C "$TMP" --strip-components=2 --wildcards '*/bin/ffmpeg' '*/bin/ffprobe'
mv "$TMP/ffmpeg" "$TMP/ffprobe" "$DEST/"

chmod +x "$DEST"/{yt-dlp,deno,ffmpeg,ffprobe}
echo "Fetched yt-dlp, deno, ffmpeg and ffprobe for $RID"
