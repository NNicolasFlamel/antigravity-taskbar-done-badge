<div align="center">

<img src="assets/logo.svg" alt="Taskbar Done Badge Logo" width="84" height="84" />

# Antigravity 任务栏完成角标插件

**当 Antigravity 在后台回答完问题时，自动在 Windows 任务栏图标右上角亮起角标提醒，切回窗口立刻消失。**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D4?logo=windows)](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge)
[![License: MIT](https://img.shields.io/badge/License-MIT-22C55E.svg)](LICENSE)
[![Build](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge/actions/workflows/ci.yml/badge.svg)](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge/actions/workflows/ci.yml)

[English](README.md) | **简体中文**

<br />

<img src="assets/preview.png" alt="Taskbar Done Badge 效果预览" width="680" />

</div>

---

## 关于这个插件与开发初衷

日常使用 Antigravity 时，经常会发一个稍微复杂的问题，然后顺手切去浏览器查资料、写文档或者看代码。但 Antigravity 桌面端目前还没有原生的任务栏完成角标——有时候切出去太投入，完全忘了 AI 其实早就答完了；要么就是隔一会儿切回去看一眼，打断了原本的思路。

一开始我们也考虑过 Windows 原生的任务栏角标接口（`SetOverlayIcon`），但它把角标固定死在了右下角，位置和外观都没法自由调整。于是干脆借助 Antigravity 的 `Stop` 生命周期 Hook，做了这个轻量小插件：**只在 Antigravity 处于后台、回答真正结束时，在任务栏图标右上角（或左上角）亮起一枚精致的完成角标；你点回窗口看回答，它就立刻消失并退出，平时不留任何后台常驻进程。**

这个项目最初只是为了解决自己的日常小困扰。自己用了一段时间觉得非常顺手，又补齐了双击安装和可视化设置界面，便整理出来开源分享给大家。如果你也习惯在等 AI 回答时切去做别的事，希望这个小插件能帮你省去来回切窗口确认的麻烦。

---

## 30 秒傻瓜式安装（仅支持 Windows 10 / 11）

### 方法一：鼠标双击安装（最简单，完全不用敲命令）

1. 点击本页右上角的绿色 **`<> Code`** 按钮 → 点 **`Download ZIP`** 下载压缩包，并**解压**出来。
2. 打开解压后的文件夹，直接**双击 `Install.bat`**。
3. 等待约 2 秒，看到任务栏上的 Antigravity 图标右上角亮起预览角标，就**装好了**！（无需重启电脑或客户端）

> 小提示：如果首次双击 `Install.bat` 时 Windows 弹出蓝色安全提醒，点「**更多信息 → 仍要运行**」即可；或者直接用下面方法二。

### 方法二：一行命令自动装（连下载解压都省了）

在桌面右键选「在终端中打开」（或按 `Win + X` 选 **终端 / PowerShell**），复制下面这一行粘贴进去按回车即可：

```powershell
irm https://raw.githubusercontent.com/NNicolasFlamel/antigravity-taskbar-done-badge/main/scripts/web-install.ps1 | iex
```

---

## 怎么使用？

**装完就不用管了，全自动运行：**

- 给 Antigravity 提问后，放心切去刷网页、看文档、写代码；
- 等它回答结束，任务栏 Antigravity 图标右上角会自动亮起谷歌四色渐变小对勾；
- 你一点回 Antigravity 窗口，角标会**立刻消失**，平时不占任何后台内存；
- 如果你本来就在看着 Antigravity 窗口，它不会弹出来打扰你。

---

## 改颜色、换左上角、加提示音（可视化界面）

不用改代码、不用懂 JSON，点点鼠标就能换样式：

- 直接**双击 `Settings.bat`**（解压文件夹里或插件安装目录里都有）；
- 自由选择：**右上角 / 左上角**、**谷歌渐变 / 绿底对勾 / 蓝底对勾 / 经典小红点**、**角标大小**、**白色外框**、**系统提示音**、**任务栏闪烁**；
- 点「**预览 5 秒**」可以直接在任务栏看实时效果，满意后点「**保存设置**」立即生效！

---

## 临时关闭或彻底卸载

- **临时关闭**：在 Antigravity 左侧 **Plugins → Installed** 里找到 **Taskbar Done Badge**，把开关关掉即可。
- **彻底卸载**：直接双击 **`Uninstall.bat`**。

---

## 常见疑问

- **安全吗？会不会影响或修改 Antigravity？**
  完全安全。所有源码公开透明，安装时仅调用 Windows 自带组件在本机编译；**不修改 Antigravity 任何文件、不注入进程、运行时零联网、平时零后台常驻**。
- **双屏 / 高分屏 / 任务栏居中移动能用吗？**
  全都支持！任务栏图标随其他软件开关左右移动时会自动跟随，支持多显示器、高 DPI 缩放、宽按钮模式，全屏看视频/打游戏时会自动隐藏。
- **支持 macOS / Linux 吗？**
  暂不支持，目前仅适用于 Windows 10 / 11 + Antigravity 桌面端。

---

<details>
<summary><b>开发者 / 进阶说明（手动编辑 config.json、Git 安装、实现原理）</b></summary>

### 手动编辑 `config.json`

配置文件路径：`%USERPROFILE%\.gemini\config\plugins\taskbar-done-badge\config.json`（改完保存下一轮即生效，无需重编译）：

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

| 配置项 | 可选值 | 默认值 | 说明 |
| :--- | :--- | :--- | :--- |
| `corner` | `"top-right"`, `"top-left"` | `"top-right"` | 角标位置（右上角 / 左上角） |
| `theme` | `"google"`, `"green"`, `"blue"`, `"red"` | `"google"` | 样式主题（`red` 为纯红未读圆点，其余带白色对勾） |
| `border` | `true`, `false` | `false` | 是否显示外圈白色描边 |
| `size` | `12` ～ `32` | `18` | 96 DPI 下的逻辑像素直径（高分屏自动缩放） |
| `sound` | `true`, `false` | `false` | 回答完成时是否播放 Windows 默认通知提示音 |
| `flashTaskbar` | `true`, `false` | `false` | 是否同时触发 Windows 原生任务栏橙色闪烁（`FlashWindowEx`） |

### 通过 Git 安装

```powershell
git clone https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge.git
cd antigravity-taskbar-done-badge
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Preview
```

### 命令行临时预览其他样式

```powershell
& "$env:USERPROFILE\.gemini\config\plugins\taskbar-done-badge\bin\TaskbarBadgeOverlay.exe" --force --theme=green --border=true --corner=top-left --timeout=6
```

### 实现原理

1. `hooks.json` 注册了 Antigravity 的 `Stop` 生命周期 Hook，调用 `bin\TaskbarBadgeHook.exe`。
2. 回答正常结束且 `Antigravity` 不在前台时，`TaskbarBadgeHook.exe` 以完全分离模式（`bInheritHandles = false`）启动 `bin\TaskbarBadgeOverlay.exe`，约 `60 ms` 内返回 `{"decision":"stop"}` 退出。
3. `TaskbarBadgeOverlay.exe` 通过 Windows UI Automation 定位任务栏按钮（`Appid: electron.app.Antigravity`），使用 `UpdateLayeredWindow` 绘制逐像素抗锯齿的鼠标穿透浮层（`WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`），并在切回窗口的瞬间自动销毁退出。

</details>

## 开源协议

[MIT](LICENSE)
