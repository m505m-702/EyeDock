@echo off
chcp 65001 >nul
title Uninstall EyeDock
color 0C

echo ============================================================
echo             Uninstalling EyeDock...
echo ============================================================
echo.

taskkill /F /IM EyeDock.exe >nul 2>&1

reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v "EyeDock" /f >nul 2>&1
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\EyeDock" /f >nul 2>&1

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$d = Join-Path ([Environment]::GetFolderPath('Desktop')) 'EyeDock.lnk'; " ^
  "if (Test-Path $d) { Remove-Item $d -Force }; " ^
  "$sm = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\EyeDock'; " ^
  "if (Test-Path $sm) { Remove-Item $sm -Recurse -Force }"

set "INSTALL_DIR=%LOCALAPPDATA%\Programs\EyeDock"
echo [OK] EyeDock has been uninstalled.
timeout /t 2 >nul

start "" /min cmd /c "timeout /t 2 >nul & rmdir /S /Q \"%INSTALL_DIR%\""
exit /b 0
