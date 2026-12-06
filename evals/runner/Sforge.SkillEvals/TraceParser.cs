using System.Text;
using System.Text.Json;

namespace Sforge.SkillEvals;

/// <summary>Reads the output of <c>claude -p --output-format stream-json --verbose</c>.</summary>
public static class TraceParser
{
    public static RunTrace Parse(string streamJson)
    {
        var calls = new List<ToolCall>();
        var transcript = new StringBuilder();
        string? lastText = null;
        string? result = null;
        double cost = 0;
        var turns = 0;
        var isError = false;

        foreach (var line in streamJson.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            JsonElement root;
            try
            {
                root = JsonDocument.Parse(line).RootElement;
            }
            catch (JsonException)
            {
                continue;
            }

            switch (Str(root, "type"))
            {
                case "assistant":
                    foreach (var item in Content(root))
                    {
                        switch (Str(item, "type"))
                        {
                            case "text":
                                lastText = Str(item, "text");
                                transcript.Append("assistant: ").AppendLine(lastText);
                                break;
                            case "tool_use":
                                var input = item.TryGetProperty("input", out var i) ? i.GetRawText() : "{}";
                                calls.Add(new ToolCall(Str(item, "name") ?? string.Empty, input));
                                transcript.Append("tool_use ").Append(Str(item, "name")).Append(": ").AppendLine(Flatten(input));
                                break;
                        }
                    }

                    break;
                case "user":
                    foreach (var item in Content(root).Where(c => Str(c, "type") == "tool_result"))
                    {
                        transcript.Append("tool_result: ").AppendLine(ResultText(item));
                    }

                    break;
                case "result":
                    result = Str(root, "result");
                    cost = root.TryGetProperty("total_cost_usd", out var c) && c.ValueKind == JsonValueKind.Number ? c.GetDouble() : 0;
                    turns = root.TryGetProperty("num_turns", out var t) && t.ValueKind == JsonValueKind.Number ? t.GetInt32() : 0;
                    isError = root.TryGetProperty("is_error", out var e) && e.ValueKind == JsonValueKind.True;
                    break;
            }
        }

        return new RunTrace(calls, result ?? lastText ?? string.Empty, cost, turns, isError, transcript.ToString());
    }

    /// <summary>The string values of a tool input, one per line: what a command or a path looks like unescaped.</summary>
    public static string Flatten(string inputJson)
    {
        try
        {
            var values = new List<string>();
            Collect(JsonDocument.Parse(inputJson).RootElement, values);
            return string.Join("\n", values);
        }
        catch (JsonException)
        {
            return inputJson;
        }
    }

    private static void Collect(JsonElement element, List<string> values)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                values.Add(element.GetString()!);
                break;
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    Collect(property.Value, values);
                }

                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    Collect(item, values);
                }

                break;
            default:
                values.Add(element.GetRawText());
                break;
        }
    }

    private static IEnumerable<JsonElement> Content(JsonElement root) =>
        root.TryGetProperty("message", out var message) && message.TryGetProperty("content", out var content)
                                                       && content.ValueKind == JsonValueKind.Array
            ? content.EnumerateArray().ToList()
            : [];

    private static string ResultText(JsonElement item)
    {
        if (!item.TryGetProperty("content", out var content))
        {
            return string.Empty;
        }

        return content.ValueKind == JsonValueKind.String
            ? content.GetString()!
            : content.ValueKind == JsonValueKind.Array
                ? string.Join("\n", content.EnumerateArray().Select(c => Str(c, "text")).Where(t => t is not null))
                : content.GetRawText();
    }

    private static string? Str(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
