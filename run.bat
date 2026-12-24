@echo off
rem 版本号：v1.3
rem AutoMosaic run script - comments are in English
setlocal
set "EXE=%~dp0bin\Release\net8.0-windows\AutoMosaic.exe"
if not exist "%EXE%" (
  echo Executable not found. Run build.bat first.
  exit /b 1
)
start "" "%EXE%"
endlocal
