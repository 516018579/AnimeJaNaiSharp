using System;
using System.IO;

using AnimeJaNaiSharp;

namespace AnimeJaNaiSharp.SDV1Beta34Compact;

/// <summary>
/// The embedded <c>2x_AnimeJaNai_SD_V1beta34_Compact.onnx</c> model (2.4 MB), SD V1 beta34 Compact: tuned for low-resolution SD sources.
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

    /// <summary>Creates an upscaler over the embedded model with default options.</summary>
    public static AnimeJaNaiUpscaler Create() => AnimeJaNaiUpscaler.Load(OpenRead());

    /// <summary>Creates an upscaler over the embedded model with the given options.</summary>
    public static AnimeJaNaiUpscaler Create(AnimeJaNaiOptions options) => AnimeJaNaiUpscaler.Load(OpenRead(), options);
}
