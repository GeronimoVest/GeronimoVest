param([switch]$Production)
$ErrorActionPreference = 'Stop'
$exe = if ($Production) {'LayerTest.exe'} else {'MockTest.exe'}
Push-Location $PSScriptRoot
$oldLocal=$env:LOCALAPPDATA
$scratch=Join-Path $PSScriptRoot ([guid]::NewGuid().ToString())
$folder=Join-Path $scratch 'TAVVest'
[IO.Directory]::CreateDirectory($folder) | Out-Null
$env:LOCALAPPDATA=$scratch
$env:TAV_TEST_SETTINGS=Join-Path $folder 'hands.txt'
$copy = Join-Path $PSScriptRoot 'Tactical Assault VR.exe'
try {
    if (Test-Path -LiteralPath $copy) {throw 'Test scratch filename in use'}
    & (Join-Path $PSScriptRoot $exe)
    if ($LASTEXITCODE) {throw 'Non-game passthrough test failed'}
    [IO.File]::Copy((Join-Path $PSScriptRoot $exe),$copy,$false)
    try {
        & $copy game
        if ($LASTEXITCODE) {throw 'Mock OpenXR test failed'}
    } finally {Remove-Item -LiteralPath $copy}
} finally {
    $env:LOCALAPPDATA=$oldLocal
    [IO.File]::Delete($env:TAV_TEST_SETTINGS)
    $env:TAV_TEST_SETTINGS=$null
    [IO.Directory]::Delete($folder)
    [IO.Directory]::Delete($scratch)
    Pop-Location
}


