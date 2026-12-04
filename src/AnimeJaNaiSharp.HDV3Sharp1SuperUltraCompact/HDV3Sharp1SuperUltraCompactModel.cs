using System;
using System.IO;

namespace AnimeJaNaiSharp.HDV3Sharp1SuperUltraCompact;

/// <summary>
/// The embedded <c>2x_AnimeJaNai_HD_V3Sharp1_SuperUltraCompact.onnx</c> model (185 KB), hD V3 Sharp1 SuperUltraCompact: sharpened, fastest variant.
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
}
