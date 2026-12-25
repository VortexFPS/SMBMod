#!/usr/bin/env bash
set -euo pipefail

# Builds everything a Vortex Arena server needs into dist/:
#   SMBMod.Server.dll, SMBMod.Shared.dll   the server mod
#   SMBMod.Client.wasm                     the client mod (only when WASI_SDK_PATH is set)
#   zzz-smbmod-gameboy.pk3                 Game Boy models, sounds, pictures and cartridges
#   smbmod-manifest.json                   size and SHA-256 of each file above
#
# Usage: [WASI_SDK_PATH=/path/to/wasi-sdk-29.0] ./scripts/build-mod.sh
# scripts/build-mod.ps1 does the same in PowerShell.

# Set VORTEX_ARENA_ROOT if Vortex Arena is outside ../VortexArena.
if [[ $# -gt 0 ]]; then
  case "$1" in
    -h|--help) sed -n '4,13s/^# \{0,1\}//p' "$0"; exit 0 ;;
    *) echo "Unknown argument: $1" >&2; exit 1 ;;
  esac
fi

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DIST="$ROOT/dist"
PYTHON="${PYTHON:-python3}"

for tool in dotnet "$PYTHON"; do
  command -v "$tool" >/dev/null || { echo "ERROR: $tool is not installed or not on PATH." >&2; exit 1; }
done
if [[ -n "${WASI_SDK_PATH:-}" && ! -d "$WASI_SDK_PATH" ]]; then
  echo "ERROR: WASI_SDK_PATH is not a directory: $WASI_SDK_PATH" >&2
  exit 1
fi

# Only what this script makes: a server that loads the mod from dist/ keeps its record files there too.
mkdir -p "$DIST"
rm -f "$DIST"/{SMBMod.Server.dll,SMBMod.Shared.dll,SMBMod.Client.wasm,zzz-smbmod-gameboy.pk3,smbmod-manifest.json}

echo "==> Building SMBMod.Server (Release)..."
dotnet build "$ROOT/src/SMBMod.Server/SMBMod.Server.csproj" -c Release
cp "$ROOT/src/SMBMod.Server/bin/Release/net10.0/"{SMBMod.Server.dll,SMBMod.Shared.dll} "$DIST/"

echo "==> Packaging Game Boy asset pack (zzz-smbmod-gameboy.pk3)..."
# Sorted names and one fixed date, so that unchanged assets give an unchanged file: players are asked to accept
# the mod again, and download the pack again, whenever its hash changes.
"$PYTHON" - "$ROOT/assets/gameboy" "$DIST/zzz-smbmod-gameboy.pk3" <<'PY'
import pathlib, sys, zipfile

root, out = pathlib.Path(sys.argv[1]), sys.argv[2]
# A local download may have landed inside the asset tree. Never offer it to joining players.
local_only = {"goat.p8", "smb.p8", "goat.p8.part", "smb.p8.part"}
names = sorted(p.relative_to(root).as_posix() for p in root.rglob("*")
               if p.is_file() and p.name.lower() not in local_only)
with zipfile.ZipFile(out, "w") as pack:
    for name in names:
        info = zipfile.ZipInfo(name, (1980, 1, 1, 0, 0, 0))
        info.compress_type = zipfile.ZIP_DEFLATED
        info.external_attr = 0o100644 << 16
        pack.writestr(info, (root / name).read_bytes())
print(f"    {len(names)} files")
PY

if [[ -n "${WASI_SDK_PATH:-}" ]]; then
  echo "==> Publishing SMBMod.Client.wasm (NativeAOT-LLVM, WASI preview 1)..."
  dotnet publish "$ROOT/src/SMBMod.Client/SMBMod.Client.csproj" -c Release
  cp "$ROOT/src/SMBMod.Client/bin/Release/net10.0/wasi-wasm/publish/SMBMod.Client.wasm" "$DIST/"
else
  echo "WARN: WASI_SDK_PATH is not set; dist/ has no SMBMod.Client.wasm (no HUD, menus or playable Game Boy)." >&2
fi

echo "==> Writing smbmod-manifest.json..."
COMMIT="$(git -C "$ROOT" rev-parse HEAD 2>/dev/null || true)"
"$PYTHON" - "$ROOT" "$DIST" "$COMMIT" <<'PY'
import hashlib, json, pathlib, re, sys

root, dist, commit = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2]), sys.argv[3]
source = (root / "src/SMBMod.Server/Core/SmbQuakeMod.cs").read_text(encoding="utf-8")

def constant(name):
    found = re.search(r'public string ' + name + r' => "([^"]+)"', source)
    if not found:
        sys.exit(f"SmbQuakeMod.cs has no constant {name}")
    return found.group(1)

files = []
for name in ("SMBMod.Server.dll", "SMBMod.Shared.dll", "SMBMod.Client.wasm", "zzz-smbmod-gameboy.pk3"):
    path = dist / name
    if path.is_file():
        data = path.read_bytes()
        files.append({"name": name, "bytes": len(data), "sha256": hashlib.sha256(data).hexdigest()})
manifest = {"id": constant("Id"), "version": constant("Version"), "commit": commit or None, "files": files}
with open(dist / "smbmod-manifest.json", "w", encoding="utf-8", newline="\n") as out:
    out.write(json.dumps(manifest, indent=2) + "\n")
for file in files:
    print(f"    {file['sha256']}  {file['bytes']:>10}  {file['name']}")
PY

echo "Ready in: $DIST"
