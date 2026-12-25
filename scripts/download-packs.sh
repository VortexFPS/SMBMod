#!/usr/bin/env bash
set -euo pipefail

# Downloads the required (and optional) external Quake 1 / SMB model and content packs locally.
# These packs are NOT stored in this repository (matching upstream MarioSMB/modpack).
#
# Usage:
#   ./scripts/download-packs.sh [--all] [--dir /path/to/packs]

INCLUDE_OPTIONAL=0
OUT_DIR="${SMBMOD_PACKS_DIR:-$HOME/XonData/mods/smbmod/packs}"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --all) INCLUDE_OPTIONAL=1; shift ;;
    --dir) OUT_DIR="$2"; shift 2 ;;
    -h|--help)
      echo "Usage: $0 [--all] [--dir <target-dir>]"
      echo "  Default dir: \$HOME/XonData/mods/smbmod/packs"
      echo "  --all: also download the 16 optional Quake 1 mission packs"
      exit 0 ;;
    *) echo "Unknown argument: $1" >&2; exit 1 ;;
  esac
done

mkdir -p "$OUT_DIR"

REQUIRED_PACKS=(
  "https://dl.xonotic.fps.gratis/zzz-quake1-assets_05.pk3"
  "https://dl.xonotic.fps.gratis/zzz-quake1-champions_01.pk3"
  "https://dl.xonotic.fps.gratis/zzz-quake1-items_01.pk3"
  "https://dl.xonotic.fps.gratis/zzz-quake1-monsters_01.pk3"
)

OPTIONAL_PACKS=(
  "https://dl.xonotic.fps.gratis/q1-horde_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-hipnotic_02.pk3"
  "https://dl.xonotic.fps.gratis/q1-rogue_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-impel_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-bbelief_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-cn_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-coldlight_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-contract_02.pk3"
  "https://dl.xonotic.fps.gratis/q1-dopa_04.pk3"
  "https://dl.xonotic.fps.gratis/q1-eod_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-sot_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-targetquake_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-terra_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-tiddles_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-insomnia_01.pk3"
  "https://dl.xonotic.fps.gratis/q1-dmd_01.pk3"
)

download_list() {
  for url in "$@"; do
    name="$(basename "$url")"
    dest="$OUT_DIR/$name"
    if [[ -s "$dest" ]]; then
      echo "[ok]   $name (already present)"
    else
      echo "[get]  $name <- $url"
      curl -fsSL "$url" -o "$dest.part"
      mv "$dest.part" "$dest"
    fi
  done
}

download_list "${REQUIRED_PACKS[@]}"
if (( INCLUDE_OPTIONAL == 1 )); then
  download_list "${OPTIONAL_PACKS[@]}"
fi

echo "Packs ready in: $OUT_DIR"
ls -lh "$OUT_DIR"
