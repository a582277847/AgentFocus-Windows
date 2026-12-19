using CodexFocus.Core.Monitoring;
using CodexFocus.Core.Settings;
using CodexFocus.Core.Transcript;
using CodexFocus.Windows.Windows;

namespace CodexFocus.Tests;

internal static class AntigravityAndMiniDouyinTests
{
    public static void AntigravityEventReaderHandlesMultiInvocationTurn()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"ag-events-{Guid.NewGuid():N}.jsonl");
        try
        {
            var t1 = DateTimeOffset.Parse("2026-12-18T14:00:00Z");
            var t2 = DateTimeOffset.Parse("2026-12-18T14:00:05Z");
            var t3 = DateTimeOffset.Parse("2026-12-18T14:00:12Z");

            File.WriteAllLines(tempFile, [
                $$"""{"type":"task_started","turn_id":"conv-1","timestamp":"{{t1:O}}"}""",
                $$"""{"type":"task_started","turn_id":"conv-1","timestamp":"{{t2:O}}"}"""
            ]);

            var reader = new AntigravityEventReader(tempFile);
            var latest = reader.LatestTaskEvent();
            TestAssert.NotNull(latest, "Should parse latest task_started event");
            TestAssert.Equal(CodexTranscriptEventKind.TaskStarted, latest!.Kind);

            var stateBeforeDone = reader.CurrentSessionStateAfter(latest);
            TestAssert.Null(stateBeforeDone.Completion, "Should not complete before task_complete");

            File.AppendAllLines(tempFile, [
                $$"""{"type":"task_complete","turn_id":"conv-1","timestamp":"{{t3:O}}"}"""
            ]);

            var stateAfterDone = reader.CurrentSessionStateAfter(latest);
            TestAssert.NotNull(stateAfterDone.Completion, "Should detect task_complete for matching turn_id");
            TestAssert.Equal(CodexTranscriptEventKind.TaskComplete, stateAfterDone.Completion!.Kind);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    public static void WindowMatcherMatchesEdgeDouyinByTitleWhenAllowed()
    {
        var windows = new[]
        {
            new WindowMatch((IntPtr)1, "抖音-记录美好生活", "msedge", 0, 0, 360, 640, 10),
            new WindowMatch((IntPtr)2, "New Tab - Edge", "msedge", 0, 0, 1920, 1080, 11)
        };

        var selected = WindowMatcher.SelectBest(windows, ["抖音", "Douyin"], currentProcessId: 99, allowTitleMatch: true);
        TestAssert.NotNull(selected, "Edge mini-Douyin window should match by title");
        TestAssert.Equal("抖音-记录美好生活", selected!.Title);
    }

    public static void AppSettingsDefaultsIncludeAntigravityChatGptAndAspectRatio()
    {
        var settings = AppSettings.CreateDefault();
        TestAssert.True(settings.CodexWindowKeywords.Contains("ChatGPT"), "ChatGPT process name should be in default Codex keywords");
        TestAssert.True(settings.AntigravityWindowKeywords.Contains("Antigravity"), "Antigravity should be in default Antigravity keywords");
        TestAssert.True(settings.OrcaWindowKeywords.Contains("Orca"), "Orca should be in default Orca keywords");
        TestAssert.Equal(9, settings.DouyinAspectWidth);
        TestAssert.Equal(16, settings.DouyinAspectHeight);
        TestAssert.Equal(360, settings.DouyinTargetWidth);
        TestAssert.Equal(640, settings.DouyinTargetHeight);
    }

    public static void AntigravityEventReaderTagsOrcaSource()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"ag-orca-events-{Guid.NewGuid():N}.jsonl");
        try
        {
            var t1 = DateTimeOffset.Parse("2026-12-19T08:00:00Z");
            File.WriteAllLines(tempFile, [
                $$"""{"type":"task_started","turn_id":"orca-conv-1","source":"orca","timestamp":"{{t1:O}}"}"""
            ]);

            var withOrca = new AntigravityEventReader(tempFile, includeAntigravity: false, includeOrca: true);
            var latest = withOrca.LatestTaskEvent();
            TestAssert.NotNull(latest, "Should read Orca-sourced Antigravity event");
            TestAssert.Equal(AgentTarget.Orca, latest!.TargetOverride);

            var withoutOrca = new AntigravityEventReader(tempFile, includeAntigravity: true, includeOrca: false);
            TestAssert.Null(withoutOrca.LatestTaskEvent(), "Should skip Orca-sourced event when includeOrca is false");
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    public static void CodexTranscriptReaderTagsOrcaDesktopSessions()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"orca-codex-sessions-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var sessionPath = Path.Combine(tempDir, "rollout-orca.jsonl");
            var now = DateTimeOffset.UtcNow;
            File.WriteAllLines(sessionPath, [
                $$$"""{"timestamp":"{{{now:O}}}","type":"session_meta","payload":{"originator":"orca_desktop","cwd":"C:\\Users\\test\\repo"}}""",
                $$$"""{"timestamp":"{{{now.AddSeconds(1):O}}}","type":"event_msg","payload":{"type":"task_started","turn_id":"turn-orca-1"}}"""
            ]);

            var withOrca = new CodexTranscriptReader(tempDir, now.AddSeconds(5), includeCodexDesktop: false, includeOrca: true);
            var latest = withOrca.LatestTaskEvent();
            TestAssert.NotNull(latest, "Should read orca_desktop Codex session");
            TestAssert.Equal(AgentTarget.Orca, latest!.TargetOverride);

            var withoutOrca = new CodexTranscriptReader(tempDir, now.AddSeconds(5), includeCodexDesktop: true, includeOrca: false);
            TestAssert.Null(withoutOrca.LatestTaskEvent(), "Should skip orca_desktop session when includeOrca is false");
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    public static void MonitorReturnsToOrcaWhenEventTargetsOrca()
    {
        var now = DateTimeOffset.Parse("2026-12-19T08:00:00Z");
        var source = new StubOrcaSource();
        var actions = new StubTargetCapturingActions();
        var monitor = new CodexActivityMonitor(source, actions, TimeSpan.Zero, () => now, AgentTarget.Antigravity);

        monitor.Start();
        source.Latest = new CodexTaskEvent(CodexTranscriptEventKind.TaskStarted, "t1", now.AddSeconds(1), "orca.jsonl", 1, AgentTarget.Orca);
        monitor.TickAsync(CancellationToken.None).GetAwaiter().GetResult();
        TestAssert.Equal(1, actions.ResumeCount);

        source.Completion = new CodexTaskEvent(CodexTranscriptEventKind.TaskComplete, "t1", now.AddSeconds(5), "orca.jsonl", 2, AgentTarget.Orca);
        monitor.TickAsync(CancellationToken.None).GetAwaiter().GetResult();
        TestAssert.Equal(AgentTarget.Orca, actions.LastReturnTarget);
    }

    private sealed class StubOrcaSource : ICodexTranscriptSource
    {
        public CodexTaskEvent? Latest { get; set; }
        public CodexTaskEvent? Completion { get; set; }
        public CodexTaskEvent? LatestTaskEvent() => Latest;
        public CodexSessionState CurrentSessionStateAfter(CodexTaskEvent startEvent) => new(Completion, null);
    }

    private sealed class StubTargetCapturingActions : ICodexFocusActions
    {
        public int ResumeCount { get; private set; }
        public AgentTarget? LastReturnTarget { get; private set; }
        public Task ResumeDouyinAsync(CancellationToken cancellationToken)
        {
            ResumeCount++;
            return Task.CompletedTask;
        }
        public Task PauseDouyinAndReturnToCodexAsync(CancellationToken cancellationToken)
        {
            LastReturnTarget = AgentTarget.Codex;
            return Task.CompletedTask;
        }
        public Task PauseDouyinAndReturnAsync(AgentTarget target, CancellationToken cancellationToken)
        {
            LastReturnTarget = target;
            return Task.CompletedTask;
        }
    }
}
