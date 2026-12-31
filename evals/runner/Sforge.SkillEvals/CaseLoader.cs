using System.Globalization;
using System.Text.RegularExpressions;
using YamlDotNet.Serialization;

namespace Sforge.SkillEvals;

/// <summary>
/// Reads <c>case.yaml</c> files in the claude plugin eval format. Only the fields this runner can honor are
/// accepted; any other field is an error, so a case never passes because a setting was ignored.
/// </summary>
public static class CaseLoader
{
    private const int SupportedMajorVersion = 1;

    private static readonly string[] TopFields =
        ["schema_version", "name", "description", "tags", "runs", "context", "execution", "graders", "expected_outcome"];

    private static readonly string[] ContextFields = ["scaffold_script"];

    private static readonly string[] ExecutionFields =
        ["prompt", "max_turns", "timeout_seconds", "model", "allowed_tools", "env", "append_system_prompt", "agent", "cwd", "answers", "deny", "deny_message", "app_tool"];

    private static readonly string[] AnswerFields = ["question", "option", "text"];

    // "arm" only matters for the baseline arm, which this runner never runs.
    private static readonly Dictionary<string, string[]> GraderFields = new()
    {
        ["tool_used"] = ["type", "name", "tool", "input_match", "min", "max", "weight", "arm"],
        ["tool_order"] = ["type", "name", "before", "after", "weight", "arm"],
        ["regex"] = ["type", "name", "target", "pattern", "flags", "match", "weight", "arm"],
        ["file_exists"] = ["type", "name", "path", "exists", "weight", "arm"],
        ["llm"] = ["type", "name", "criteria", "focus", "weight", "arm"],
    };

    public static EvalCase Load(string folder)
    {
        var caseName = Path.GetFileName(Path.GetFullPath(folder).TrimEnd('\\', '/'));
        var file = Path.Combine(folder, "case.yaml");
        if (!File.Exists(file))
        {
            throw new CaseFormatException($"{caseName}: no case.yaml");
        }

        object? document;
        try
        {
            document = new DeserializerBuilder().Build().Deserialize<object>(File.ReadAllText(file));
        }
        catch (YamlDotNet.Core.YamlException error)
        {
            throw new CaseFormatException($"{caseName}: case.yaml is not valid YAML: {error.Message}");
        }

        var root = Map(document, caseName, "case.yaml");
        CheckFields(root, TopFields, caseName, "the case");
        var version = Text(root, "schema_version", caseName)
                      ?? throw new CaseFormatException($"{caseName}: missing schema_version (for example \"1.0\")");
        if (!int.TryParse(version.Split('.')[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var major) || major > SupportedMajorVersion)
        {
            throw new CaseFormatException($"{caseName}: schema_version \"{version}\" is not supported (up to {SupportedMajorVersion}.x)");
        }

        var name = Text(root, "name", caseName) ?? throw new CaseFormatException($"{caseName}: missing name");
        var context = root.TryGetValue("context", out var c) ? Map(c, caseName, "context") : [];
        CheckFields(context, ContextFields, caseName, "context");
        var execution = root.TryGetValue("execution", out var e) ? Map(e, caseName, "execution") : [];
        CheckFields(execution, ExecutionFields, caseName, "execution");

        var scaffold = Text(context, "scaffold_script", caseName);
        var prompt = Text(execution, "prompt", caseName) ?? PromptFile(folder, caseName);
        var graders = root.TryGetValue("graders", out var g) && g is List<object> list && list.Count > 0
            ? list.Select((item, index) => ParseGrader(item, caseName, index)).ToList()
            : throw new CaseFormatException($"{caseName}: graders needs at least one grader");
        var duplicate = graders.GroupBy(x => x.Name).FirstOrDefault(x => x.Count() > 1);
        if (duplicate is not null)
        {
            throw new CaseFormatException($"{caseName}: duplicate grader name \"{duplicate.Key}\"");
        }

        return new EvalCase(
            name,
            Path.GetFullPath(folder),
            Strings(root, "tags", caseName),
            Number(root, "runs", caseName) ?? 1,
            scaffold is null ? null : Path.Combine(Path.GetFullPath(folder), scaffold),
            prompt,
            Number(execution, "max_turns", caseName) ?? 10,
            Number(execution, "timeout_seconds", caseName) ?? 300,
            Text(execution, "model", caseName),
            Strings(execution, "allowed_tools", caseName),
            execution.TryGetValue("env", out var env)
                ? Map(env, caseName, "execution.env").ToDictionary(p => p.Key, p => Convert.ToString(p.Value, CultureInfo.InvariantCulture) ?? string.Empty)
                : new Dictionary<string, string>(),
            Text(execution, "append_system_prompt", caseName),
            graders,
            Text(execution, "agent", caseName),
            WorkingFolder(Text(execution, "cwd", caseName), caseName),
            Permissions(execution, caseName),
            AppToolReply(execution, caseName));
    }

    /// <summary>execution.app_tool: <c>opened</c> or <c>refused</c>; claude then also gets the sforge-app open_task stand-in.</summary>
    private static string? AppToolReply(Dictionary<string, object> execution, string caseName) =>
        Text(execution, "app_tool", caseName) switch
        {
            null => null,
            var reply when AppTool.Replies.Contains(reply) => reply,
            var other => throw new CaseFormatException($"{caseName}: app_tool must be {string.Join(" or ", AppTool.Replies)}, not {other}"),
        };

    /// <summary>execution.answers and execution.deny: either one runs claude with the runner's permission tool.</summary>
    private static PermissionSettings? Permissions(Dictionary<string, object> execution, string caseName)
    {
        if (!execution.ContainsKey("answers") && !execution.ContainsKey("deny"))
        {
            return null;
        }

        var answers = !execution.TryGetValue("answers", out var value)
            ? []
            : value is List<object> list
                ? list.Select((item, index) => ParseAnswer(item, caseName, index)).ToList()
                : throw new CaseFormatException($"{caseName}: answers must be a list");
        return new PermissionSettings(answers, Strings(execution, "deny", caseName), Text(execution, "deny_message", caseName));
    }

    private static QuestionAnswer ParseAnswer(object item, string caseName, int index)
    {
        var map = Map(item, caseName, $"answers[{index}]");
        CheckFields(map, AnswerFields, caseName, $"answers[{index}]");
        var question = Text(map, "question", caseName) ?? throw new CaseFormatException($"{caseName}: answers[{index}] needs question");
        var option = Number(map, "option", caseName);
        var text = Text(map, "text", caseName);
        if (option is null == string.IsNullOrWhiteSpace(text))
        {
            throw new CaseFormatException($"{caseName}: answers[{index}] needs either option or text");
        }

        return option is null or >= 1
            ? new QuestionAnswer(question, option, text)
            : throw new CaseFormatException($"{caseName}: answers[{index}] option must be 1 or more");
    }

    /// <summary>
    /// execution.cwd: a folder under the run's work folder (for example a task worktree), where claude starts.
    /// It is relative and stays inside the work folder.
    /// </summary>
    private static string? WorkingFolder(string? cwd, string caseName)
    {
        if (cwd is null)
        {
            return null;
        }

        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "work")) + Path.DirectorySeparatorChar;
        if (Path.IsPathRooted(cwd) || !Path.GetFullPath(Path.Combine(root, cwd)).StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new CaseFormatException($"{caseName}: execution.cwd must be a folder inside the work folder, not {cwd}");
        }

        return cwd;
    }

    /// <summary>Every folder directly under <paramref name="evalsFolder"/> that holds a case.yaml, by folder name.</summary>
    public static IReadOnlyList<EvalCase> LoadAll(string evalsFolder, string? nameGlob)
    {
        var filter = nameGlob is null
            ? null
            : new Regex("^" + Regex.Escape(nameGlob).Replace("\\*", ".*").Replace("\\?", ".") + "$", RegexOptions.IgnoreCase);
        return Directory.EnumerateDirectories(evalsFolder)
            .Where(d => File.Exists(Path.Combine(d, "case.yaml")))
            .Order(StringComparer.Ordinal)
            .Select(Load)
            .Where(c => filter is null || filter.IsMatch(c.Name))
            .ToList();
    }

    private static Grader ParseGrader(object item, string caseName, int index)
    {
        var map = Map(item, caseName, $"graders[{index}]");
        var type = Text(map, "type", caseName) ?? throw new CaseFormatException($"{caseName}: graders[{index}] has no type");
        if (!GraderFields.TryGetValue(type, out var fields))
        {
            throw new CaseFormatException($"{caseName}: grader type \"{type}\" is not supported by this runner");
        }

        CheckFields(map, fields, caseName, $"the {type} grader");
        var name = Text(map, "name", caseName) ?? throw new CaseFormatException($"{caseName}: graders[{index}] has no name");
        var weight = map.TryGetValue("weight", out var w)
            ? double.Parse(Convert.ToString(w, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture)
            : 1.0;
        string Required(string field) =>
            Text(map, field, caseName) ?? throw new CaseFormatException($"{caseName}: grader \"{name}\" needs {field}");

        switch (type)
        {
            case "tool_used":
                return new ToolUsedGrader(name, weight, new ToolRef(Required("tool"), Text(map, "input_match", caseName)),
                    Number(map, "min", caseName), Number(map, "max", caseName));
            case "tool_order":
                return new ToolOrderGrader(name, weight, ToolReference(map, "before", caseName, name), ToolReference(map, "after", caseName, name));
            case "regex":
                var (target, path) = RegexTarget(map, caseName, name);
                var match = Text(map, "match", caseName) ?? "contains";
                if (match is not ("contains" or "not_contains") && !Regex.IsMatch(match, "^count:\\d+$"))
                {
                    throw new CaseFormatException($"{caseName}: grader \"{name}\" match must be contains, not_contains, or count:N");
                }

                return new RegexGrader(name, weight, target, path, Required("pattern"), Text(map, "flags", caseName) ?? string.Empty, match);
            case "file_exists":
                var exists = Text(map, "exists", caseName);
                return new FileExistsGrader(name, weight, Required("path"), exists is null || bool.Parse(exists));
            default:
                var focus = Text(map, "focus", caseName) ?? "last_message";
                if (focus is not ("last_message" or "trace"))
                {
                    throw new CaseFormatException($"{caseName}: grader \"{name}\" focus \"{focus}\" is not supported (last_message or trace)");
                }

                return new LlmGrader(name, weight, Required("criteria"), focus);
        }
    }

    private static (string Target, string? Path) RegexTarget(Dictionary<string, object> map, string caseName, string name)
    {
        if (!map.TryGetValue("target", out var target))
        {
            return ("last_message", null);
        }

        if (target is string text)
        {
            return text is "last_message" or "trace"
                ? (text, null)
                : throw new CaseFormatException($"{caseName}: grader \"{name}\" target \"{text}\" is not supported (last_message, trace, or a file)");
        }

        var source = Map(target, caseName, $"grader \"{name}\" target");
        return Text(source, "source", caseName) == "file" && Text(source, "path", caseName) is { } path
            ? ("file", path)
            : throw new CaseFormatException($"{caseName}: grader \"{name}\" target must be last_message, trace, or {{source: file, path: ...}}");
    }

    private static ToolRef ToolReference(Dictionary<string, object> map, string field, string caseName, string name)
    {
        if (!map.TryGetValue(field, out var value))
        {
            throw new CaseFormatException($"{caseName}: grader \"{name}\" needs {field}");
        }

        if (value is string tool)
        {
            return new ToolRef(tool, null);
        }

        var reference = Map(value, caseName, $"grader \"{name}\" {field}");
        return new ToolRef(Text(reference, "tool", caseName) ?? throw new CaseFormatException($"{caseName}: grader \"{name}\" {field} needs tool"),
            Text(reference, "input_match", caseName));
    }

    private static string PromptFile(string folder, string caseName)
    {
        var file = Path.Combine(folder, "prompt.md");
        if (!File.Exists(file))
        {
            throw new CaseFormatException($"{caseName}: no prompt (execution.prompt or prompt.md)");
        }

        var text = File.ReadAllText(file);
        if (text.StartsWith("---", StringComparison.Ordinal))
        {
            throw new CaseFormatException($"{caseName}: prompt.md has front matter; put the execution settings in case.yaml");
        }

        return text.Trim();
    }

    private static void CheckFields(Dictionary<string, object> map, string[] allowed, string caseName, string where)
    {
        var unknown = map.Keys.FirstOrDefault(k => !allowed.Contains(k));
        if (unknown is not null)
        {
            throw new CaseFormatException($"{caseName}: {where} has the field \"{unknown}\", which this runner does not support");
        }
    }

    private static Dictionary<string, object> Map(object? value, string caseName, string where) =>
        value is Dictionary<object, object> map
            ? map.ToDictionary(p => Convert.ToString(p.Key, CultureInfo.InvariantCulture)!, p => p.Value)
            : throw new CaseFormatException($"{caseName}: {where} must be a mapping");

    private static string? Text(Dictionary<string, object> map, string field, string caseName) =>
        map.TryGetValue(field, out var value)
            ? value as string ?? throw new CaseFormatException($"{caseName}: {field} must be a single value")
            : null;

    private static int? Number(Dictionary<string, object> map, string field, string caseName)
    {
        var text = Text(map, field, caseName);
        return text is null
            ? null
            : int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number >= 0
                ? number
                : throw new CaseFormatException($"{caseName}: {field} must be a whole number");
    }

    private static IReadOnlyList<string> Strings(Dictionary<string, object> map, string field, string caseName) =>
        !map.TryGetValue(field, out var value)
            ? []
            : value is List<object> list
                ? list.Select(v => Convert.ToString(v, CultureInfo.InvariantCulture)!).ToList()
                : throw new CaseFormatException($"{caseName}: {field} must be a list");
}
