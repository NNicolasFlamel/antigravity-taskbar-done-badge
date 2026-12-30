param(
    [switch]$SelfTest
)

$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Windows.Forms, System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()

$isZh = [System.Globalization.CultureInfo]::CurrentUICulture.Name -like 'zh*'

# Pure ASCII JSON with \uXXXX escapes prevents PowerShell 5.1 UTF-8/GBK encoding issues.
$zhJson = @'
{
  "title": "Antigravity \u4efb\u52a1\u680f\u89d2\u6807\u8bbe\u7f6e",
  "notInstalled": "\u68c0\u6d4b\u5230\u63d2\u4ef6\u5c1a\u672a\u5b89\u88c5\uff0c\u8bf7\u5148\u53cc\u51fb Install.bat \u5b8c\u6210\u5b89\u88c5\u3002",
  "cornerLabel": "\u89d2\u6807\u4f4d\u7f6e",
  "cornerTopRight": "\u53f3\u4e0a\u89d2 (top-right)",
  "cornerTopLeft": "\u5de6\u4e0a\u89d2 (top-left)",
  "themeLabel": "\u89d2\u6807\u6837\u5f0f",
  "themeGoogle": "\u8c37\u6b4c\u56db\u8272\u6e10\u53d8 + \u767d\u5bf9\u52fe (google)",
  "themeGreen": "\u7eff\u5e95\u767d\u5bf9\u52fe (green)",
  "themeBlue": "\u84dd\u5e95\u767d\u5bf9\u52fe (blue)",
  "themeRed": "\u7ecf\u5178\u672a\u8bfb\u5c0f\u7ea2\u70b9 (red)",
  "sizeLabel": "\u89d2\u6807\u5927\u5c0f (12~32)",
  "borderCheck": "\u663e\u793a\u6700\u5916\u5708\u767d\u8272\u63cf\u8fb9",
  "soundCheck": "\u56de\u7b54\u5b8c\u6210\u65f6\u64ad\u653e\u7cfb\u7edf\u63d0\u793a\u97f3",
  "flashCheck": "\u540c\u65f6\u95ea\u70c1\u4efb\u52a1\u680f\u56fe\u6807",
  "btnPreview": "\u9884\u89c8 5 \u79d2",
  "btnSave": "\u4fdd\u5b58\u8bbe\u7f6e",
  "btnClose": "\u5173\u95ed",
  "savedMsg": "\u5df2\u4fdd\u5b58\uff01\u4e0b\u4e00\u8f6e\u56de\u7b54\u7acb\u5373\u751f\u6548\u3002",
  "previewMsg": "\u6b63\u5728\u4efb\u52a1\u6807\u9884\u89c8 5 \u79d2..."
}
'@

$enJson = @'
{
  "title": "Antigravity Taskbar Badge Settings",
  "notInstalled": "Plugin is not installed yet. Please double-click Install.bat first.",
  "cornerLabel": "Badge Position",
  "cornerTopRight": "Top-Right (top-right)",
  "cornerTopLeft": "Top-Left (top-left)",
  "themeLabel": "Badge Style",
  "themeGoogle": "Google 4-Color Gradient + Check (google)",
  "themeGreen": "Green Circle + Check (green)",
  "themeBlue": "Blue Circle + Check (blue)",
  "themeRed": "Red Unread Dot (red)",
  "sizeLabel": "Badge Size (12-32 px)",
  "borderCheck": "Show white outer border",
  "soundCheck": "Play Windows notification sound",
  "flashCheck": "Also flash taskbar icon",
  "btnPreview": "Preview (5s)",
  "btnSave": "Save",
  "btnClose": "Close",
  "savedMsg": "Saved! Takes effect on the next response.",
  "previewMsg": "Showing 5-second preview on taskbar..."
}
'@

$t = if ($isZh) { $zhJson | ConvertFrom-Json } else { $enJson | ConvertFrom-Json }

$installedRoot = Join-Path $env:USERPROFILE '.gemini\config\plugins\taskbar-done-badge'
$configPath = Join-Path $installedRoot 'config.json'
$overlayExe = Join-Path $installedRoot 'bin\TaskbarBadgeOverlay.exe'

if (-not (Test-Path $overlayExe)) {
    if ($SelfTest) {
        throw "Overlay binary not found at $overlayExe"
    }
    [System.Windows.Forms.MessageBox]::Show(
        $t.notInstalled,
        $t.title,
        [System.Windows.Forms.MessageBoxButtons]::OK,
        [System.Windows.Forms.MessageBoxIcon]::Information
    ) | Out-Null
    exit 1
}

# Load current settings with safe defaults
$cfg = [ordered]@{
    corner       = 'top-right'
    theme        = 'google'
    border       = $false
    size         = 18
    sound        = $false
    flashTaskbar = $false
}

if (Test-Path $configPath) {
    try {
        $raw = Get-Content $configPath -Raw | ConvertFrom-Json
        if ($raw.corner) { $cfg.corner = [string]$raw.corner }
        if ($raw.theme) { $cfg.theme = [string]$raw.theme }
        if ($null -ne $raw.border) { $cfg.border = [bool]$raw.border }
        if ($null -ne $raw.size) { $cfg.size = [Math]::Min(32, [Math]::Max(12, [int]$raw.size)) }
        if ($null -ne $raw.sound) { $cfg.sound = [bool]$raw.sound }
        if ($null -ne $raw.flashTaskbar) { $cfg.flashTaskbar = [bool]$raw.flashTaskbar }
    } catch {}
}

$form = New-Object System.Windows.Forms.Form
$form.Text = $t.title
$form.Size = New-Object System.Drawing.Size(430, 385)
$form.StartPosition = 'CenterScreen'
$form.FormBorderStyle = 'FixedDialog'
$form.MaximizeBox = $false
$form.MinimizeBox = $false
$form.BackColor = [System.Drawing.Color]::FromArgb(248, 250, 252)
$form.Font = New-Object System.Drawing.Font('Segoe UI', 9.5)

$cornerValues = @('top-right', 'top-left')
$themeValues = @('google', 'green', 'blue', 'red')

# Corner
$lblCorner = New-Object System.Windows.Forms.Label
$lblCorner.Text = $t.cornerLabel
$lblCorner.Location = New-Object System.Drawing.Point(24, 22)
$lblCorner.AutoSize = $true
$form.Controls.Add($lblCorner)

$cmbCorner = New-Object System.Windows.Forms.ComboBox
$cmbCorner.DropDownStyle = 'DropDownList'
$cmbCorner.Location = New-Object System.Drawing.Point(24, 45)
$cmbCorner.Size = New-Object System.Drawing.Size(366, 28)
[void]$cmbCorner.Items.Add($t.cornerTopRight)
[void]$cmbCorner.Items.Add($t.cornerTopLeft)
$cmbCorner.SelectedIndex = if ($cfg.corner -eq 'top-left') { 1 } else { 0 }
$form.Controls.Add($cmbCorner)

# Theme
$lblTheme = New-Object System.Windows.Forms.Label
$lblTheme.Text = $t.themeLabel
$lblTheme.Location = New-Object System.Drawing.Point(24, 84)
$lblTheme.AutoSize = $true
$form.Controls.Add($lblTheme)

$cmbTheme = New-Object System.Windows.Forms.ComboBox
$cmbTheme.DropDownStyle = 'DropDownList'
$cmbTheme.Location = New-Object System.Drawing.Point(24, 107)
$cmbTheme.Size = New-Object System.Drawing.Size(366, 28)
[void]$cmbTheme.Items.Add($t.themeGoogle)
[void]$cmbTheme.Items.Add($t.themeGreen)
[void]$cmbTheme.Items.Add($t.themeBlue)
[void]$cmbTheme.Items.Add($t.themeRed)
$themeIdx = [Array]::IndexOf($themeValues, $cfg.theme.ToLowerInvariant())
$cmbTheme.SelectedIndex = if ($themeIdx -ge 0) { $themeIdx } else { 0 }
$form.Controls.Add($cmbTheme)

# Size
$lblSize = New-Object System.Windows.Forms.Label
$lblSize.Text = $t.sizeLabel
$lblSize.Location = New-Object System.Drawing.Point(24, 148)
$lblSize.AutoSize = $true
$form.Controls.Add($lblSize)

$numSize = New-Object System.Windows.Forms.NumericUpDown
$numSize.Minimum = 12
$numSize.Maximum = 32
$numSize.Value = $cfg.size
$numSize.Location = New-Object System.Drawing.Point(324, 145)
$numSize.Size = New-Object System.Drawing.Size(66, 26)
$form.Controls.Add($numSize)

$trkSize = New-Object System.Windows.Forms.TrackBar
$trkSize.Minimum = 12
$trkSize.Maximum = 32
$trkSize.TickFrequency = 2
$trkSize.Value = $cfg.size
$trkSize.Location = New-Object System.Drawing.Point(20, 174)
$trkSize.Size = New-Object System.Drawing.Size(374, 34)
$form.Controls.Add($trkSize)

$trkSize.Add_ValueChanged({
    if ($numSize.Value -ne $trkSize.Value) { $numSize.Value = $trkSize.Value }
})
$numSize.Add_ValueChanged({
    if ($trkSize.Value -ne [int]$numSize.Value) { $trkSize.Value = [int]$numSize.Value }
})

# Checkboxes
$chkBorder = New-Object System.Windows.Forms.CheckBox
$chkBorder.Text = $t.borderCheck
$chkBorder.Checked = $cfg.border
$chkBorder.Location = New-Object System.Drawing.Point(24, 214)
$chkBorder.AutoSize = $true
$form.Controls.Add($chkBorder)

$chkSound = New-Object System.Windows.Forms.CheckBox
$chkSound.Text = $t.soundCheck
$chkSound.Checked = $cfg.sound
$chkSound.Location = New-Object System.Drawing.Point(24, 240)
$chkSound.AutoSize = $true
$form.Controls.Add($chkSound)

$chkFlash = New-Object System.Windows.Forms.CheckBox
$chkFlash.Text = $t.flashCheck
$chkFlash.Checked = $cfg.flashTaskbar
$chkFlash.Location = New-Object System.Drawing.Point(24, 266)
$chkFlash.AutoSize = $true
$form.Controls.Add($chkFlash)

# Status label
$lblStatus = New-Object System.Windows.Forms.Label
$lblStatus.Text = ''
$lblStatus.ForeColor = [System.Drawing.Color]::FromArgb(22, 163, 74)
$lblStatus.Location = New-Object System.Drawing.Point(24, 294)
$lblStatus.Size = New-Object System.Drawing.Size(366, 20)
$form.Controls.Add($lblStatus)

# Buttons
$btnPreview = New-Object System.Windows.Forms.Button
$btnPreview.Text = $t.btnPreview
$btnPreview.Location = New-Object System.Drawing.Point(24, 316)
$btnPreview.Size = New-Object System.Drawing.Size(114, 32)
$form.Controls.Add($btnPreview)

$btnSave = New-Object System.Windows.Forms.Button
$btnSave.Text = $t.btnSave
$btnSave.Location = New-Object System.Drawing.Point(150, 316)
$btnSave.Size = New-Object System.Drawing.Size(114, 32)
$btnSave.BackColor = [System.Drawing.Color]::FromArgb(37, 99, 235)
$btnSave.ForeColor = [System.Drawing.Color]::White
$btnSave.FlatStyle = 'Flat'
$form.Controls.Add($btnSave)

$btnClose = New-Object System.Windows.Forms.Button
$btnClose.Text = $t.btnClose
$btnClose.Location = New-Object System.Drawing.Point(276, 316)
$btnClose.Size = New-Object System.Drawing.Size(114, 32)
$form.Controls.Add($btnClose)

$getSelected = {
    [ordered]@{
        corner       = $cornerValues[$cmbCorner.SelectedIndex]
        theme        = $themeValues[$cmbTheme.SelectedIndex]
        border       = [bool]$chkBorder.Checked
        size         = [int]$numSize.Value
        sound        = [bool]$chkSound.Checked
        flashTaskbar = [bool]$chkFlash.Checked
    }
}

$btnPreview.Add_Click({
    $sel = & $getSelected
    Get-Process -Name TaskbarBadgeOverlay -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    $argsList = @(
        '--force',
        '--timeout=5',
        "--corner=$($sel.corner)",
        "--theme=$($sel.theme)",
        "--border=$($sel.border.ToString().ToLowerInvariant())",
        "--size=$($sel.size)",
        $(if ($sel.sound) { '--sound' } else { '--no-sound' }),
        '--no-flash'
    ) -join ' '
    Start-Process -FilePath $overlayExe -ArgumentList $argsList
    $lblStatus.Text = $t.previewMsg
})

$btnSave.Add_Click({
    $sel = & $getSelected
    $jsonOut = ($sel | ConvertTo-Json -Depth 3) + "`r`n"
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($configPath, $jsonOut, $utf8NoBom)
    $lblStatus.Text = $t.savedMsg
})

$btnClose.Add_Click({
    $form.Close()
})

if ($SelfTest) {
    $sel = & $getSelected
    Write-Output "SELF_TEST_OK title=[$($form.Text)] corner=$($sel.corner) theme=$($sel.theme) size=$($sel.size) border=$($sel.border) sound=$($sel.sound) flash=$($sel.flashTaskbar)"
    $form.Dispose()
    exit 0
}

[void]$form.ShowDialog()
$form.Dispose()
