$ErrorActionPreference = 'Stop'

$targetRoot = Join-Path $env:USERPROFILE '.gemini\config\plugins\taskbar-done-badge'

Get-Process -Name TaskbarBadgeOverlay -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

if (Test-Path $targetRoot) {
    Remove-Item -Path $targetRoot -Recurse -Force
    Write-Host "Uninstalled 'taskbar-done-badge' from $targetRoot" -ForegroundColor Green
} else {
    Write-Host "Plugin is not installed at $targetRoot"
}
