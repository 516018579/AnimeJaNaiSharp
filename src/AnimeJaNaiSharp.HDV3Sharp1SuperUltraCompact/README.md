# AnimeJaNaiSharp.HDV3Sharp1SuperUltraCompact

Embedded **2x_AnimeJaNai_HD_V3Sharp1_SuperUltraCompact.onnx** (185 KB) — HD V3 Sharp1 SuperUltraCompact: sharpened, fastest variant.

This package only exposes the model as a `Stream`; inference lives in
[AnimeJaNaiSharp.Core](https://www.nuget.org/packages/AnimeJaNaiSharp.Core).

```bash
dotnet add package AnimeJaNaiSharp.Core
dotnet add package AnimeJaNaiSharp.HDV3Sharp1SuperUltraCompact
```

```csharp
using AnimeJaNaiSharp;
using AnimeJaNaiSharp.HDV3Sharp1SuperUltraCompact;

using var upscaler = AnimeJaNaiUpscaler.Load(HDV3Sharp1SuperUltraCompactModel.OpenRead());
SuperResolutionResult result = upscaler.Upscale(rgb24, width, height);
```

Model © the-database (the-database/mpv-AnimeJaNai); redistributed with attribution, see the
[project repository](https://github.com/516018579/AnimeJaNaiSharp) for details.
