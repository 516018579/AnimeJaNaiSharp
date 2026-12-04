# AnimeJaNaiSharp.HDV3Sharp1Compact

Embedded **2x_AnimeJaNai_HD_V3Sharp1_Compact.onnx** (2.4 MB) — HD V3 Sharp1 Compact: sharpened variant of the Compact model.

This package only exposes the model as a `Stream`; inference lives in
[AnimeJaNaiSharp.Core](https://www.nuget.org/packages/AnimeJaNaiSharp.Core).

```bash
dotnet add package AnimeJaNaiSharp.Core
dotnet add package AnimeJaNaiSharp.HDV3Sharp1Compact
```

```csharp
using AnimeJaNaiSharp;
using AnimeJaNaiSharp.HDV3Sharp1Compact;

using var upscaler = AnimeJaNaiUpscaler.Load(HDV3Sharp1CompactModel.OpenRead());
SuperResolutionResult result = upscaler.Upscale(rgb24, width, height);
```

Model © the-database (the-database/mpv-AnimeJaNai); redistributed with attribution, see the
[project repository](https://github.com/516018579/AnimeJaNaiSharp) for details.
