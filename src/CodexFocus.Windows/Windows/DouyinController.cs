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
    private EmbeddedDouyinWindow? embeddedWindow;
    private Action<bool>? onEmbeddedTopmostChanged;
    private Action<bool>? onEmbeddedPureModeChanged;
    private Action<bool>? onEmbeddedHideControlsChanged;
    private Action<bool>? onEmbeddedLockRatioChanged;
    private AgentTarget? foregroundAgentBeforeDouyin;

    public DouyinController(WindowActivator windowActivator, AppSettings settings, Action<string>? log = null)
    {
        this.windowActivator = windowActivator;
        this.settings = settings;
        this.log = log ?? (_ => { });
    }

    public bool IsEmbeddedWindowOpen => embeddedWindow is not null;

    public bool IsDouyinWindowVisible
    {
        get
        {
            var win = embeddedWindow;
            if (win is not null)
            {
                return InvokeOnUi(() => win.IsVisible && win.WindowState != System.Windows.WindowState.Minimized);
            }

            var external = FindDouyinWindow();
            return external is not null && !NativeMethods.IsIconic(external.Handle);
        }
    }

    public void ToggleDouyinWindowVisibility()
    {
        var win = embeddedWindow;
        if (win is not null)
        {
            var shouldHide = InvokeOnUi(() => win.IsVisible && win.WindowState != System.Windows.WindowState.Minimized);
            if (shouldHide)
            {
                InvokeOnUi(() =>
                {
                    _ = win.TryPauseAsync();
                    win.Hide();
                    return true;
                });
                log("已隐藏内置抖音小窗（并暂停播放）");
            }
            else
            {
                InvokeOnUi(() =>
                {
                    if (win.WindowState == System.Windows.WindowState.Minimized)
                    {
                        win.WindowState = System.Windows.WindowState.Normal;
                    }

                    win.Show();
                    win.Activate();
                    return true;
                });
                log("已显示内置抖音小窗");
            }

            return;
        }

        LaunchMiniDouyin();
    }

    public IntPtr PinnedDouyinHandle => IsEmbeddedWindowOpen
        ? IntPtr.Zero
        : (pipDouyinHandle != IntPtr.Zero ? pipDouyinHandle : pinnedDouyinHandle);

    public void AttachEmbeddedCallbacks(
        EmbeddedDouyinWindow? existingWindow,
        Action<bool> onTopmostChanged,
        Action<bool> onPureModeChanged,
        Action<bool> onHideControlsChanged,
        Action<bool> onLockRatioChanged)
    {
        embeddedWindow = existingWindow;
        onEmbeddedTopmostChanged = onTopmostChanged;
        onEmbeddedPureModeChanged = onPureModeChanged;
        onEmbeddedHideControlsChanged = onHideControlsChanged;
        onEmbeddedLockRatioChanged = onLockRatioChanged;
    }

    public EmbeddedDouyinWindow? GetEmbeddedWindow() => embeddedWindow;

    public void PushEmbeddedUiSettings()
    {
        var win = embeddedWindow;
        if (win is null)
        {
            return;
        }

        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null)
        {
            return;
        }

        dispatcher.BeginInvoke(() => _ = win.PushUiSettingsAsync());
    }

    public void NavigateMiniWindow(string url)
    {
        var normalized = AppSettings.NormalizeUrl(url);
        settings.MiniWindowUrl = normalized;
        var win = embeddedWindow;
        if (win is not null)
        {
            InvokeOnUi(() =>
            {
                if (win.WindowState == System.Windows.WindowState.Minimized)
                {
                    win.WindowState = System.Windows.WindowState.Normal;
                }

                win.Show();
                win.Activate();
                win.NavigateTo(normalized);
                return true;
            });
            return;
        }

        LaunchMiniDouyin();
    }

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

    public void SyncPipSingleWindowMode(IReadOnlyList<WindowMatch>? snapshot = null)
    {
        if (IsEmbeddedWindowOpen)
        {
            return;
        }

        var windows = snapshot ?? windowActivator.EnumerateWindows();

        if (pinnedDouyinHandle == IntPtr.Zero)
        {
            // Auto-adopt an already-open Douyin Edge mini-window (e.g., after app restart)
            var existingMini = windows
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
        var pipCandidate = FindPipWindowCandidate(windows);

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

    private WindowMatch? FindPipWindowCandidate(IReadOnlyList<WindowMatch>? snapshot = null)
    {
        var windows = snapshot ?? windowActivator.EnumerateWindows();
        return windows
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

    public WindowMatch? FindDouyinWindow(IReadOnlyList<WindowMatch>? snapshot = null)
    {
        var win = embeddedWindow;
        if (win is not null)
        {
            var match = InvokeOnUi(() =>
            {
                if (embeddedWindow is null)
                {
                    return null;
                }

                var hwnd = win.WindowHandle;
                var w = (int)Math.Round(win.ActualWidth > 0 ? win.ActualWidth : win.Width);
                var h = (int)Math.Round(win.ActualHeight > 0 ? win.ActualHeight : win.Height);
                var title = string.IsNullOrWhiteSpace(win.Title) ? "内置抖音小窗" : win.Title;
                return new WindowMatch(hwnd, title, "内置小窗", 0, 0, w, h, Environment.ProcessId);
            });
            if (match is not null)
            {
                return match;
            }
        }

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

        return snapshot is not null
            ? windowActivator.FindFirst(snapshot, settings.DouyinWindowKeywords, allowTitleMatch: true)
            : windowActivator.FindFirst(settings.DouyinWindowKeywords, allowTitleMatch: true);
    }

    public async Task ResumeDouyinAsync(CancellationToken cancellationToken)
    {
        var currentActionId = Interlocked.Increment(ref actionId);
        CaptureForegroundAgentTarget();
        var win = embeddedWindow;
        if (win is not null)
        {
            var (hwnd, title) = await InvokeOnUiAsync(() =>
            {
                if (win.WindowState == System.Windows.WindowState.Minimized)
                {
                    win.WindowState = System.Windows.WindowState.Normal;
                }

                win.Show();
                win.Activate();
                return (win.WindowHandle, win.Title ?? "内置抖音小窗");
            }).ConfigureAwait(false);

            if (hwnd != IntPtr.Zero)
            {
                windowActivator.Activate(new WindowMatch(hwnd, title, "内置小窗", 0, 0, 360, 640, Environment.ProcessId), settings.DouyinAlwaysOnTop);
            }

            if (currentActionId != actionId)
            {
                return;
            }

            var embeddedState = await InvokeOnUiAsync(() => win.GetPlaybackStateAsync()).ConfigureAwait(false);
            if (embeddedState == MediaPlaybackCheck.Playing)
            {
                pausedByApp = false;
                log("内置抖音小窗已在播放中，保持播放");
                return;
            }

            var played = await InvokeOnUiAsync(() => win.TryPlayAsync()).ConfigureAwait(false);
            pausedByApp = false;
            log(played ? "已激活内置抖音小窗并恢复播放" : "已激活内置抖音小窗（等待视频加载）");
            return;
        }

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
        var effectiveTarget = foregroundAgentBeforeDouyin ?? target;
        foregroundAgentBeforeDouyin = null;
        var win = embeddedWindow;
        if (win is not null)
        {
            var paused = await InvokeOnUiAsync(() => win.TryPauseAsync()).ConfigureAwait(false);
            if (currentActionId != actionId)
            {
                return;
            }

            pausedByApp = true;
            log(paused ? "已直接暂停内置抖音小窗" : "内置抖音小窗未在播放，直接切回 AI");
            if (settings.ReturnDelayMilliseconds > 0)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(settings.ReturnDelayMilliseconds), cancellationToken).ConfigureAwait(false);
            }

            if (currentActionId == actionId)
            {
                ActivateAgent(effectiveTarget);
            }

            return;
        }

        var douyin = FindDouyinWindow();
        if (douyin is null)
        {
            log("未找到抖音窗口，跳过暂停");
            ActivateAgent(effectiveTarget);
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
            ActivateAgent(effectiveTarget);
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
                    ActivateAgent(effectiveTarget);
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
            ActivateAgent(effectiveTarget);
        }
    }

    public bool ActivateDouyinForTest()
    {
        var win = embeddedWindow;
        if (win is not null)
        {
            InvokeOnUi(() =>
            {
                if (win.WindowState == System.Windows.WindowState.Minimized)
                {
                    win.WindowState = System.Windows.WindowState.Normal;
                }

                win.Show();
                win.Activate();
                return true;
            });
            log("已切到内置抖音小窗");
            return true;
        }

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

    public bool ActivateOrcaForTest()
    {
        return ActivateAgent(AgentTarget.Orca);
    }

    public async Task SendDouyinClearScreenAsync()
    {
        var win = embeddedWindow;
        if (win is not null)
        {
            await InvokeOnUiAsync(() => win.SendKeyAsync("j", 74)).ConfigureAwait(false);
            log("已向内置抖音小窗发送：清屏 (J)");
            return;
        }

        await SendDouyinShortcutAsync(NativeMethods.VkJ, withAlt: false, "清屏 (J)").ConfigureAwait(false);
    }

    public async Task SendDouyinMiniPlayerAsync()
    {
        var win = embeddedWindow;
        if (win is not null)
        {
            await InvokeOnUiAsync(() => win.SendKeyAsync("u", 85)).ConfigureAwait(false);
            log("已向内置抖音小窗发送：小窗快捷键 (U)");
            return;
        }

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
        var win = embeddedWindow;
        if (win is not null)
        {
            embeddedWindow = null;
            InvokeOnUi(() =>
            {
                win.Close();
                return true;
            });
            log("已同步关闭内置抖音小窗");
        }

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
        var win = embeddedWindow;
        if (win is not null)
        {
            settings.DouyinAlwaysOnTop = topmost;
            InvokeOnUi(() =>
            {
                win.ApplyWindowChromeState();
                return true;
            });
            log($"已{(topmost ? "开启" : "取消")}内置抖音小窗置顶");
            return true;
        }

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
        var win = embeddedWindow;
        if (win is not null)
        {
            settings.DouyinAlwaysOnTop = topmost;
            InvokeOnUi(() =>
            {
                win.ApplyTargetSize(width, height);
                win.ApplyWindowChromeState();
                return true;
            });
            log($"已调整内置抖音小窗为 {width}x{height}（置顶：{(topmost ? "开" : "关")}）");
            return true;
        }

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
        if (IsEmbeddedWindowOpen || !settings.DouyinAspectRatioLocked || settings.DouyinAspectWidth <= 0 || settings.DouyinAspectHeight <= 0)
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
        var existingEmbedded = embeddedWindow;
        if (existingEmbedded is not null)
        {
            InvokeOnUi(() =>
            {
                if (existingEmbedded.WindowState == System.Windows.WindowState.Minimized)
                {
                    existingEmbedded.WindowState = System.Windows.WindowState.Normal;
                }

                existingEmbedded.Show();
                existingEmbedded.Activate();
                return true;
            });
            log("内置抖音小窗已打开，已直接切到现有小窗");
            return true;
        }

        var ok = InvokeOnUi(() =>
        {
            var win = new EmbeddedDouyinWindow(
                settings,
                topmost => onEmbeddedTopmostChanged?.Invoke(topmost),
                pure => onEmbeddedPureModeChanged?.Invoke(pure),
                hideCtrl => onEmbeddedHideControlsChanged?.Invoke(hideCtrl),
                lockRatio => onEmbeddedLockRatioChanged?.Invoke(lockRatio),
                log);
            win.Closed += (_, _) =>
            {
                if (ReferenceEquals(embeddedWindow, win))
                {
                    embeddedWindow = null;
                    log("内置抖音小窗已关闭");
                }
            };
            embeddedWindow = win;
            win.Show();
            win.Activate();
            return true;
        });

        return ok;
    }

    private static T InvokeOnUi<T>(Func<T> func)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            return func();
        }

        return dispatcher.Invoke(func);
    }

    private static async Task<T> InvokeOnUiAsync<T>(Func<T> func)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            return func();
        }

        return await dispatcher.InvokeAsync(func).Task.ConfigureAwait(false);
    }

    private static async Task<T> InvokeOnUiAsync<T>(Func<Task<T>> func)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            return await func().ConfigureAwait(false);
        }

        var innerTask = await dispatcher.InvokeAsync(func).Task.ConfigureAwait(false);
        return await innerTask.ConfigureAwait(false);
    }

    private static async Task InvokeOnUiAsync(Func<Task> func)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            await func().ConfigureAwait(false);
            return;
        }

        var innerTask = await dispatcher.InvokeAsync(func).Task.ConfigureAwait(false);
        await innerTask.ConfigureAwait(false);
    }

    private void CaptureForegroundAgentTarget()
    {
        var fg = windowActivator.GetForegroundWindowMatch();
        if (fg is null)
        {
            return;
        }

        if (settings.OrcaWindowKeywords.Any(k => string.Equals(fg.ProcessName, k, StringComparison.OrdinalIgnoreCase)))
        {
            foregroundAgentBeforeDouyin = AgentTarget.Orca;
            log($"记录当前前台窗口：Orca（{fg.Description}）");
        }
        else if (settings.AntigravityWindowKeywords.Any(k => string.Equals(fg.ProcessName, k, StringComparison.OrdinalIgnoreCase)))
        {
            foregroundAgentBeforeDouyin = AgentTarget.Antigravity;
            log($"记录当前前台窗口：反重力（{fg.Description}）");
        }
        else if (settings.CodexWindowKeywords.Any(k => string.Equals(fg.ProcessName, k, StringComparison.OrdinalIgnoreCase)))
        {
            foregroundAgentBeforeDouyin = AgentTarget.Codex;
            log($"记录当前前台窗口：GPT / Codex（{fg.Description}）");
        }
    }

    private bool ActivateAgent(AgentTarget target)
    {
        var keywords = target switch
        {
            AgentTarget.Antigravity => settings.AntigravityWindowKeywords,
            AgentTarget.Orca => settings.OrcaWindowKeywords,
            _ => settings.CodexWindowKeywords
        };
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
