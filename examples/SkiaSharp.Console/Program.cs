using System.Diagnostics;
using System.Runtime.InteropServices;

using Simd.AnimeJaNaiSharp;

using SkiaSharp;

// A tiny end-to-end demo: decode an image with SkiaSharp, run the AnimeJaNai 2x generator
// through the pure managed SimdOnnx engine, and write the upscaled PNG back out.
//
//   dotnet run --project examples/SkiaSharp.Console -- [model.onnx] [input.png] [output.png] [--tile=N]

string modelPath = args.Length > 0 ? args[0] : Path.Combine(FindRoot(), "models", "2x_AnimeJaNai_HD_V3_Compact.onnx");
string inputPath = args.Length > 1 ? args[1] : Path.Combine(FindRoot(), "examples", "Samples", "input.png");
string outputPath = args.Length > 2 ? args[2] : Path.Combine(FindRoot(), "examples", "Samples", "output.png");
int? tile = null;
foreach (string arg in args)
{
    if (arg.StartsWith("--tile=", StringComparison.Ordinal))
        tile = int.Parse(arg["--tile=".Length..]);
}

if (!File.Exists(modelPath)) { Console.Error.WriteLine($"Model not found: {modelPath}"); return 1; }
if (!File.Exists(inputPath)) { Console.Error.WriteLine($"Input image not found: {inputPath}"); return 1; }

using SKBitmap decoded = SKBitmap.Decode(inputPath);
if (decoded is null) { Console.Error.WriteLine($"Could not decode image: {inputPath}"); return 1; }
using SKBitmap rgba = decoded.Copy(SKColorType.Rgba8888);
int width = rgba.Width, height = rgba.Height;
byte[] source = rgba.Bytes;

AnimeJaNaiOptions options = tile is int requestedTile
    ? new AnimeJaNaiOptions { TileSize = requestedTile, ForceTiling = true }
    : new();
using AnimeJaNaiUpscaler upscaler = AnimeJaNaiUpscaler.Load(modelPath, options);
Console.WriteLine($"Model:    {Path.GetFileName(modelPath)} ({new FileInfo(modelPath).Length:N0} bytes)");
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
