namespace CodexFocus.Core.Settings;

public sealed class DouyinUiProfile
{
    public double RightScale { get; set; } = 0.60;

    public double BottomScale { get; set; } = 0.70;

    public double ControlScale { get; set; } = 0.75;

    public double DanmuScale { get; set; } = 0.55;

    public void Normalize()
    {
        RightScale = Math.Round(Math.Clamp(RightScale <= 0 ? 0.60 : RightScale, 0.25, 1.20), 2);
        BottomScale = Math.Round(Math.Clamp(BottomScale <= 0 ? 0.70 : BottomScale, 0.25, 1.20), 2);
        ControlScale = Math.Round(Math.Clamp(ControlScale <= 0 ? 0.75 : ControlScale, 0.30, 1.20), 2);
        DanmuScale = Math.Round(Math.Clamp(DanmuScale <= 0 ? 0.55 : DanmuScale, 0.25, 1.20), 2);
    }

    public static DouyinUiProfile CreateDefaultPortrait() => new()
    {
        RightScale = 0.62,
        BottomScale = 0.72,
        ControlScale = 0.78,
        DanmuScale = 0.58
    };

    public static DouyinUiProfile CreateDefaultLandscape() => new()
    {
        RightScale = 0.48,
        BottomScale = 0.62,
        ControlScale = 0.62,
        DanmuScale = 0.48
    };
}

public sealed class AppSettings
{
    public double PollIntervalSeconds { get; set; }

    public int ActivationDelayMilliseconds { get; set; }

    public int ReturnDelayMilliseconds { get; set; }

    public int TaskSwitchDelaySeconds { get; set; }

    public bool AutoStartMonitoring { get; set; }

    public bool StartWithWindows { get; set; }

    public List<string> DouyinWindowKeywords { get; set; } = [];

    public List<string> CodexWindowKeywords { get; set; } = [];

    public List<string> AntigravityWindowKeywords { get; set; } = [];

    public List<string> OrcaWindowKeywords { get; set; } = [];

    public bool MonitorCodex { get; set; } = true;

    public bool MonitorAntigravity { get; set; } = true;

    public bool MonitorOrca { get; set; } = true;

    public bool DouyinAspectRatioLocked { get; set; } = true;

    public int DouyinAspectWidth { get; set; } = 9;

    public int DouyinAspectHeight { get; set; } = 16;

    public int DouyinTargetWidth { get; set; } = 360;

    public bool DouyinAlwaysOnTop { get; set; }

    public bool DouyinPureVideoMode { get; set; }

    public bool DouyinHideControls { get; set; }

    public string DouyinCustomTitle { get; set; } = "带薪思考 · 灵感缓存区";

    public string MiniWindowUrl { get; set; } = "https://www.douyin.com/?recommend=1";

    /// <summary>
    /// "Ask", "MinimizeToTray", or "Exit"
    /// </summary>
    public string CloseBehavior { get; set; } = "Ask";

    public DouyinUiProfile PortraitUi { get; set; } = DouyinUiProfile.CreateDefaultPortrait();

    public DouyinUiProfile LandscapeUi { get; set; } = DouyinUiProfile.CreateDefaultLandscape();

    public int DouyinTargetHeight => DouyinAspectWidth <= 0
        ? DouyinTargetWidth
        : (int)Math.Round(DouyinTargetWidth * (double)DouyinAspectHeight / DouyinAspectWidth);

    public static AppSettings CreateDefault()
    {
        return new AppSettings
        {
            PollIntervalSeconds = 0.2,
            ActivationDelayMilliseconds = 100,
            ReturnDelayMilliseconds = 0,
            TaskSwitchDelaySeconds = 3,
            AutoStartMonitoring = true,
            StartWithWindows = false,
            MonitorCodex = true,
            MonitorAntigravity = true,
            MonitorOrca = true,
            DouyinAspectRatioLocked = true,
            DouyinAspectWidth = 9,
            DouyinAspectHeight = 16,
            DouyinTargetWidth = 360,
            DouyinAlwaysOnTop = false,
            DouyinWindowKeywords = ["正在努力工作", "抖音", "Douyin", "TikTok", "douyin"],
            CodexWindowKeywords = ["ChatGPT", "Codex"],
            AntigravityWindowKeywords = ["Antigravity"],
            OrcaWindowKeywords = ["Orca"]
        };
    }

    public void Normalize()
    {
        PollIntervalSeconds = PollIntervalSeconds <= 0 ? 0.2 : Math.Clamp(PollIntervalSeconds, 0.1, 30);
        ActivationDelayMilliseconds = ActivationDelayMilliseconds <= 0 ? 100 : Math.Clamp(ActivationDelayMilliseconds, 50, 2_000);
        ReturnDelayMilliseconds = ReturnDelayMilliseconds < 0 ? 0 : Math.Clamp(ReturnDelayMilliseconds, 0, 2_000);
        TaskSwitchDelaySeconds = TaskSwitchDelaySeconds < 0 ? 3 : Math.Clamp(TaskSwitchDelaySeconds, 0, 60);
        DouyinAspectWidth = DouyinAspectWidth <= 0 ? 9 : Math.Clamp(DouyinAspectWidth, 1, 32);
        DouyinAspectHeight = DouyinAspectHeight <= 0 ? 16 : Math.Clamp(DouyinAspectHeight, 1, 32);
        DouyinTargetWidth = DouyinTargetWidth <= 0 ? 360 : Math.Clamp(DouyinTargetWidth, 220, 1_200);

        if (DouyinWindowKeywords.Count == 0)
        {
            DouyinWindowKeywords = ["抖音", "Douyin", "TikTok", "douyin"];
        }

        if (CodexWindowKeywords.Count == 0)
        {
            CodexWindowKeywords = ["ChatGPT", "Codex"];
        }

        if (AntigravityWindowKeywords.Count == 0)
        {
            AntigravityWindowKeywords = ["Antigravity"];
        }

        if (OrcaWindowKeywords.Count == 0)
        {
            OrcaWindowKeywords = ["Orca"];
        }

        if (CloseBehavior is not ("Ask" or "MinimizeToTray" or "Exit"))
        {
            CloseBehavior = "Ask";
        }

        if (string.IsNullOrWhiteSpace(DouyinCustomTitle))
        {
            DouyinCustomTitle = "带薪思考 · 灵感缓存区";
        }

        MiniWindowUrl = NormalizeUrl(MiniWindowUrl);

        PortraitUi ??= DouyinUiProfile.CreateDefaultPortrait();
        LandscapeUi ??= DouyinUiProfile.CreateDefaultLandscape();
        PortraitUi.Normalize();
        LandscapeUi.Normalize();
    }

    public static string NormalizeUrl(string? raw)
    {
        var trimmed = (raw ?? "").Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return "https://www.douyin.com/?recommend=1";
        }

        if (!trimmed.Contains("://", StringComparison.Ordinal))
        {
            trimmed = "https://" + trimmed;
        }

        return Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            ? uri.AbsoluteUri
            : "https://www.douyin.com/?recommend=1";
    }
}
