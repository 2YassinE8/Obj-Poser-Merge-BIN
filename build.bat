@echo off
REM Put this file in the Re4UhdToolkit folder (next to the "src" folder) and double-click it.
REM Requires the .NET SDK (6, 7 or 8): https://dotnet.microsoft.com/download

where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET SDK not found. Install it from https://dotnet.microsoft.com/download then run this again.
  pause
  exit /b 1
)

dotnet build src\RE4_UHD_BIN_MERGE.csproj -c Release -o artifacts\build
if errorlevel 1 (
  echo Build FAILED.
  pause
  exit /b 1
)

echo.
echo Done. Your program is here: artifacts\build\RE4_UHD_BIN_MERGE.exe
pause
