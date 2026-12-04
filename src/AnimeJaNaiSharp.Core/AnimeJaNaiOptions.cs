namespace AnimeJaNaiSharp;

/// <summary>
/// Options for <see cref="AnimeJaNaiUpscaler"/>. All members are safe to reuse across
/// <see cref="AnimeJaNaiUpscaler.Upscale"/> calls.
/// </summary>
public sealed record AnimeJaNaiOptions
{
    /// <summary>
    /// Device family that runs the model. <see cref="AnimeJaNaiBackend.Auto"/> (default) uses
    /// <see cref="AnimeJaNaiBackend.Metal"/> on Apple Silicon and
    /// <see cref="AnimeJaNaiBackend.Vulkan"/> on GPUs with fp16 matrix cores, falling back to the
    /// vectorized CPU engine elsewhere; <see cref="AnimeJaNaiBackend.Vulkan"/> or
    /// <see cref="AnimeJaNaiBackend.Metal"/> request one backend explicitly.
    /// </summary>
    public AnimeJaNaiBackend Backend { get; init; } = AnimeJaNaiBackend.Auto;

    /// <summary>
    /// Intra-op thread budget of one inference run. <c>0</c> (default) lets the engine use the
    /// process default (one worker per core). Concurrency across <c>Upscale</c> calls is independent
    /// of this value: every concurrent call runs with its own session.
    /// </summary>
    public int ThreadCount { get; init; }

    /// <summary>
    /// Preferred tile edge, in <em>source</em> pixels, used when the whole image does not fit the
    /// <see cref="MaxArenaBytes"/> budget. Rounded down to an even number (the model's 2x
    /// pixel-shuffle and nearest-neighbour skip are cleanly aligned on even tiles); must be at
    /// least 32.
    /// </summary>
    public int TileSize { get; init; } = 512;

    /// <summary>Overlap between neighbouring tiles, in source pixels. Bigger overlaps hide tile seams
    /// better at the cost of extra inference work: 32 already covers most of the generator's
    /// receptive field, while 8 shows measurable seams on high-frequency content.</summary>
    public int TileOverlap { get; init; } = 32;

    /// <summary>
    /// Upper bound of one inference arena. The AnimeJaNai HD V3 Compact generator needs roughly
    /// 0.5 KiB of arena per source pixel (a 512x512 tile is about 128 MiB), so this budget decides
    /// whether the whole image runs in one pass or is split into tiles.
    /// </summary>
    public long MaxArenaBytes { get; init; } = 512L * 1024 * 1024;

    /// <summary>
    /// True to always process tile by tile even when the whole image fits, so peak memory is
    /// bounded by <see cref="TileSize"/> regardless of the input size.
    /// </summary>
    public bool ForceTiling { get; init; }
}
