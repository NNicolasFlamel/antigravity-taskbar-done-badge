$ErrorActionPreference = 'Stop'

$zipUrl = 'https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge/archive/refs/heads/main.zip'
$tempDir = Join-Path $env:TEMP ("antigravity-badge-install-" + [Guid]::NewGuid().ToString('N').Substring(0, 8))
$zipFile = Join-Path $tempDir 'repo.zip'

try {
    New-Item -ItemType Directory -Force -Path $tempDir | Out-Null
    Write-Host "Downloading Antigravity Taskbar Done Badge..."
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    Invoke-WebRequest -Uri $zipUrl -OutFile $zipFile -UseBasicParsing

    Write-Host "Extracting files..."
    Expand-Archive -Path $zipFile -DestinationPath $tempDir -Force

    $extractedDir = Get-ChildItem -Path $tempDir -Directory | Select-Object -First 1
    if (-not $extractedDir) {
        throw "Failed to extract repository archive."
    }

    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $extractedDir.FullName 'install.ps1') -Preview
    if ($LASTEXITCODE -ne 0) {
        throw "Installer exited with code $LASTEXITCODE"
    }
}
finally {
    if (Test-Path $tempDir) {
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
