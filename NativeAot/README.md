# NativeAOT support files

Only used when publishing with `-p:AotBuild=true` (see `OnionMedia.Avalonia.csproj`).

- `rd.xml`: reflection roots for libraries that are not trim/AOT safe
  (FFMpegCore deserializes ffprobe output via reflection, YoutubeDLSharp's `OptionSet` enumerates its fields).
- `TreeDataGridStub/`: empty API shell of `Avalonia.Controls.TreeDataGrid` (commercial package).
  The Devolutions macOS theme references its types in static fields, which ILC cannot skip.
  Never ship this as a real TreeDataGrid; the theme only needs the types to exist.

Publish: `dotnet publish OnionMedia.Avalonia -c Release -r osx-arm64 -p:AotBuild=true`
