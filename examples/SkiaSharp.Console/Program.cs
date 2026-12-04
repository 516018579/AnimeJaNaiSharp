using System.Diagnostics;
using System.Runtime.InteropServices;

using AnimeJaNaiSharp;
using AnimeJaNaiSharp.HDV3Compact;

using SkiaSharp;

// A tiny end-to-end demo: decode an image with SkiaSharp, run the AnimeJaNai 2x generator
// through the pure managed SimdOnnx engine, and write the upscaled PNG back out.
//
// The default model is embedded in AnimeJaNaiSharp.HDV3Compact; pass --model=path.onnx to use a
// file instead.
//
//   dotnet run --project examples/SkiaSharp.Console -- [input.png] [output.png] [--tile=N] [--model=path] [--backend=auto|cpu|vulkan|metal]

string? modelPath = null;
int? tile = null;
AnimeJaNaiBackend backend = AnimeJaNaiBackend.Auto;
List<string> positional = [];
foreach (string arg in args)
{
    if (arg.StartsWith("--tile=", StringComparison.Ordinal))
        tile = int.Parse(arg["--tile=".Length..]);
    else if (arg.StartsWith("--model=", StringComparison.Ordinal))
        modelPath = arg["--model=".Length..];
    else if (arg.StartsWith("--backend=", StringComparison.Ordinal))
        backend = Enum.Parse<AnimeJaNaiBackend>(arg["--backend=".Length..], ignoreCase: true);
    else
        positional.Add(arg);
}

string inputPath = positional.Count > 0 ? positional[0] : Path.Combine(FindRoot(), "examples", "Samples", "input.png");
string outputPath = positional.Count > 1 ? positional[1] : Path.Combine(FindRoot(), "examples", "Samples", "output.png");

if (!File.Exists(inputPath)) { Console.Error.WriteLine($"Input image not found: {inputPath}"); return 1; }
if (modelPath is not null && !File.Exists(modelPath)) { Console.Error.WriteLine($"Model not found: {modelPath}"); return 1; }

using SKBitmap decoded = SKBitmap.Decode(inputPath);
if (decoded is null) { Console.Error.WriteLine($"Could not decode image: {inputPath}"); return 1; }
using SKBitmap rgba = decoded.Copy(SKColorType.Rgba8888);
int width = rgba.Width, height = rgba.Height;
byte[] source = rgba.Bytes;

AnimeJaNaiOptions options = new() { Backend = backend };
if (tile is int requestedTile) options = options with { TileSize = requestedTile, ForceTiling = true };
using AnimeJaNaiUpscaler upscaler = modelPath is not null
    ? AnimeJaNaiUpscaler.Load(modelPath, options)
    : HDV3CompactModel.Create(options);
Console.WriteLine($"Model:    {(modelPath is null ? "embedded 2x_AnimeJaNai_HD_V3_Compact.onnx" : Path.GetFileName(modelPath))}");
Console.WriteLine($"Backend:  {upscaler.Backend}{(upscaler.DeviceName is null ? "" : $" ({upscaler.DeviceName})")}");
if (upscaler.BackendFallbackReason is not null) Console.WriteLine($"Fallback: {upscaler.BackendFallbackReason}");
Console.WriteLine($"Threads:  {upscaler.EffectiveThreadCount}");
Console.WriteLine($"Tiling:   {(tile is int t ? $"{t}px forced" : "auto")}");

// One small warm-up so the measured call is inference, not plan compilation.
_ = upscaler.Upscale(source, Math.Min(width, 16), Math.Min(height, 16), 0, ImagePixelFormat.Rgba32);

Stopwatch sw = Stopwatch.StartNew();
SuperResolutionResult result = upscaler.Upscale(source, width, height, 0, ImagePixelFormat.Rgba32);
sw.Stop();

double megapixels = result.Width * (double)result.Height / 1_000_000;
Console.WriteLine($"Upscaled: {width}x{height} -> {result.Width}x{result.Height} in {sw.ElapsedMilliseconds} ms ({megapixels / sw.Elapsed.TotalSeconds:F2} MP/s)");

using SKBitmap outBitmap = new(result.Width, result.Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
Marshal.Copy(result.Pixels, 0, outBitmap.GetPixels(), result.Pixels.Length);
using (SKImage image = SKImage.FromBitmap(outBitmap))
using (SKData png = image.Encode(SKEncodedImageFormat.Png, 100))
using (FileStream fs = File.Create(outputPath))
{
    png.SaveTo(fs);
}
Console.WriteLine($"Wrote:    {outputPath}");
return 0;

static string FindRoot()
{
    string? dir = AppContext.BaseDirectory;
    while (dir is not null && !File.Exists(Path.Combine(dir, "AnimeJaNaiSharp.slnx")))
        dir = Path.GetDirectoryName(dir);
    return dir ?? Directory.GetCurrentDirectory();
}
