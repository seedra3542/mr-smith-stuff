@echo off
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET SDK not found. Installing .NET 8 SDK with winget ^(one time^)...
  winget install --id Microsoft.DotNet.SDK.8 -e --accept-source-agreements --accept-package-agreements
  echo.
  echo If the install succeeded, close this window and double-click run-mr-smith.bat again.
  echo If winget is missing, install the .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
dotnet build MrSmithPet.csproj -c Release -nologo -v q
if errorlevel 1 (
  echo Build failed.
  pause
  exit /b 1
)
start "" "bin\Release\net8.0-windows\MrSmithPet.exe"
exit /b 0
