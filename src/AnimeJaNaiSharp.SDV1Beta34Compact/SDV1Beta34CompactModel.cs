using System;
using System.IO;

namespace AnimeJaNaiSharp.SDV1Beta34Compact;

/// <summary>
/// The embedded <c>2x_AnimeJaNai_SD_V1beta34_Compact.onnx</c> model (2.4 MB), sD V1 beta34 Compact: tuned for low-resolution SD sources.
/// Load it with the <c>AnimeJaNaiSharp.Core</c> upscaler.
/// </summary>
public static class SDV1Beta34CompactModel
{
    /// <summary>Manifest resource name of the embedded ONNX model.</summary>
    public const string ResourceName = "AnimeJaNaiSharp.SDV1Beta34Compact.2x_AnimeJaNai_SD_V1beta34_Compact.onnx";

    /// <summary>Opens a forward-only stream over the embedded ONNX model.</summary>
    public static Stream OpenRead()
        => typeof(SDV1Beta34CompactModel).Assembly.GetManifestResourceStream(ResourceName)
           ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");
}
