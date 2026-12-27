@echo off
setlocal
cd /d "%~dp0"
call Launch.cmd check || exit /b 1
set "VEST_HOME=%~dp0"
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $p=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'GeronimoVest 1.5.4.lnk'; if(Test-Path -LiteralPath $p){Write-Host 'Existing shortcut kept. Launch.cmd also starts this build.';exit 0}; $s=(New-Object -ComObject WScript.Shell).CreateShortcut($p); $s.TargetPath=Join-Path $env:VEST_HOME 'GeronimoVest.exe'; $s.WorkingDirectory=$env:VEST_HOME; $s.Save(); Write-Host 'Desktop shortcut created.'"
if errorlevel 1 echo Could not create shortcut. Launch.cmd works without installation.
pause
