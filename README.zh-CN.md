<div align="center">

<img src="assets/logo.svg" alt="Taskbar Done Badge Logo" width="88" height="88" />

# Antigravity Taskbar Done Badge

**当 Antigravity 在后台回答完你的问题时，直接在 Windows 10/11 任务栏图标右上角（或左上角）亮起完成角标。**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D4?logo=windows)](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge)
[![License: MIT](https://img.shields.io/badge/License-MIT-22C55E.svg)](LICENSE)
[![Build](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge/actions/workflows/ci.yml/badge.svg)](https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge/actions/workflows/ci.yml)

[English](README.md) | **简体中文**

<br />

<img src="assets/preview.png" alt="Taskbar Done Badge 效果预览" width="680" />

</div>

---

## 为什么做这个插件？

提问后切去刷网页、写文档或看代码时，很难一眼判断后台的 Antigravity 是否已经答完。Windows 原生的 `SetOverlayIcon` 接口又把角标死锁在右下角、样式受限。

**Taskbar Done Badge** 基于 Antigravity 的 `Stop` 生命周期 Hook，结合 Windows UI Automation 和透明穿透浮层，在后台回答完成时，直接在任务栏 Antigravity 图标的**右上角或左上角**渲染一枚精致的完成角标，切回窗口后自动消失。

## 主要特性

- **自由指定右上角 / 左上角**：突破 Windows 原生角标只能固定在右下角的限制。
- **4 套内置样式，改 `config.json` 即生效**：支持 `google`（无白框谷歌四色渐变 + 白对勾）、`green`（绿底白对勾）、`blue`（蓝底白对勾）、`red`（经典未读小红点），还可按需开关白色外框、调节尺寸。
- **智能不打扰**：仅在 Antigravity 处于后台且正常回答完成时触发；如果你正在看着 Antigravity 窗口，或手动取消生成，不会误触。
- **切回即消，平时零常驻**：一旦点击或切换回 Antigravity 窗口，角标立即消失并自动退出进程，平时不占后台内存。
- **完全鼠标穿透、不抢焦点**：直接点角标也能正常点中下面的 Antigravity 图标切回窗口。
- **高兼容桌面适配**：自动跟随 Windows 11 居中任务栏图标左右位移、兼容多显示器任务栏、兼容“从不合并任务栏按钮”宽标签、Per-Monitor 高 DPI 清晰渲染，全屏看视频/自动隐藏任务栏时自动避让。
- **纯源码本地编译、零外部依赖**：仅调用 Windows 自带 `.NET Framework 4.x` 编译器（`csc.exe`）约 2 秒编完，不依赖 Python/Node/VS，不注入 Antigravity 进程，无任何联网行为。

## 环境要求

- **系统**：Windows 10 / Windows 11
- **客户端**：Google Antigravity 桌面端（Antigravity App）

## 快速安装

1. 克隆仓库（或点击 GitHub 页面 **Code → Download ZIP** 解压）：

   ```powershell
   git clone https://github.com/NNicolasFlamel/antigravity-taskbar-done-badge.git
   cd antigravity-taskbar-done-badge
   ```

2. 运行一键安装脚本（会自动复制到 `%USERPROFILE%\.gemini\config\plugins\taskbar-done-badge` 并在本机编译）：

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
   ```

3. 安装完成！下一轮对话起就会自动生效。你也可以随时在 Antigravity 左侧 **Plugins → Installed → Taskbar Done Badge** 中一键开启或关闭（如果桌面端缓存未及时刷新出新目录，刷新界面或重启一次客户端即可看到）。

> 想安装后立刻预览效果，可以加上 `-Preview` 参数：
> ```powershell
> powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Preview
> ```

## 自定义配置（`config.json`）

直接编辑 `%USERPROFILE%\.gemini\config\plugins\taskbar-done-badge\config.json`，保存后下一轮回答立刻生效，**无需重新编译**：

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
| `corner` | `"top-right"`, `"top-left"` | `"top-right"` | 角标显示在任务栏图标的右上角或左上角 |
| `theme` | `"google"`, `"green"`, `"red"`, `"blue"` | `"google"` | 主题风格（`red` 为纯红圆点，其余带白色对勾） |
| `border` | `true`, `false` | `false` | 是否在角标最外圈添加白色描边 |
| `size` | `12` ～ `32` | `18` | 96 DPI 下的逻辑像素大小（高分屏自动按 DPI 等比缩放） |
| `sound` | `true`, `false` | `false` | 显示角标时是否同步播放 Windows 默认系统通知提示音 |
| `flashTaskbar` | `true`, `false` | `false` | 是否同时触发 Windows 原生任务栏图标橙色闪烁（`FlashWindowEx`） |

## 手动预览测试

即使 Antigravity 当前在前台，也可以运行下面的命令强制预览 6 秒：

```powershell
& "$env:USERPROFILE\.gemini\config\plugins\taskbar-done-badge\bin\TaskbarBadgeOverlay.exe" --force --timeout=6
```

也可以通过命令行临时试看其他样式（不改动 `config.json`）：

```powershell
& "$env:USERPROFILE\.gemini\config\plugins\taskbar-done-badge\bin\TaskbarBadgeOverlay.exe" --force --theme=green --border=true --corner=top-left --timeout=6
```

## 卸载

在仓库目录运行卸载脚本（或直接删除 `%USERPROFILE%\.gemini\config\plugins\taskbar-done-badge` 文件夹）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1
```

## 实现原理与安全说明

1. `hooks.json` 注册了 Antigravity 的 `Stop` 生命周期 Hook，调用 `bin\TaskbarBadgeHook.exe`。
2. 每轮正常结束且 `Antigravity` 不在前台时，`TaskbarBadgeHook.exe` 以完全分离模式（`bInheritHandles = false`）拉起 `bin\TaskbarBadgeOverlay.exe`，并在约 `60 ms` 内返回 `{"decision":"stop"}` 退出，绝不卡顿对话。
3. `TaskbarBadgeOverlay.exe` 通过 Windows 原生 UI Automation 实时读取任务栏 Antigravity 按钮坐标，使用 `UpdateLayeredWindow` 绘制逐像素抗锯齿的穿透浮层（`WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`），并在你切回 Antigravity 的瞬间退出清理。
4. 全程**不注入 DLL、不修改 Antigravity 客户端文件、无任何网络请求或数据上报**，全部源码透明可审计。

## 开源协议

[MIT](LICENSE)
