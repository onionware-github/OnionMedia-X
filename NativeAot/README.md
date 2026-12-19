# NativeAOT support files

Only used when publishing with `-p:AotBuild=true` (see `OnionMedia.Avalonia.csproj`).

- `rd.xml`: reflection roots for libraries that are not trim/AOT safe
  (FFMpegCore deserializes ffprobe output via reflection, YoutubeDLSharp's `OptionSet` enumerates its fields).
- `TreeDataGridStub/`: empty API shell of `Avalonia.Controls.TreeDataGrid` (commercial package).
  The Devolutions macOS theme references its types in static fields, which ILC cannot skip.
  Never ship this as a real TreeDataGrid; the theme only needs the types to exist.

Publish: `dotnet publish OnionMedia.Avalonia -c Release -r osx-arm64 -p:AotBuild=true`

## Releases (macOS)

`Packaging/macOS/build-app.sh <version> [osx-arm64|osx-x64]` publishes with NativeAOT, builds `OnionMedia X.app`
(Info.plist and icon come from `Packaging/macOS/` and `Assets/`), signs it ad-hoc and writes
`dist/OnionMedia-X-<version>-macos-<arch>.zip`. Set `MACOS_SIGN_IDENTITY` to sign with a Developer ID instead.

Pushing a tag like `v1.2.3` runs `.github/workflows/release.yml`, which builds both architectures and creates the
GitHub release (tags with a `-` suffix, e.g. `v1.2.3-beta`, become pre-releases).
The ad-hoc signed app is not notarized: on first start macOS asks for confirmation (right-click > Open).
