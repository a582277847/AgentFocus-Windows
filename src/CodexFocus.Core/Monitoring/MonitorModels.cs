using CodexFocus.Core.Transcript;

namespace CodexFocus.Core.Monitoring;

public enum AgentTarget
{
    Codex,
    Antigravity,
    Orca
}

public static class AgentTargetExtensions
{
    public static string DisplayName(this AgentTarget target) => target switch
    {
        AgentTarget.Antigravity => "反重力",
        AgentTarget.Orca => "Orca",
        _ => "GPT / Codex"
    };
}

public enum FocusMonitorState
{
    Stopped,
    Idle,
    Busy,
    WaitingApproval
}

public interface ICodexTranscriptSource
{
    CodexTaskEvent? LatestTaskEvent();

    CodexSessionState CurrentSessionStateAfter(CodexTaskEvent startEvent);

    IReadOnlyList<CodexTaskEvent> ActiveIncompleteTasks() => [];
}

public interface ICodexFocusActions
{
    bool IsInDouyin => false;

    Task ResumeDouyinAsync(CancellationToken cancellationToken);

    Task PauseDouyinAndReturnToCodexAsync(CancellationToken cancellationToken);

    Task PauseDouyinAndReturnAsync(AgentTarget target, CancellationToken cancellationToken)
        => PauseDouyinAndReturnToCodexAsync(cancellationToken);
}
