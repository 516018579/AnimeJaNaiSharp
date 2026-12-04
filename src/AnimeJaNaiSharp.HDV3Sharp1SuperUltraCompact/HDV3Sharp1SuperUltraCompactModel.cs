using System;
using System.IO;

using AnimeJaNaiSharp;

namespace AnimeJaNaiSharp.HDV3Sharp1SuperUltraCompact;

/// <summary>
/// The embedded <c>2x_AnimeJaNai_HD_V3Sharp1_SuperUltraCompact.onnx</c> model (185 KB), HD V3 Sharp1 SuperUltraCompact: sharpened, fastest variant.
/// Load it with the <c>AnimeJaNaiSharp.Core</c> upscaler.
/// </summary>
public static class HDV3Sharp1SuperUltraCompactModel
{
    /// <summary>Manifest resource name of the embedded ONNX model.</summary>
    public const string ResourceName = "AnimeJaNaiSharp.HDV3Sharp1SuperUltraCompact.2x_AnimeJaNai_HD_V3Sharp1_SuperUltraCompact.onnx";

    /// <summary>Opens a forward-only stream over the embedded ONNX model.</summary>
    public static Stream OpenRead()
        => typeof(HDV3Sharp1SuperUltraCompactModel).Assembly.GetManifestResourceStream(ResourceName)
           ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");

    /// <summary>Creates an upscaler over the embedded model with default options.</summary>
    public static AnimeJaNaiUpscaler Create() => AnimeJaNaiUpscaler.Load(OpenRead());

    /// <summary>Creates an upscaler over the embedded model with the given options.</summary>
    public static AnimeJaNaiUpscaler Create(AnimeJaNaiOptions options) => AnimeJaNaiUpscaler.Load(OpenRead(), options);
}
