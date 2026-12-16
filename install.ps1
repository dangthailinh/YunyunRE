[CmdletBinding()]
param(
    [string]$GameDir = (Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Steam\steamapps\common\Yunyun_Syndrome'),
    [switch]$Restore
)

$ErrorActionPreference = 'Stop'
$build = Join-Path $PSScriptRoot 'build'
$copies = Join-Path $PSScriptRoot 'portable_build'
$game = Join-Path $copies 'YunyunSyndrome_Portable'
$python = Join-Path $PSScriptRoot '.venv\Scripts\python.exe'
$denpa = Join-Path $PSScriptRoot 'tools\denpa.ps1'
$translation = Join-Path $PSScriptRoot 'tools\viet_hoa.py'
$steamId = Join-Path $game 'steam_appid.txt'
$createdId = Join-Path $build 'created-appid'

function Copy-OriginalGame {
    if (!(Test-Path -LiteralPath (Join-Path $GameDir 'Yunyun_Syndrome.exe') -PathType Leaf)) {
        throw "Game not found. Use -GameDir with the folder containing Yunyun_Syndrome.exe."
    }
    $source = (Resolve-Path -LiteralPath $GameDir).Path.TrimEnd('\')
    if ($game.StartsWith($source + '\', [StringComparison]::OrdinalIgnoreCase)) {
        throw 'Extract YunyunRE outside the game folder.'
    }
    $data = Join-Path $source 'Yunyun_Syndrome_Data'
    $appHash = (Get-FileHash -LiteralPath (Join-Path $data 'Managed\App.dll')).Hash
    $dataHash = (Get-FileHash -LiteralPath (Join-Path $data 'data.unity3d')).Hash
    if ($appHash -ne 'AD5144D88B8D1AB82F661597EA4D65C65DBDEBE9C2F3105D6951A919645F778D' -or
        $dataHash -ne '854A2A8A62C40C313D0FDF1E23A97D7187FB3509B18D786387650316EB6D0A46') {
        throw 'Expected a clean Windows copy of Yunyun Syndrome build 27023341.'
    }
    Write-Host 'Copying the original game to portable_build...'
    New-Item -ItemType Directory -Force -Path $copies | Out-Null
    $staging = Join-Path $copies ('copy-' + [guid]::NewGuid().ToString('N'))
    try {
        Copy-Item -LiteralPath $source -Destination $staging -Recurse -Force
        [IO.Directory]::Move($staging, $game)
    } finally {
        if ((Test-Path -LiteralPath $staging) -and
            (Split-Path -Parent (Resolve-Path -LiteralPath $staging).Path) -eq $copies) {
            Remove-Item -LiteralPath $staging -Recurse -Force
        }
    }
}

function Prepare-Python {
    if (!(Test-Path -LiteralPath $python)) {
        & python -c "import sys; sys.exit(0 if sys.version_info >= (3,11) and sys.maxsize > 2**32 else 1)"
        if ($LASTEXITCODE -ne 0) { throw 'Install Python 3.11 x64 and add python to PATH.' }
        & python -m venv (Join-Path $PSScriptRoot '.venv')
        if ($LASTEXITCODE -ne 0) { throw 'Could not create .venv' }
    }
    & $python -m pip install --disable-pip-version-check --quiet -r (Join-Path $PSScriptRoot 'requirements.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Could not install UnityPy.' }
}

if (Get-Process -Name 'Yunyun_Syndrome' -ErrorAction SilentlyContinue) {
    throw 'Close Yunyun Syndrome before installing or restoring.'
}
New-Item -ItemType Directory -Force -Path $build | Out-Null
$lock = [IO.File]::Open((Join-Path $build 'install.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
try {
    if ($Restore) {
        if (!(Test-Path -LiteralPath $game)) { throw 'No local game copy to restore.' }
        if (Test-Path -LiteralPath (Join-Path $build 'original-27023341\installed.json')) {
            if (!(Test-Path -LiteralPath $python)) { Prepare-Python }
            & $python $translation --restore
            if ($LASTEXITCODE -ne 0) { throw 'Could not restore the original localization.' }
        }
        & $denpa -Restore
        if (Test-Path -LiteralPath $createdId) {
            if ((Test-Path -LiteralPath $steamId) -and (Get-Content -LiteralPath $steamId -Raw) -eq '2914150') {
                Remove-Item -LiteralPath $steamId
            }
            Remove-Item -LiteralPath $createdId
        }
        Write-Host 'Restored the local game copy.'
        return
    }
    if (!(Test-Path -LiteralPath $game)) { Copy-OriginalGame }
    Write-Host 'Preparing the Vietnamese translation and DENPA...'
    Prepare-Python
    & $denpa
    & $python $translation --apply
    if ($LASTEXITCODE -ne 0) {
        throw 'Vietnamese patch failed. Retry the installation or use -Restore to undo DENPA.'
    }
    # Steamworks needs the game's App ID when launched from the local development copy.
    if (!(Test-Path -LiteralPath $steamId)) {
        Set-Content -LiteralPath $steamId -Value '2914150' -Encoding ASCII -NoNewline
        Set-Content -LiteralPath $createdId -Value '2914150' -Encoding ASCII
    }
    Write-Host "Ready: $game\Yunyun_Syndrome.exe"
} finally {
    $lock.Dispose()
}
