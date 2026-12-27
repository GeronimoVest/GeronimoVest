@echo off
setlocal
cd /d "%~dp0"
if not exist "GeronimoVest.exe" goto missing
if not exist "GeronimoAudio.exe" goto missing
if not exist "OpenXR\GeronimoLayer.dll" goto missing
if not exist "OpenXR\GeronimoLayer.json" goto missing
if /i "%~1"=="check" exit /b 0
start "" "%~dp0GeronimoVest.exe"
exit /b 0
:missing
echo Extract the entire GeronimoVest 1.5.4 ZIP before launching.
pause
exit /b 1
