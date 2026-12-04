# Models

本目录用于存放 AnimeJaNai HD V3 的 2x 超分 ONNX 模型（**不随仓库分发**，用脚本下载）：

```bash
GH_PROXY=https://gh-proxy.com/ ./scripts/download-model.sh
```

脚本从 [the-database/mpv-AnimeJaNai](https://github.com/the-database/mpv-AnimeJaNai) 的
release `3.0.0` 资产 `2x_AnimeJaNai_HD_V3_ModelsOnly.zip` 中解出全部 `*.onnx`。

构建时每个模型会被相应 `src/AnimeJaNaiSharp.<模型名>/` 项目以 `EmbeddedResource` 嵌入该包的 DLL，
所以这里的 `.onnx` 只是构建输入，不随仓库提交。

| 文件 | 大小 | 说明 |
| --- | --- | --- |
| `2x_AnimeJaNai_HD_V3_Compact.onnx` | 2.4 MB | HD V3，画质/速度均衡（推荐） |
| `2x_AnimeJaNai_HD_V3_UltraCompact.onnx` | 1.2 MB | 更轻量 |
| `2x_AnimeJaNai_HD_V3_SuperUltraCompact.onnx` | 185 KB | 最快，锐度/细节较弱 |
| `2x_AnimeJaNai_HD_V3Sharp1_Compact.onnx` | 2.4 MB | Sharp1 锐化变体 |
| `2x_AnimeJaNai_HD_V3Sharp1_UltraCompact.onnx` | 1.2 MB | Sharp1 锐化变体 |
| `2x_AnimeJaNai_HD_V3Sharp1_SuperUltraCompact.onnx` | 185 KB | Sharp1 锐化变体 |
| `2x_AnimeJaNai_SD_V1beta34_Compact.onnx` | 2.4 MB | 面向 SD（低分辨率）片源 |

模型版权归 the-database 所有，见 [../THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md)。
