using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CodexFocus.Windows.Services;

public sealed class AntigravityHookInstaller
{
    public const string HookKey = "agent-focus";

    public string DataDirectory { get; }

    public string EventFilePath { get; }

    public string HookScriptPath { get; }

    public string PreCmdPath { get; }

    public string StopCmdPath { get; }

    public string HooksJsonPath { get; }

    public AntigravityHookInstaller()
    {
        DataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CodexFocusWindows");
        EventFilePath = Path.Combine(DataDirectory, "antigravity-events.jsonl");
        HookScriptPath = Path.Combine(DataDirectory, "ag-hook.js");
        PreCmdPath = Path.Combine(DataDirectory, "ag-pre.cmd");
        StopCmdPath = Path.Combine(DataDirectory, "ag-stop.cmd");
        HooksJsonPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".gemini",
            "config",
            "hooks.json");
    }

    public bool IsInstalled()
    {
        if (!File.Exists(HookScriptPath) || !File.Exists(PreCmdPath) || !File.Exists(StopCmdPath) || !File.Exists(HooksJsonPath))
        {
            return false;
        }

        try
        {
            var script = File.ReadAllText(HookScriptPath);
            if (!script.Contains("raw.toLowerCase().includes('.orca')", StringComparison.Ordinal))
            {
                return false;
            }

            var root = JsonNode.Parse(File.ReadAllText(HooksJsonPath)) as JsonObject;
            return root is not null && root.ContainsKey(HookKey);
        }
        catch
        {
            return false;
        }
    }

    public (bool Success, string Message) InstallOrUpdate()
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            File.WriteAllText(HookScriptPath, BuildHookScript(EventFilePath), utf8NoBom);
            File.WriteAllText(PreCmdPath, "@echo off\r\nnode \"%~dp0ag-hook.js\" task_started\r\n", utf8NoBom);
            File.WriteAllText(StopCmdPath, "@echo off\r\nnode \"%~dp0ag-hook.js\" task_complete\r\n", utf8NoBom);

            var configDir = Path.GetDirectoryName(HooksJsonPath)!;
            Directory.CreateDirectory(configDir);

            JsonObject root;
            if (File.Exists(HooksJsonPath))
            {
                var existing = File.ReadAllText(HooksJsonPath);
                root = JsonNode.Parse(existing) as JsonObject ?? new JsonObject();
            }
            else
            {
                root = new JsonObject();
            }

            var preCommand = $"C:\\Windows\\System32\\cmd.exe /d /v:off /c \"if exist {PreCmdPath} (call {PreCmdPath} 2>nul || echo {{}}) else (echo {{}})\"";
            var stopCommand = $"C:\\Windows\\System32\\cmd.exe /d /v:off /c \"if exist {StopCmdPath} (call {StopCmdPath} 2>nul || echo {{}}) else (echo {{}})\"";

            var hookEntry = new JsonObject
            {
                ["PreInvocation"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["type"] = "command",
                        ["command"] = preCommand,
                        ["timeout"] = 10
                    }
                },
                ["Stop"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["type"] = "command",
                        ["command"] = stopCommand,
                        ["timeout"] = 10
                    }
                }
            };

            root[HookKey] = hookEntry;

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            File.WriteAllText(HooksJsonPath, root.ToJsonString(options), utf8NoBom);

            return (true, $"已写入反重力 Hook：{HooksJsonPath}");
        }
        catch (Exception ex)
        {
            return (false, $"配置反重力 Hook 失败：{ex.Message}");
        }
    }

    private static string BuildHookScript(string eventFilePath)
    {
        var escapedPath = eventFilePath.Replace("\\", "\\\\");
        return $$"""
            const fs = require('fs');
            const path = require('path');

            const eventType = process.argv[2] || 'task_started';
            const eventFile = '{{escapedPath}}';

            let raw = '';
            process.stdin.setEncoding('utf8');
            process.stdin.on('data', chunk => { raw += chunk; });
            process.stdin.on('end', () => {
              try {
                let turnId = 'antigravity-default';
                if (raw.trim()) {
                  const data = JSON.parse(raw);
                  if (data && data.conversationId) {
                    turnId = String(data.conversationId);
                  }
                }
                fs.mkdirSync(path.dirname(eventFile), { recursive: true });
                const isOrca = Object.keys(process.env).some(k => k.startsWith('ORCA_'))
                  || raw.toLowerCase().includes('.orca')
                  || process.cwd().toLowerCase().includes('.orca');
                const entry = JSON.stringify({
                  type: eventType,
                  turn_id: turnId,
                  source: isOrca ? 'orca' : 'antigravity',
                  timestamp: new Date().toISOString()
                }) + '\n';
                fs.appendFileSync(eventFile, entry, 'utf8');
                try {
                  const stat = fs.statSync(eventFile);
                  if (stat.size > 262144) {
                    const lines = fs.readFileSync(eventFile, 'utf8').trim().split(/\r?\n/);
                    fs.writeFileSync(eventFile, lines.slice(-200).join('\n') + '\n', 'utf8');
                  }
                } catch {}
              } catch {}
              process.stdout.write('{}\n');
            });
            """;
    }
}
