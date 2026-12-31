@echo off
chcp 65001 >nul
setlocal EnableDelayedExpansion
title EyeDock v8.0 - Windows 10/11 Native Setup (No Python Needed)
color 0B

echo ============================================================
echo   EyeDock v8.0 - 22 Eyes + 34 Interactive 3D Heads (AR/EN)
echo   Native Windows .EXE  ^|  Zero Python  ^|  Zero SDKs
echo ============================================================
echo.

:: 1. Find Windows built-in .NET Framework 4 C# Compiler (csc.exe)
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

:: 2. Stop any running EyeDock.exe before updating
taskkill /F /IM EyeDock.exe >nul 2>&1

:: 3. Prepare installation folder
set "INSTALL_DIR=%LOCALAPPDATA%\Programs\EyeDock"
if not exist "%INSTALL_DIR%" mkdir "%INSTALL_DIR%"

echo [*] Building native EyeDock.exe v7.2 ^(embedding 34 3D head sprites, no Python required^)...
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
  /out:"%INSTALL_DIR%\EyeDock.exe" ^
  "%~dp0EyeDock.cs"

if %errorlevel% neq 0 (
    echo.
    echo [X] Build failed. See compiler message above.
    pause
    exit /b 1
)

copy /Y "%~dp0eye_dock.ico" "%INSTALL_DIR%\eye_dock.ico" >nul
copy /Y "%~dp0Uninstall_EyeDock.bat" "%INSTALL_DIR%\Uninstall_EyeDock.bat" >nul
echo [OK] Built: %INSTALL_DIR%\EyeDock.exe

:: 4. Create Desktop & Start Menu shortcuts pointing directly to EyeDock.exe
echo [*] Creating Desktop and Start Menu shortcuts...
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ws = New-Object -ComObject WScript.Shell; " ^
  "$desktop = [Environment]::GetFolderPath('Desktop'); " ^
  "$sc1 = $ws.CreateShortcut((Join-Path $desktop 'EyeDock.lnk')); " ^
  "$sc1.TargetPath = '%INSTALL_DIR%\EyeDock.exe'; " ^
  "$sc1.WorkingDirectory = '%INSTALL_DIR%'; " ^
  "$sc1.IconLocation = '%INSTALL_DIR%\eye_dock.ico,0'; " ^
  "$sc1.Description = 'EyeDock v8.0 Living Eyes & 34 Interactive 3D Heads'; " ^
  "$sc1.Save(); " ^
  "$smDir = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\EyeDock'; " ^
  "if (-not (Test-Path $smDir)) { New-Item -ItemType Directory -Path $smDir | Out-Null }; " ^
  "$sc2 = $ws.CreateShortcut((Join-Path $smDir 'EyeDock.lnk')); " ^
  "$sc2.TargetPath = '%INSTALL_DIR%\EyeDock.exe'; " ^
  "$sc2.WorkingDirectory = '%INSTALL_DIR%'; " ^
  "$sc2.IconLocation = '%INSTALL_DIR%\eye_dock.ico,0'; " ^
  "$sc2.Save(); " ^
  "$sc3 = $ws.CreateShortcut((Join-Path $smDir 'Uninstall EyeDock.lnk')); " ^
  "$sc3.TargetPath = '%INSTALL_DIR%\Uninstall_EyeDock.bat'; " ^
  "$sc3.WorkingDirectory = '%INSTALL_DIR%'; " ^
  "$sc3.IconLocation = 'shell32.dll,31'; " ^
  "$sc3.Save();"

:: 5. Register in Windows 11 Installed Apps (Add/Remove Programs)
echo [*] Registering EyeDock v8.0 in Windows Installed Apps...
set "UNINST_KEY=HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\EyeDock"
reg add "%UNINST_KEY%" /v "DisplayName" /t REG_SZ /d "EyeDock" /f >nul
reg add "%UNINST_KEY%" /v "DisplayVersion" /t REG_SZ /d "8.0" /f >nul
reg add "%UNINST_KEY%" /v "Publisher" /t REG_SZ /d "EyeDock" /f >nul
reg add "%UNINST_KEY%" /v "DisplayIcon" /t REG_SZ /d "%INSTALL_DIR%\eye_dock.ico" /f >nul
reg add "%UNINST_KEY%" /v "InstallLocation" /t REG_SZ /d "%INSTALL_DIR%" /f >nul
reg add "%UNINST_KEY%" /v "UninstallString" /t REG_SZ /d "\"%INSTALL_DIR%\Uninstall_EyeDock.bat\"" /f >nul
reg add "%UNINST_KEY%" /v "NoModify" /t REG_DWORD /d 1 /f >nul
reg add "%UNINST_KEY%" /v "NoRepair" /t REG_DWORD /d 1 /f >nul

:: 6. Optional Startup with Windows 11
echo.
set /p "AUTOSTART=Run EyeDock automatically when Windows starts? (Y/N) [Y]: "
if "%AUTOSTART%"=="" set "AUTOSTART=Y"
if /I "%AUTOSTART%"=="Y" (
    reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v "EyeDock" /t REG_SZ /d "\"%INSTALL_DIR%\EyeDock.exe\"" /f >nul
    echo [OK] Added to Windows Startup.
)

:: 7. Launch EyeDock.exe immediately
echo.
echo [OK] EyeDock v8.0 installed successfully!
echo [*] Launching EyeDock...
start "" "%INSTALL_DIR%\EyeDock.exe"
timeout /t 2 >nul
exit /b 0
