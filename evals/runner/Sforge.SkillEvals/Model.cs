namespace Sforge.SkillEvals;

/// <summary>One eval case: a claude plugin eval case.yaml, limited to the fields this runner supports.</summary>
public sealed record EvalCase(
    string Name,
    string Folder,
    IReadOnlyList<string> Tags,
    int Runs,
    string? ScaffoldScript,
    string Prompt,
    int MaxTurns,
    int TimeoutSeconds,
    string? Model,
    IReadOnlyList<string> AllowedTools,
    IReadOnlyDictionary<string, string> Env,
    string? AppendSystemPrompt,
    IReadOnlyList<Grader> Graders,
    string? Agent = null,
    string? WorkingFolder = null,
    PermissionSettings? Permissions = null,
    string? AppTool = null);

/// <summary>An answer of the eval's permission tool: an AskUserQuestion question that matches picks option <c>Option</c> (from 1), or answers <c>Text</c> the way the developer types it under Other.</summary>
public sealed record QuestionAnswer(string QuestionPattern, int? Option, string? Text = null);

/// <summary>
/// execution.answers and execution.deny: with either, claude runs with the runner's permission tool, which answers
/// AskUserQuestion calls and denies the tool calls whose input matches a deny pattern. execution.deny_message is the text
/// of the refusal, for a case where the host refuses and not the developer.
/// </summary>
public sealed record PermissionSettings(IReadOnlyList<QuestionAnswer> Answers, IReadOnlyList<string> Deny, string? DenyMessage = null);

/// <summary>A case.yaml that this runner cannot run as written.</summary>
public sealed class CaseFormatException(string message) : Exception(message);

public abstract record Grader(string Name, double Weight);

/// <summary>A tool, optionally with a regular expression that its input (as JSON) must match.</summary>
public sealed record ToolRef(string Tool, string? InputMatch);

public sealed record ToolUsedGrader(string Name, double Weight, ToolRef Tool, int? Min, int? Max) : Grader(Name, Weight);

public sealed record ToolOrderGrader(string Name, double Weight, ToolRef Before, ToolRef After) : Grader(Name, Weight);

/// <summary><c>Target</c> is <c>last_message</c>, <c>trace</c>, or <c>file</c> (then <c>FilePath</c> is set).</summary>
public sealed record RegexGrader(string Name, double Weight, string Target, string? FilePath, string Pattern, string Flags, string Match)
    : Grader(Name, Weight);

public sealed record FileExistsGrader(string Name, double Weight, string Path, bool Exists) : Grader(Name, Weight);

/// <summary><c>Focus</c> is <c>last_message</c>, <c>trace</c>, or <c>file</c> (then <c>FilePath</c> is set).</summary>
public sealed record LlmGrader(string Name, double Weight, string Criteria, string Focus, string? FilePath = null) : Grader(Name, Weight);

public sealed record ToolCall(string Name, string InputJson);

/// <summary>What a headless run did: its tool calls, its final message, and its cost.</summary>
public sealed record RunTrace(IReadOnlyList<ToolCall> Calls, string LastMessage, double CostUsd, int Turns, bool IsError, string Text);

public sealed record Verdict(string Grader, double Weight, bool Passed, string Detail);

public sealed record CaseScore(double Score, IReadOnlyList<Verdict> Verdicts, double JudgeCostUsd);

/// <summary>Answers the prompt of an <c>llm</c> grader.</summary>
public interface IJudge
{
    (string Answer, double CostUsd) Ask(string prompt);
}

/// <summary>A program and the arguments that come before the runner's own (for example a fake claude in tests).</summary>
public sealed record CommandLine(string Program, IReadOnlyList<string> PrefixArguments);

public sealed record RunnerOptions(
    string PluginFolder,
    string EvalsFolder,
    string OutputFolder,
    CommandLine Claude,
    string BashPath,
    double? MaxCostUsd,
    string? CaseGlob,
    bool KeepTemp,
    string TempRoot);

public sealed record CaseResult(
    string Case,
    double Score,
    double CostUsd,
    IReadOnlyList<Verdict> Verdicts,
    string LastMessage,
    string? Error,
    string WorkFolder);

public sealed record SuiteResult(IReadOnlyList<CaseResult> Cases, IReadOnlyList<string> NotStarted, double TotalCostUsd)
{
    public int ExitCode => Cases.All(c => c.Score >= 1.0) && NotStarted.Count == 0 ? 0 : 1;
}
