# Contributing to GeronimoVest

Start from a separate working copy. Keep released builds and personal profiles intact. Describe one reproducible issue or change at a time. For a suspected security issue, follow [SECURITY.md](SECURITY.md).

## Build on Windows x64

Install Visual Studio 2022 C++ x64 tools, the Windows SDK and .NET Framework 4.8. Use an x64 developer PowerShell from the repository root. Node.js runs the mock Player harness. A standalone Lua interpreter is only needed for adapter simulation.

```powershell
Set-Location Source
.\Rebuild.cmd
if ($LASTEXITCODE) { throw 'Build failed' }
.\Native\Test.ps1
.\Audio\AudioTest.exe
Start-Process .\Built\GeronimoVest.exe -ArgumentList '--self-test' -Wait -PassThru
Start-Process .\Built\GeronimoVest.exe -ArgumentList '--smoke' -Wait -PassThru
node Tests/Mock.js Built/GeronimoVest.exe
```

Check each process exit code. The rebuild includes a self-test. Smoke mode renders dashboard images. Run the mock again with each option separately in a fresh shell from `Source`.

```powershell
try {
    $env:LATE = '1'
    node Tests/Mock.js Built/GeronimoVest.exe
} finally { Remove-Item Env:LATE -ErrorAction SilentlyContinue }
try {
    $env:V150 = '1'
    node Tests/Mock.js Built/GeronimoVest.exe
} finally { Remove-Item Env:V150 -ErrorAction SilentlyContinue }
```

Keep these tests sequential. They share mock ports 49331 and 50883. Run `lua adapter/test.lua` from the repository root for simulated callbacks. See [technical verification](docs/Technical-Verification.txt) for replay input requirements. Original recording samples are separate from source.

## Review checklist

- Keep real vest output, Steam launch and production registration out of automated tests. Use the mock Player and isolated fixtures.
- For cue changes, compare expected triggers and false positives, including quiet sounds, rapid repeats and collisions with higher-priority effects.
- For settings or UI changes, verify defaults, save and reload, invalid inputs and all affected dashboard pages.
- Explain how to reproduce the change, which tests passed and what remains unverified. Distinguish simulation, audio replay and physical hardware results.
- Share only the smallest necessary redacted diagnostic excerpt. Keep personal profiles, game files, recordings and generated build artifacts out of proposed source changes.

## Reconnect check

Run the mock with REJOIN=1 in a separate shell. It removes the vest, sends a pistol event while offline, restores the vest and sends a fresh rifle event 90 ms later. Only the rifle pulse should arrive after startup.

Run the Player harness with GEAR=1 separately for support, release, equipment, damage and disabled NVG cases. GreenSelfTest runs during --self-test. The fake registration test expects a local fixture layer.json manifest.
