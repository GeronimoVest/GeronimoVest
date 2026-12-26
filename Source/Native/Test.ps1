param([switch]$Production)
$ErrorActionPreference = 'Stop'
$exe = if ($Production) {'LayerTest.exe'} else {'MockTest.exe'}
Push-Location $PSScriptRoot
$copy = Join-Path $PSScriptRoot 'Geronimo-Win64-Shipping.exe'
try {
    if (Test-Path -LiteralPath $copy) {throw 'Test scratch filename in use'}
    & (Join-Path $PSScriptRoot $exe)
    if ($LASTEXITCODE) {throw 'Non-game passthrough test failed'}
    [IO.File]::Copy((Join-Path $PSScriptRoot $exe),$copy,$false)
    try {
        & $copy game
        if ($LASTEXITCODE) {throw 'Mock OpenXR test failed'}
    } finally {Remove-Item -LiteralPath $copy}
} finally {Pop-Location}


