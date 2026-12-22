yt-dlp: universal binary (x86_64 + arm64), shared for both Mac architectures.
Version: 2023.11.16
Source: https://github.com/yt-dlp/yt-dlp

ffmpeg and ffprobe are NOT in this folder. They are architecture-specific and live in:
- Platforms/Mac/Output-x64/ExternalBinaries/ffmpeg+yt-dlp/binaries/     (Intel Macs)
- Platforms/Mac/Output-arm64/ExternalBinaries/ffmpeg+yt-dlp/binaries/   (Apple Silicon Macs)

Only the folder matching the RuntimeIdentifier you build with ("osx-x64" or "osx-arm64")
is copied into the app's output, so each build only ships the binaries it actually needs
instead of a bloated universal (fat) binary.

Download GPL static builds (with libx264/libx265) for the matching architecture from:
- https://ffmpeg.martin-riedl.de/ (separate x64/arm64 builds, SHA256 checksums, actively maintained)
- https://www.osxexperts.net/ (separate x64/arm64 builds, SHA256 checksums)

After downloading, give the files execution permission (`chmod +x ffmpeg ffprobe`) and remove
the quarantine flag so Gatekeeper doesn't block them:
`xattr -dr com.apple.quarantine <path-to-binaries-folder>`
