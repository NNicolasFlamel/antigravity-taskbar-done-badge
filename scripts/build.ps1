$ErrorActionPreference = 'Stop'

$pluginRoot = Split-Path -Parent $PSScriptRoot
$binDir = Join-Path $pluginRoot 'bin'
$srcDir = Join-Path $pluginRoot 'src'
New-Item -ItemType Directory -Force -Path $binDir | Out-Null

# Locate built-in .NET Framework 4.x C# compiler (no Visual Studio or SDK required)
$frameworkCandidates = @(
    'C:\Windows\Microsoft.NET\Framework64\v4.0.30319',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319'
)

$fwDir = $null
foreach ($dir in $frameworkCandidates) {
    if (Test-Path (Join-Path $dir 'csc.exe')) {
        $fwDir = $dir
        break
    }
}

if (-not $fwDir) {
    throw "Could not find .NET Framework 4.x csc.exe under C:\Windows\Microsoft.NET\Framework*."
}

$csc = Join-Path $fwDir 'csc.exe'
$wpfLib = Join-Path $fwDir 'WPF'

# Ensure any active overlay releases its file handle before overwriting
Get-Process -Name TaskbarBadgeOverlay -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

Write-Host "Compiling TaskbarBadgeHook.exe..."
& $csc /nologo /target:exe /optimize+ /warnaserror+ `
    /reference:System.Web.Extensions.dll `
    /out:"$(Join-Path $binDir 'TaskbarBadgeHook.exe')" `
    "$(Join-Path $srcDir 'TaskbarBadgeHook.cs')"
if ($LASTEXITCODE -ne 0) { throw "Failed compiling TaskbarBadgeHook.exe" }

Write-Host "Compiling TaskbarBadgeOverlay.exe..."
& $csc /nologo /target:winexe /optimize+ /warnaserror+ `
    /lib:"$wpfLib" `
    /reference:System.Web.Extensions.dll `
    /reference:System.Windows.Forms.dll `
    /reference:System.Drawing.dll `
    /reference:UIAutomationClient.dll `
    /reference:UIAutomationTypes.dll `
    /reference:WindowsBase.dll `
    /out:"$(Join-Path $binDir 'TaskbarBadgeOverlay.exe')" `
    "$(Join-Path $srcDir 'TaskbarBadgeOverlay.cs')"
if ($LASTEXITCODE -ne 0) { throw "Failed compiling TaskbarBadgeOverlay.exe" }

Write-Host "Build succeeded:"
Get-ChildItem $binDir -Filter *.exe | Select-Object Name, Length, LastWriteTime
