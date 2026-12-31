using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Sforge.SkillEvals;

/// <summary>
/// The eval's permission tool: a stdio MCP server with one tool, <c>approve</c>, that claude calls through
/// <c>--permission-prompt-tool</c> for every permission request. Only with such a tool does a headless claude have
/// AskUserQuestion, so a case can answer the agent's questions and refuse the class A commands that sforge's guard
/// asks about.
/// </summary>
public static class PermissionTool
{
    public const string ServerName = "evalperm";

    /// <summary>The name claude knows the tool by (<c>--permission-prompt-tool</c>).</summary>
    public const string ToolName = "mcp__evalperm__approve";

    /// <summary>The program argument that runs the runner as this server.</summary>
    public const string Command = "permission-server";

    private const string AskTool = "AskUserQuestion";

    // Keeps non-ASCII text (Chinese option labels) readable in the log and the replies.
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>
    /// The answer to one permission request: AskUserQuestion is allowed with <c>updatedInput.answers</c> when every
    /// question has an answer, else denied; another tool is denied when its input matches a deny pattern, else allowed
    /// with its input unchanged.
    /// </summary>
    public static JsonObject Decide(PermissionSettings settings, string toolName, JsonObject input) =>
        toolName == AskTool ? Answer(settings, input) : Check(settings, input);

    /// <summary>Serves MCP over <paramref name="input"/> and <paramref name="output"/>, logging each request as a JSON line.</summary>
    public static void Serve(TextReader input, TextWriter output, PermissionSettings settings, string logPath)
    {
        while (input.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (JsonNode.Parse(line) is not JsonObject request)
            {
                continue;
            }

            var id = request["id"];
            var method = request["method"]?.GetValue<string>();
            JsonNode? result = method switch
            {
                "initialize" => Initialize(request),
                "tools/list" => ToolList(),
                "tools/call" => Call(request, settings, logPath),
                _ => new JsonObject(),
            };

            // A notification (no id) gets no reply.
            if (id is null)
            {
                continue;
            }

            var reply = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id.DeepClone(), ["result"] = result };
            output.Write(reply.ToJsonString(Json) + "\n");
            output.Flush();
        }
    }

    private static JsonObject Answer(PermissionSettings settings, JsonObject input)
    {
        var answers = new JsonObject();
        var unanswered = new List<string>();
        foreach (var question in input["questions"] as JsonArray ?? [])
        {
            var text = question?["question"]?.GetValue<string>() ?? string.Empty;
            var labels = (question?["options"] as JsonArray ?? []).Select(o => o?["label"]?.GetValue<string>()).ToList();
            var answer = settings.Answers.FirstOrDefault(a => Regex.IsMatch(text, a.QuestionPattern));
            if (answer?.Text is { } typed)
            {
                answers[text] = typed;
            }
            else if (answer?.Option is { } option && option >= 1 && option <= labels.Count && labels[option - 1] is { } label)
            {
                answers[text] = label;
            }
            else
            {
                unanswered.Add(text);
            }
        }

        if (unanswered.Count > 0)
        {
            return new JsonObject
            {
                ["behavior"] = "deny",
                ["message"] = "The eval has no answer for: " + string.Join(" | ", unanswered),
            };
        }

        var updated = input.DeepClone().AsObject();
        updated["answers"] = answers;
        return new JsonObject { ["behavior"] = "allow", ["updatedInput"] = updated };
    }

    private static JsonObject Check(PermissionSettings settings, JsonObject input)
    {
        var text = input.ToJsonString(Json);
        return settings.Deny.Any(pattern => Regex.IsMatch(text, pattern))
            ? new JsonObject { ["behavior"] = "deny", ["message"] = settings.DenyMessage ?? "The developer declined this command." }
            : new JsonObject { ["behavior"] = "allow", ["updatedInput"] = input.DeepClone() };
    }

    private static JsonObject Initialize(JsonObject request) => new()
    {
        ["protocolVersion"] = request["params"]?["protocolVersion"]?.DeepClone() ?? "2024-11-05",
        ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
        ["serverInfo"] = new JsonObject { ["name"] = ServerName, ["version"] = "1.0" },
    };

    private static JsonObject ToolList() => new()
    {
        ["tools"] = new JsonArray(new JsonObject
        {
            ["name"] = "approve",
            ["description"] = "Answers a permission request of the eval run.",
            ["inputSchema"] = new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["tool_name"] = new JsonObject { ["type"] = "string" },
                    ["input"] = new JsonObject { ["type"] = "object" },
                    ["tool_use_id"] = new JsonObject { ["type"] = "string" },
                },
            },
        }),
    };

    private static JsonObject Call(JsonObject request, PermissionSettings settings, string logPath)
    {
        var arguments = request["params"]?["arguments"] as JsonObject ?? new JsonObject();
        File.AppendAllText(logPath, arguments.ToJsonString(Json) + "\n");
        var toolName = arguments["tool_name"]?.GetValue<string>() ?? string.Empty;
        var decision = Decide(settings, toolName, arguments["input"] as JsonObject ?? new JsonObject());
        return new JsonObject
        {
            ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = decision.ToJsonString(Json) }),
        };
    }
}
