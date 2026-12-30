<div align="center">

<img src="assets/logo.svg" alt="Taskbar Done Badge Logo" width="88" height="88" />

# Antigravity Taskbar Done Badge

**Show a crisp completion badge right on the Windows 10/11 Antigravity taskbar icon when a response finishes in the background.**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D4?logo=windows)](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge)
[![License: MIT](https://img.shields.io/badge/License-MIT-22C55E.svg)](LICENSE)
[![Build](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge/actions/workflows/ci.yml/badge.svg)](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge/actions/workflows/ci.yml)

**English** | [简体中文](README.zh-CN.md)

<br />

<img src="assets/preview.png" alt="Taskbar Done Badge Preview" width="680" />

</div>

---

## Why This Plugin?

When you send a prompt to Antigravity and switch to your browser, terminal, or documents, Windows doesn't put a status badge on the Antigravity taskbar icon once the answer is ready — and Windows' native `SetOverlayIcon` API is hardcoded to the bottom-right corner.

**Taskbar Done Badge** uses Antigravity's native `Stop` lifecycle hook together with Windows UI Automation and a click-through layered overlay so you get an instant, unobtrusive completion badge right on the **top-right (or top-left)** corner of your Antigravity taskbar icon.

## Features

- **Top-Right / Top-Left Placement** — Breaks free from Windows' bottom-right-only `SetOverlayIcon` limitation.
- **4 Built-in Styles via `config.json`** — `google` (borderless 4-color gradient + white checkmark), `green`, `blue`, and `red` (unread dot), with optional white border and custom size.
- **Smart & Unobtrusive** — Only triggers when Antigravity is in the background and the turn finishes normally (never interrupts while you're already looking at Antigravity or when you cancel a run).
- **Auto-Dismiss & Zero Idle Footprint** — Disappears the instant you switch back to Antigravity and exits cleanly; no background daemon runs while idle.
- **Click-Through & Non-Focus-Stealing** — Clicking directly on the badge clicks straight through to the Antigravity taskbar icon.
- **Dynamic Taskbar Tracking** — Automatically follows centered Windows 11 icons as other apps open/close, works across multi-monitor taskbars, supports "Never combine" wide taskbar buttons, adapts to Per-Monitor HiDPI scaling, and hides automatically during fullscreen apps or auto-hidden taskbars.
- **Zero External Dependencies & 100% Auditable** — Pure C# source compiled locally on your machine using Windows' built-in `.NET Framework 4.x` (`csc.exe`). No DLL injection, no network requests, no telemetry.

## Requirements

- **OS**: Windows 10 or Windows 11 (x64 / x86 with built-in .NET Framework 4.x)
- **App**: Google Antigravity Desktop App

## Quick Install

1. Clone this repository (or download and unzip the source code):

   ```powershell
   git clone https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge.git
   cd antigravity-taskbar-done-badge
   ```

2. Run the one-click installer (copies the plugin to `%USERPROFILE%\.gemini\config\plugins\taskbar-done-badge` and compiles it locally in ~2 seconds):

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
   ```

3. That's it! Antigravity automatically discovers enabled plugins on the next turn. You can also manage or toggle it anytime under **Plugins → Installed → Taskbar Done Badge** (refresh or restart Antigravity if the UI cache hasn't listed the new folder yet).

> Want to preview the badge immediately after installing? Pass `-Preview`:
> ```powershell
> powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Preview
> ```

## Configuration (`config.json`)

Edit `%USERPROFILE%\.gemini\config\plugins\taskbar-done-badge\config.json` — changes take effect on the very next response without recompiling:

```json
{
  "corner": "top-right",
  "theme": "google",
  "border": false,
  "size": 18,
  "sound": false,
  "flashTaskbar": false
}
```

| Option | Values | Default | Description |
| :--- | :--- | :--- | :--- |
| `corner` | `"top-right"`, `"top-left"` | `"top-right"` | Corner of the Antigravity taskbar icon where the badge appears |
| `theme` | `"google"`, `"green"`, `"red"`, `"blue"` | `"google"` | Badge color style (`red` renders a clean unread dot; others show a white checkmark) |
| `border` | `true`, `false` | `false` | Whether to draw a crisp white outer ring around the badge |
| `size` | `12` – `32` | `18` | Logical badge diameter in pixels at 96 DPI (scales automatically with display DPI) |
| `sound` | `true`, `false` | `false` | Play your Windows default notification sound when the badge appears |
| `flashTaskbar` | `true`, `false` | `false` | Also trigger native Windows taskbar flashing (`FlashWindowEx`) |

## Manual Test & Troubleshooting

Preview the badge for 6 seconds even while Antigravity is in the foreground:

```powershell
& "$env:USERPROFILE\.gemini\config\plugins\taskbar-done-badge\bin\TaskbarBadgeOverlay.exe" --force --timeout=6
```

You can also try themes on the fly via CLI flags:

```powershell
& "$env:USERPROFILE\.gemini\config\plugins\taskbar-done-badge\bin\TaskbarBadgeOverlay.exe" --force --theme=green --border=true --corner=top-left --timeout=6
```

## Uninstall

Run the uninstaller from the repository directory (or remove `%USERPROFILE%\.gemini\config\plugins\taskbar-done-badge` directly):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1
```

## How It Works (Security & Privacy)

1. `hooks.json` registers a `Stop` lifecycle hook calling `bin\TaskbarBadgeHook.exe`.
2. When an Antigravity turn finishes (`terminationReason != "USER_CANCELED"`) and `Antigravity` is **not** the active foreground window, `TaskbarBadgeHook.exe` spawns `bin\TaskbarBadgeOverlay.exe` detached (`bInheritHandles = false`) and immediately exits with `{"decision":"stop"}` in ~60 ms so it never blocks Antigravity.
3. `TaskbarBadgeOverlay.exe` locates the Antigravity button via standard Windows UI Automation (`Appid: electron.app.Antigravity`), renders an anti-aliased premultiplied-alpha window (`UpdateLayeredWindow` + `WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`), tracks taskbar movement, and exits the moment `Antigravity` regains focus.
4. No DLL injection, no modification to Antigravity binaries, no background service when idle, and zero network calls.

## License

[MIT](LICENSE)
