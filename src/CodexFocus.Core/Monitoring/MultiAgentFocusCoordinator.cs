namespace CodexFocus.Core.Monitoring;

/// <summary>
/// Coordinates multiple CodexActivityMonitor instances (e.g. Antigravity + Codex running concurrently in Orca)
/// so Douyin only resumes once when work starts, and only pauses & returns once ALL busy agents finish.
/// </summary>
public sealed class MultiAgentFocusCoordinator : ICodexFocusActions
{
    private readonly ICodexFocusActions inner;
    private readonly Func<bool> hasAnyBusyMonitor;
    private readonly Action<string> log;
    private readonly object syncRoot = new();
    private bool inDouyin;

    public MultiAgentFocusCoordinator(
        ICodexFocusActions inner,
        Func<bool> hasAnyBusyMonitor,
        Action<string>? log = null)
    {
        this.inner = inner;
        this.hasAnyBusyMonitor = hasAnyBusyMonitor;
        this.log = log ?? (_ => { });
    }

    public bool IsInDouyin
    {
        get
        {
            lock (syncRoot)
            {
                return inDouyin;
            }
        }
    }

    public void Reset()
    {
        lock (syncRoot)
        {
            inDouyin = false;
        }
    }

    public async Task ResumeDouyinAsync(CancellationToken cancellationToken)
    {
        lock (syncRoot)
        {
            if (inDouyin)
            {
                return;
            }

            inDouyin = true;
        }

        await inner.ResumeDouyinAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task PauseDouyinAndReturnToCodexAsync(CancellationToken cancellationToken)
    {
        return PauseDouyinAndReturnAsync(AgentTarget.Codex, cancellationToken);
    }

    public async Task PauseDouyinAndReturnAsync(AgentTarget target, CancellationToken cancellationToken)
    {
        if (hasAnyBusyMonitor())
        {
            log("仍有其他并行 Agent 正在工作，继续播放抖音等待全部完成");
            return;
        }

        lock (syncRoot)
        {
            inDouyin = false;
        }

        await inner.PauseDouyinAndReturnAsync(target, cancellationToken).ConfigureAwait(false);
    }
}
