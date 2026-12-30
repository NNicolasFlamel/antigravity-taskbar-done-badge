@echo off
chcp 65001 >nul
title Antigravity Taskbar Done Badge - Install
echo ============================================================
echo   Antigravity Taskbar Done Badge - One-Click Installer
echo ============================================================
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1" -Preview
echo.
if %errorlevel% neq 0 (
    echo [ERROR] Installation failed. Please check the message above.
) else (
    echo Done! You should see the badge preview on your taskbar now.
    echo Tip: Double-click Settings.bat anytime to customize style/corner/sound.
)
echo.
pause
