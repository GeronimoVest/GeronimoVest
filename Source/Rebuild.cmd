@echo off
setlocal
cd /d "%~dp0"
call Native\Build.cmd || exit /b 1
cd /d "%~dp0"
call Audio\Build.cmd || exit /b 1
cd /d "%~dp0"
if not exist Built\OpenXR mkdir Built\OpenXR
copy /y Native\TAVLayer.dll Built\OpenXR\
copy /y Native\TAVLayer.json Built\OpenXR\
copy /y Audio\TAVAudio.exe Built\
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /out:"Built\TAVR Vest.exe" Bridge.cs Override.cs InjuryPulse.cs HolsterDetector.cs Hands.cs Dashboard.cs Settings.cs Response.cs Vest.cs Registration.cs Cues.cs Effects.cs DamageFlash.cs || exit /b 1
start "" /wait "Built\TAVR Vest.exe" --self-test
exit /b %errorlevel%
