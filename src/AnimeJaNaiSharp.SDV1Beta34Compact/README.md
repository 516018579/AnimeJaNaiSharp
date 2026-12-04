# AnimeJaNaiSharp.SDV1Beta34Compact

Embedded **2x_AnimeJaNai_SD_V1beta34_Compact.onnx** (2.4 MB) — SD V1 beta34 Compact: tuned for low-resolution SD sources.

This package embeds the model and depends on
[AnimeJaNaiSharp.Core](https://www.nuget.org/packages/AnimeJaNaiSharp.Core); installing it pulls Core in.

```bash
dotnet add package AnimeJaNaiSharp.SDV1Beta34Compact
```

```csharp
using AnimeJaNaiSharp;
using AnimeJaNaiSharp.SDV1Beta34Compact;

using var upscaler = SDV1Beta34CompactModel.Create();
SuperResolutionResult result = upscaler.Upscale(rgb24, width, height);
```

Model © the-database (the-database/mpv-AnimeJaNai); redistributed with attribution, see the
[project repository](https://github.com/516018579/AnimeJaNaiSharp) for details.
