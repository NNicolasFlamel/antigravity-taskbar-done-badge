<div align="center">

<img src="assets/logo.svg" alt="Taskbar Done Badge Logo" width="84" height="84" />

# Antigravity Taskbar Done Badge

**Get a clear completion badge right on your Windows taskbar icon when Antigravity finishes answering in the background.**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D4?logo=windows)](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge)
[![License: MIT](https://img.shields.io/badge/License-MIT-22C55E.svg)](LICENSE)
[![Build](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge/actions/workflows/ci.yml/badge.svg)](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge/actions/workflows/ci.yml)

**English** | [简体中文](README.zh-CN.md)

<br />

<img src="assets/preview.png" alt="Taskbar Done Badge Preview" width="680" />

</div>

---

## About & Why We Built This

When using Antigravity, it's common to send a complex prompt and switch over to your browser, docs, or code while it works. Because the Antigravity desktop app doesn't currently offer a native completion badge on the Windows taskbar, it's easy to either forget the reply finished minutes ago or keep switching back just to check on progress.

Windows' built-in `SetOverlayIcon` API also restricts badges to the bottom-right corner with limited visual control. So we built a small, lightweight plugin around Antigravity's `Stop` lifecycle hook: whenever a response finishes while Antigravity is in the background, a crisp badge appears in the top-right (or top-left) corner of its taskbar icon, then vanishes and exits cleanly the instant you click back — with zero background process left running when idle.

This started as a personal quality-of-life tool to solve a daily annoyance. After smoothing out the styling and adding double-click install and visual settings, we decided to share it as an open-source project for anyone else on Windows who likes to multitask while Antigravity works.

---

## Install in 30 Seconds (Windows 10 / 11)

### Option A: Double-Click Install (Easiest — No Commands Needed)

1. Click the green **`<> Code`** button at the top-right of this page → click **`Download ZIP`**, then **unzip** the folder.
2. Open the unzipped folder and **double-click `Install.bat`**.
3. Wait 2 seconds — when you see the badge pop up on your Antigravity taskbar icon, **you're all set!**

> If Windows shows a blue SmartScreen prompt on first double-click, click **More info → Run anyway** (or use Option B below).

### Option B: One-Line PowerShell Install (No Download / No Git Needed)

Press `Win + X` → open **Terminal / PowerShell**, paste this single line, and press `Enter`:

```powershell
irm https://raw.githubusercontent.com/NNicolasFlamel/antigravity-taskbar-done-badge/main/scripts/web-install.ps1 | iex
```

---

## How to Use

**Nothing to configure — it works automatically!**

- Ask Antigravity a question and switch to your browser, docs, or other apps.
- As soon as Antigravity finishes answering, a badge appears on the **top-right** of its taskbar icon.
- The moment you click back to Antigravity, the badge **disappears automatically** (zero background process when idle).
- If you're already looking at Antigravity, it stays out of your way and won't pop up.

---

## Customize Color, Position, or Sound (Visual Settings)

Want to switch to a **green check**, **blue check**, or **red dot**, move it to the **top-left**, add a **white border**, resize it, or turn on a **notification sound**?

- Just **double-click `Settings.bat`** (inside the folder you downloaded, or inside `%USERPROFILE%\.gemini\config\plugins\taskbar-done-badge`).
- Pick your options, click **Preview (5s)** to see it live on your taskbar, and click **Save**.

---

## Pause or Uninstall

- **Temporarily turn off**: Open Antigravity → **Plugins → Installed** → toggle off **Taskbar Done Badge**.
- **Completely uninstall**: Double-click **`Uninstall.bat`**.

---

## FAQ

- **Which systems are supported?** Windows 10 and Windows 11 running the Google Antigravity Desktop App.
- **Is it safe?** Yes! Everything is open-source C# code compiled locally on your PC using Windows' built-in `.NET Framework`. It does **not** inject into or modify Antigravity, makes **zero** network calls at runtime, and uses **zero** background memory when idle.
- **Does it work with multi-monitor / centered / wide taskbars?** Yes — it automatically tracks Windows 11 centered icons, multi-monitor taskbars, "Never combine" buttons, HiDPI scaling, and hides during fullscreen videos/games.

---

<details>
<summary><b>Advanced / Developer Details (config.json, CLI flags, Architecture)</b></summary>

### Manual `config.json`

Edit `%USERPROFILE%\.gemini\config\plugins\taskbar-done-badge\config.json` (takes effect on the next response without rebuilding):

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
| `corner` | `"top-right"`, `"top-left"` | `"top-right"` | Corner of the Antigravity taskbar icon |
| `theme` | `"google"`, `"green"`, `"blue"`, `"red"` | `"google"` | Badge color theme (`red` renders a clean dot without checkmark) |
| `border` | `true`, `false` | `false` | Draw a crisp white outer ring around the badge |
| `size` | `12` – `32` | `18` | Logical diameter at 96 DPI (scales automatically with display DPI) |
| `sound` | `true`, `false` | `false` | Play Windows default notification sound |
| `flashTaskbar` | `true`, `false` | `false` | Also trigger native Windows taskbar flashing (`FlashWindowEx`) |

### Install via Git

```powershell
git clone https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge.git
cd antigravity-taskbar-done-badge
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Preview
```

### CLI Preview Test

```powershell
& "$env:USERPROFILE\.gemini\config\plugins\taskbar-done-badge\bin\TaskbarBadgeOverlay.exe" --force --theme=green --border=true --corner=top-left --timeout=6
```

### How It Works

1. `hooks.json` registers an Antigravity `Stop` lifecycle hook invoking `bin\TaskbarBadgeHook.exe`.
2. On normal turn completion when `Antigravity` is not the foreground window, `TaskbarBadgeHook.exe` launches `bin\TaskbarBadgeOverlay.exe` detached (`bInheritHandles = false`) and immediately returns `{"decision":"stop"}` (~60 ms).
3. `TaskbarBadgeOverlay.exe` finds the Antigravity taskbar button via Windows UI Automation (`Appid: electron.app.Antigravity`), draws a per-pixel alpha click-through overlay (`UpdateLayeredWindow` + `WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`), and exits the instant `Antigravity` regains focus.

</details>

## License

[MIT](LICENSE)
