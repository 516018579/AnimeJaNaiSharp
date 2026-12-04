# AnimeJaNaiSharp.HDV3Sharp1UltraCompact

Embedded **2x_AnimeJaNai_HD_V3Sharp1_UltraCompact.onnx** (1.2 MB) — HD V3 Sharp1 UltraCompact: sharpened, lighter variant.

This package only exposes the model as a `Stream`; inference lives in
[AnimeJaNaiSharp.Core](https://www.nuget.org/packages/AnimeJaNaiSharp.Core).

```bash
dotnet add package AnimeJaNaiSharp.Core
dotnet add package AnimeJaNaiSharp.HDV3Sharp1UltraCompact
```

```csharp
using AnimeJaNaiSharp;
using AnimeJaNaiSharp.HDV3Sharp1UltraCompact;

using var upscaler = AnimeJaNaiUpscaler.Load(HDV3Sharp1UltraCompactModel.OpenRead());
SuperResolutionResult result = upscaler.Upscale(rgb24, width, height);
```

Model © the-database (the-database/mpv-AnimeJaNai); redistributed with attribution, see the
[project repository](https://github.com/516018579/AnimeJaNaiSharp) for details.
