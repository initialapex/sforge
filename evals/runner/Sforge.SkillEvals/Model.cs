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
    IReadOnlyList<Grader> Graders);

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

/// <summary><c>Focus</c> is <c>last_message</c> or <c>trace</c>.</summary>
public sealed record LlmGrader(string Name, double Weight, string Criteria, string Focus) : Grader(Name, Weight);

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

public static class CaseLoader
{
    public static EvalCase Load(string folder) => throw new NotImplementedException();

    public static IReadOnlyList<EvalCase> LoadAll(string evalsFolder, string? nameGlob) => throw new NotImplementedException();
}

public static class TraceParser
{
    public static RunTrace Parse(string streamJson) => throw new NotImplementedException();
}

public static class Grading
{
    public static CaseScore Score(IReadOnlyList<Grader> graders, RunTrace trace, string workFolder, IJudge judge) =>
        throw new NotImplementedException();

    public static string JudgePrompt(string criteria, string text) => throw new NotImplementedException();

    public static (bool Passed, string Reason) ParseVerdict(string answer) => throw new NotImplementedException();
}

public sealed class SuiteRunner(RunnerOptions options, IJudge judge)
{
    public RunnerOptions Options { get; } = options;

    public IJudge Judge { get; } = judge;

    /// <summary>Runs every case and writes report.md, result.json, and the traces into the output folder.</summary>
    public SuiteResult Run() => throw new NotImplementedException();
}

/// <summary>Finds Git Bash for the scaffold scripts (not the WSL bash in System32).</summary>
public static class BashLocator
{
    public static string Find() => throw new NotImplementedException();
}
