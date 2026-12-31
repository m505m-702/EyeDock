@echo off
chcp 65001 >nul
setlocal EnableDelayedExpansion
title EyeDock v8.2 - Build Portable EXE
color 0A

echo ============================================================
echo        EyeDock v8.2 - Portable Builder (No Install)
echo ============================================================
echo.

set "CSC_EXE="
if exist "%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" (
    set "CSC_EXE=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
) else if exist "%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" (
    set "CSC_EXE=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)

if not defined CSC_EXE (
    echo [X] Could not find Windows .NET Framework 4 compiler ^(csc.exe^).
    pause
    exit /b 1
)

taskkill /F /IM EyeDock.exe >nul 2>&1

echo [*] Compiling portable EyeDock.exe v8.2 (embedding 34 3D heads)...
set "HEAD_RES="
for %%F in ("%~dp0assets\heads\*.png") do (
    set "HEAD_RES=!HEAD_RES! /resource:"%%~fF",EyeDock.Heads.%%~nxF"
)
"%CSC_EXE%" /nologo /target:winexe /optimize+ /platform:anycpu /utf8output ^
  /win32icon:"%~dp0eye_dock.ico" ^
  /r:System.dll ^
  /r:System.Core.dll ^
  /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll ^
  /r:System.Runtime.Serialization.dll ^
  /r:System.Security.dll ^
  /r:System.IO.Compression.dll ^
  /r:System.IO.Compression.FileSystem.dll ^
  !HEAD_RES! ^
  /out:"%~dp0EyeDock.exe" ^
  "%~dp0EyeDock.cs"

if %errorlevel% neq 0 (
    echo [X] Build failed.
    pause
    exit /b 1
)

echo [OK] Portable executable ready: %~dp0EyeDock.exe
timeout /t 2 >nul
exit /b 0
