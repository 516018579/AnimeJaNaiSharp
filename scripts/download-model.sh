#!/usr/bin/env bash
# Downloads the AnimeJaNai HD V3 models (released by the-database) into models/.
#
# The archive comes from the GitHub release 3.0.0 of
# https://github.com/the-database/mpv-AnimeJaNai. GitHub itself may be unreachable in some
# networks; GH_PROXY lets you route the download through a mirror.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
MODELS="$ROOT/models"
ASSET="2x_AnimeJaNai_HD_V3_ModelsOnly.zip"
URL="https://github.com/the-database/mpv-AnimeJaNai/releases/download/3.0.0/$ASSET"
GH_PROXY="${GH_PROXY:-}"   # e.g. https://gh-proxy.com/

mkdir -p "$MODELS"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

echo "Downloading $ASSET ..."
curl -fL --retry 5 --retry-delay 2 -C - -o "$TMP/$ASSET" "${GH_PROXY}${URL}"

echo "Extracting .onnx models ..."
unzip -j -o "$TMP/$ASSET" '*.onnx' -d "$MODELS"
rm -f "$TMP/$ASSET"

ls -lh "$MODELS"
