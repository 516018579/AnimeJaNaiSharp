using System;
using System.IO;

namespace AnimeJaNaiSharp.HDV3Sharp1UltraCompact;

/// <summary>
/// The embedded <c>2x_AnimeJaNai_HD_V3Sharp1_UltraCompact.onnx</c> model (1.2 MB), hD V3 Sharp1 UltraCompact: sharpened, lighter variant.
/// Load it with the <c>AnimeJaNaiSharp.Core</c> upscaler.
/// </summary>
public static class HDV3Sharp1UltraCompactModel
{
    /// <summary>Manifest resource name of the embedded ONNX model.</summary>
    public const string ResourceName = "AnimeJaNaiSharp.HDV3Sharp1UltraCompact.2x_AnimeJaNai_HD_V3Sharp1_UltraCompact.onnx";

    /// <summary>Opens a forward-only stream over the embedded ONNX model.</summary>
    public static Stream OpenRead()
        => typeof(HDV3Sharp1UltraCompactModel).Assembly.GetManifestResourceStream(ResourceName)
           ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");
}
