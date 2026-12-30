@echo off
chcp 65001 >nul
title Antigravity Taskbar Done Badge - Uninstall
echo ============================================================
echo   Antigravity Taskbar Done Badge - Uninstaller
echo ============================================================
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0uninstall.ps1"
echo.
pause
