@echo off
setlocal
cd /d "%~dp0"
if not defined VSCMD_VER (
  for /f "usebackq tokens=*" %%A in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do call "%%A\VC\Auxiliary\Build\vcvars64.bat"
)
set FLAGS=/nologo /std:c++17 /W4 /WX /O2 /MT /EHsc /guard:cf
cl %FLAGS% /LD Layer.cpp ws2_32.lib /link /OUT:GeronimoLayer.dll /guard:cf || exit /b 1
cl %FLAGS% Test.cpp ws2_32.lib /link /OUT:LayerTest.exe /guard:cf || exit /b 1
cl %FLAGS% /DGERONIMO_ISOLATED_TEST /LD Layer.cpp /FoMockLayer.obj ws2_32.lib /link /OUT:MockLayer.dll /IMPLIB:MockLayer.lib /guard:cf || exit /b 1
cl %FLAGS% /DGERONIMO_ISOLATED_TEST Test.cpp /FoMockTest.obj ws2_32.lib /link /OUT:MockTest.exe /guard:cf || exit /b 1


