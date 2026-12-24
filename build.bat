@echo off
rem 版本号：v1.3
rem AutoMosaic build script - comments are in English
setlocal
set "PROJ=%~dp0AutoMosaic.csproj"
where dotnet >nul 2>&1
if errorlevel 1 (
  echo dotnet SDK not found. Please install .NET 8 SDK first.
  exit /b 1
)
dotnet build "%PROJ%" -c Release
if errorlevel 1 (
  echo Build failed.
  exit /b 1
)
echo Build succeeded. Output: %~dp0bin\Release\net8.0-windows
endlocal
