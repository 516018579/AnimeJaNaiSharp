using Sdcb.SimdOnnx.Backends.Metal;
using Sdcb.SimdOnnx.Backends.Vulkan;
using Sdcb.SimdOnnx.Engine;

namespace AnimeJaNaiSharp;

/// <summary>One bound inference pass: interleaved NHWC input in, interleaved NHWC output out.</summary>
internal interface IEngineSession : IDisposable
{
    /// <summary>Writable NHWC input of the bound source shape (<c>[1, h, w, 3]</c> floats).</summary>
    Span<float> Input { get; }

    /// <summary>Runs the bound shape and returns NHWC <c>[1, h*2, w*2, 3]</c> floats.</summary>
    ReadOnlySpan<float> Run();
}

internal sealed class CpuEngineSession(CpuSession session) : IEngineSession
{
    public Span<float> Input => session.Input;

    public ReadOnlySpan<float> Run() => session.Run();

    public void Dispose() => session.Dispose();
}

/// <summary>A Vulkan session for one fixed source shape.</summary>
internal sealed class VkEngineSession : IEngineSession
{
    private readonly VkInferenceSession _session;

    public VkEngineSession(VkInferenceSession session, long key)
    {
        _session = session;
        Key = key;
    }

    internal long Key { get; }

    public Span<float> Input => _session.Input;

    public ReadOnlySpan<float> Run()
    {
        _session.Run();
        return _session.Output;
    }

    public void Dispose() => _session.Dispose();
}

/// <summary>A Metal session for one fixed source shape.</summary>
internal sealed class MtlEngineSession : IEngineSession
{
    private readonly MtlInferenceSession _session;

    public MtlEngineSession(MtlInferenceSession session, long key)
    {
        _session = session;
        Key = key;
    }

    internal long Key { get; }

    public Span<float> Input => _session.Input;

    public ReadOnlySpan<float> Run()
    {
        _session.Run();
        return _session.Output;
    }

    public void Dispose() => _session.Dispose();
}
