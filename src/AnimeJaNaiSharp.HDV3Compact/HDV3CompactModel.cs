using System;
using System.IO;

namespace AnimeJaNaiSharp.HDV3Compact;

/// <summary>
/// The embedded <c>2x_AnimeJaNai_HD_V3_Compact.onnx</c> model (2.4 MB), hD V3 Compact: balanced quality and speed (recommended default).
/// Load it with the <c>AnimeJaNaiSharp.Core</c> upscaler.
/// </summary>
public static class HDV3CompactModel
{
    /// <summary>Manifest resource name of the embedded ONNX model.</summary>
    public const string ResourceName = "AnimeJaNaiSharp.HDV3Compact.2x_AnimeJaNai_HD_V3_Compact.onnx";

    /// <summary>Opens a forward-only stream over the embedded ONNX model.</summary>
    public static Stream OpenRead()
        => typeof(HDV3CompactModel).Assembly.GetManifestResourceStream(ResourceName)
           ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");
}
