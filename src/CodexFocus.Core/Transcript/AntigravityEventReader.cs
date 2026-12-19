using System.Text;
using System.Text.Json;
using CodexFocus.Core.Monitoring;

namespace CodexFocus.Core.Transcript;

public sealed class AntigravityEventReader : ICodexTranscriptSource
{
    private readonly string eventFilePath;
    private readonly bool includeAntigravity;
    private readonly bool includeOrca;

    public AntigravityEventReader(string eventFilePath, bool includeAntigravity = true, bool includeOrca = true)
    {
        this.eventFilePath = eventFilePath;
        this.includeAntigravity = includeAntigravity;
        this.includeOrca = includeOrca;
    }

    public string EventFilePath => eventFilePath;

    public CodexTaskEvent? LatestTaskEvent()
    {
        if ((!includeAntigravity && !includeOrca) || !File.Exists(eventFilePath))
        {
            return null;
        }

        CodexTaskEvent? latest = null;
        var lines = ReadAllLinesShared(eventFilePath);
        for (var i = 0; i < lines.Count; i++)
        {
            var parsed = TryParseEvent(lines[i], eventFilePath, i + 1, includeAntigravity, includeOrca);
            if (parsed is not null)
            {
                latest = parsed;
            }
        }

        return latest;
    }

    public IReadOnlyList<CodexTaskEvent> ActiveIncompleteTasks()
    {
        if ((!includeAntigravity && !includeOrca) || !File.Exists(eventFilePath))
        {
            return [];
        }

        var activeCutoff = DateTimeOffset.UtcNow - TimeSpan.FromMinutes(30);
        var latestByTurn = new Dictionary<string, CodexTaskEvent>(StringComparer.Ordinal);
        var lines = ReadAllLinesShared(eventFilePath);
        for (var i = 0; i < lines.Count; i++)
        {
            var parsed = TryParseEvent(lines[i], eventFilePath, i + 1, includeAntigravity, includeOrca);
            if (parsed is not null)
            {
                latestByTurn[parsed.TurnId] = parsed;
            }
        }

        return latestByTurn.Values
            .Where(e => e.Kind == CodexTranscriptEventKind.TaskStarted && e.Timestamp >= activeCutoff)
            .OrderBy(e => e.Timestamp)
            .ThenBy(e => e.LineNumber)
            .ToList();
    }

    public CodexSessionState CurrentSessionStateAfter(CodexTaskEvent startEvent)
    {
        if (!File.Exists(eventFilePath))
        {
            return new CodexSessionState(null, null);
        }

        var lines = ReadAllLinesShared(eventFilePath);
        for (var i = Math.Max(0, startEvent.LineNumber); i < lines.Count; i++)
        {
            var parsed = TryParseEvent(lines[i], eventFilePath, i + 1, includeAntigravity: true, includeOrca: true);
            if (parsed is null)
            {
                continue;
            }

            if (parsed.Timestamp < startEvent.Timestamp)
            {
                continue;
            }

            if (string.Equals(parsed.TurnId, startEvent.TurnId, StringComparison.Ordinal) &&
                (parsed.Kind == CodexTranscriptEventKind.TaskComplete ||
                 parsed.Kind == CodexTranscriptEventKind.TurnAborted))
            {
                return new CodexSessionState(parsed, null);
            }
        }

        return new CodexSessionState(null, null);
    }

    private static CodexTaskEvent? TryParseEvent(
        string line,
        string path,
        int lineNumber,
        bool includeAntigravity,
        bool includeOrca)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            if (!root.TryGetProperty("type", out var typeElement) ||
                !root.TryGetProperty("turn_id", out var turnElement) ||
                !root.TryGetProperty("timestamp", out var timestampElement) ||
                !DateTimeOffset.TryParse(timestampElement.GetString(), out var timestamp))
            {
                return null;
            }

            var kind = typeElement.GetString() switch
            {
                "task_started" => CodexTranscriptEventKind.TaskStarted,
                "task_complete" => CodexTranscriptEventKind.TaskComplete,
                "turn_aborted" => CodexTranscriptEventKind.TurnAborted,
                _ => (CodexTranscriptEventKind?)null
            };

            var turnId = turnElement.GetString();
            if (kind is null || string.IsNullOrWhiteSpace(turnId))
            {
                return null;
            }

            var isOrca = root.TryGetProperty("source", out var sourceElement) &&
                         string.Equals(sourceElement.GetString(), "orca", StringComparison.OrdinalIgnoreCase);

            if (isOrca && !includeOrca)
            {
                return null;
            }

            if (!isOrca && !includeAntigravity)
            {
                return null;
            }

            var targetOverride = isOrca ? AgentTarget.Orca : AgentTarget.Antigravity;
            return new CodexTaskEvent(kind.Value, turnId, timestamp, path, lineNumber, targetOverride);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IReadOnlyList<string> ReadAllLinesShared(string path)
    {
        try
        {
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return reader.ReadToEnd()
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        }
        catch (IOException)
        {
            return [];
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
    }
}
