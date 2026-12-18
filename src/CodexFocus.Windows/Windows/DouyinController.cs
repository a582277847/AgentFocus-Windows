using System.Diagnostics;
using System.IO;
using CodexFocus.Core.Monitoring;
using CodexFocus.Core.Settings;

namespace CodexFocus.Windows.Windows;

public sealed class DouyinController : ICodexFocusActions
{
    private readonly WindowActivator windowActivator;
    private readonly WindowsMediaController mediaController = new();
    private readonly AppSettings settings;
    private readonly Action<string> log;
    private bool pausedByApp;
    private int actionId;
    private int lastObservedDouyinWidth;
    private int lastObservedDouyinHeight;
    private IntPtr pinnedDouyinHandle = IntPtr.Zero;
    private IntPtr pipDouyinHandle = IntPtr.Zero;
    private bool parentMinimizedForPip;

    public DouyinController(WindowActivator windowActivator, AppSettings settings, Action<string>? log = null)
    {
        this.windowActivator = windowActivator;
        this.settings = settings;
        this.log = log ?? (_ => { });
    }

    public IntPtr PinnedDouyinHandle => pipDouyinHandle != IntPtr.Zero ? pipDouyinHandle : pinnedDouyinHandle;

    public void PinDouyinWindow(WindowMatch? match)
    {
        if (match is null)
        {
            pinnedDouyinHandle = IntPtr.Zero;
            pipDouyinHandle = IntPtr.Zero;
            parentMinimizedForPip = false;
            return;
        }

        pinnedDouyinHandle = match.Handle;
        lastObservedDouyinWidth = match.Right - match.Left;
        lastObservedDouyinHeight = match.Bottom - match.Top;
        log($"已绑定抖音窗口：{match.Description}");
    }

    public void SyncPipSingleWindowMode()
    {
        if (pinnedDouyinHandle == IntPtr.Zero)
        {
            // Auto-adopt an already-open Douyin Edge mini-window (e.g., after app restart)
            var existingMini = windowActivator.EnumerateWindows()
                .FirstOrDefault(w =>
                    w.ProcessId != Environment.ProcessId &&
                    string.Equals(w.ProcessName, "msedge", StringComparison.OrdinalIgnoreCase) &&
                    !w.Title.Contains("Microsoft", StringComparison.OrdinalIgnoreCase) &&
                    (w.Title.Contains(settings.DouyinCustomTitle, StringComparison.OrdinalIgnoreCase) ||
                     w.Title.Contains("正在努力工作", StringComparison.OrdinalIgnoreCase) ||
                     w.Title.Contains("带薪思考", StringComparison.OrdinalIgnoreCase) ||
                     w.Title.Contains("抖音", StringComparison.OrdinalIgnoreCase)) &&
                    (NativeMethods.GetWindowLongW(w.Handle, NativeMethods.GwlExStyle) & NativeMethods.WsExTopMost) == 0);

            if (existingMini is not null)
            {
                pinnedDouyinHandle = existingMini.Handle;
                log($"已自动接管抖音小窗：{existingMini.Description}");
            }
            else
            {
                return;
            }
        }

        // Edge Document Picture-in-Picture windows are always WS_EX_TOPMOST msedge windows
        // (or titled "画中画" / "Picture-in-Picture" / "douyin.com").
        var pipCandidate = FindPipWindowCandidate();

        if (pipCandidate is not null)
        {
            if (pipDouyinHandle != pipCandidate.Handle)
            {
                pipDouyinHandle = pipCandidate.Handle;
                log($"检测到抖音画中画小窗（{pipCandidate.Description}），已自动收起原窗口");
            }

            if (!NativeMethods.IsIconic(pinnedDouyinHandle))
            {
                NativeMethods.ShowWindow(pinnedDouyinHandle, NativeMethods.SwMinimize);
                parentMinimizedForPip = true;
            }
        }
        else if (pipDouyinHandle != IntPtr.Zero)
        {
            pipDouyinHandle = IntPtr.Zero;
            if (parentMinimizedForPip && NativeMethods.IsWindowVisible(pinnedDouyinHandle))
            {
                NativeMethods.ShowWindow(pinnedDouyinHandle, NativeMethods.SwRestore);
                log("画中画小窗已关闭，已恢复原抖音窗口");
            }

            parentMinimizedForPip = false;
        }
    }

    public async Task ToggleSinglePipWindowAsync()
    {
        if (pinnedDouyinHandle == IntPtr.Zero)
        {
            var found = FindDouyinWindow();
            if (found is not null)
            {
                PinDouyinWindow(found);
            }
            else
            {
                log("未找到抖音窗口，请先打开或绑定抖音小窗");
                return;
            }
        }

        // If PiP window is already open, toggle showing/hiding the parent window
        var existingPip = FindPipWindowCandidate();
        if (existingPip is not null)
        {
            pipDouyinHandle = existingPip.Handle;
            if (!NativeMethods.IsIconic(pinnedDouyinHandle))
            {
                NativeMethods.ShowWindow(pinnedDouyinHandle, NativeMethods.SwMinimize);
                parentMinimizedForPip = true;
                log("已收起原抖音窗口，只保留纯净视频小窗");
            }
            else
            {
                NativeMethods.ShowWindow(pinnedDouyinHandle, NativeMethods.SwRestore);
                parentMinimizedForPip = false;
                log("已恢复显示原抖音窗口");
            }

            return;
        }

        // Otherwise activate Douyin, send 'U' to trigger PiP, and auto-minimize parent when PiP appears
        var parent = windowActivator.FindByHandle(pinnedDouyinHandle);
        if (parent is null)
        {
            log("原抖音窗口已关闭");
            return;
        }

        windowActivator.Activate(parent, settings.DouyinAlwaysOnTop);
        await Task.Delay(120).ConfigureAwait(false);
        windowActivator.SendKey(NativeMethods.VkU, withAlt: false);
        log("已尝试触发抖音画中画 (U)...");

        for (var i = 0; i < 12; i++)
        {
            await Task.Delay(150).ConfigureAwait(false);
            var pip = FindPipWindowCandidate();
            if (pip is not null)
            {
                pipDouyinHandle = pip.Handle;
                NativeMethods.ShowWindow(pinnedDouyinHandle, NativeMethods.SwMinimize);
                parentMinimizedForPip = true;
                log($"已进入纯净单窗模式（{pip.Description}），原窗口已收起");
                return;
            }
        }

        log("提示：如未自动弹出画中画，请在抖音画面内按一下 U 键，弹出后会自动收起原窗口");
    }

    private WindowMatch? FindPipWindowCandidate()
    {
        return windowActivator.EnumerateWindows()
            .FirstOrDefault(w =>
            {
                if (w.Handle == pinnedDouyinHandle || w.ProcessId == Environment.ProcessId)
                {
                    return false;
                }

                if (!string.Equals(w.ProcessName, "msedge", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                if (w.Area < 20_000)
                {
                    return false;
                }

                var isTopmost = (NativeMethods.GetWindowLongW(w.Handle, NativeMethods.GwlExStyle) & NativeMethods.WsExTopMost) != 0;
                var isPipTitle = w.Title.Contains("画中画", StringComparison.OrdinalIgnoreCase) ||
                                 w.Title.Contains("Picture", StringComparison.OrdinalIgnoreCase) ||
                                 w.Title.Contains("douyin.com", StringComparison.OrdinalIgnoreCase);

                if (w.Title.Contains("Microsoft", StringComparison.OrdinalIgnoreCase) &&
                    w.Title.Contains("Edge", StringComparison.OrdinalIgnoreCase) &&
                    !isTopmost)
                {
                    return false;
                }

                return isTopmost || isPipTitle;
            });
    }

    public WindowMatch? FindDouyinWindow()
    {
        if (pipDouyinHandle != IntPtr.Zero)
        {
            var pip = windowActivator.FindByHandle(pipDouyinHandle);
            if (pip is not null)
            {
                return pip;
            }

            pipDouyinHandle = IntPtr.Zero;
        }

        if (pinnedDouyinHandle != IntPtr.Zero)
        {
            var pinned = windowActivator.FindByHandle(pinnedDouyinHandle);
            if (pinned is not null)
            {
                return pinned;
            }

            pinnedDouyinHandle = IntPtr.Zero;
        }

        return windowActivator.FindFirst(settings.DouyinWindowKeywords, allowTitleMatch: true);
    }

    public async Task ResumeDouyinAsync(CancellationToken cancellationToken)
    {
        var currentActionId = Interlocked.Increment(ref actionId);
        var douyin = FindDouyinWindow();
        if (douyin is null)
        {
            log("未找到抖音窗口（可点击“打开低内存抖音小窗”）");
            return;
        }

        log($"激活抖音：{douyin.Description}");
        windowActivator.Activate(douyin, settings.DouyinAlwaysOnTop);

        var playbackState = await mediaController.GetDouyinPlaybackStateAsync().ConfigureAwait(false);
        if (currentActionId != actionId)
        {
            return;
        }

        if (playbackState == MediaPlaybackCheck.Playing)
        {
            pausedByApp = false;
            log("检测到抖音已在播放中，保持播放（不会误暂停）");
            return;
        }

        if (playbackState == MediaPlaybackCheck.Paused)
        {
            if (await mediaController.TryPlayDouyinAsync().ConfigureAwait(false))
            {
                pausedByApp = false;
                log("已通过系统媒体控制恢复抖音播放");
                return;
            }
        }
        else if (!pausedByApp)
        {
            log("未检测到暂停状态且非本应用暂停，跳过空格触发");
            return;
        }

        await Task.Delay(TimeSpan.FromMilliseconds(settings.ActivationDelayMilliseconds), cancellationToken).ConfigureAwait(false);
        if (currentActionId != actionId)
        {
            return;
        }

        if (windowActivator.SendSpaceKey())
        {
            pausedByApp = false;
            log("已发送空格键继续播放（不移动鼠标）");
        }
        else
        {
            log("发送空格键继续播放失败");
        }
    }

    public Task PauseDouyinAndReturnToCodexAsync(CancellationToken cancellationToken)
    {
        return PauseDouyinAndReturnAsync(AgentTarget.Codex, cancellationToken);
    }

    public async Task PauseDouyinAndReturnAsync(AgentTarget target, CancellationToken cancellationToken)
    {
        var currentActionId = Interlocked.Increment(ref actionId);
        var douyin = FindDouyinWindow();
        if (douyin is null)
        {
            log("未找到抖音窗口，跳过暂停");
            ActivateAgent(target);
            return;
        }

        var playbackState = await mediaController.GetDouyinPlaybackStateAsync().ConfigureAwait(false);
        if (currentActionId != actionId)
        {
            return;
        }

        if (playbackState == MediaPlaybackCheck.Paused)
        {
            pausedByApp = true;
            log("检测到抖音已暂停，直接切回 AI");
            ActivateAgent(target);
            return;
        }

        if (playbackState == MediaPlaybackCheck.Playing)
        {
            if (await mediaController.TryPauseDouyinAsync().ConfigureAwait(false))
            {
                pausedByApp = true;
                log("已通过系统媒体控制暂停抖音");
                await Task.Delay(TimeSpan.FromMilliseconds(Math.Max(settings.ReturnDelayMilliseconds, 80)), cancellationToken).ConfigureAwait(false);
                if (currentActionId == actionId)
                {
                    ActivateAgent(target);
                }

                return;
            }
        }

        log($"激活抖音准备暂停：{douyin.Description}");
        windowActivator.Activate(douyin, settings.DouyinAlwaysOnTop);

        if (!pausedByApp)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(settings.ActivationDelayMilliseconds), cancellationToken).ConfigureAwait(false);
            if (currentActionId == actionId && windowActivator.SendSpaceKey())
            {
                pausedByApp = true;
                log("已发送空格键暂停播放（不移动鼠标）");
            }
        }
        else
        {
            log("抖音已由本应用暂停，跳过重复触发");
        }

        var returnDelay = Math.Max(settings.ReturnDelayMilliseconds, 150);
        await Task.Delay(TimeSpan.FromMilliseconds(returnDelay), cancellationToken).ConfigureAwait(false);
        if (currentActionId == actionId)
        {
            ActivateAgent(target);
        }
    }

    public bool ActivateDouyinForTest()
    {
        var douyin = FindDouyinWindow();
        if (douyin is null)
        {
            log("测试失败：未找到抖音窗口");
            return false;
        }

        var activated = windowActivator.Activate(douyin);
        log(activated ? $"已切到抖音：{douyin.Description}" : "切到抖音失败");
        return activated;
    }

    public bool ActivateCodexForTest()
    {
        return ActivateAgent(AgentTarget.Codex);
    }

    public bool ActivateAntigravityForTest()
    {
        return ActivateAgent(AgentTarget.Antigravity);
    }

    public async Task SendDouyinClearScreenAsync()
    {
        await SendDouyinShortcutAsync(NativeMethods.VkJ, withAlt: false, "清屏 (J)").ConfigureAwait(false);
    }

    public async Task SendDouyinMiniPlayerAsync()
    {
        // If PiP is already open, close it and restore parent window
        var existingPip = FindPipWindowCandidate();
        if (existingPip is not null)
        {
            NativeMethods.PostMessageW(existingPip.Handle, NativeMethods.WmClose, IntPtr.Zero, IntPtr.Zero);
            pipDouyinHandle = IntPtr.Zero;
            if (pinnedDouyinHandle != IntPtr.Zero)
            {
                NativeMethods.ShowWindow(pinnedDouyinHandle, NativeMethods.SwRestore);
                parentMinimizedForPip = false;
            }

            log("已关闭画中画小窗并恢复原抖音窗口");
            return;
        }

        // Ensure parent window is pinned and restored before sending 'U'
        var douyin = FindDouyinWindow();
        if (douyin is null)
        {
            log("操作失败：未找到抖音窗口（画中画小窗 U）");
            return;
        }

        if (pinnedDouyinHandle == IntPtr.Zero)
        {
            pinnedDouyinHandle = douyin.Handle;
        }

        windowActivator.Activate(douyin, settings.DouyinAlwaysOnTop);
        await Task.Delay(120).ConfigureAwait(false);
        var ok = windowActivator.SendKey(NativeMethods.VkU, withAlt: false);
        log(ok ? "已发送画中画快捷键 (U)" : "发送画中画快捷键 (U) 失败");

        for (var i = 0; i < 12; i++)
        {
            await Task.Delay(150).ConfigureAwait(false);
            var pip = FindPipWindowCandidate();
            if (pip is not null)
            {
                pipDouyinHandle = pip.Handle;
                NativeMethods.ShowWindow(pinnedDouyinHandle, NativeMethods.SwMinimize);
                parentMinimizedForPip = true;
                log("已进入画中画小窗模式，原窗口已自动收起");
                return;
            }
        }
    }

    public async Task SendDouyinShrinkUiAsync()
    {
        await SendDouyinShortcutAsync(NativeMethods.VkOemMinus, withAlt: true, "界面缩小 (Alt+-)").ConfigureAwait(false);
    }

    public async Task SendDouyinEnlargeUiAsync()
    {
        await SendDouyinShortcutAsync(NativeMethods.VkOemPlus, withAlt: true, "界面放大 (Alt+=)").ConfigureAwait(false);
    }

    public async Task SendDouyinResetUiAsync()
    {
        await SendDouyinShortcutAsync(NativeMethods.Vk0, withAlt: true, "重置界面缩放 (Alt+0)").ConfigureAwait(false);
    }

    public async Task SendDouyinShrinkCtrlBarAsync()
    {
        await SendDouyinShortcutAsync(NativeMethods.VkOemOpenBrackets, withAlt: true, "底栏缩小 (Alt+[)").ConfigureAwait(false);
    }

    public async Task SendDouyinEnlargeCtrlBarAsync()
    {
        await SendDouyinShortcutAsync(NativeMethods.VkOemCloseBrackets, withAlt: true, "底栏放大 (Alt+])").ConfigureAwait(false);
    }

    private async Task SendDouyinShortcutAsync(ushort vk, bool withAlt, string label)
    {
        var douyin = FindDouyinWindow();
        if (douyin is null)
        {
            log($"操作失败：未找到抖音窗口（{label}）");
            return;
        }

        windowActivator.Activate(douyin);
        await Task.Delay(90).ConfigureAwait(false);
        var ok = windowActivator.SendKey(vk, withAlt);
        log(ok ? $"已向抖音发送：{label}" : $"发送失败：{label}");
    }

    public void ClosePinnedDouyinWindow()
    {
        if (pipDouyinHandle != IntPtr.Zero && NativeMethods.IsWindowVisible(pipDouyinHandle))
        {
            NativeMethods.PostMessageW(pipDouyinHandle, NativeMethods.WmClose, IntPtr.Zero, IntPtr.Zero);
            pipDouyinHandle = IntPtr.Zero;
        }

        var handle = pinnedDouyinHandle;
        if (handle != IntPtr.Zero)
        {
            NativeMethods.PostMessageW(handle, NativeMethods.WmClose, IntPtr.Zero, IntPtr.Zero);
            pinnedDouyinHandle = IntPtr.Zero;
            parentMinimizedForPip = false;
            log("已同步关闭抖音小窗");
        }
    }

    public bool SetDouyinTopmost(bool topmost)
    {
        var handle = pinnedDouyinHandle != IntPtr.Zero
            ? pinnedDouyinHandle
            : FindDouyinWindow()?.Handle ?? IntPtr.Zero;
        if (handle == IntPtr.Zero)
        {
            log("未找到抖音窗口，无法切换置顶");
            return false;
        }

        var ok = windowActivator.SetTopmost(handle, topmost);
        log(ok ? $"已{(topmost ? "开启" : "取消")}抖音小窗置顶" : "切换抖音小窗置顶失败");
        return ok;
    }

    public bool ApplyDouyinWindowSize(int width, int height, bool topmost)
    {
        var douyin = FindDouyinWindow();
        if (douyin is null)
        {
            log("未找到抖音窗口，无法调整大小");
            return false;
        }

        var ok = windowActivator.ResizeWindow(douyin, width, height, topmost);
        if (ok)
        {
            lastObservedDouyinWidth = width;
            lastObservedDouyinHeight = height;
            log($"已调整抖音窗口为 {width}x{height}（置顶：{(topmost ? "开" : "关")}）");
        }
        else
        {
            log("调整抖音窗口大小失败");
        }

        return ok;
    }

    public void SyncDouyinAspectRatioIfResized()
    {
        if (!settings.DouyinAspectRatioLocked || settings.DouyinAspectWidth <= 0 || settings.DouyinAspectHeight <= 0)
        {
            return;
        }

        // Only enforce proportional lock on an explicitly bound mini-window (launched via "打开低内存抖音小窗" or manually bound),
        // never on an unbound regular browser window.
        if (pinnedDouyinHandle == IntPtr.Zero)
        {
            return;
        }

        var douyin = windowActivator.FindByHandle(pinnedDouyinHandle);
        if (douyin is null || NativeMethods.IsIconic(douyin.Handle) || NativeMethods.IsZoomed(douyin.Handle))
        {
            return;
        }

        // Skip regular multi-tab browser windows (app-mode Edge windows don't have "Microsoft Edge" in their title).
        if (douyin.Title.Contains("Microsoft", StringComparison.OrdinalIgnoreCase) &&
            douyin.Title.Contains("Edge", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var currentW = douyin.Right - douyin.Left;
        var currentH = douyin.Bottom - douyin.Top;
        if (currentW <= 0 || currentH <= 0)
        {
            return;
        }

        if (lastObservedDouyinWidth == 0 || lastObservedDouyinHeight == 0)
        {
            lastObservedDouyinWidth = currentW;
            lastObservedDouyinHeight = currentH;
            return;
        }

        if (Math.Abs(currentW - lastObservedDouyinWidth) <= 2 && Math.Abs(currentH - lastObservedDouyinHeight) <= 2)
        {
            return;
        }

        var ratio = (double)settings.DouyinAspectWidth / settings.DouyinAspectHeight;
        var deltaW = Math.Abs(currentW - lastObservedDouyinWidth);
        var deltaH = Math.Abs(currentH - lastObservedDouyinHeight);

        int targetW;
        int targetH;
        if (deltaW >= deltaH)
        {
            targetW = Math.Clamp(currentW, 220, 1400);
            targetH = (int)Math.Round(targetW / ratio);
        }
        else
        {
            targetH = Math.Clamp(currentH, 220, 1600);
            targetW = (int)Math.Round(targetH * ratio);
        }

        if (Math.Abs(targetW - currentW) > 4 || Math.Abs(targetH - currentH) > 4)
        {
            if (windowActivator.ResizeWindow(douyin, targetW, targetH, settings.DouyinAlwaysOnTop))
            {
                lastObservedDouyinWidth = targetW;
                lastObservedDouyinHeight = targetH;
                return;
            }
        }

        lastObservedDouyinWidth = currentW;
        lastObservedDouyinHeight = currentH;
    }

    public bool LaunchMiniDouyin()
    {
        var width = settings.DouyinTargetWidth;
        var height = settings.DouyinTargetHeight;
        var existingHandles = windowActivator.EnumerateWindows()
            .Select(w => w.Handle)
            .ToHashSet();

        var edgePaths = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft", "Edge", "Application", "msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft", "Edge", "Application", "msedge.exe")
        };

        var browserPath = edgePaths.FirstOrDefault(File.Exists) ?? "msedge.exe";
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = browserPath,
                Arguments = $"--app=https://www.douyin.com --window-size={width},{height}",
                UseShellExecute = true
            });
            log($"已启动低内存 Edge 抖音小窗（{width}x{height}），正在自动绑定窗口...");
            _ = AutoBindNewDouyinWindowAsync(existingHandles, width, height);
            return true;
        }
        catch (Exception ex)
        {
            log($"启动抖音小窗失败：{ex.Message}");
            return false;
        }
    }

    private async Task AutoBindNewDouyinWindowAsync(HashSet<IntPtr> existingHandles, int width, int height)
    {
        for (var i = 0; i < 30; i++)
        {
            await Task.Delay(250).ConfigureAwait(false);
            var candidate = windowActivator.EnumerateWindows()
                .FirstOrDefault(w => !existingHandles.Contains(w.Handle) &&
                                     w.ProcessId != Environment.ProcessId &&
                                     w.Area > 10_000 &&
                                     (string.Equals(w.ProcessName, "msedge", StringComparison.OrdinalIgnoreCase) ||
                                      w.Title.Contains("抖音", StringComparison.OrdinalIgnoreCase)));
            if (candidate is not null)
            {
                PinDouyinWindow(candidate);
                windowActivator.ResizeWindow(candidate, width, height, settings.DouyinAlwaysOnTop);
                return;
            }
        }
    }

    private bool ActivateAgent(AgentTarget target)
    {
        var keywords = target == AgentTarget.Antigravity
            ? settings.AntigravityWindowKeywords
            : settings.CodexWindowKeywords;
        var name = target.DisplayName();

        var match = windowActivator.FindFirst(keywords, allowTitleMatch: false);
        if (match is null)
        {
            log($"未找到 {name} 窗口");
            return false;
        }

        var activated = windowActivator.Activate(match);
        log(activated ? $"已切回 {name}：{match.Description}" : $"切回 {name} 失败");
        return activated;
    }
}
