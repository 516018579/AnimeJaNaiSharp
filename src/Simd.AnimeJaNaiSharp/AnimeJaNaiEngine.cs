using System.Buffers;

namespace Simd.AnimeJaNaiSharp;

/// <summary>
/// One <see cref="AnimeJaNaiEngine"/> session: the compiled model, a small session pool and the
/// per-run input/output conversion. Sessions are reused so the grow-only native arena is not
/// re-allocated for every tile.
/// </summary>
internal sealed class AnimeJaNaiEngine : IDisposable
{
    private Sdcb.SimdOnnx.Engine.CpuModel _model;
    private readonly Sdcb.SimdOnnx.Engine.CompileOptions _compileOptions;
    private readonly int _threads;
    private readonly Stack<Sdcb.SimdOnnx.Engine.CpuSession> _idle = new();
    private readonly object _gate = new();
    private bool _disposed;

    internal AnimeJaNaiEngine(Sdcb.SimdOnnx.Onnx.OnnxModel onnx, int threads)
    {
        // Channels-last plan with physical (NHWC) graph I/O: the interleaved source pixels and the
        // upscaled output need no layout conversion at either end.
        _compileOptions = new Sdcb.SimdOnnx.Engine.CompileOptions(Nhwc: true, PhysicalIo: true);
        Volatile.Write(ref _model, new Sdcb.SimdOnnx.Engine.CpuModel(onnx, _compileOptions));
        _threads = threads < 0 ? throw new ArgumentOutOfRangeException(nameof(threads)) : threads;
    }

    /// <summary>Rejects models that are not the 2x RGB generator this class drives.</summary>
    internal static void Validate(Sdcb.SimdOnnx.Onnx.OnnxModel onnx)
    {
        if (onnx.Graph.Inputs.Count == 0) throw new InvalidDataException("The ONNX graph has no inputs.");
        if (onnx.Graph.Outputs.Count == 0) throw new InvalidDataException("The ONNX graph has no outputs.");
        Sdcb.SimdOnnx.Onnx.OnnxValueInfoData input = onnx.Graph.Inputs[0];
        int[]? shape = input.Shape;
        if (input.ElementType != 1 || shape is not { Length: 4 } || shape[1] != 3)
            throw new InvalidDataException("The model input must be a 4-D float tensor shaped [N, 3, H, W].");
        Sdcb.SimdOnnx.Onnx.OnnxValueInfoData output = onnx.Graph.Outputs[0];
        if (output.ElementType != 1 || output.Shape is not { Length: 4 } || output.Shape[1] != 3)
            throw new InvalidDataException("The model output must be a 4-D float tensor shaped [N, 3, H, W].");
    }

    internal Sdcb.SimdOnnx.Engine.CpuSession RentSession()
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            if (_idle.Count > 0) return _idle.Pop();
        }
        return new Sdcb.SimdOnnx.Engine.CpuSession(_model) { Threads = _threads };
    }

    internal void ReturnSession(Sdcb.SimdOnnx.Engine.CpuSession session)
    {
        lock (_gate)
        {
            if (!_disposed)
            {
                _idle.Push(session);
                return;
            }
        }
        session.Dispose();
    }

    /// <summary>Binds the tile shape (compiling its plan the first time) and returns the writable input.</summary>
    internal Span<float> Prepare(Sdcb.SimdOnnx.Engine.CpuSession session, int height, int width)
    {
        session.Reshape([1, 3, height, width], _model);
        return session.Input;
    }

    /// <summary>Runs the bound shape; the returned span is NHWC <c>[1, h*2, w, 3]</c> and is valid until the
    /// session runs again.</summary>
    internal ReadOnlySpan<float> Run(Sdcb.SimdOnnx.Engine.CpuSession session) => session.Run();

    /// <summary>Rough arena need of one inference pass: the observed cost of this generator is about
    /// 0.5 KiB per source pixel.</summary>
    private const long ArenaBytesPerPixel = 512;

    /// <summary>
    /// Estimated arena bytes of a full-image plan, used to decide between one pass and tiles. Returns
    /// <see cref="long.MaxValue"/> when the image cannot fit <paramref name="budget"/> at the rough
    /// per-pixel cost, so huge inputs are never planned (planning a 4K image is slow and pointless).
    /// </summary>
    internal long EstimateArenaBytes(int height, int width, long budget)
    {
        long rough = (long)height * width * ArenaBytesPerPixel;
        // Never plan an image whose plan would not fit an int-sized arena: the engine's per-node
        // sizes overflow long before that, so the result would be meaningless.
        if (rough > budget || rough > MaxPlanArenaBytes) return long.MaxValue;
        try
        {
            Sdcb.SimdOnnx.Engine.ExecPlan plan = _model.Plan([1, 3, height, width]);
            long bytes = plan.ArenaFloats * sizeof(float);
            return bytes <= 0 ? long.MaxValue : bytes;
        }
        catch (Exception)
        {
            // A graph that cannot even be planned at this size cannot be run at this size.
            return long.MaxValue;
        }
    }

    /// <summary>Largest full-image plan this class is willing to compile (and the engine can represent).</summary>
    private const long MaxPlanArenaBytes = 2L * 1024 * 1024 * 1024;

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            while (_idle.Count > 0) _idle.Pop().Dispose();
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(AnimeJaNaiUpscaler));
    }
}
