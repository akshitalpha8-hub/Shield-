@echo off
setlocal
dotnet restore GuardianShield.csproj
if %errorlevel% neq 0 exit /b %errorlevel%
dotnet publish GuardianShield.csproj -c Release -r win-x64 --self-contained true -o publish
if %errorlevel% neq 0 exit /b %errorlevel%
echo.
echo Published files are in .\publish
echo Install Inno Setup and run:
echo   ISCC.exe installer\GuardianShield.iss
pause
