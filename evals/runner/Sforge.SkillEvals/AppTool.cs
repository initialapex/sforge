using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sforge.SkillEvals;

/// <summary>
/// A stand-in for sforge-app's <c>start_task</c> tool: a stdio MCP server named <c>sforge_app</c> whose one tool,
/// <c>start_task(repository, request)</c>, opens nothing and answers the way the app would. It lets a case check how
/// the forge lead dispatches work to other repositories; each call is logged as a JSON line.
/// </summary>
public static class AppTool
{
    public const string ServerName = "sforge_app";

    /// <summary>The name claude knows the tool by.</summary>
    public const string ToolName = "mcp__sforge_app__start_task";

    /// <summary>The program argument that runs the runner as this server.</summary>
    public const string Command = "app-server";

    /// <summary>execution.app_tool values: every call succeeds, or every call is refused.</summary>
    public static readonly string[] Replies = ["started", "refused"];

    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>
    /// The tool's answer to one call: <c>{started: true, repository, conversation}</c> for <c>started</c>,
    /// <c>{started: false, reason}</c> for <c>refused</c> or a call without a repository or a request.
    /// </summary>
    public static JsonObject Decide(string reply, JsonObject arguments, int callNumber)
    {
        var repository = arguments["repository"] is JsonValue r && r.TryGetValue(out string? name) ? name : null;
        var request = arguments["request"] is JsonValue q && q.TryGetValue(out string? text) ? text : null;
        if (string.IsNullOrWhiteSpace(repository) || string.IsNullOrWhiteSpace(request))
        {
            return new JsonObject { ["started"] = false, ["reason"] = "start_task needs a repository and a request." };
        }

        return reply == "refused"
            ? new JsonObject { ["started"] = false, ["reason"] = "The developer closed sforge-app." }
            : new JsonObject { ["started"] = true, ["repository"] = repository, ["conversation"] = $"eval-{callNumber}" };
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

    // The description is the one sforge-app gives (dispatch-channel decision of the multi-repo-dispatch task).
    private static JsonObject ToolList() => new()
    {
        ["tools"] = new JsonArray(new JsonObject
        {
            ["name"] = "start_task",
            ["description"] = "Starts a new task in a repository of the developer's group: sforge-app opens a new chat there "
                + "with the request, the same as the developer typing it into that repository's input box, and the chat's "
                + "agent becomes the lead of the task's workshop.",
            ["inputSchema"] = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["repository"] = new JsonObject
                    {
                        ["type"] = "string",
                        ["description"] = "The repository's name as the group lists it; the current repository included.",
                    },
                    ["request"] = new JsonObject
                    {
                        ["type"] = "string",
                        ["description"] = "The whole request for the new lead: what to do, the suggested type, and what it depends on.",
                    },
                },
                ["required"] = new JsonArray("repository", "request"),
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
