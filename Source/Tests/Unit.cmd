@echo off
setlocal
cd /d "%~dp0"
if not exist isolated mkdir isolated
set "csc=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%csc%" /nologo /out:isolated\RegistrationTests.exe RegistrationTests.cs ..\Registration.cs || exit /b 1
"%csc%" /nologo /out:isolated\VestTests.exe VestTests.cs ..\Vest.cs || exit /b 1
"%csc%" /nologo /out:isolated\FlashTests.exe FlashTests.cs ..\DamageFlash.cs ..\InjuryPulse.cs || exit /b 1
cd isolated
echo {}>"fixture layer.json"
RegistrationTests.exe || exit /b 1
VestTests.exe || exit /b 1
FlashTests.exe || exit /b 1
