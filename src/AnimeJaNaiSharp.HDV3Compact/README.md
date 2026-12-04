# AnimeJaNaiSharp.HDV3Compact

Embedded **2x_AnimeJaNai_HD_V3_Compact.onnx** (2.4 MB) — HD V3 Compact: balanced quality and speed (recommended default).

This package only exposes the model as a `Stream`; inference lives in
[AnimeJaNaiSharp.Core](https://www.nuget.org/packages/AnimeJaNaiSharp.Core).

```bash
dotnet add package AnimeJaNaiSharp.Core
dotnet add package AnimeJaNaiSharp.HDV3Compact
```

```csharp
using AnimeJaNaiSharp;
using AnimeJaNaiSharp.HDV3Compact;

using var upscaler = AnimeJaNaiUpscaler.Load(HDV3CompactModel.OpenRead());
SuperResolutionResult result = upscaler.Upscale(rgb24, width, height);
```

Model © the-database (the-database/mpv-AnimeJaNai); redistributed with attribution, see the
[project repository](https://github.com/516018579/AnimeJaNaiSharp) for details.
