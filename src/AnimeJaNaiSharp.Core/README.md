# AnimeJaNaiSharp.Core

Pure C# 2x anime image super-resolution inference. This package contains the engine and the pixel
pipeline only — **no model**. Pick one of the embedded model packages:

| Package | Model | Size |
| --- | --- | ---: |
| [AnimeJaNaiSharp.HDV3Compact](https://www.nuget.org/packages/AnimeJaNaiSharp.HDV3Compact) | `2x_AnimeJaNai_HD_V3_Compact` | 2.4 MB |
| AnimeJaNaiSharp.HDV3UltraCompact | `2x_AnimeJaNai_HD_V3_UltraCompact` | 1.2 MB |
| AnimeJaNaiSharp.HDV3SuperUltraCompact | `2x_AnimeJaNai_HD_V3_SuperUltraCompact` | 185 KB |
| AnimeJaNaiSharp.HDV3Sharp1Compact | `2x_AnimeJaNai_HD_V3Sharp1_Compact` | 2.4 MB |
| AnimeJaNaiSharp.HDV3Sharp1UltraCompact | `2x_AnimeJaNai_HD_V3Sharp1_UltraCompact` | 1.2 MB |
| AnimeJaNaiSharp.HDV3Sharp1SuperUltraCompact | `2x_AnimeJaNai_HD_V3Sharp1_SuperUltraCompact` | 185 KB |
| AnimeJaNaiSharp.SDV1Beta34Compact | `2x_AnimeJaNai_SD_V1beta34_Compact` | 2.4 MB |

```bash
# The model package depends on Core, so this installs both.
dotnet add package AnimeJaNaiSharp.HDV3Compact
```

```csharp
using AnimeJaNaiSharp;
using AnimeJaNaiSharp.HDV3Compact;

using var upscaler = AnimeJaNaiUpscaler.Load(HDV3CompactModel.OpenRead());
SuperResolutionResult result = upscaler.Upscale(rgb24, width, height);

// or point at a model file on disk:
// using var upscaler = AnimeJaNaiUpscaler.Load("2x_AnimeJaNai_HD_V3_Compact.onnx");
```

The engine is the pure managed SimdOnnx interpreter compiled in as internal source — no ONNX Runtime,
no native binaries. Inputs may be interleaved `Rgb24`, `Bgr24`, `Rgba32` or `Bgra32` pixels (with an
optional stride), or planar `float` NCHW; large images are tiled with feathered blending and the 2x
result is returned as tightly packed pixels.

Target framework: `net10.0`.

Full documentation, benchmarks and the model download script live in the
[project repository](https://github.com/516018579/AnimeJaNaiSharp).
