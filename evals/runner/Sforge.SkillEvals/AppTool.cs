using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sforge.SkillEvals;

/// <summary>
/// A stand-in for sforge-app's <c>open_task</c> tool: a stdio MCP server named <c>sforge_app</c> whose one tool,
/// <c>open_task(request, repository?)</c>, opens nothing and answers the way the app would. It lets a case check how
/// the forge lead dispatches work to other repositories; each call is logged as a JSON line.
/// </summary>
public static class AppTool
{
    public const string ServerName = "sforge_app";

    /// <summary>The name claude knows the tool by.</summary>
    public const string ToolName = "mcp__sforge_app__open_task";

    /// <summary>The program argument that runs the runner as this server.</summary>
    public const string Command = "app-server";

    /// <summary>execution.app_tool values: every call succeeds, or every call is refused.</summary>
    public static readonly string[] Replies = ["opened", "refused"];

    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>
    /// The tool's answer to one call: <c>{opened: true, session, repository}</c> for <c>opened</c>,
    /// <c>{opened: false, error}</c> for <c>refused</c> or a call without a request. The repository is echoed as given
    /// (the app answers its full path); without one it is the current directory, the caller's own repository.
    /// </summary>
    public static JsonObject Decide(string reply, JsonObject arguments, int callNumber)
    {
        var repository = arguments["repository"] is JsonValue r && r.TryGetValue(out string? name) ? name : null;
        var request = arguments["request"] is JsonValue q && q.TryGetValue(out string? text) ? text : null;
        if (string.IsNullOrWhiteSpace(request))
        {
            return new JsonObject { ["opened"] = false, ["error"] = "open_task needs a request." };
        }

        return reply == "refused"
            ? new JsonObject { ["opened"] = false, ["error"] = "sforge-app is not running, so it cannot open the task." }
            : new JsonObject
            {
                ["opened"] = true,
                ["session"] = $"eval-{callNumber}",
                ["repository"] = string.IsNullOrWhiteSpace(repository) ? Directory.GetCurrentDirectory() : repository,
            };
    }

    /// <summary>Serves MCP over <paramref name="input"/> and <paramref name="output"/>, logging each call's arguments as a JSON line.</summary>
    public static void Serve(TextReader input, TextWriter output, string reply, string logPath)
    {
        var calls = 0;
        while (input.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line) || JsonNode.Parse(line) is not JsonObject request)
            {
                continue;
            }

            var id = request["id"];
            JsonNode? result = request["method"]?.GetValue<string>() switch
            {
                "initialize" => Initialize(request),
                "tools/list" => ToolList(),
                "tools/call" => Call(request, reply, logPath, ++calls),
                _ => new JsonObject(),
            };

            // A notification (no id) gets no reply.
            if (id is null)
            {
                continue;
            }

            var answer = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id.DeepClone(), ["result"] = result };
            output.Write(answer.ToJsonString(Json) + "\n");
            output.Flush();
        }
    }

    private static JsonObject Initialize(JsonObject request) => new()
    {
        ["protocolVersion"] = request["params"]?["protocolVersion"]?.DeepClone() ?? "2024-11-05",
        ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
        ["serverInfo"] = new JsonObject { ["name"] = ServerName, ["version"] = "1.0" },
    };

    // The descriptions and the schema are the ones sforge-app lists.
    private static JsonObject ToolList() => new()
    {
        ["tools"] = new JsonArray(new JsonObject
        {
            ["name"] = "open_task",
            ["description"] = """
                Opens a new task as its own workshop with its own lead in sforge-app. One call opens one task.
                Use it instead of starting tasks with subagents or `sforge start` when several tasks are wanted, also for another repository of the open group.
                List the split and let the developer confirm it first: the task starts at once, without another question.
                Returns {"opened":true,"session":"<id>","repository":"<path>"}, or {"opened":false,"error":"<reason>"}; one call that fails does not affect the others.
                """,
            ["inputSchema"] = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["request"] = new JsonObject
                    {
                        ["description"] = "The full, self-contained request of the task. The new lead sees nothing of this conversation.",
                        ["type"] = "string",
                    },
                    ["repository"] = new JsonObject
                    {
                        ["description"] = "Name or path of the repository to open the task in: this one or another one of the open group. Omit it for this repository.",
                        ["type"] = new JsonArray("string", "null"),
                        ["default"] = null,
                    },
                },
                ["required"] = new JsonArray("request"),
            },
        }),
    };

    private static JsonObject Call(JsonObject request, string reply, string logPath, int callNumber)
    {
        var arguments = request["params"]?["arguments"] as JsonObject ?? new JsonObject();
        File.AppendAllText(logPath, arguments.ToJsonString(Json) + "\n");
        var decision = Decide(reply, arguments, callNumber);
        return new JsonObject
        {
            ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = decision.ToJsonString(Json) }),
        };
    }
}
