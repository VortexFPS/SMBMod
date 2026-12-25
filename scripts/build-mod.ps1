<#
.SYNOPSIS
Builds everything a Vortex Arena server needs into dist/. The PowerShell twin of build-mod.sh.

.DESCRIPTION
Set VORTEX_ARENA_ROOT if Vortex Arena is outside ../VortexArena.
dist/ then holds:
  SMBMod.Server.dll, SMBMod.Shared.dll   the server mod
  SMBMod.Client.wasm                     the client mod (only when WASI_SDK_PATH is set)
  zzz-smbmod-gameboy.pk3                 Game Boy models, sounds, pictures and cartridges
  smbmod-manifest.json                   size and SHA-256 of each file above

Works in Windows PowerShell 5.1 and in PowerShell 7 on any system.

.EXAMPLE
$env:WASI_SDK_PATH = 'C:\wasi-sdk-29.0'; ./scripts/build-mod.ps1
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
$outputs = 'SMBMod.Server.dll', 'SMBMod.Shared.dll', 'SMBMod.Client.wasm', 'zzz-smbmod-gameboy.pk3'
$manifestPath = Join-Path $dist 'smbmod-manifest.json'

function Invoke-DotNet {
    & dotnet @args | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed with exit code $LASTEXITCODE" }
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'dotnet is not installed or not on PATH.' }
if ($env:WASI_SDK_PATH -and -not (Test-Path -LiteralPath $env:WASI_SDK_PATH -PathType Container)) {
    throw "WASI_SDK_PATH is not a directory: $env:WASI_SDK_PATH"
}

# Only what this script makes: a server that loads the mod from dist/ keeps its record files there too.
[void](New-Item -ItemType Directory -Force -Path $dist)
foreach ($path in @($outputs | ForEach-Object { Join-Path $dist $_ }) + $manifestPath) {
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
}

Write-Host '==> Building SMBMod.Server (Release)...'
Invoke-DotNet build (Join-Path $root 'src/SMBMod.Server/SMBMod.Server.csproj') -c Release
$built = Join-Path $root 'src/SMBMod.Server/bin/Release/net10.0'
Copy-Item -LiteralPath (Join-Path $built 'SMBMod.Server.dll'), (Join-Path $built 'SMBMod.Shared.dll') -Destination $dist

Write-Host '==> Packaging Game Boy asset pack (zzz-smbmod-gameboy.pk3)...'
# Sorted names and one fixed date, so that unchanged assets give an unchanged file: players are asked to accept
# the mod again, and download the pack again, whenever its hash changes.
Add-Type -AssemblyName System.IO.Compression
$assets = (Resolve-Path -LiteralPath (Join-Path $root 'assets/gameboy')).ProviderPath
# Keep local downloads out of the server pack even when they landed inside the asset tree.
$localOnly = 'goat.p8', 'smb.p8', 'goat.p8.part', 'smb.p8.part'
[string[]]$names = Get-ChildItem -LiteralPath $assets -Recurse -File -Force |
    Where-Object { $_.Name -notin $localOnly } |
    ForEach-Object { $_.FullName.Substring($assets.Length + 1).Replace('\', '/') }
[Array]::Sort($names, [StringComparer]::Ordinal)
$date = New-Object DateTimeOffset (1980, 1, 1, 0, 0, 0, [TimeSpan]::Zero)
$stream = [IO.File]::Create((Join-Path $dist 'zzz-smbmod-gameboy.pk3'))
try {
    $zip = New-Object IO.Compression.ZipArchive ($stream, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($name in $names) {
            $entry = $zip.CreateEntry($name, [IO.Compression.CompressionLevel]::Optimal)
            $entry.LastWriteTime = $date
            $bytes = [IO.File]::ReadAllBytes((Join-Path $assets $name))
            $target = $entry.Open()
            try { $target.Write($bytes, 0, $bytes.Length) } finally { $target.Dispose() }
        }
    }
    finally { $zip.Dispose() }
}
finally { $stream.Dispose() }
Write-Host "    $($names.Length) files"

if ($env:WASI_SDK_PATH) {
    Write-Host '==> Publishing SMBMod.Client.wasm (NativeAOT-LLVM, WASI preview 1)...'
    Invoke-DotNet publish (Join-Path $root 'src/SMBMod.Client/SMBMod.Client.csproj') -c Release
    Copy-Item -LiteralPath (Join-Path $root 'src/SMBMod.Client/bin/Release/net10.0/wasi-wasm/publish/SMBMod.Client.wasm') -Destination $dist
}
else {
    Write-Warning 'WASI_SDK_PATH is not set; dist/ has no SMBMod.Client.wasm (no HUD, menus or playable Game Boy).'
}

Write-Host '==> Writing smbmod-manifest.json...'
$source = [IO.File]::ReadAllText((Join-Path $root 'src/SMBMod.Server/Core/SmbQuakeMod.cs'))
function Get-ModConstant([string]$Name) {
    $found = [regex]::Match($source, "public string $Name => `"([^`"]+)`"")
    if (-not $found.Success) { throw "SmbQuakeMod.cs has no constant $Name" }
    $found.Groups[1].Value
}
$commit = $null
if (Get-Command git -ErrorAction SilentlyContinue) {
    # Outside a git checkout git writes to stderr, which Windows PowerShell would turn into a terminating error.
    $ErrorActionPreference = 'Continue'
    $commit = & git -C $root rev-parse HEAD 2>$null
    if ($LASTEXITCODE -ne 0) { $commit = $null }
    $ErrorActionPreference = 'Stop'
}
$files = @(foreach ($name in $outputs) {
    $path = Join-Path $dist $name
    if (Test-Path -LiteralPath $path) {
        [ordered]@{
            name   = $name
            bytes  = (Get-Item -LiteralPath $path).Length
            sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    }
})
$manifest = [ordered]@{ id = (Get-ModConstant 'Id'); version = (Get-ModConstant 'Version'); commit = $commit; files = $files }
# Not Set-Content: Windows PowerShell would put a byte order mark in front.
[IO.File]::WriteAllText($manifestPath, ($manifest | ConvertTo-Json -Depth 4).Replace("`r`n", "`n") + "`n")
foreach ($file in $files) { Write-Host ('    {0}  {1,10}  {2}' -f $file.sha256, $file.bytes, $file.name) }

Write-Host "Ready in: $dist"
