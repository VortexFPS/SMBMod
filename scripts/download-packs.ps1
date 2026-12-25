<#
.SYNOPSIS
Downloads the external Quake model and content packs. The PowerShell twin of download-packs.sh.

.DESCRIPTION
The packs are not stored in this repository, matching upstream MarioSMB/modpack. A pack that is already in the
target folder is not downloaded again. Works in Windows PowerShell 5.1 and in PowerShell 7 on any system.

.PARAMETER All
Also downloads the 16 optional Quake mission packs.

.PARAMETER OptionalCarts
Also downloads the PICO-8 cartridges goat.p8 (CC BY-NC-SA 4.0) and smb.p8 (no licence recorded). They are not part of
this repository; see assets/gameboy/data/p8/LICENSES.md. They go to the SMBMOD_CARTS_DIR environment variable's folder,
or to XonData/mods/smbmod/carts in your home folder.

.PARAMETER Dir
Target folder. Default: the SMBMOD_PACKS_DIR environment variable, or XonData/mods/smbmod/packs in your home folder.

.EXAMPLE
./scripts/download-packs.ps1 -All

.EXAMPLE
./scripts/download-packs.ps1 -OptionalCarts
#>
[CmdletBinding()]
param(
    [switch]$All,
    [switch]$OptionalCarts,
    [string]$Dir
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
# The progress bar slows Windows PowerShell's downloads down many times over.
$ProgressPreference = 'SilentlyContinue'
# Windows PowerShell may not offer TLS 1.2 on its own.
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

if (-not $Dir) { $Dir = $env:SMBMOD_PACKS_DIR }
if (-not $Dir) { $Dir = Join-Path $HOME 'XonData/mods/smbmod/packs' }
$cartsDir = $env:SMBMOD_CARTS_DIR
if (-not $cartsDir) { $cartsDir = Join-Path $HOME 'XonData/mods/smbmod/carts' }

$baseUrl = 'https://dl.xonotic.fps.gratis'
$requiredPacks = @(
    'zzz-quake1-assets_05.pk3'
    'zzz-quake1-champions_01.pk3'
    'zzz-quake1-items_01.pk3'
    'zzz-quake1-monsters_01.pk3'
)
$optionalPacks = @(
    'q1-horde_01.pk3'
    'q1-hipnotic_02.pk3'
    'q1-rogue_01.pk3'
    'q1-impel_01.pk3'
    'q1-bbelief_01.pk3'
    'q1-cn_01.pk3'
    'q1-coldlight_01.pk3'
    'q1-contract_02.pk3'
    'q1-dopa_04.pk3'
    'q1-eod_01.pk3'
    'q1-sot_01.pk3'
    'q1-targetquake_01.pk3'
    'q1-terra_01.pk3'
    'q1-tiddles_01.pk3'
    'q1-insomnia_01.pk3'
    'q1-dmd_01.pk3'
)
# Not redistributed here: see assets/gameboy/data/p8/LICENSES.md.
$cartsUrl = 'https://raw.githubusercontent.com/MarioSMB/modpack/quake/assets/gameboy/data/p8'
$optionalCartNames = 'goat.p8', 'smb.p8'

function Get-MissingFile([string]$BaseUrl, [string[]]$Names, [string]$Folder) {
    foreach ($name in $Names) {
        $target = Join-Path $Folder $name
        if ((Test-Path -LiteralPath $target) -and (Get-Item -LiteralPath $target).Length -gt 0) {
            Write-Host "[ok]   $name (already present)"
            continue
        }
        Write-Host "[get]  $name <- $BaseUrl/$name"
        # Under another name until it is complete, so that an interrupted download is not taken for a finished one.
        Invoke-WebRequest -Uri "$BaseUrl/$name" -OutFile "$target.part" -UseBasicParsing
        Move-Item -LiteralPath "$target.part" -Destination $target -Force
    }
}

[void](New-Item -ItemType Directory -Force -Path $Dir)
$Dir = (Resolve-Path -LiteralPath $Dir).ProviderPath

$packs = $requiredPacks
if ($All) { $packs += $optionalPacks }
Get-MissingFile $baseUrl $packs $Dir

Write-Host "Packs ready in: $Dir"
Get-ChildItem -LiteralPath $Dir -Filter *.pk3 | Sort-Object Name |
    ForEach-Object { Write-Host ('{0,8:N1} MB  {1}' -f ($_.Length / 1MB), $_.Name) }

if ($OptionalCarts) {
    [void](New-Item -ItemType Directory -Force -Path $cartsDir)
    $cartsDir = (Resolve-Path -LiteralPath $cartsDir).ProviderPath
    Get-MissingFile $cartsUrl $optionalCartNames $cartsDir
    Write-Host "Optional cartridges ready in: $cartsDir"
    Write-Host 'goat.p8 is CC BY-NC-SA 4.0 (non-commercial); no licence is recorded for smb.p8.'
}
