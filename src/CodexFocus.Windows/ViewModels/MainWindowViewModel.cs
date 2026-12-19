using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using CodexFocus.Core.Monitoring;
using CodexFocus.Core.Settings;
using CodexFocus.Core.Transcript;
using CodexFocus.Windows.Services;
using CodexFocus.Windows.Windows;

namespace CodexFocus.Windows.ViewModels;

public sealed class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly JsonSettingsStore settingsStore = new();
    private readonly StartupRegistryService startupRegistry = new();
    private readonly AntigravityHookInstaller antigravityHookInstaller = new();
    private readonly DebugFileLogger logger = new();
    private readonly DispatcherTimer timer = new();
    private readonly DispatcherTimer saveDebounceTimer = new();
    private readonly WindowActivator windowActivator = new();
    private readonly LocalUiConfigServer uiConfigServer;
    private readonly ThreadSafeLogBuffer logBuffer;
    private readonly string sessionsRoot;
    private AppSettings settings;
    private CodexActivityMonitor codexMonitor;
    private CodexActivityMonitor antigravityMonitor;
    private DouyinController douyinController;
    private MultiAgentFocusCoordinator focusCoordinator;
    private bool tickRunning;
    private int tickCounter;
    private string statusText = "初始化中";
    private string antigravityWindowText = "未检测";
    private string codexWindowText = "未检测";
    private string orcaWindowText = "未检测";
    private string douyinWindowText = "未检测";
    private string antigravityHookStatusText = "未检测";
    private double pollIntervalSeconds;
    private int taskSwitchDelaySeconds;
    private bool autoStartMonitoring;
    private bool startWithWindows;
    private bool monitorAntigravity;
    private bool monitorCodex;
    private bool monitorOrca;
    private bool douyinAspectRatioLocked;
    private bool douyinAlwaysOnTop;
    private int douyinTargetWidth;
    private int douyinAspectWidth;
    private int douyinAspectHeight;
    private string douyinKeywordsText = "";
    private string codexKeywordsText = "";
    private string antigravityKeywordsText = "";
    private string orcaKeywordsText = "";
    private bool isMonitoring;
    private bool isApplyingSettings;
    private WindowMatch? selectedDouyinWindow;

    public MainWindowViewModel()
    {
        sessionsRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".codex",
            "sessions");
        settings = settingsStore.Load();
        startWithWindows = startupRegistry.IsEnabled() || settings.StartWithWindows;
        logBuffer = new ThreadSafeLogBuffer(
            () => System.Windows.Application.Current?.Dispatcher.CheckAccess() ?? true,
            action => System.Windows.Application.Current?.Dispatcher.BeginInvoke(action),
            logger.Write);
        ApplySettingsToProperties();

        douyinController = CreateDouyinController();
        focusCoordinator = CreateFocusCoordinator();
        codexMonitor = CreateCodexMonitor();
        antigravityMonitor = CreateAntigravityMonitor();
        uiConfigServer = new LocalUiConfigServer(() => settings, AddLog);
        uiConfigServer.Start();
        timer.Tick += TimerOnTick;
        saveDebounceTimer.Interval = TimeSpan.FromMilliseconds(350);
        saveDebounceTimer.Tick += (_, _) =>
        {
            saveDebounceTimer.Stop();
            settingsStore.Save(settings);
        };

        StartCommand = new RelayCommand(StartMonitoring, () => !IsMonitoring);
        StopCommand = new RelayCommand(StopMonitoring, () => IsMonitoring);
        SaveSettingsCommand = new RelayCommand(SaveSettings);
        RefreshWindowsCommand = new RelayCommand(() =>
        {
            RefreshWindowStatus();
            RefreshSelectableWindows();
        });
        TestDouyinCommand = new RelayCommand(() => douyinController.ActivateDouyinForTest());
        TestCodexCommand = new RelayCommand(() => douyinController.ActivateCodexForTest());
        TestAntigravityCommand = new RelayCommand(() => douyinController.ActivateAntigravityForTest());
        TestOrcaCommand = new RelayCommand(() => douyinController.ActivateOrcaForTest());
        LaunchMiniDouyinCommand = new RelayCommand(() => douyinController.LaunchMiniDouyin());
        NavigateMiniWindowCommand = new RelayCommand(() => NavigateToUrl(MiniWindowUrl));
        OpenDouyinPresetCommand = new RelayCommand(() => NavigateToUrl("https://www.douyin.com/?recommend=1"));
        OpenBilibiliPresetCommand = new RelayCommand(() => NavigateToUrl("https://www.bilibili.com"));
        OpenYoutubePresetCommand = new RelayCommand(() => NavigateToUrl("https://www.youtube.com"));
        ApplyDouyinSizeCommand = new RelayCommand(ApplyCurrentDouyinSize);
        SetPortraitRatioCommand = new RelayCommand(() => SetAspectRatio(9, 16, 360));
        SetLandscapeRatioCommand = new RelayCommand(() => SetAspectRatio(16, 9, 480));
        DouyinClearScreenCommand = new RelayCommand(() => _ = douyinController.SendDouyinClearScreenAsync());
        DouyinMiniPlayerCommand = new RelayCommand(() => _ = douyinController.SendDouyinMiniPlayerAsync());
        ToggleSinglePipWindowCommand = new RelayCommand(TogglePureVideoMode);
        ToggleHideControlsCommand = new RelayCommand(ToggleHideControls);
        DouyinResetUiCommand = new RelayCommand(ResetCurrentOrientationUiProfile);
        InstallAntigravityHookCommand = new RelayCommand(InstallAntigravityHook);

        RefreshWindowStatus();
        RefreshSelectableWindows();
        RefreshHookStatus();
        StatusText = settings.AutoStartMonitoring ? "准备自动监听" : "已停止";
        if (settings.AutoStartMonitoring)
        {
            StartMonitoring();
        }
    }

    public IntPtr PinnedDouyinHandle => douyinController.PinnedDouyinHandle;

    public string CloseBehavior
    {
        get => settings.CloseBehavior;
        set
        {
            settings.CloseBehavior = value;
            settings.Normalize();
            settingsStore.Save(settings);
        }
    }

    public ObservableCollection<string> Logs => logBuffer.Entries;

    public ObservableCollection<WindowMatch> AvailableWindows { get; } = [];

    public WindowMatch? SelectedDouyinWindow
    {
        get => selectedDouyinWindow;
        set
        {
            if (SetProperty(ref selectedDouyinWindow, value) && value is not null)
            {
                douyinController.PinDouyinWindow(value);
                RefreshWindowStatus();
            }
        }
    }

    public RelayCommand StartCommand { get; }

    public RelayCommand StopCommand { get; }

    public RelayCommand SaveSettingsCommand { get; }

    public RelayCommand RefreshWindowsCommand { get; }

    public RelayCommand TestDouyinCommand { get; }

    public RelayCommand TestCodexCommand { get; }

    public RelayCommand TestAntigravityCommand { get; }

    public RelayCommand TestOrcaCommand { get; }

    public RelayCommand LaunchMiniDouyinCommand { get; }

    public RelayCommand NavigateMiniWindowCommand { get; }

    public RelayCommand OpenDouyinPresetCommand { get; }

    public RelayCommand OpenBilibiliPresetCommand { get; }

    public RelayCommand OpenYoutubePresetCommand { get; }

    public RelayCommand ApplyDouyinSizeCommand { get; }

    public RelayCommand SetPortraitRatioCommand { get; }

    public RelayCommand SetLandscapeRatioCommand { get; }

    public RelayCommand DouyinClearScreenCommand { get; }

    public RelayCommand DouyinMiniPlayerCommand { get; }

    public RelayCommand ToggleSinglePipWindowCommand { get; }

    public RelayCommand ToggleHideControlsCommand { get; }

    public RelayCommand DouyinResetUiCommand { get; }

    public RelayCommand InstallAntigravityHookCommand { get; }

    public string StatusText
    {
        get => statusText;
        private set => SetProperty(ref statusText, value);
    }

    public string AntigravityWindowText
    {
        get => antigravityWindowText;
        private set => SetProperty(ref antigravityWindowText, value);
    }

    public string CodexWindowText
    {
        get => codexWindowText;
        private set => SetProperty(ref codexWindowText, value);
    }

    public string OrcaWindowText
    {
        get => orcaWindowText;
        private set => SetProperty(ref orcaWindowText, value);
    }

    public string DouyinWindowText
    {
        get => douyinWindowText;
        private set => SetProperty(ref douyinWindowText, value);
    }

    public string AntigravityHookStatusText
    {
        get => antigravityHookStatusText;
        private set => SetProperty(ref antigravityHookStatusText, value);
    }

    public string DouyinSizeLabel => $"{DouyinTargetWidth} × {DouyinTargetHeight}（{DouyinAspectWidth}:{DouyinAspectHeight}）";

    public bool IsLandscapeMode => DouyinAspectWidth > DouyinAspectHeight;

    public string PureVideoButtonText => settings.DouyinPureVideoMode ? "退出纯净模式" : "纯净单窗模式";

    public string HideControlsButtonText => settings.DouyinHideControls ? "显示底栏" : "隐藏底栏";

    public string DouyinCustomTitle
    {
        get => settings.DouyinCustomTitle;
        set
        {
            var next = string.IsNullOrWhiteSpace(value) ? "带薪思考 · 灵感缓存区" : value.Trim();
            if (!string.Equals(settings.DouyinCustomTitle, next, StringComparison.Ordinal))
            {
                settings.DouyinCustomTitle = next;
                OnPropertyChanged();
                douyinController.PushEmbeddedUiSettings();
                ScheduleSettingsSave();
            }
        }
    }

    public string MiniWindowUrl
    {
        get => settings.MiniWindowUrl;
        set
        {
            var next = value ?? "";
            if (!string.Equals(settings.MiniWindowUrl, next, StringComparison.Ordinal))
            {
                settings.MiniWindowUrl = next;
                OnPropertyChanged();
                ScheduleSettingsSave();
            }
        }
    }

    private void NavigateToUrl(string url)
    {
        var normalized = AppSettings.NormalizeUrl(url);
        settings.MiniWindowUrl = normalized;
        OnPropertyChanged(nameof(MiniWindowUrl));
        settingsStore.Save(settings);
        douyinController.NavigateMiniWindow(normalized);
    }

    public string CurrentUiProfileTitle => IsLandscapeMode ? "当前调节：16:9 横屏界面" : "当前调节：9:16 竖屏界面";

    private DouyinUiProfile ActiveUiProfile => IsLandscapeMode ? settings.LandscapeUi : settings.PortraitUi;

    public int ActiveRightScalePercent
    {
        get => (int)Math.Round(ActiveUiProfile.RightScale * 100);
        set
        {
            var clamped = Math.Clamp(value, 25, 120);
            var scaled = Math.Round(clamped / 100.0, 2);
            if (Math.Abs(ActiveUiProfile.RightScale - scaled) > 0.001)
            {
                ActiveUiProfile.RightScale = scaled;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ActiveRightScaleLabel));
                douyinController.PushEmbeddedUiSettings();
                ScheduleSettingsSave();
            }
        }
    }

    public string ActiveRightScaleLabel => $"{ActiveRightScalePercent}%";

    public int ActiveBottomScalePercent
    {
        get => (int)Math.Round(ActiveUiProfile.BottomScale * 100);
        set
        {
            var clamped = Math.Clamp(value, 25, 120);
            var scaled = Math.Round(clamped / 100.0, 2);
            if (Math.Abs(ActiveUiProfile.BottomScale - scaled) > 0.001)
            {
                ActiveUiProfile.BottomScale = scaled;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ActiveBottomScaleLabel));
                douyinController.PushEmbeddedUiSettings();
                ScheduleSettingsSave();
            }
        }
    }

    public string ActiveBottomScaleLabel => $"{ActiveBottomScalePercent}%";

    public int ActiveControlScalePercent
    {
        get => (int)Math.Round(ActiveUiProfile.ControlScale * 100);
        set
        {
            var clamped = Math.Clamp(value, 30, 120);
            var scaled = Math.Round(clamped / 100.0, 2);
            if (Math.Abs(ActiveUiProfile.ControlScale - scaled) > 0.001)
            {
                ActiveUiProfile.ControlScale = scaled;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ActiveControlScaleLabel));
                douyinController.PushEmbeddedUiSettings();
                ScheduleSettingsSave();
            }
        }
    }

    public string ActiveControlScaleLabel => $"{ActiveControlScalePercent}%";

    public int ActiveDanmuScalePercent
    {
        get => (int)Math.Round(ActiveUiProfile.DanmuScale * 100);
        set
        {
            var clamped = Math.Clamp(value, 25, 120);
            var scaled = Math.Round(clamped / 100.0, 2);
            if (Math.Abs(ActiveUiProfile.DanmuScale - scaled) > 0.001)
            {
                ActiveUiProfile.DanmuScale = scaled;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ActiveDanmuScaleLabel));
                ScheduleSettingsSave();
            }
        }
    }

    public string ActiveDanmuScaleLabel => $"{ActiveDanmuScalePercent}%";

    public int DouyinTargetHeight => DouyinAspectWidth <= 0
        ? DouyinTargetWidth
        : (int)Math.Round(DouyinTargetWidth * (double)DouyinAspectHeight / DouyinAspectWidth);

    public double PollIntervalSeconds
    {
        get => pollIntervalSeconds;
        set => SetProperty(ref pollIntervalSeconds, value);
    }

    public int TaskSwitchDelaySeconds
    {
        get => taskSwitchDelaySeconds;
        set => SetProperty(ref taskSwitchDelaySeconds, value);
    }

    public bool AutoStartMonitoring
    {
        get => autoStartMonitoring;
        set => SetProperty(ref autoStartMonitoring, value);
    }

    public bool StartWithWindows
    {
        get => startWithWindows;
        set => SetProperty(ref startWithWindows, value);
    }

    public bool MonitorAntigravity
    {
        get => monitorAntigravity;
        set
        {
            if (SetProperty(ref monitorAntigravity, value) && !isApplyingSettings)
            {
                settings.MonitorAntigravity = value;
                ScheduleSettingsSave();
                ReapplyMonitorTargets();
            }
        }
    }

    public bool MonitorCodex
    {
        get => monitorCodex;
        set
        {
            if (SetProperty(ref monitorCodex, value) && !isApplyingSettings)
            {
                settings.MonitorCodex = value;
                ScheduleSettingsSave();
                ReapplyMonitorTargets();
            }
        }
    }

    public bool MonitorOrca
    {
        get => monitorOrca;
        set
        {
            if (SetProperty(ref monitorOrca, value) && !isApplyingSettings)
            {
                settings.MonitorOrca = value;
                ScheduleSettingsSave();
                ReapplyMonitorTargets();
            }
        }
    }

    public bool DouyinAspectRatioLocked
    {
        get => douyinAspectRatioLocked;
        set
        {
            if (SetProperty(ref douyinAspectRatioLocked, value) && !isApplyingSettings)
            {
                settings.DouyinAspectRatioLocked = value;
                douyinController.PushEmbeddedUiSettings();
                ScheduleSettingsSave();
                AddLog(value ? "已开启小窗拖动锁定比例" : "已关闭小窗锁定比例（可自由拉伸大小）");
            }
        }
    }

    public bool DouyinAlwaysOnTop
    {
        get => douyinAlwaysOnTop;
        set
        {
            if (SetProperty(ref douyinAlwaysOnTop, value))
            {
                settings.DouyinAlwaysOnTop = value;
                douyinController.SetDouyinTopmost(value);
            }
        }
    }

    public int DouyinTargetWidth
    {
        get => douyinTargetWidth;
        set
        {
            var clamped = Math.Clamp(value, 220, 960);
            if (SetProperty(ref douyinTargetWidth, clamped))
            {
                settings.DouyinTargetWidth = clamped;
                OnPropertyChanged(nameof(DouyinTargetHeight));
                OnPropertyChanged(nameof(DouyinSizeLabel));
            OnPropertyChanged(nameof(MiniWindowUrl));
                ApplyCurrentDouyinSize();
            }
        }
    }

    public int DouyinAspectWidth
    {
        get => douyinAspectWidth;
        set
        {
            if (SetProperty(ref douyinAspectWidth, Math.Clamp(value, 1, 32)))
            {
                settings.DouyinAspectWidth = douyinAspectWidth;
                OnPropertyChanged(nameof(DouyinTargetHeight));
                OnPropertyChanged(nameof(DouyinSizeLabel));
            OnPropertyChanged(nameof(MiniWindowUrl));
            }
        }
    }

    public int DouyinAspectHeight
    {
        get => douyinAspectHeight;
        set
        {
            if (SetProperty(ref douyinAspectHeight, Math.Clamp(value, 1, 32)))
            {
                settings.DouyinAspectHeight = douyinAspectHeight;
                OnPropertyChanged(nameof(DouyinTargetHeight));
                OnPropertyChanged(nameof(DouyinSizeLabel));
            OnPropertyChanged(nameof(MiniWindowUrl));
            }
        }
    }

    public string DouyinKeywordsText
    {
        get => douyinKeywordsText;
        set => SetProperty(ref douyinKeywordsText, value);
    }

    public string CodexKeywordsText
    {
        get => codexKeywordsText;
        set => SetProperty(ref codexKeywordsText, value);
    }

    public string AntigravityKeywordsText
    {
        get => antigravityKeywordsText;
        set => SetProperty(ref antigravityKeywordsText, value);
    }

    public string OrcaKeywordsText
    {
        get => orcaKeywordsText;
        set => SetProperty(ref orcaKeywordsText, value);
    }

    public bool IsMonitoring
    {
        get => isMonitoring;
        private set
        {
            if (SetProperty(ref isMonitoring, value))
            {
                StartCommand.RaiseCanExecuteChanged();
                StopCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private void ScheduleSettingsSave()
    {
        saveDebounceTimer.Stop();
        saveDebounceTimer.Start();
    }

    public void CloseDouyinWindowOnExit()
    {
        douyinController.ClosePinnedDouyinWindow();
    }

    public bool IsDouyinWindowVisible => douyinController.IsDouyinWindowVisible;

    public void ToggleDouyinWindowVisibility()
    {
        douyinController.ToggleDouyinWindowVisibility();
    }

    public void ToggleMonitoring()
    {
        if (IsMonitoring)
        {
            StopMonitoring();
        }
        else
        {
            StartMonitoring();
        }
    }

    public void Dispose()
    {
        timer.Stop();
        saveDebounceTimer.Stop();
        uiConfigServer.Dispose();
    }

    private MultiAgentFocusCoordinator CreateFocusCoordinator()
    {
        return new MultiAgentFocusCoordinator(
            douyinController,
            () =>
            {
                var agWaiting = antigravityMonitor?.State == FocusMonitorState.WaitingApproval;
                var cxWaiting = codexMonitor?.State == FocusMonitorState.WaitingApproval;
                if (agWaiting || cxWaiting)
                {
                    return false;
                }

                return antigravityMonitor?.State == FocusMonitorState.Busy ||
                       codexMonitor?.State == FocusMonitorState.Busy;
            },
            AddLog);
    }

    private CodexActivityMonitor CreateCodexMonitor()
    {
        var reader = new CodexTranscriptReader(
            sessionsRoot,
            includeCodexDesktop: settings.MonitorCodex,
            includeOrca: settings.MonitorOrca);
        return new CodexActivityMonitor(
            reader,
            focusCoordinator,
            TimeSpan.FromSeconds(settings.TaskSwitchDelaySeconds),
            () => DateTimeOffset.UtcNow,
            AgentTarget.Codex);
    }

    private CodexActivityMonitor CreateAntigravityMonitor()
    {
        var reader = new AntigravityEventReader(
            antigravityHookInstaller.EventFilePath,
            includeAntigravity: settings.MonitorAntigravity,
            includeOrca: settings.MonitorOrca);
        return new CodexActivityMonitor(
            reader,
            focusCoordinator,
            TimeSpan.FromSeconds(settings.TaskSwitchDelaySeconds),
            () => DateTimeOffset.UtcNow,
            AgentTarget.Antigravity);
    }

    private DouyinController CreateDouyinController()
    {
        var previousHandle = douyinController?.PinnedDouyinHandle ?? IntPtr.Zero;
        var existingEmbedded = douyinController?.GetEmbeddedWindow();
        var controller = new DouyinController(windowActivator, settings, AddLog);
        controller.AttachEmbeddedCallbacks(
            existingEmbedded,
            topmost =>
            {
                if (douyinAlwaysOnTop != topmost)
                {
                    douyinAlwaysOnTop = topmost;
                    OnPropertyChanged(nameof(DouyinAlwaysOnTop));
                }

                ScheduleSettingsSave();
            },
            pure =>
            {
                OnPropertyChanged(nameof(PureVideoButtonText));
                ScheduleSettingsSave();
            },
            hideCtrl =>
            {
                OnPropertyChanged(nameof(HideControlsButtonText));
                ScheduleSettingsSave();
            },
            lockRatio =>
            {
                if (douyinAspectRatioLocked != lockRatio)
                {
                    douyinAspectRatioLocked = lockRatio;
                    OnPropertyChanged(nameof(DouyinAspectRatioLocked));
                }

                ScheduleSettingsSave();
                AddLog(lockRatio ? "已开启小窗拖动锁定比例" : "已关闭小窗锁定比例（可自由拉伸大小）");
            });
        if (previousHandle != IntPtr.Zero)
        {
            var match = windowActivator.FindByHandle(previousHandle);
            if (match is not null)
            {
                controller.PinDouyinWindow(match);
            }
        }

        return controller;
    }

    private void StartMonitoring()
    {
        SaveSettings();
        var needsAgHook = settings.MonitorAntigravity || settings.MonitorOrca;
        if (needsAgHook && !antigravityHookInstaller.IsInstalled())
        {
            InstallAntigravityHook();
        }

        focusCoordinator = CreateFocusCoordinator();
        codexMonitor = CreateCodexMonitor();
        antigravityMonitor = CreateAntigravityMonitor();

        if (settings.MonitorCodex || settings.MonitorOrca)
        {
            codexMonitor.Start();
        }

        if (settings.MonitorAntigravity || settings.MonitorOrca)
        {
            antigravityMonitor.Start();
        }

        timer.Interval = TimeSpan.FromSeconds(settings.PollIntervalSeconds);
        timer.Start();
        IsMonitoring = true;
        UpdateCombinedStatusText();
        AddLog("开始监听：" + BuildActiveTargetsSummary());
    }

    private void StopMonitoring()
    {
        timer.Stop();
        codexMonitor.Stop();
        antigravityMonitor.Stop();
        focusCoordinator.Reset();
        IsMonitoring = false;
        StatusText = "已停止";
        AddLog("停止监听");
    }

    private void ReapplyMonitorTargets()
    {
        if (!IsMonitoring)
        {
            AddLog("已更新监听开关：" + BuildActiveTargetsSummary());
            return;
        }

        var needsAgHook = settings.MonitorAntigravity || settings.MonitorOrca;
        if (needsAgHook && !antigravityHookInstaller.IsInstalled())
        {
            InstallAntigravityHook();
        }

        codexMonitor.Stop();
        antigravityMonitor.Stop();
        focusCoordinator.Reset();
        codexMonitor = CreateCodexMonitor();
        antigravityMonitor = CreateAntigravityMonitor();

        if (settings.MonitorCodex || settings.MonitorOrca)
        {
            codexMonitor.Start();
        }

        if (settings.MonitorAntigravity || settings.MonitorOrca)
        {
            antigravityMonitor.Start();
        }

        UpdateCombinedStatusText();
        AddLog("已实时切换监听目标：" + BuildActiveTargetsSummary());
    }

    private async void TimerOnTick(object? sender, EventArgs e)
    {
        if (tickRunning)
        {
            return;
        }

        tickRunning = true;
        try
        {
            var shouldRefreshLabels = (++tickCounter % 4) == 0;
            var monitorAg = settings.MonitorAntigravity || settings.MonitorOrca;
            var monitorCx = settings.MonitorCodex || settings.MonitorOrca;

            var snapshot = await Task.Run(async () =>
            {
                if (monitorAg)
                {
                    await antigravityMonitor.TickAsync(CancellationToken.None).ConfigureAwait(false);
                }

                if (monitorCx)
                {
                    await codexMonitor.TickAsync(CancellationToken.None).ConfigureAwait(false);
                }

                var windows = windowActivator.EnumerateWindows();
                douyinController.SyncPipSingleWindowMode(windows);
                douyinController.SyncDouyinAspectRatioIfResized();
                return shouldRefreshLabels ? windows : null;
            });

            UpdateCombinedStatusText();
            if (snapshot is not null)
            {
                RefreshWindowStatus(snapshot);
            }
        }
        catch (Exception ex)
        {
            AddLog($"监听异常：{ex.Message}");
        }
        finally
        {
            tickRunning = false;
        }
    }

    private void UpdateCombinedStatusText()
    {
        if ((settings.MonitorAntigravity || settings.MonitorOrca) &&
            antigravityMonitor.State is FocusMonitorState.Busy or FocusMonitorState.WaitingApproval)
        {
            StatusText = antigravityMonitor.StatusText;
            return;
        }

        if ((settings.MonitorCodex || settings.MonitorOrca) &&
            codexMonitor.State is FocusMonitorState.Busy or FocusMonitorState.WaitingApproval)
        {
            StatusText = codexMonitor.StatusText;
            return;
        }

        StatusText = $"正在监听：{BuildActiveTargetsSummary()}";
    }

    private string BuildActiveTargetsSummary()
    {
        var active = new List<string>();
        if (settings.MonitorAntigravity)
        {
            active.Add("反重力");
        }

        if (settings.MonitorCodex)
        {
            active.Add("GPT / Codex");
        }

        if (settings.MonitorOrca)
        {
            active.Add("Orca");
        }

        return active.Count == 0 ? "无（请至少勾选一个 AI）" : string.Join(" + ", active);
    }

    private void SaveSettings()
    {
        settings.PollIntervalSeconds = PollIntervalSeconds;
        settings.TaskSwitchDelaySeconds = TaskSwitchDelaySeconds;
        settings.AutoStartMonitoring = AutoStartMonitoring;
        settings.StartWithWindows = StartWithWindows;
        settings.MonitorAntigravity = MonitorAntigravity;
        settings.MonitorCodex = MonitorCodex;
        settings.MonitorOrca = MonitorOrca;
        settings.DouyinAspectRatioLocked = DouyinAspectRatioLocked;
        settings.DouyinAlwaysOnTop = DouyinAlwaysOnTop;
        settings.DouyinTargetWidth = DouyinTargetWidth;
        settings.DouyinAspectWidth = DouyinAspectWidth;
        settings.DouyinAspectHeight = DouyinAspectHeight;
        settings.DouyinWindowKeywords = SplitKeywords(DouyinKeywordsText);
        settings.CodexWindowKeywords = SplitKeywords(CodexKeywordsText);
        settings.AntigravityWindowKeywords = SplitKeywords(AntigravityKeywordsText);
        settings.OrcaWindowKeywords = SplitKeywords(OrcaKeywordsText);
        settings.Normalize();
        ApplySettingsToProperties();
        settingsStore.Save(settings);
        startupRegistry.SetEnabled(settings.StartWithWindows);
        douyinController = CreateDouyinController();
        focusCoordinator = CreateFocusCoordinator();
        AddLog("设置已保存");
    }

    private void RefreshWindowStatus(IReadOnlyList<WindowMatch>? snapshot = null)
    {
        var windows = snapshot ?? windowActivator.EnumerateWindows();
        var antigravity = windowActivator.FindFirst(windows, settings.AntigravityWindowKeywords, allowTitleMatch: false);
        var codex = windowActivator.FindFirst(windows, settings.CodexWindowKeywords, allowTitleMatch: false);
        var orca = windowActivator.FindFirst(windows, settings.OrcaWindowKeywords, allowTitleMatch: false);
        var douyin = douyinController.FindDouyinWindow(windows);
        AntigravityWindowText = antigravity?.Description ?? "未找到反重力窗口";
        CodexWindowText = codex?.Description ?? "未找到 GPT / Codex 窗口";
        OrcaWindowText = orca?.Description ?? "未找到 Orca 窗口";
        DouyinWindowText = douyin is null
            ? "未找到抖音窗口（可点下方一键打开小窗）"
            : $"{douyin.Description} [{douyin.Right - douyin.Left}×{douyin.Bottom - douyin.Top}]";
    }

    private void RefreshHookStatus()
    {
        AntigravityHookStatusText = antigravityHookInstaller.IsInstalled()
            ? "反重力 Hook：已配置"
            : "反重力 Hook：未配置（点击一键配置）";
    }

    private void RefreshSelectableWindows()
    {
        var windows = windowActivator.EnumerateSelectableWindows();
        AvailableWindows.Clear();
        foreach (var w in windows)
        {
            AvailableWindows.Add(w);
        }

        var pinned = douyinController.PinnedDouyinHandle;
        if (pinned != IntPtr.Zero)
        {
            selectedDouyinWindow = AvailableWindows.FirstOrDefault(w => w.Handle == pinned);
            OnPropertyChanged(nameof(SelectedDouyinWindow));
        }
    }

    private void InstallAntigravityHook()
    {
        var (success, message) = antigravityHookInstaller.InstallOrUpdate();
        AddLog(message);
        RefreshHookStatus();
        if (success)
        {
            AddLog("提示：反重力开启新对话或重启后会立即生效");
        }
    }

    private void SetAspectRatio(int w, int h, int defaultWidth)
    {
        DouyinAspectWidth = w;
        DouyinAspectHeight = h;
        DouyinTargetWidth = defaultWidth;
        NotifyActiveUiProfileChanged();
        ApplyCurrentDouyinSize();
    }

    private void ResetCurrentOrientationUiProfile()
    {
        if (IsLandscapeMode)
        {
            settings.LandscapeUi = DouyinUiProfile.CreateDefaultLandscape();
        }
        else
        {
            settings.PortraitUi = DouyinUiProfile.CreateDefaultPortrait();
        }

        settingsStore.Save(settings);
        NotifyActiveUiProfileChanged();
        douyinController.PushEmbeddedUiSettings();
        AddLog($"已重置{(IsLandscapeMode ? "16:9 横屏" : "9:16 竖屏")}界面缩放为默认值");
    }

    private void TogglePureVideoMode()
    {
        settings.DouyinPureVideoMode = !settings.DouyinPureVideoMode;
        settingsStore.Save(settings);
        OnPropertyChanged(nameof(PureVideoButtonText));
        douyinController.PushEmbeddedUiSettings();
        AddLog(settings.DouyinPureVideoMode
            ? "已开启纯净单窗模式（仅隐藏界面元素，不强行置顶）"
            : "已退出纯净单窗模式，恢复界面元素");
    }

    private void ToggleHideControls()
    {
        settings.DouyinHideControls = !settings.DouyinHideControls;
        settingsStore.Save(settings);
        OnPropertyChanged(nameof(HideControlsButtonText));
        douyinController.PushEmbeddedUiSettings();
        AddLog(settings.DouyinHideControls ? "已隐藏底部播放控制栏" : "已恢复显示底部播放控制栏");
    }

    private void NotifyActiveUiProfileChanged()
    {
        OnPropertyChanged(nameof(IsLandscapeMode));
        OnPropertyChanged(nameof(CurrentUiProfileTitle));
        OnPropertyChanged(nameof(ActiveRightScalePercent));
        OnPropertyChanged(nameof(ActiveRightScaleLabel));
        OnPropertyChanged(nameof(ActiveBottomScalePercent));
        OnPropertyChanged(nameof(ActiveBottomScaleLabel));
        OnPropertyChanged(nameof(ActiveControlScalePercent));
        OnPropertyChanged(nameof(ActiveControlScaleLabel));
        OnPropertyChanged(nameof(ActiveDanmuScalePercent));
        OnPropertyChanged(nameof(ActiveDanmuScaleLabel));
    }

    private void ApplyCurrentDouyinSize()
    {
        douyinController.ApplyDouyinWindowSize(DouyinTargetWidth, DouyinTargetHeight, DouyinAlwaysOnTop);
    }

    private void ApplySettingsToProperties()
    {
        isApplyingSettings = true;
        try
        {
            settings.Normalize();
            PollIntervalSeconds = settings.PollIntervalSeconds;
            TaskSwitchDelaySeconds = settings.TaskSwitchDelaySeconds;
            AutoStartMonitoring = settings.AutoStartMonitoring;
            StartWithWindows = settings.StartWithWindows || startupRegistry.IsEnabled();
            MonitorAntigravity = settings.MonitorAntigravity;
            MonitorCodex = settings.MonitorCodex;
            MonitorOrca = settings.MonitorOrca;
            douyinAspectRatioLocked = settings.DouyinAspectRatioLocked;
            douyinAlwaysOnTop = settings.DouyinAlwaysOnTop;
            douyinAspectWidth = settings.DouyinAspectWidth;
            douyinAspectHeight = settings.DouyinAspectHeight;
            douyinTargetWidth = settings.DouyinTargetWidth;
            OnPropertyChanged(nameof(DouyinAspectRatioLocked));
            OnPropertyChanged(nameof(DouyinAlwaysOnTop));
            OnPropertyChanged(nameof(DouyinAspectWidth));
            OnPropertyChanged(nameof(DouyinAspectHeight));
            OnPropertyChanged(nameof(DouyinTargetWidth));
            OnPropertyChanged(nameof(DouyinTargetHeight));
            OnPropertyChanged(nameof(DouyinSizeLabel));
            OnPropertyChanged(nameof(MiniWindowUrl));
            DouyinKeywordsText = string.Join(", ", settings.DouyinWindowKeywords);
            CodexKeywordsText = string.Join(", ", settings.CodexWindowKeywords);
            AntigravityKeywordsText = string.Join(", ", settings.AntigravityWindowKeywords);
            OrcaKeywordsText = string.Join(", ", settings.OrcaWindowKeywords);
        }
        finally
        {
            isApplyingSettings = false;
        }
    }

    private void AddLog(string message)
    {
        logBuffer.Add(message);
    }

    private static List<string> SplitKeywords(string text)
    {
        return text.Split([',', ';', '\r', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
