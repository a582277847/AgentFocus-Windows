namespace CodexFocus.Core.Settings;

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

    public bool MonitorCodex { get; set; } = true;

    public bool MonitorAntigravity { get; set; } = true;

    public bool DouyinAspectRatioLocked { get; set; } = true;

    public int DouyinAspectWidth { get; set; } = 9;

    public int DouyinAspectHeight { get; set; } = 16;

    public int DouyinTargetWidth { get; set; } = 360;

    public bool DouyinAlwaysOnTop { get; set; }

    /// <summary>
    /// "Ask", "MinimizeToTray", or "Exit"
    /// </summary>
    public string CloseBehavior { get; set; } = "Ask";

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
            DouyinAspectRatioLocked = true,
            DouyinAspectWidth = 9,
            DouyinAspectHeight = 16,
            DouyinTargetWidth = 360,
            DouyinAlwaysOnTop = false,
            DouyinWindowKeywords = ["抖音", "Douyin", "TikTok", "douyin"],
            CodexWindowKeywords = ["ChatGPT", "Codex"],
            AntigravityWindowKeywords = ["Antigravity"]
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

        if (CloseBehavior is not ("Ask" or "MinimizeToTray" or "Exit"))
        {
            CloseBehavior = "Ask";
        }
    }
}
