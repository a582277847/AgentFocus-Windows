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
        TestAssert.Equal(9, settings.DouyinAspectWidth);
        TestAssert.Equal(16, settings.DouyinAspectHeight);
        TestAssert.Equal(360, settings.DouyinTargetWidth);
        TestAssert.Equal(640, settings.DouyinTargetHeight);
    }
}
