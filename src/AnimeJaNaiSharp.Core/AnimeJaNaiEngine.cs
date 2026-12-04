using System.Buffers;
using System.Runtime.InteropServices;

using Sdcb.SimdOnnx.Backends;
using Sdcb.SimdOnnx.Backends.Metal;
using Sdcb.SimdOnnx.Backends.Vulkan;
using Sdcb.SimdOnnx.Engine;
using Sdcb.SimdOnnx.Onnx;

namespace AnimeJaNaiSharp;

/// <summary>
/// One <see cref="AnimeJaNaiEngine"/> session: the compiled model, a small session pool and the
/// per-run input/output conversion. Sessions are reused so the grow-only native arena is not
/// re-allocated for every tile.
/// <para>
/// The engine runs on the CPU (<see cref="AnimeJaNaiBackend.Cpu"/>) or, when a usable device is
/// found, on the Vulkan / Metal backend of SimdOnnx. GPU sessions are bound to one source shape, so
/// they are cached per shape and the least recently used shapes are evicted.
/// </para>
/// </summary>
internal sealed class AnimeJaNaiEngine : IDisposable
{
    private CpuModel? _model;                    // CPU plans, null on a GPU backend
    private CompileOptions _compileOptions;      // CPU plan options, or GPU plan options
    private readonly OnnxModel _onnx = null!;
    private readonly int _threads;
    private readonly Stack<CpuEngineSession> _idleCpu = new();
    private readonly Dictionary<long, Stack<IEngineSession>> _idleGpu = new();
    private readonly LinkedList<long> _gpuOrder = new();
    private VkBackend? _vk;
    private MetalBackend? _mtl;
    private readonly object _gate = new();
    private int _cachedGpuSessions;
    private bool _disposed;

    /// <summary>Largest number of idle GPU sessions kept for shape reuse.</summary>
    private const int MaxCachedGpuSessions = 8;

    internal AnimeJaNaiEngine(OnnxModel onnx, int threads, AnimeJaNaiBackend backend)
    {
        _onnx = onnx;
        _threads = threads < 0 ? throw new ArgumentOutOfRangeException(nameof(threads)) : threads;
        (Backend, _vk, _mtl, DeviceName, FallbackReason) = SelectBackend(backend);
        if (Backend == AnimeJaNaiBackend.Cpu)
        {
            // Channels-last plan with physical (NHWC) graph I/O: the interleaved source pixels and
            // the upscaled output need no layout conversion at either end.
            _compileOptions = new CompileOptions(Nhwc: true, PhysicalIo: true);
            _model = new CpuModel(onnx, _compileOptions);
        }
        else
        {
            _compileOptions = new CompileOptions(Nhwc: true, PhysicalIo: true,
                Target: Backend == AnimeJaNaiBackend.Vulkan ? PlanTarget.Vulkan : PlanTarget.Metal);
            if (!VerifyGpu(out string? error) && backend == AnimeJaNaiBackend.Auto)
            {
                DisposeGpuBackend();
                FallbackReason = error;
                Backend = AnimeJaNaiBackend.Cpu;
                DeviceName = null;
                _compileOptions = new CompileOptions(Nhwc: true, PhysicalIo: true);
                _model = new CpuModel(onnx, _compileOptions);
            }
        }
    }

    /// <summary>The backend this engine actually runs on (never <see cref="AnimeJaNaiBackend.Auto"/>).</summary>
    internal AnimeJaNaiBackend Backend { get; private set; }

    /// <summary>Driver-reported GPU name; <c>null</c> on the CPU backend.</summary>
    internal string? DeviceName { get; private set; }

    /// <summary>Why <see cref="AnimeJaNaiBackend.Auto"/> stayed on the CPU, when it did.</summary>
    internal string? FallbackReason { get; private set; }

    /// <summary>True when the engine owns a GPU device (sessions are per-shape).</summary>
    private bool IsGpu => Backend is AnimeJaNaiBackend.Vulkan or AnimeJaNaiBackend.Metal;

    private (AnimeJaNaiBackend Backend, VkBackend? Vk, MetalBackend? Mtl, string? Device, string? FallbackReason)
        SelectBackend(AnimeJaNaiBackend requested)
    {
        switch (requested)
        {
            case AnimeJaNaiBackend.Cpu:
                return (AnimeJaNaiBackend.Cpu, null, null, null, null);

            case AnimeJaNaiBackend.Vulkan:
                if (VkBackend.TryGetDefault(out VkBackend? vk))
                    return (AnimeJaNaiBackend.Vulkan, vk, null, vk.DeviceName, null);
                throw new PlatformNotSupportedException(
                    "The Vulkan backend was requested but no usable Vulkan device was found.");

            case AnimeJaNaiBackend.Metal:
                if (OperatingSystem.IsMacOS() && MetalBackend.TryGetDefault(out MetalBackend? mtl))
                    return (AnimeJaNaiBackend.Metal, null, mtl, mtl.DeviceName, null);
                throw new PlatformNotSupportedException(
                    "The Metal backend was requested but no usable Metal device was found (macOS on Apple Silicon only).");

            case AnimeJaNaiBackend.Auto:
                if (AppleSilicon && MetalBackend.TryGetDefault(out MetalBackend? autoMetal))
                    return (AnimeJaNaiBackend.Metal, null, autoMetal, autoMetal.DeviceName, null);
                if (VkBackend.TryGetDefault(out VkBackend? autoVk))
                {
                    GpuDeviceInfo d = autoVk.Device;
                    // Same policy as SimdPaddleOCR: a plain integrated GPU without fp16 matrix
                    // cores is usually slower than the vectorized CPU path.
                    if (d.CooperativeMatrixFp16 || d.SubgroupSizeMin >= 64)
                        return (AnimeJaNaiBackend.Vulkan, autoVk, null, autoVk.DeviceName, null);
                    return (AnimeJaNaiBackend.Cpu, null, null, null,
                        $"The Vulkan device '{d.Name}' has no fp16 matrix cores and narrow subgroups; the CPU engine is faster.");
                }
                return (AnimeJaNaiBackend.Cpu, null, null, null, "No usable GPU backend was found.");

            default:
                throw new ArgumentOutOfRangeException(nameof(requested), requested, "Unknown backend.");
        }
    }

    private static bool AppleSilicon =>
        OperatingSystem.IsMacOS() && RuntimeInformation.ProcessArchitecture == Architecture.Arm64;

    /// <summary>Compiles and runs a tiny plan so a broken device/graph combination is caught at load
    /// time and <see cref="AnimeJaNaiBackend.Auto"/> can fall back to the CPU.</summary>
    private bool VerifyGpu(out string? error)
    {
        const int size = 16;
        try
        {
            using IEngineSession session = CreateGpuSession(size, size);
            session.Input.Clear();
            ReadOnlySpan<float> output = session.Run();
            int expected = size * 2 * size * 2 * 3;
            if (output.Length != expected)
            {
                error = $"The GPU model returned {output.Length} floats, expected {expected}.";
                return false;
            }
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>Rejects models that are not the 2x RGB generator this class drives.</summary>
    internal static void Validate(OnnxModel onnx)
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

    /// <summary>Rents a session bound to the given source shape: a CPU session is reshaped on the
    /// spot, a GPU session is taken from (or added to) the per-shape cache.</summary>
    internal IEngineSession RentSession(int height, int width)
    {
        if (!IsGpu)
        {
            CpuModel model = _model!;
            var session = new CpuSession(model) { Threads = _threads };
            session.Reshape([1, 3, height, width], model);
            return new CpuEngineSession(session);
        }

        long key = ShapeKey(height, width);
        lock (_gate)
        {
            ThrowIfDisposed();
            if (_idleGpu.TryGetValue(key, out Stack<IEngineSession>? stack) && stack.Count > 0)
            {
                _cachedGpuSessions--;
                TouchShape(key);
                return stack.Pop();
            }
        }
        return CreateGpuSession(height, width);
    }

    private IEngineSession CreateGpuSession(int height, int width)
    {
        int[] shape = [1, 3, height, width];
        long key = ShapeKey(height, width);
        return Backend == AnimeJaNaiBackend.Vulkan
            ? new VkEngineSession(_vk!.NewSession(_onnx, shape, _compileOptions), key)
            : new MtlEngineSession(_mtl!.NewSession(_onnx, shape, _compileOptions), key);
    }

    internal void ReturnSession(IEngineSession session)
    {
        lock (_gate)
        {
            if (!_disposed)
            {
                if (session is CpuEngineSession cpu)
                {
                    _idleCpu.Push(cpu);
                    return;
                }
                long key = session switch
                {
                    VkEngineSession vk => vk.Key,
                    MtlEngineSession mtl => mtl.Key,
                    _ => throw new InvalidOperationException("A GPU session has no shape key."),
                };
                PushGpu(key, session);
                return;
            }
        }
        session.Dispose();
    }

    private void PushGpu(long key, IEngineSession session)
    {
        if (!_idleGpu.TryGetValue(key, out Stack<IEngineSession>? stack))
        {
            stack = new Stack<IEngineSession>();
            _idleGpu.Add(key, stack);
        }
        stack.Push(session);
        _cachedGpuSessions++;
        TouchShape(key);
        EvictGpuSessions();
    }

    private void EvictGpuSessions()
    {
        while (_cachedGpuSessions > MaxCachedGpuSessions && _gpuOrder.First is { } node)
        {
            long key = node.Value;
            if (_idleGpu.TryGetValue(key, out Stack<IEngineSession>? stack) && stack.Count > 0)
            {
                stack.Pop().Dispose();
                _cachedGpuSessions--;
                if (stack.Count == 0)
                {
                    _idleGpu.Remove(key);
                    _gpuOrder.Remove(node);
                }
                continue;
            }
            _idleGpu.Remove(key);
            _gpuOrder.Remove(node);
        }
    }

    private void TouchShape(long key)
    {
        if (_gpuOrder.Find(key) is { } node) _gpuOrder.Remove(node);
        _gpuOrder.AddLast(key);
    }

    private static long ShapeKey(int height, int width) => ((long)height << 32) | (uint)width;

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
        if (IsGpu) return rough;
        try
        {
            ExecPlan plan = _model!.Plan([1, 3, height, width]);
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
            while (_idleCpu.Count > 0) _idleCpu.Pop().Dispose();
            foreach (Stack<IEngineSession> stack in _idleGpu.Values)
                while (stack.Count > 0) stack.Pop().Dispose();
            _idleGpu.Clear();
            _cachedGpuSessions = 0;
            DisposeGpuBackend();
        }
    }

    private void DisposeGpuBackend()
    {
        _vk = null;
        _mtl = null;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(AnimeJaNaiUpscaler));
    }
}
