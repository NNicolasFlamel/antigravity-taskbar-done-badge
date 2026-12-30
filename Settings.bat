@echo off
chcp 65001 >nul
start "" /b powershell -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "%~dp0scripts\settings-ui.ps1"
