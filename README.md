# AgentFocus-Windows（反重力 Antigravity + GPT/Codex + Orca 抖音小窗自动切换）

<p align="center">
  <img src="./docs/assets/agent-focus-meme.jpg" alt="AgentFocus-Windows" width="380" />
</p>

> 基于开源项目 [Xhuiz/CodexFocus-Windows](https://github.com/Xhuiz/CodexFocus-Windows) 与原版 [GeniusMarker/CodexFocus](https://github.com/GeniusMarker/CodexFocus) 深度改造，新增 **Google Antigravity（反重力）**、**GPT / Codex Desktop** 与 **Orca（多 Agent 工作台）** 支持、低内存 Edge 抖音小窗、不抢鼠标控制、标题栏悬浮置顶图钉及系统托盘常驻。

> [!IMPORTANT]
> **测试范围说明**：作者目前**仅实测了 Google Antigravity（反重力）+ Edge 抖音小窗**的完整联动流程；GPT / Codex 桌面端、Orca、抖音桌面客户端以及其他 Windows 版本/环境**均未做完整实测**，如遇到兼容问题欢迎提 Issue 或 PR。

## 核心功能

- **三引擎自动监听（谁干完切回谁）**
  - **Google Antigravity（反重力）**：一键自动写入 `~/.gemini/config/hooks.json`（保留你原有的 `orca-status` 等 Hook 配置），通过 `PreInvocation` / `Stop` 钩子实时感知任务开始与结束。
  - **GPT / Codex Desktop**：监听 `~/.codex/sessions` 会话日志，默认兼容 Windows 下 `ChatGPT.exe` 与 `Codex.exe` 进程名。
  - **Orca（反重力 & Codex）**：自动识别在 Orca 中运行的 Antigravity（通过 `ORCA_PANE_KEY` 环境变量）与 Codex（通过会话 `originator: orca_desktop`），任务完成后自动暂停抖音并**精准切回 `Orca.exe` 窗口**。
- **不抢鼠标 + 智能防误暂停**
  - 通过 Windows 系统媒体会话（SMTC）检测抖音真实播放状态，若发消息时视频已在播放则保持播放、绝不误暂停；
  - 使用系统媒体控制 / 空格键（`Space`）暂停与恢复，全程**不移动你的鼠标指针**。
- **内置抖音小窗（WebView2，免装任何浏览器扩展！）**
  - `v3.0.0` 起软件直接内置基于系统 Edge WebView2 内核的独立抖音小窗，**无需再加载 `douyin-mini-css` 扩展**，单文件 `.exe` 下载即用；
  - 界面精简 CSS、三个独立实时缩放滑块（9:16 竖屏与 16:9 横屏分别记忆）、纯净单窗模式、高清多尺寸 Q 版图标、伪装标题与标题栏原生置顶图钉全部内置；
  - 拖动边框通过 `WM_SIZING` 原生等比锁定比例，直接通过 JS 精准控制 `<video>` 播放与暂停，不抢鼠标、不误伤普通浏览器，主软件关闭时自动同步关闭小窗；
  - 登录态持久化保存在 `%LOCALAPPDATA%\CodexFocusWindows\WebView2`（仅首次打开需扫码登录一次）。
- **关闭确认 & 右下角托盘常驻**
  - 点关闭 `×` 弹出确认：可选择最小化到右下角系统托盘继续后台监听，或彻底退出；双击托盘图标随时恢复窗口。

## 快速开始

### 方式一：直接下载 Release（推荐）
1. 前往 [Releases](https://github.com/a582277847/AgentFocus-Windows/releases) 下载：
   - **单文件直接运行版（推荐）**：`AgentFocus-Windows-v3.0.0-win-x64.exe`（**免装任何浏览器扩展**，下载双击即用）；
   - **完整压缩包**：`AgentFocus-Windows-v3.0.0-win-x64.zip`（含单文件 `.exe` + 可选外置 Edge 扩展 `douyin-mini-css`）。
   - *(需系统已安装 [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)，Windows 10/11 默认已自带 WebView2 运行时)*
2. 双击运行 `.exe`；
3. 首次启动会自动配置反重力 Hook（在反重力中开启新对话或重启后立即生效）；
4. 点击 **「打开内置抖音小窗」**（首次扫码登录一次抖音）即可开始使用。

### 可选：外部 Edge 扩展（`douyin-mini-css`）

> `v3.0.0` 使用软件自带的**内置抖音小窗**已不再需要安装此扩展；仅当你手动绑定外部 Edge 浏览器窗口时才需要加载。

> **这个扩展的作用是什么？**
> 仅运行桌面端 `.exe` 就能完成 AI 自动切换与暂停；加载 `douyin-mini-css` 扩展后，还能解锁完整的**小窗画面精调与伪装体验**：
> 1. **实时独立缩放界面元素**：配合软件里的三个滑块，实时调整抖音小窗的**右侧互动栏、左下角文案、底部控制栏**大小（9:16 竖屏与 16:9 横屏分别独立记忆）；
> 2. **一键纯净单窗模式**：点击软件里的「纯净单窗模式」，瞬间隐藏全部按钮、文案、弹幕与进度条（鼠标移到底部自动浮现进度条）；
> 3. **修复 16:9 横屏小窗布局**：自动去除抖音网页顶部占位与最小高度限制，让 16:9 视频完整居中铺满；
> 4. **精简干扰浮层**：自动缩小并淡化左上角超大圆形关闭 `✕` 与右上角 `消息 (99+)` 胶囊；
> 5. **自定义小窗标题与左上角图标**：实时同步软件里填写的伪装标题，并将左上角抖音图标替换为自定义 Q 版头像（自动拦截抖音未读消息红点改回原图标）。

**安装步骤（2 秒搞定）：**
1. 在 Edge 地址栏打开 `edge://extensions/`，开启 **开发人员模式**；
2. 点击 **加载解压缩的扩展**，选择压缩包或仓库中的 `douyin-mini-css` 文件夹；
3. 切回抖音小窗按 `F5` 刷新即可生效。

### 方式二：从源码编译
需要 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)（Windows 10/11）：

```powershell
dotnet build CodexFocus.sln -c Release
dotnet run --project tests/CodexFocus.Tests/CodexFocus.Tests.csproj -c Release --no-build
```

编译产物位于 `src/CodexFocus.Windows/bin/Release/net8.0-windows10.0.19041.0/CodexFocus.Windows.exe`。

## 致谢

- 上游 Windows 移植版：[Xhuiz/CodexFocus-Windows](https://github.com/Xhuiz/CodexFocus-Windows)
- 原版 macOS 创意与实现：[GeniusMarker/CodexFocus](https://github.com/GeniusMarker/CodexFocus)
