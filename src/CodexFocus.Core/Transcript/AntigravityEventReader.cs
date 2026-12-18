using System.Text;
using System.Text.Json;
using CodexFocus.Core.Monitoring;

namespace CodexFocus.Core.Transcript;

public sealed class AntigravityEventReader : ICodexTranscriptSource
{
    private readonly string eventFilePath;

    public AntigravityEventReader(string eventFilePath)
    {
        this.eventFilePath = eventFilePath;
    }

    public string EventFilePath => eventFilePath;

    public CodexTaskEvent? LatestTaskEvent()
    {
        if (!File.Exists(eventFilePath))
        {
            return null;
        }

        CodexTaskEvent? latest = null;
        var lines = ReadAllLinesShared(eventFilePath);
        for (var i = 0; i < lines.Count; i++)
        {
            var parsed = TryParseEvent(lines[i], eventFilePath, i + 1);
            if (parsed is not null)
            {
                latest = parsed;
            }
        }

        return latest;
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
            var parsed = TryParseEvent(lines[i], eventFilePath, i + 1);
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

    private static CodexTaskEvent? TryParseEvent(string line, string path, int lineNumber)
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
            return kind is null || string.IsNullOrWhiteSpace(turnId)
                ? null
                : new CodexTaskEvent(kind.Value, turnId, timestamp, path, lineNumber);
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
