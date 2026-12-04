namespace Simd.AnimeJaNaiSharp;

/// <summary>
/// The upscaled image returned by <see cref="AnimeJaNaiUpscaler.Upscale"/>. Pixels are tightly packed
/// (row stride = <see cref="Width"/> * bytes per pixel) in the requested <see cref="ImagePixelFormat"/>.
/// </summary>
public sealed class SuperResolutionResult
{
    internal SuperResolutionResult(byte[] pixels, int width, int height, ImagePixelFormat format)
    {
        Pixels = pixels;
        Width = width;
        Height = height;
        Format = format;
        Stride = checked(width * ImagePixels.BytesPerPixel(format));
    }

    /// <summary>The upscaled pixels, tightly packed.</summary>
    public byte[] Pixels { get; }

    /// <summary>Width of the upscaled image (<see cref="AnimeJaNaiUpscaler.ScaleFactor"/> times the source width).</summary>
    public int Width { get; }

    /// <summary>Height of the upscaled image (<see cref="AnimeJaNaiUpscaler.ScaleFactor"/> times the source height).</summary>
    public int Height { get; }

    /// <summary>Row stride of <see cref="Pixels"/> in bytes (tightly packed).</summary>
    public int Stride { get; }

    /// <summary>Pixel layout of <see cref="Pixels"/>; the same layout as the source image.</summary>
    public ImagePixelFormat Format { get; }

    /// <summary>Upscaling factor applied to the source image.</summary>
    public int Scale => AnimeJaNaiUpscaler.ScaleFactor;

    /// <summary>Converts the result to RGB24 regardless of <see cref="Format"/>.</summary>
    public SuperResolutionResult ToRgb24()
    {
        if (Format == ImagePixelFormat.Rgb24) return this;
        byte[] rgb = new byte[checked(Width * 3 * Height)];
        int srcBpp = ImagePixels.BytesPerPixel(Format);
        bool swap = Format != ImagePixelFormat.Rgb24 && Format != ImagePixelFormat.Rgba32;
        for (int y = 0; y < Height; y++)
        {
            int src = y * Stride;
            int dst = y * Width * 3;
            for (int x = 0; x < Width; x++)
            {
                byte c0 = Pixels[src], c1 = Pixels[src + 1], c2 = Pixels[src + 2];
                rgb[dst] = swap ? c2 : c0;
                rgb[dst + 1] = c1;
                rgb[dst + 2] = swap ? c0 : c2;
                src += srcBpp;
                dst += 3;
            }
        }
        return new SuperResolutionResult(rgb, Width, Height, ImagePixelFormat.Rgb24);
    }
}
