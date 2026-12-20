@echo off
chcp 65001 >nul
setlocal EnableDelayedExpansion
title EyeDock v5.0 - Build Portable EXE
color 0A

echo ============================================================
echo        EyeDock v5.0 - Portable Builder (No Install)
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

echo [*] Compiling portable EyeDock.exe in current folder...
"%CSC_EXE%" /nologo /target:winexe /optimize+ /platform:anycpu /utf8output ^
  /win32icon:"%~dp0eye_dock.ico" ^
  /r:System.dll ^
  /r:System.Core.dll ^
  /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll ^
  /r:System.Runtime.Serialization.dll ^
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
