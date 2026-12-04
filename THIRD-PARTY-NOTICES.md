# Third-Party Notices

This project redistributes no third-party binaries in source form except the sources of
[SimdOnnx](https://github.com/sdcb/SimdOnnx), which are compiled into the library assembly, and the
AnimeJaNai model files fetched by `scripts/download-model.sh`.

## SimdOnnx

- Copyright (c) sdcb and contributors.
- License: MIT — https://github.com/sdcb/SimdOnnx/blob/main/LICENSE
- Vendored under `external/SimdOnnx` and compiled into `Simd.AnimeJaNaiSharp.dll` as internal types via
  `Sdcb.SimdOnnx.Sources.props`.

## AnimeJaNai HD V3 models

- Author: the-database — https://github.com/the-database/mpv-AnimeJaNai
- Distributed in the GitHub release `3.0.0` asset `2x_AnimeJaNai_HD_V3_ModelsOnly.zip`.
- The upstream repository declares its license as "Other" (no SPDX identifier); the model weights are
  not accompanied by an explicit license file. **They are not covered by this project's Apache-2.0
  license.** Review the upstream terms and use them accordingly; they are downloaded by the user, not
  redistributed here.

## SkiaSharp (example only)

- Copyright (c) Microsoft Corporation / Mono Project.
- License: MIT — https://github.com/mono/SkiaSharp/blob/main/LICENSE.md
- Only referenced by `examples/SkiaSharp.Console`; the library itself has no third-party runtime dependency.
