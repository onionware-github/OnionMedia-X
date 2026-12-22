#!/usr/bin/env bash
# Builds a NativeAOT Linux build and zips it as onionware-onionmedia_x-<arch>.zip.
# The asset name and the top-level "publish/" folder are what the Flathub manifest
# (flathub/io.github.onionware_github.onionmedia) and its x-checker-data expect, so don't change them.
# Usage: Packaging/Linux/build-zip.sh <version> [linux-x64|linux-arm64] [output-dir]
set -euo pipefail

VERSION="${1:?usage: build-zip.sh <version> [rid] [output-dir]}"
VERSION="${VERSION#v}"
RID="${2:-linux-x64}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="${3:-$ROOT/dist}"
ARCH="${RID#linux-}"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

PKG="$WORK/publish"
mkdir -p "$PKG" "$OUT"
OUT="$(cd "$OUT" && pwd)"

dotnet publish "$ROOT/OnionMedia.Avalonia" -c Release -r "$RID" \
    -p:AotBuild=true -p:IlcOptimizationPreference=Size -p:Version="$VERSION" -o "$WORK/build"

find "$WORK/build" \( -name '*.pdb' -o -name '*.dbg' \) -delete
cp -R "$WORK/build/." "$PKG/"
"$ROOT/Packaging/Linux/fetch-binaries.sh" "$RID" "$PKG/ExternalBinaries/ffmpeg+yt-dlp/binaries"

chmod +x "$PKG/OnionMedia_X" "$PKG/start.sh"

ZIP="$OUT/onionware-onionmedia_x-$ARCH.zip"
rm -f "$ZIP"
(cd "$WORK" && zip -qry "$ZIP" publish)
echo "Created $ZIP"
