@echo off
setlocal
cd /d "%~dp0"
if not defined VSCMD_VER (
  for /f "usebackq tokens=*" %%A in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do call "%%A\VC\Auxiliary\Build\vcvars64.bat"
)
set FLAGS=/nologo /std:c++17 /W4 /WX /O2 /MT /EHsc /guard:cf
cl %FLAGS% Audio.cpp ole32.lib mmdevapi.lib /link /OUT:TAVAudio.exe /guard:cf || exit /b 1
cl %FLAGS% Test.cpp ole32.lib mmdevapi.lib /link /OUT:AudioTest.exe /guard:cf || exit /b 1
cl %FLAGS% Silent.cpp ole32.lib mmdevapi.lib /link /OUT:SilentTest.exe /guard:cf || exit /b 1
