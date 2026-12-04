using System.Buffers;
using System.Diagnostics;

using Sdcb.SimdOnnx.Engine;
using Sdcb.SimdOnnx.Onnx;

namespace AnimeJaNaiSharp;

/// <summary>
/// 2x anime image super-resolution with the AnimeJaNai HD V3 Compact generator (a Real-ESRGAN
/// Compact / SRVGGNetCompact 2x network) running on the pure managed
/// <see href="https://github.com/sdcb/SimdOnnx">SimdOnnx</see> engine. No ONNX Runtime, no native
/// libraries, no image-decoding dependency: pass interleaved pixels in, get interleaved pixels out.
/// <para>
/// The same code path drives the other 2x models of the same family (UltraCompact,
/// SuperUltraCompact, Sharp1 variants, SD V1beta34 Compact): any ONNX graph whose input is a
/// 4-D float RGB tensor and whose output is its 2x upscale is accepted.
/// </para>
/// <para>
/// Thread-safe: concurrent <see cref="Upscale"/> calls each rent their own inference session from a
/// small pool. Large source images are processed tile by tile with a feathered overlap, so peak
/// memory stays bounded by <see cref="AnimeJaNaiOptions.MaxArenaBytes"/> / <see cref="AnimeJaNaiOptions.TileSize"/>.
/// </para>
/// </summary>
public sealed class AnimeJaNaiUpscaler : IDisposable
{
    /// <summary>The AnimeJaNai HD V3 generator upscales by a fixed factor of 2.</summary>
    public const int ScaleFactor = 2;

    private readonly AnimeJaNaiEngine _engine;
    private readonly AnimeJaNaiOptions _options;
    private bool _disposed;

    private AnimeJaNaiUpscaler(OnnxModel onnx, AnimeJaNaiOptions options)
    {
        _options = options;
        AnimeJaNaiEngine.Validate(onnx);
        _engine = new AnimeJaNaiEngine(onnx, options.ThreadCount, options.Backend);
        EffectiveThreadCount = options.ThreadCount <= 0 ? Environment.ProcessorCount : options.ThreadCount;
    }

    /// <summary>Loads the AnimeJaNai ONNX generator from a file.</summary>
    public static AnimeJaNaiUpscaler Load(string modelPath, AnimeJaNaiOptions? options = null)
    {
        if (modelPath is null) throw new ArgumentNullException(nameof(modelPath));
        if (!File.Exists(modelPath)) throw new FileNotFoundException("The AnimeJaNai ONNX model was not found.", modelPath);
        return new AnimeJaNaiUpscaler(OnnxModel.Load(modelPath), options ?? new AnimeJaNaiOptions());
    }

    /// <summary>Loads the AnimeJaNai ONNX generator from the current stream position. The caller owns the stream.</summary>
    public static AnimeJaNaiUpscaler Load(Stream stream, AnimeJaNaiOptions? options = null)
    {
        if (stream is null) throw new ArgumentNullException(nameof(stream));
        return new AnimeJaNaiUpscaler(OnnxModel.Load(stream), options ?? new AnimeJaNaiOptions());
    }

    /// <summary>Loads the AnimeJaNai ONNX generator from a byte buffer.</summary>
    public static AnimeJaNaiUpscaler Load(ReadOnlyMemory<byte> model, AnimeJaNaiOptions? options = null)
    {
        if (model.Length == 0) throw new ArgumentException("The ONNX model is empty.", nameof(model));
        return new AnimeJaNaiUpscaler(OnnxModel.Load(model.Span), options ?? new AnimeJaNaiOptions());
    }

    /// <summary>Loads the AnimeJaNai ONNX generator from a file on a worker thread.</summary>
    public static Task<AnimeJaNaiUpscaler> LoadAsync(string modelPath, AnimeJaNaiOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (modelPath is null) throw new ArgumentNullException(nameof(modelPath));
        return Task.Run(() => Load(modelPath, options), cancellationToken);
    }

    /// <summary>The options this upscaler was created with.</summary>
    public AnimeJaNaiOptions Options => _options;

    /// <summary>Upscaling factor (always <see cref="ScaleFactor"/>).</summary>
    public int Scale => ScaleFactor;

    /// <summary>Thread budget one inference run uses (the process default when the option was 0).</summary>
    public int EffectiveThreadCount { get; }

    /// <summary>The backend the upscaler was actually loaded on (never <see cref="AnimeJaNaiBackend.Auto"/>).</summary>
    public AnimeJaNaiBackend Backend => _engine.Backend;

    /// <summary>Driver-reported GPU name, or <c>null</c> on the CPU backend.</summary>
    public string? DeviceName => _engine.DeviceName;

    /// <summary>Why <see cref="AnimeJaNaiBackend.Auto"/> stayed on the CPU, or <c>null</c>.</summary>
    public string? BackendFallbackReason => _engine.FallbackReason;

    /// <summary>
    /// Arena bytes a single full-image pass of the given source size needs, or
    /// <see cref="long.MaxValue"/> when the image is too large for one pass (it is then tiled).
    /// </summary>
    public long EstimateArenaBytes(int width, int height)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        return _engine.EstimateArenaBytes(height, width, long.MaxValue);
    }

    /// <summary>
    /// Upscales an interleaved source image. Pixels are read as
    /// <paramref name="width"/> x <paramref name="height"/> with the given row stride (0 = tightly
    /// packed) and <paramref name="format"/>; the result has <c>width * 2</c> by <c>height * 2</c>
    /// pixels in the same layout.
    /// </summary>
    public SuperResolutionResult Upscale(ReadOnlySpan<byte> pixels, int width, int height,
        int stride = 0, ImagePixelFormat format = ImagePixelFormat.Bgr24)
    {
        ThrowIfDisposed();
        stride = ImagePixels.ValidateSource(pixels, width, height, stride, format);

        int outWidth = checked(width * ScaleFactor);
        int outHeight = checked(height * ScaleFactor);
        int bpp = ImagePixels.BytesPerPixel(format);
        byte[] output = new byte[checked(outWidth * bpp * outHeight)];

        bool singlePass = !_options.ForceTiling
            && _engine.EstimateArenaBytes(height, width, _options.MaxArenaBytes) <= _options.MaxArenaBytes;
        if (singlePass)
            RunWholeImage(pixels, width, height, stride, format, output);
        else
            RunTiled(pixels, width, height, stride, format, output);

        return new SuperResolutionResult(output, outWidth, outHeight, format);
    }

    /// <summary>
    /// Runs the model on normalized NCHW float input (<c>[3, height, width]</c>, RGB, 0..1) and
    /// returns the raw upscaled output in NCHW order (<c>[3, height*2, width*2]</c>). This is the
    /// lossless path used to verify numerical parity with ONNX Runtime; <see cref="Upscale"/> is the
    /// 8-bit convenience wrapper.
    /// </summary>
    public float[] UpscaleNchw(ReadOnlySpan<float> nchw, int width, int height)
    {
        ThrowIfDisposed();
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        if (nchw.Length < 3L * width * height)
            throw new ArgumentException($"The input buffer must hold 3 x {width} x {height} floats.", nameof(nchw));

        IEngineSession session = _engine.RentSession(height, width);
        try
        {
            Span<float> input = session.Input;
            int plane = width * height;
            for (int c = 0; c < 3; c++)
                for (int i = 0, p = c * plane; i < plane; i++, p++)
                    input[i * 3 + c] = nchw[p];

            ReadOnlySpan<float> output = session.Run();
            int pixels = width * height * ScaleFactor * ScaleFactor;
            if (output.Length != pixels * 3)
                throw new InvalidOperationException($"The model returned {output.Length} floats, expected {pixels * 3}.");
            float[] nchwOut = new float[output.Length];
            for (int i = 0; i < pixels; i++)
            {
                nchwOut[i] = output[i * 3];
                nchwOut[pixels + i] = output[i * 3 + 1];
                nchwOut[2 * pixels + i] = output[i * 3 + 2];
            }
            return nchwOut;
        }
        finally
        {
            _engine.ReturnSession(session);
        }
    }

    private void RunWholeImage(ReadOnlySpan<byte> pixels, int width, int height, int stride,
        ImagePixelFormat format, byte[] output)
    {
        IEngineSession session = _engine.RentSession(height, width);
        try
        {
            Span<float> input = session.Input;
            FillInput(input, pixels, width, height, stride, format, 0, 0, width, height);
            ReadOnlySpan<float> result = session.Run();
            int expected = width * ScaleFactor * height * ScaleFactor * 3;
            if (result.Length != expected)
                throw new InvalidDataException(
                    $"The model returned {result.Length} floats for a {width}x{height} source; a 2x RGB model must return {expected}. Is this a 2x model?");
            WriteRgb(result, width * ScaleFactor, height * ScaleFactor, output, format);
        }
        finally
        {
            _engine.ReturnSession(session);
        }
    }

    private void RunTiled(ReadOnlySpan<byte> pixels, int width, int height, int stride,
        ImagePixelFormat format, byte[] output)
    {
        int tile = ResolveTileSize();
        int overlap = Math.Min(_options.TileOverlap, tile / 2);
        int step = tile - overlap;
        if (step <= 0) throw new InvalidOperationException("TileOverlap must be smaller than TileSize.");

        int[] xs = AxisStarts(width, tile, step);
        int[] ys = AxisStarts(height, tile, step);
        int outWidth = width * ScaleFactor;
        int bandRows = tile * ScaleFactor;

        // Horizontal tile geometry (tile width per column).
        int[] tileWidths = new int[xs.Length];
        for (int i = 0; i < xs.Length; i++) tileWidths[i] = Math.Min(tile, width - xs[i]);

        float[] sumR = ArrayPool<float>.Shared.Rent(outWidth * bandRows);
        float[] sumG = ArrayPool<float>.Shared.Rent(outWidth * bandRows);
        float[] sumB = ArrayPool<float>.Shared.Rent(outWidth * bandRows);
        float[] sumW = ArrayPool<float>.Shared.Rent(outWidth * bandRows);
        try
        {
            Array.Clear(sumR, 0, outWidth * bandRows);
            Array.Clear(sumG, 0, outWidth * bandRows);
            Array.Clear(sumB, 0, outWidth * bandRows);
            Array.Clear(sumW, 0, outWidth * bandRows);

            int baseRow = 0; // output row that band row 0 maps to
            for (int row = 0; row < ys.Length; row++)
            {
                int y0 = ys[row];
                int th = Math.Min(tile, height - y0);
                int nextStart = row + 1 < ys.Length ? ys[row + 1] : height;
                int flushTo = nextStart * ScaleFactor;

                for (int col = 0; col < xs.Length; col++)
                {
                    int x0 = xs[col];
                    int tw = tileWidths[col];
                    IEngineSession session = _engine.RentSession(th, tw);
                    try
                    {
                        Span<float> input = session.Input;
                        FillInput(input, pixels, width, height, stride, format, x0, y0, tw, th);
                        ReadOnlySpan<float> result = session.Run();
                        int expected = tw * ScaleFactor * th * ScaleFactor * 3;
                        if (result.Length != expected)
                            throw new InvalidDataException(
                                $"The model returned {result.Length} floats for a {tw}x{th} tile; a 2x RGB model must return {expected}. Is this a 2x model?");
                        BlendTile(result, tw, th, x0, y0, width, height, overlap,
                            sumR, sumG, sumB, sumW, outWidth, y0 * ScaleFactor - baseRow);
                    }
                    finally
                    {
                        _engine.ReturnSession(session);
                    }
                }

                // Rows above the next tile row start are final: normalize them into the output.
                int deltaRows = flushTo - baseRow;
                FlushBand(output, format, outWidth, baseRow, deltaRows, sumR, sumG, sumB, sumW);
                int shift = deltaRows * outWidth;
                int remaining = bandRows * outWidth - shift;
                if (remaining > 0)
                {
                    Array.Copy(sumR, shift, sumR, 0, remaining);
                    Array.Copy(sumG, shift, sumG, 0, remaining);
                    Array.Copy(sumB, shift, sumB, 0, remaining);
                    Array.Copy(sumW, shift, sumW, 0, remaining);
                    int clearCount = Math.Min(shift, bandRows * outWidth - remaining);
                    if (clearCount > 0)
                    {
                        Array.Clear(sumR, remaining, clearCount);
                        Array.Clear(sumG, remaining, clearCount);
                        Array.Clear(sumB, remaining, clearCount);
                        Array.Clear(sumW, remaining, clearCount);
                    }
                }
                baseRow = flushTo;
            }
            Debug.Assert(baseRow == height * ScaleFactor, "the tile grid must cover the whole output");
        }
        finally
        {
            ArrayPool<float>.Shared.Return(sumR);
            ArrayPool<float>.Shared.Return(sumG);
            ArrayPool<float>.Shared.Return(sumB);
            ArrayPool<float>.Shared.Return(sumW);
        }
    }

    private static void FlushBand(byte[] output, ImagePixelFormat format, int outWidth,
        int baseRow, int rows, float[] sumR, float[] sumG, float[] sumB, float[] sumW)
    {
        int bpp = ImagePixels.BytesPerPixel(format);
        bool swap = !ImagePixels.IsRgb(format);
        int stride = outWidth * bpp;
        for (int r = 0; r < rows; r++)
        {
            int src = r * outWidth;
            int dst = (baseRow + r) * stride;
            for (int x = 0; x < outWidth; x++, src++, dst += bpp)
            {
                float w = sumW[src];
                if (w <= 0) continue;
                float inv = 1f / w;
                byte c0 = ToByte(sumR[src] * inv);
                byte c1 = ToByte(sumG[src] * inv);
                byte c2 = ToByte(sumB[src] * inv);
                output[dst] = swap ? c2 : c0;
                output[dst + 1] = c1;
                output[dst + 2] = swap ? c0 : c2;
                if (bpp == 4) output[dst + 3] = 255;
            }
        }
    }

    private static void BlendTile(ReadOnlySpan<float> rgb, int tw, int th, int x0, int y0,
        int width, int height, int overlap, float[] sumR, float[] sumG, float[] sumB, float[] sumW,
        int outWidth, int outYOffset)
    {
        int ow = tw * ScaleFactor;
        int oh = th * ScaleFactor;
        int outX = x0 * ScaleFactor;
        int overlapOut = overlap * ScaleFactor;

        float[] wxArr = new float[ow];
        float[] wyArr = new float[oh];
        BuildRamp(wxArr, ow, x0 > 0 ? overlapOut : 0, x0 + tw < width ? overlapOut : 0);
        BuildRamp(wyArr, oh, y0 > 0 ? overlapOut : 0, y0 + th < height ? overlapOut : 0);

        for (int y = 0; y < oh; y++)
        {
            int dst = (outYOffset + y) * outWidth + outX;
            int src = y * ow * 3;
            float wyv = wyArr[y];
            for (int x = 0; x < ow; x++, src += 3, dst++)
            {
                float w = wxArr[x] * wyv;
                if (w <= 0) continue;
                sumR[dst] += rgb[src] * w;
                sumG[dst] += rgb[src + 1] * w;
                sumB[dst] += rgb[src + 2] * w;
                sumW[dst] += w;
            }
        }
    }

    /// <summary>Linear ramp: weight (d + 0.5) / overlap at an overlapped edge, 1 in the interior.</summary>
    private static void BuildRamp(float[] ramp, int length, int left, int right)
    {
        for (int i = 0; i < length; i++)
        {
            float w = 1f;
            if (left > 0) w = MathF.Min(w, (i + 0.5f) / left);
            if (right > 0) w = MathF.Min(w, (length - i - 0.5f) / right);
            ramp[i] = w;
        }
    }

    private int ResolveTileSize()
    {
        int tile = _options.TileSize;
        if (tile < 32) throw new ArgumentOutOfRangeException(nameof(AnimeJaNaiOptions.TileSize), "TileSize must be at least 32.");
        return tile - tile % 2; // the 2x pixel-shuffle/model skip align on even source pixels
    }

    private static int[] AxisStarts(int length, int tile, int step)
    {
        if (length <= tile) return [0];
        List<int> starts = new();
        int last = length - tile;
        for (int p = 0; p < last; p += step) starts.Add(p);
        starts.Add(last);
        return [.. starts];
    }

    private static void FillInput(Span<float> input, ReadOnlySpan<byte> source, int width, int height,
        int stride, ImagePixelFormat format, int x0, int y0, int tw, int th)
    {
        int bpp = ImagePixels.BytesPerPixel(format);
        bool rgb = ImagePixels.IsRgb(format);
        const float scale = 1f / 255f;
        for (int y = 0; y < th; y++)
        {
            int src = (y0 + y) * stride + x0 * bpp;
            int dst = y * tw * 3;
            for (int x = 0; x < tw; x++, src += bpp, dst += 3)
            {
                byte c0 = source[src], c1 = source[src + 1], c2 = source[src + 2];
                input[dst] = (rgb ? c0 : c2) * scale;
                input[dst + 1] = c1 * scale;
                input[dst + 2] = (rgb ? c2 : c0) * scale;
            }
        }
    }

    private static void WriteRgb(ReadOnlySpan<float> rgb, int outWidth, int outHeight, byte[] output,
        ImagePixelFormat format)
    {
        int bpp = ImagePixels.BytesPerPixel(format);
        bool swap = !ImagePixels.IsRgb(format);
        int dst = 0;
        int count = outWidth * outHeight;
        for (int i = 0, src = 0; i < count; i++, src += 3, dst += bpp)
        {
            byte c0 = ToByte(rgb[src]);
            byte c1 = ToByte(rgb[src + 1]);
            byte c2 = ToByte(rgb[src + 2]);
            output[dst] = swap ? c2 : c0;
            output[dst + 1] = c1;
            output[dst + 2] = swap ? c0 : c2;
            if (bpp == 4) output[dst + 3] = 255;
        }
    }

    private static byte ToByte(float value)
    {
        int v = (int)(value * 255f + 0.5f);
        return v <= 0 ? (byte)0 : v >= 255 ? (byte)255 : (byte)v;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(AnimeJaNaiUpscaler));
    }

    /// <summary>Releases the pooled sessions and their native arenas.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _engine.Dispose();
    }
}
