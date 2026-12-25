#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DIST="$ROOT/dist"
mkdir -p "$DIST"

echo "==> Building SMBMod.Server (Release)..."
dotnet build "$ROOT/src/SMBMod.Server/SMBMod.Server.csproj" -c Release
cp "$ROOT/src/SMBMod.Server/bin/Release/net10.0/SMBMod.Server.dll" "$DIST/"
cp "$ROOT/src/SMBMod.Server/bin/Release/net10.0/SMBMod.Shared.dll" "$DIST/"

echo "==> Packaging Game Boy asset pack (zzz-smbmod-gameboy.pk3)..."
(cd "$ROOT/assets/gameboy" && python3 -c "
import os, zipfile, sys
out = sys.argv[1]
with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED) as zf:
    for base, _, files in sorted(os.walk('.')):
        for f in sorted(files):
            full = os.path.join(base, f)
            rel = os.path.relpath(full, '.').replace(os.sep, '/')
            zf.write(full, rel)
" "$DIST/zzz-smbmod-gameboy.pk3")

if [[ -n "${WASI_SDK_PATH:-}" ]]; then
  echo "==> Publishing SMBMod.Client.wasm (NativeAOT-LLVM WASI preview 1)..."
  dotnet publish "$ROOT/src/SMBMod.Client/SMBMod.Client.csproj" -c Release
  cp "$ROOT/src/SMBMod.Client/bin/Release/net10.0/wasi-wasm/publish/SMBMod.Client.wasm" "$DIST/"
else
  echo "WARN: WASI_SDK_PATH is not set; skipping SMBMod.Client.wasm publish." >&2
fi

ls -lh "$DIST"
