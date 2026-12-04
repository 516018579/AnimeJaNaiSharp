# AnimeJaNaiSharp.HDV3UltraCompact

Embedded **2x_AnimeJaNai_HD_V3_UltraCompact.onnx** (1.2 MB) — HD V3 UltraCompact: lighter and faster than Compact.

This package embeds the model and depends on
[AnimeJaNaiSharp.Core](https://www.nuget.org/packages/AnimeJaNaiSharp.Core); installing it pulls Core in.

```bash
dotnet add package AnimeJaNaiSharp.HDV3UltraCompact
```

```csharp
using AnimeJaNaiSharp;
using AnimeJaNaiSharp.HDV3UltraCompact;

using var upscaler = HDV3UltraCompactModel.Create();
SuperResolutionResult result = upscaler.Upscale(rgb24, width, height);
```

Model © the-database (the-database/mpv-AnimeJaNai); redistributed with attribution, see the
[project repository](https://github.com/516018579/AnimeJaNaiSharp) for details.
