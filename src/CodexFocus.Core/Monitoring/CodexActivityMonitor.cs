using CodexFocus.Core.Transcript;

namespace CodexFocus.Core.Monitoring;

public sealed class CodexActivityMonitor
{
    private readonly ICodexTranscriptSource transcriptSource;
    private readonly ICodexFocusActions actions;
    private readonly TimeSpan switchDelay;
    private readonly Func<DateTimeOffset> now;
    private readonly AgentTarget target;
    private readonly string targetName;
    private string? observedEventKey;
    private HashSet<string> baselineActiveKeys = new(StringComparer.Ordinal);
    private CodexTaskEvent? activeStartEvent;
    private DateTimeOffset? activeStartedAt;
    private string? activeApprovalCallId;
    private bool switchedToDouyin;
    private bool currentlyInDouyin;

    public CodexActivityMonitor(ICodexTranscriptSource transcriptSource, ICodexFocusActions actions)
        : this(transcriptSource, actions, TimeSpan.FromSeconds(3), () => DateTimeOffset.UtcNow, AgentTarget.Codex)
    {
    }

    public CodexActivityMonitor(
        ICodexTranscriptSource transcriptSource,
        ICodexFocusActions actions,
        TimeSpan switchDelay,
        Func<DateTimeOffset> now,
        AgentTarget target = AgentTarget.Codex)
    {
        this.transcriptSource = transcriptSource;
        this.actions = actions;
        this.switchDelay = switchDelay;
        this.now = now;
        this.target = target;
        targetName = target.DisplayName();
    }

    public AgentTarget Target => target;

    public bool CurrentlyInDouyin => currentlyInDouyin;

    public FocusMonitorState State { get; private set; } = FocusMonitorState.Stopped;

    public string StatusText { get; private set; } = "已停止";

    public void Start()
    {
        observedEventKey = transcriptSource.LatestTaskEvent()?.Key;
        baselineActiveKeys = transcriptSource.ActiveIncompleteTasks()
            .Select(e => e.Key)
            .ToHashSet(StringComparer.Ordinal);
        activeStartEvent = null;
        activeStartedAt = null;
        activeApprovalCallId = null;
        switchedToDouyin = false;
        currentlyInDouyin = false;
        State = FocusMonitorState.Idle;
        StatusText = $"正在监听 {targetName}";
    }

    public void Stop()
    {
        observedEventKey = null;
        baselineActiveKeys.Clear();
        activeStartEvent = null;
        activeStartedAt = null;
        activeApprovalCallId = null;
        switchedToDouyin = false;
        currentlyInDouyin = false;
        State = FocusMonitorState.Stopped;
        StatusText = "已停止";
    }

    public async Task TickAsync(CancellationToken cancellationToken)
    {
        if (State == FocusMonitorState.Stopped)
        {
            return;
        }

        if (State == FocusMonitorState.Idle)
        {
            await TickIdleAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        await TickActiveAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task TickIdleAsync(CancellationToken cancellationToken)
    {
        var latest = transcriptSource.LatestTaskEvent();
        if (latest is null)
        {
            StatusText = $"正在监听 {targetName}（暂无新事件）";
            return;
        }

        if (latest.Key == observedEventKey)
        {
            StatusText = $"正在监听 {targetName}";
            return;
        }

        observedEventKey = latest.Key;
        if (latest.Kind != CodexTranscriptEventKind.TaskStarted)
        {
            StatusText = $"最新 {targetName} 任务已结束，继续监听";
            return;
        }

        activeStartEvent = latest;
        activeStartedAt = now();
        activeApprovalCallId = null;
        switchedToDouyin = false;
        currentlyInDouyin = false;
        State = FocusMonitorState.Busy;
        var activeName = EffectiveTarget.DisplayName();
        StatusText = $"{activeName} 任务进行中，等待确认是否为长任务";
        if (switchDelay <= TimeSpan.Zero)
        {
            await SwitchToDouyinAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private AgentTarget EffectiveTarget => activeStartEvent?.TargetOverride ?? target;

    private async Task TickActiveAsync(CancellationToken cancellationToken)
    {
        if (activeStartEvent is null)
        {
            State = FocusMonitorState.Idle;
            StatusText = "任务状态已重置";
            return;
        }

        var sessionState = transcriptSource.CurrentSessionStateAfter(activeStartEvent);
        if (sessionState.Completion is not null)
        {
            await CompleteActiveTaskAsync(sessionState.Completion, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (sessionState.PendingApproval is not null)
        {
            await HandlePendingApprovalAsync(sessionState.PendingApproval, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (State == FocusMonitorState.WaitingApproval && activeApprovalCallId is not null)
        {
            activeApprovalCallId = null;
            State = FocusMonitorState.Busy;
            StatusText = switchedToDouyin ? "权限已确认，已回到抖音" : "权限已确认，继续监听任务";
            if (switchedToDouyin && !currentlyInDouyin)
            {
                await actions.ResumeDouyinAsync(cancellationToken).ConfigureAwait(false);
                currentlyInDouyin = true;
            }

            return;
        }

        State = FocusMonitorState.Busy;
        var activeName = EffectiveTarget.DisplayName();
        if (!switchedToDouyin && activeStartedAt is not null && now() - activeStartedAt >= switchDelay)
        {
            switchedToDouyin = true;
            currentlyInDouyin = true;
            StatusText = $"{activeName} 长任务进行中，已切到抖音";
            await actions.ResumeDouyinAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        StatusText = switchedToDouyin ? $"{activeName} 任务进行中" : $"{activeName} 任务进行中，暂不切换";
    }

    private async Task SwitchToDouyinAsync(CancellationToken cancellationToken)
    {
        switchedToDouyin = true;
        currentlyInDouyin = true;
        StatusText = $"{EffectiveTarget.DisplayName()} 任务进行中，已切到抖音";
        await actions.ResumeDouyinAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task CompleteActiveTaskAsync(CodexTaskEvent completion, CancellationToken cancellationToken)
    {
        var returnTarget = EffectiveTarget;
        var returnName = returnTarget.DisplayName();
        observedEventKey = completion.Key;

        // If other concurrent tasks from the same source are still running (e.g. Orca multi-bot group chat),
        // seamlessly hand off tracking to the next active task instead of pausing Douyin prematurely.
        var nextActive = transcriptSource.ActiveIncompleteTasks()
            .FirstOrDefault(e =>
                !baselineActiveKeys.Contains(e.Key) &&
                (!string.Equals(e.TurnId, completion.TurnId, StringComparison.Ordinal) ||
                 !string.Equals(e.Path, completion.Path, StringComparison.OrdinalIgnoreCase)));
        if (nextActive is not null)
        {
            activeStartEvent = nextActive;
            activeApprovalCallId = null;
            State = FocusMonitorState.Busy;
            StatusText = switchedToDouyin
                ? $"{EffectiveTarget.DisplayName()} 仍有并行任务进行中，继续留在抖音"
                : $"{EffectiveTarget.DisplayName()} 仍有并行任务进行中";
            return;
        }

        var shouldPauseAndReturn = currentlyInDouyin || actions.IsInDouyin;
        activeStartEvent = null;
        activeStartedAt = null;
        activeApprovalCallId = null;
        switchedToDouyin = false;
        currentlyInDouyin = false;
        State = FocusMonitorState.Idle;
        StatusText = completion.Kind == CodexTranscriptEventKind.TurnAborted
            ? $"{returnName} 任务已中断"
            : $"{returnName} 任务完成";

        if (shouldPauseAndReturn)
        {
            StatusText += $"，正在暂停抖音并切回 {returnName}";
            await actions.PauseDouyinAndReturnAsync(returnTarget, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            StatusText += "，未切换抖音";
        }
    }

    private async Task HandlePendingApprovalAsync(CodexApprovalEvent approval, CancellationToken cancellationToken)
    {
        var returnTarget = EffectiveTarget;
        var returnName = returnTarget.DisplayName();
        State = FocusMonitorState.WaitingApproval;
        if (activeApprovalCallId == approval.CallId)
        {
            StatusText = $"{returnName} 正在等待权限确认";
            return;
        }

        activeApprovalCallId = approval.CallId;
        StatusText = switchedToDouyin ? $"{returnName} 等待权限确认，正在暂停抖音并切回" : $"{returnName} 等待权限确认";
        if (currentlyInDouyin)
        {
            await actions.PauseDouyinAndReturnAsync(returnTarget, cancellationToken).ConfigureAwait(false);
            currentlyInDouyin = false;
        }
    }
}
