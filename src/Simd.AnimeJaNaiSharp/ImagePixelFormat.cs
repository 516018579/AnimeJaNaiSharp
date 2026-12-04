namespace Simd.AnimeJaNaiSharp;

/// <summary>
/// Interleaved pixel layout of the source image passed to <see cref="AnimeJaNaiUpscaler.Upscale"/>.
/// The upscaler reads the source in place while converting it to the model's normalized
/// channels-last float input, so no extra intermediate image is allocated.
/// </summary>
public enum ImagePixelFormat
{
    /// <summary>3 bytes, B,G,R. OpenCV / GDI+ 24bpp memory order.</summary>
    Bgr24 = 0,

    /// <summary>3 bytes, R,G,B. PNG / most browser decoders' memory order.</summary>
    Rgb24 = 1,

    /// <summary>4 bytes, B,G,R,A. Alpha ignored (the output alpha is set to 255). Skia / GDI+ 32bpp.</summary>
    Bgra32 = 2,

    /// <summary>4 bytes, R,G,B,A. Alpha ignored (the output alpha is set to 255).</summary>
    Rgba32 = 3,
}

internal static class ImagePixels
{
    internal static int BytesPerPixel(ImagePixelFormat format) => format switch
    {
        ImagePixelFormat.Bgr24 or ImagePixelFormat.Rgb24 => 3,
        ImagePixelFormat.Bgra32 or ImagePixelFormat.Rgba32 => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(format)),
    };

    /// <summary>True when the model's R,G,B channels map directly (no swizzle).</summary>
    internal static bool IsRgb(ImagePixelFormat format) =>
        format is ImagePixelFormat.Rgb24 or ImagePixelFormat.Rgba32;

    internal static int ResolveStride(int width, int stride, ImagePixelFormat format)
    {
        int bpp = BytesPerPixel(format);
        int packed = checked(width * bpp);
        if (stride == 0) return packed;
        if (stride < packed) throw new ArgumentException("Source stride is smaller than width * bytes per pixel.", nameof(stride));
        return stride;
    }

    /// <summary>Validates the source image and returns the resolved stride (0 means tightly packed rows).</summary>
    internal static int ValidateSource(ReadOnlySpan<byte> source, int width, int height, int stride, ImagePixelFormat format)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width), "Width must be positive.");
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height), "Height must be positive.");
        if (stride < 0) throw new ArgumentOutOfRangeException(nameof(stride), "Stride must not be negative.");
        if (!Enum.IsDefined(format)) throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown pixel format.");
        stride = ResolveStride(width, stride, format);
        long required = (long)stride * (height - 1) + (long)width * BytesPerPixel(format);
        if (source.Length < required)
            throw new ArgumentException($"The source buffer is too small: {source.Length} bytes, {required} required.", nameof(source));
        return stride;
    }
}
