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
- **低内存 Edge 抖音小窗 & 等比缩放**
  - 一键以 Edge 应用模式（`--app=https://www.douyin.com`）打开低内存独立小窗，并自动按窗口句柄（HWND）绑定，抖音改标题也不会丢失；
  - 支持 `9:16` 竖屏 / `16:9` 横屏快捷切换、滑块等比缩放、拖动自动锁定比例（自动忽略普通多标签浏览器和最大化窗口）；
  - 标题栏左侧自带**悬浮小图钉按钮**，一键切换小窗置顶/取消置顶。
- **内置画面快捷键 & 精简扩展**
  - 客户端内置「清屏开关 (`J`)」「界面缩小 (`Alt+-`)」「界面放大 (`Alt+=`)」「重置缩放 (`Alt+0`)」按钮；
  - 仓库附带 2KB 超轻量 Edge 扩展 [`douyin-mini-css/`](./douyin-mini-css/)，在小窗模式下自动缩小右侧互动栏与左下角文案。
- **关闭确认 & 右下角托盘常驻**
  - 点关闭 `×` 弹出确认：可选择最小化到右下角系统托盘继续后台监听，或彻底退出；双击托盘图标随时恢复窗口。

## 快速开始

### 方式一：直接下载 Release（推荐）
1. 前往 [Releases](https://github.com/a582277847/AgentFocus-Windows/releases) 下载：
   - **单文件直接运行版**：`AgentFocus-Windows-v2.4.0-win-x64.exe`（下载即用，无需解压）；
   - **完整压缩包**：`AgentFocus-Windows-v2.4.0-win-x64.zip`（含单文件 `.exe` + 最新 `douyin-mini-css` 抖音小窗精简扩展）。
   - *(需系统已安装 [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0))*
2. 双击运行 `.exe`；
3. 首次启动会自动配置反重力 Hook（在反重力中开启新对话或重启后立即生效）；
4. 点击 **「打开低内存抖音小窗 (Edge)」**（或在下拉框手动绑定已打开的抖音窗口）即可开始使用。

### 强烈建议：加载抖音小窗精简界面扩展（`douyin-mini-css`）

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
