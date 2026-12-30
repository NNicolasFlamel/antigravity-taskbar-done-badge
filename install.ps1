[CmdletBinding()]
param(
    [switch]$OverwriteConfig,
    [switch]$Preview
)

$ErrorActionPreference = 'Stop'

$sourceRoot = $PSScriptRoot
$targetRoot = Join-Path $env:USERPROFILE '.gemini\config\plugins\taskbar-done-badge'

Write-Host "Installing Antigravity plugin 'taskbar-done-badge'..."
Write-Host "  Target: $targetRoot"

# Stop running overlay if upgrading an existing install
Get-Process -Name TaskbarBadgeOverlay -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

New-Item -ItemType Directory -Force -Path $targetRoot | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $targetRoot 'assets') | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $targetRoot 'src') | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $targetRoot 'scripts') | Out-Null

# Copy plugin manifest, hook config, docs, assets, sources, and build script
Copy-Item (Join-Path $sourceRoot 'plugin.json') (Join-Path $targetRoot 'plugin.json') -Force
Copy-Item (Join-Path $sourceRoot 'hooks.json') (Join-Path $targetRoot 'hooks.json') -Force
Copy-Item (Join-Path $sourceRoot 'README.md') (Join-Path $targetRoot 'README.md') -Force
if (Test-Path (Join-Path $sourceRoot 'README.zh-CN.md')) {
    Copy-Item (Join-Path $sourceRoot 'README.zh-CN.md') (Join-Path $targetRoot 'README.zh-CN.md') -Force
}
if (Test-Path (Join-Path $sourceRoot 'LICENSE')) {
    Copy-Item (Join-Path $sourceRoot 'LICENSE') (Join-Path $targetRoot 'LICENSE') -Force
}
Copy-Item (Join-Path $sourceRoot 'assets\logo.svg') (Join-Path $targetRoot 'assets\logo.svg') -Force
Copy-Item (Join-Path $sourceRoot 'src\*.cs') (Join-Path $targetRoot 'src\') -Force
Copy-Item (Join-Path $sourceRoot 'scripts\build.ps1') (Join-Path $targetRoot 'scripts\build.ps1') -Force

# Preserve user's config.json on upgrades unless -OverwriteConfig is specified
$targetConfig = Join-Path $targetRoot 'config.json'
if ($OverwriteConfig -or -not (Test-Path $targetConfig)) {
    Copy-Item (Join-Path $sourceRoot 'config.json') $targetConfig -Force
} else {
    Write-Host "  Preserved existing config.json (pass -OverwriteConfig to reset)."
}

# Compile locally using Windows' built-in .NET Framework compiler
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $targetRoot 'scripts\build.ps1')
if ($LASTEXITCODE -ne 0) {
    throw "Local compilation failed."
}

Write-Host ""
Write-Host "Installed successfully!" -ForegroundColor Green
Write-Host "  Edit settings anytime: $targetConfig"
Write-Host "  Toggle on/off in Antigravity: Plugins -> Installed -> Taskbar Done Badge"
Write-Host "  Preview badge now: `"$targetRoot\bin\TaskbarBadgeOverlay.exe`" --force --timeout=6"

if ($Preview) {
    Start-Process -FilePath (Join-Path $targetRoot 'bin\TaskbarBadgeOverlay.exe') -ArgumentList '--force --timeout=6'
}
