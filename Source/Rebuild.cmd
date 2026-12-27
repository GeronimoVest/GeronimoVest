@echo off
setlocal
cd /d "%~dp0"
call Native\Build.cmd || exit /b 1
cd /d "%~dp0"
call Audio\Build.cmd || exit /b 1
cd /d "%~dp0"
if not exist Built\OpenXR mkdir Built\OpenXR
copy /y Native\GeronimoLayer.dll Built\OpenXR\
copy /y Native\GeronimoLayer.json Built\OpenXR\
copy /y Audio\GeronimoAudio.exe Built\
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /out:Built\GeronimoVest.exe Bridge.cs InjuryPulse.cs HolsterDetector.cs Hands.cs Dashboard.cs Settings.cs Response.cs Vest.cs Registration.cs Cues.cs Effects.cs DamageFlash.cs || exit /b 1
start "" /wait Built\GeronimoVest.exe --self-test
exit /b %errorlevel%
