# AnimeJaNaiSharp

用纯 C#（[SimdOnnx](https://github.com/sdcb/SimdOnnx) 引擎）在 .NET 10 上加载
**2x-AnimeJaNai-HD-V3-Compact** 等 AnimeJaNai 2 倍动漫超分模型，对图片做超分辨率。
没有 ONNX Runtime、没有 P/Invoke、没有原生依赖：单个托管的 `AnimeJaNaiSharp.Core.dll`，
自带 SIMD 算子实现（x64 AVX-512/AVX2、arm64 NEON 等），也可 AOT 发布。

参考 [SimdPaddleOCR](https://github.com/sdcb/SimdPaddleOCR) / [APISRSharp](../APISRSharp) 的项目结构：
引擎源码通过 `Sdcb.SimdOnnx.Sources.props` 以 **internal** 类型编进 `AnimeJaNaiSharp.Core`，对外只暴露超分 API；
每个模型作为**独立的 NuGet 包**，把 `.onnx` 以 `EmbeddedResource` 编进各自的 DLL（与 SimdPaddleOCR 的模型包一致）。

## NuGet 包

| 包 | 内容 | 大小 |
| --- | --- | ---: |
| `AnimeJaNaiSharp.Core` | 引擎 + 像素管线（不含模型，net10.0） | 800 KB |
| `AnimeJaNaiSharp.HDV3Compact` | `2x_AnimeJaNai_HD_V3_Compact`（默认推荐） | 2.4 MB |
| `AnimeJaNaiSharp.HDV3UltraCompact` | `2x_AnimeJaNai_HD_V3_UltraCompact` | 1.2 MB |
| `AnimeJaNaiSharp.HDV3SuperUltraCompact` | `2x_AnimeJaNai_HD_V3_SuperUltraCompact` | 185 KB |
| `AnimeJaNaiSharp.HDV3Sharp1Compact` | `2x_AnimeJaNai_HD_V3Sharp1_Compact`（锐化变体） | 2.4 MB |
| `AnimeJaNaiSharp.HDV3Sharp1UltraCompact` | `2x_AnimeJaNai_HD_V3Sharp1_UltraCompact` | 1.2 MB |
| `AnimeJaNaiSharp.HDV3Sharp1SuperUltraCompact` | `2x_AnimeJaNai_HD_V3Sharp1_SuperUltraCompact` | 185 KB |
| `AnimeJaNaiSharp.SDV1Beta34Compact` | `2x_AnimeJaNai_SD_V1beta34_Compact`（SD 片源优化） | 2.4 MB |

```bash
# Core is pulled in automatically as a dependency of every model package.
dotnet add package AnimeJaNaiSharp.HDV3Compact
```

## 可行性结论（已实测）

模型是 Real-ESRGAN Compact（SRVGGNetCompact）结构的 2x 动漫超分网络，ONNX 图共 39 个节点：
18×Conv(3x3, pad 1) + 17×PRelu + 1×DepthToSpace(blocksize=2, CRD) + 1×Resize(nearest 2x, 残差跳连) + Add + Clip，
输入 `[batch,3,H,W]` 动态尺寸、输出同形。

SimdOnnx 对这些算子全部支持（`Resize` 的 nearest/asymmetric 模式、`DepthToSpace` 的 CRD 模式），
因此**无需改模型、无需 ONNX Runtime**即可运行。实测结果：

| 输入 | 输出 | 耗时（Apple Silicon，10 线程） |
| --- | --- | --- |
| 64×64 | 128×128 | ~10-12 ms（首次 60 ms，含编译） |
| 128×128 | 256×256 | 42 ms |
| 200×300 | 400×600 | 150 ms |
| 512×512 | 1024×1024 | 484 ms |
| 600×400（128 分块） | 1200×800 | 188 ms |
| 1200×1012（整幅） | 2400×2024 | 3352 ms |
| 1200×1012（256 分块） | 2400×2024 | 2882 ms |

与 ONNX Runtime CPU 的数值对比（同一输入）：最大绝对误差 `1.55e-6`、平均 `4.5e-8`，
即输出逐像素一致（8 bit 下完全无差异）。

## 快速开始

### NuGet 用法（模型已嵌入包内）

```csharp
using AnimeJaNaiSharp;
using AnimeJaNaiSharp.HDV3Compact;

using var upscaler = HDV3CompactModel.Create();

// 输入为紧密排列的 BGR24 / RGB24 / BGRA32 / RGBA32 像素（也可指定行 stride）
byte[] source = /* width * height * 3 */;
SuperResolutionResult result = upscaler.Upscale(source, width: 1280, height: 720,
    stride: 0, format: ImagePixelFormat.Bgr24);

// result.Width == 2560, result.Height == 1440, result.Format == Bgr24
File.WriteAllBytes("out.raw", result.Pixels);
```

每个模型包依赖 `AnimeJaNaiSharp.Core`，安装模型包会自动拉入 Core；`<模型名>Model.Create()` 直接返回
已加载该内嵌模型的 `AnimeJaNaiUpscaler`，`OpenRead()` 则返回模型 `Stream`（供自定义容器或调试用）；
也可以绕过模型包，直接从文件/内存/流加载：

```csharp
using var fromFile = AnimeJaNaiUpscaler.Load("models/2x_AnimeJaNai_HD_V3_Compact.onnx");
using var fromMemory = AnimeJaNaiUpscaler.Load(File.ReadAllBytes("model.onnx"));
using var fromStream = AnimeJaNaiUpscaler.Load(stream);
```

### 从源码构建示例

```bash
# 1. 下载模型（约 24 MB，解压出 7 个 .onnx 到 models/）
GH_PROXY=https://gh-proxy.com/ ./scripts/download-model.sh   # 网络可直连 GitHub 时去掉 GH_PROXY

# 2. 构建
dotnet build AnimeJaNaiSharp.slnx -c Release

# 3. 跑示例（默认使用内嵌的 HD V3 Compact 模型）
dotnet run --project examples/SkiaSharp.Console -c Release -- \
  examples/Samples/input.png examples/Samples/output.png

#    也可指定磁盘上的模型或强制分块
dotnet run --project examples/SkiaSharp.Console -c Release -- \
  --model=models/2x_AnimeJaNai_HD_V3Sharp1_Compact.onnx --tile=256 input.png out.png
```

> 仓库自带 `examples/Samples/input.png`（512×512 动漫截图裁切）与它的超分结果 `output.png`，可直接对比。

## API 说明

- `ImagePixelFormat`：`Bgr24`（默认）/ `Rgb24` / `Bgra32` / `Rgba32`，输出与输入同格式；4 通道时 alpha 置 255。
- `UpscaleNchw(ReadOnlySpan<float>, width, height)`：归一化 NCHW `[3,H,W]` 浮点输入，返回 `[3,2H,2W]` 的
  浮点结果，用于与 ONNX Runtime 做数值对拍或接入自有的浮点管线。
- `AnimeJaNaiUpscaler.Load(Stream / ReadOnlyMemory<byte>)`、`LoadAsync(string/Stream/Memory)`：从文件、内存或流加载。
- 线程安全：并发调用 `Upscale` 会各自从会话池租用推理会话。
- 任意尺寸（奇偶均可）输入都支持；分块时 tile 会向下取偶数、并保留 32 像素羽化重叠。

### 选项

```csharp
AnimeJaNaiOptions options = new()
{
    ThreadCount = 0,              // 0 = 每核一个 worker（默认）
    TileSize = 512,               // 分块阈值/边长（源像素），默认 512
    TileOverlap = 32,             // 分块重叠，越大接缝越少，默认 32
    MaxArenaBytes = 512L << 20,   // 单次整幅推理的最大 arena，超出自动分块
    ForceTiling = false,          // true = 一律分块，峰值内存与图片大小无关
};
```

`MaxArenaBytes` 决定了「整幅一次跑」还是「分块」：本模型约需 **0.5 KiB arena / 源像素**
（512×512 ≈ 128 MiB），`EstimateArenaBytes(width, height)` 可提前查询。

### 分块质量

分块采用与 APISRSharp 相同的带羽化权重（线性 ramp）的浮点累加融合。在随机噪声上实测接缝误差：

| TileOverlap | 最大误差 | 平均误差 |
| --- | --- | --- |
| 8 | 61 | 0.82 |
| 16 | 29 | 0.47 |
| 32（默认） | 14 | 0.26 |
| 64 | 8 | 0.22 |

真实动漫画面下的分块与整幅输出（1200×1012、TileSize=256、overlap=32）实测：**最大差 1/255、平均差 0.005**，接缝肉眼不可见；
噪声图是接缝的最坏情况。对静态大图追求极致可继续提高 overlap，或直接用 `ForceTiling=false` 整幅推理。

## 项目结构

```
AnimeJaNaiSharp/
├── src/AnimeJaNaiSharp.Core/          # 核心包（引擎 + 对外 API）
│   ├── AnimeJaNaiUpscaler.cs          # Load / Upscale / UpscaleNchw / 分块融合
│   ├── AnimeJaNaiEngine.cs            # SimdOnnx CpuModel/CpuSession 封装与校验
│   ├── AnimeJaNaiOptions.cs           # 线程 / 分块 / 内存预算
│   ├── ImagePixelFormat.cs            # 像素格式与缓冲区校验
│   └── SuperResolutionResult.cs       # 结果（Pixels/Width/Height/Stride/Format/ToRgb24）
├── src/AnimeJaNaiSharp.HDV3Compact/   # 每模型一个包：内嵌 .onnx + XxxModel.Create()/OpenRead()
├── src/AnimeJaNaiSharp.*/             # 其余 6 个模型包
├── examples/SkiaSharp.Console/        # 端到端示例（默认用内嵌模型）
├── examples/Samples/                  # 示例输入与超分输出
├── models/                            # 源模型文件（下载脚本获取，见 models/README.md）
├── external/SimdOnnx/                 # 引擎源码（以 internal 方式编入 Core）
└── scripts/download-model.sh          # 从 GitHub Release 3.0.0 下载模型
```

## 可用的 AnimeJaNai 2x 模型

每个模型都来自 the-database 的 AnimeJaNai 项目，均为 2x，可单独安装：

- `2x_AnimeJaNai_HD_V3_Compact.onnx` — 画质/速度平衡（默认推荐，2.4 MB）→ `AnimeJaNaiSharp.HDV3Compact`
- `2x_AnimeJaNai_HD_V3_UltraCompact.onnx` — 更快、更轻（1.2 MB）→ `AnimeJaNaiSharp.HDV3UltraCompact`
- `2x_AnimeJaNai_HD_V3_SuperUltraCompact.onnx` — 最快（185 KB）→ `AnimeJaNaiSharp.HDV3SuperUltraCompact`
- `2x_AnimeJaNai_HD_V3Sharp1_*.onnx` — 锐化更强的变体（可能产生振铃）→ `AnimeJaNaiSharp.HDV3Sharp1*`
- `2x_AnimeJaNai_SD_V1beta34_Compact.onnx` — 标准清晰度（SD）源优化 → `AnimeJaNaiSharp.SDV1Beta34Compact`

> 3.1 之后的 AnimeJaNai 模型改为 SPANF3 架构且多为 fp16；本库当前只支持 fp32 的 V3 系列。

## 许可证

类库代码：Apache-2.0。模型版权归 the-database，随包分发时保留署名；详见
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
