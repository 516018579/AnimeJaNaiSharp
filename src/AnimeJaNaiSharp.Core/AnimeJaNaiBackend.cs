namespace AnimeJaNaiSharp;

/// <summary>Device family that executes the ONNX graph.</summary>
public enum AnimeJaNaiBackend
{
    /// <summary>
    /// Pick the fastest usable backend: Metal on Apple Silicon, Vulkan on GPUs with fp16 matrix
    /// cores or wide subgroups, CPU everywhere else (the same rule SimdPaddleOCR uses).
    /// </summary>
    Auto = 0,

    /// <summary>The portable vectorized CPU engine (works everywhere, no GPU requirement).</summary>
    Cpu = 1,

    /// <summary>
    /// The Vulkan backend of SimdOnnx: talks to the system Vulkan loader (<c>vulkan-1.dll</c> /
    /// <c>libvulkan.so.1</c>) and runs SPIR-V compute shaders. Windows, Linux and Android.
    /// </summary>
    Vulkan = 2,

    /// <summary>
    /// The Metal backend of SimdOnnx: talks to the system Metal framework through the Objective-C
    /// runtime and compiles its compute kernels at load time. macOS on Apple Silicon.
    /// </summary>
    Metal = 3,
}
