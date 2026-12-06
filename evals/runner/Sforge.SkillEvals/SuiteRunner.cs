using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Sforge.SkillEvals;

/// <summary>
/// Runs eval cases with headless Claude Code: a new workspace per run, the case's scaffold script in Git Bash,
/// then <c>claude -p --plugin-dir</c>, then the graders. Writes report.md, result.json, and the traces.
/// </summary>
public sealed class SuiteRunner(RunnerOptions options, IJudge judge)
{
    public const string PluginVariable = "SFORGE_EVAL_PLUGIN";
    public const string LessonsVariable = "SFORGE_LESSONS_DIR";

    public RunnerOptions Options { get; } = options;

    public IJudge Judge { get; } = judge;

    /// <summary>Runs every case and writes report.md, result.json, and the traces into the output folder.</summary>
    public SuiteResult Run(Action<string>? progress = null)
    {
        var cases = CaseLoader.LoadAll(Options.EvalsFolder, Options.CaseGlob);
        Directory.CreateDirectory(Path.Combine(Options.OutputFolder, "traces"));
        var started = DateTimeOffset.Now;
        var results = new List<CaseResult>();
        var notStarted = new List<string>();
        var total = 0.0;
        foreach (var evalCase in cases)
        {
            if (Options.MaxCostUsd is { } ceiling && total >= ceiling)
            {
                notStarted.Add(evalCase.Name);
                continue;
            }

            progress?.Invoke($"{evalCase.Name}: running");
            var result = RunCase(evalCase);
            total += result.CostUsd;
            results.Add(result);
            progress?.Invoke($"{evalCase.Name}: score {Number(result.Score)}, {Money(result.CostUsd)}{(result.Error is null ? string.Empty : ", " + result.Error)}");
        }

        var suite = new SuiteResult(results, notStarted, total);
        WriteReport(suite, started);
        return suite;
    }

    private CaseResult RunCase(EvalCase evalCase)
    {
        var scores = new List<double>();
        var cost = 0.0;
        CaseResult? last = null;
        for (var run = 1; run <= evalCase.Runs; run++)
        {
            last = RunOnce(evalCase, evalCase.Runs == 1 ? evalCase.Name : $"{evalCase.Name}-{run}");
            scores.Add(last.Score);
            cost += last.CostUsd;
        }

        return last! with { Score = scores.Average(), CostUsd = cost };
    }

    private CaseResult RunOnce(EvalCase evalCase, string traceName)
    {
        var runFolder = Path.Combine(Options.TempRoot, $"{evalCase.Name}-{Guid.NewGuid().ToString("N")[..8]}");
        var work = Path.Combine(runFolder, "work");
        var lessons = Path.Combine(runFolder, "lessons");
        Directory.CreateDirectory(work);
        var environment = new Dictionary<string, string>
        {
            [PluginVariable] = Options.PluginFolder,
            ["CLAUDE_PLUGIN_ROOT"] = Options.PluginFolder,
            [LessonsVariable] = lessons,
        };

        try
        {
            if (evalCase.ScaffoldScript is not null)
            {
                var scaffold = Processes.Run(Options.BashPath, [evalCase.ScaffoldScript], work, environment, null, TimeSpan.FromMinutes(5));
                if (scaffold.ExitCode != 0)
                {
                    var error = $"scaffold failed (exit {scaffold.ExitCode}): {Tail(scaffold.Error + scaffold.Output)}";
                    return new CaseResult(evalCase.Name, 0, 0, [], string.Empty, error, work);
                }
            }

            var claudeEnvironment = new Dictionary<string, string>(evalCase.Env) { [LessonsVariable] = lessons };
            var claude = Processes.Run(Options.Claude.Program, ClaudeArguments(evalCase), work, claudeEnvironment, evalCase.Prompt,
                TimeSpan.FromSeconds(evalCase.TimeoutSeconds));
            File.WriteAllText(Path.Combine(Options.OutputFolder, "traces", traceName + ".jsonl"), claude.Output);
            var trace = TraceParser.Parse(claude.Output);
            var score = Grading.Score(evalCase.Graders, trace, work, Judge);
            string? problem = claude.TimedOut
                ? $"timed out after {evalCase.TimeoutSeconds} s"
                : trace.IsError || claude.ExitCode != 0
                    ? $"claude exit {claude.ExitCode}{(trace.IsError ? " (error result)" : string.Empty)}: {Tail(claude.Error)}"
                    : null;
            return new CaseResult(evalCase.Name, score.Score, trace.CostUsd + score.JudgeCostUsd, score.Verdicts, trace.LastMessage,
                problem, work);
        }
        finally
        {
            if (!Options.KeepTemp)
            {
                TryDelete(runFolder);
            }
        }
    }

    private List<string> ClaudeArguments(EvalCase evalCase)
    {
        var arguments = new List<string>(Options.Claude.PrefixArguments)
        {
            "-p", "--output-format", "stream-json", "--verbose",
            "--plugin-dir", Options.PluginFolder,
            "--max-turns", evalCase.MaxTurns.ToString(CultureInfo.InvariantCulture),
            "--permission-mode", "acceptEdits",
        };
        if (evalCase.AllowedTools.Count > 0)
        {
            arguments.AddRange(["--allowedTools", string.Join(",", evalCase.AllowedTools)]);
        }

        if (evalCase.Model is not null)
        {
            arguments.AddRange(["--model", evalCase.Model]);
        }

        if (evalCase.AppendSystemPrompt is not null)
        {
            arguments.AddRange(["--append-system-prompt", evalCase.AppendSystemPrompt]);
        }

        return arguments;
    }

    private void WriteReport(SuiteResult suite, DateTimeOffset started)
    {
        var text = new StringBuilder();
        text.Append("# Skill evals\n\n")
            .Append($"Plugin: `{Options.PluginFolder}` · {started:yyyy-MM-dd HH:mm} · total {Money(suite.TotalCostUsd)} · ")
            .Append(suite.ExitCode == 0 ? "all passed" : "not all passed").Append("\n\n")
            .Append("| Case | Score | Cost | Result |\n|------|-------|------|--------|\n");
        foreach (var result in suite.Cases)
        {
            var state = result.Error ?? (result.Score >= 1.0 ? "pass" : "fail");
            text.Append($"| {result.Case} | {Number(result.Score)} | {Money(result.CostUsd)} | {state.ReplaceLineEndings(" ")} |\n");
        }

        foreach (var name in suite.NotStarted)
        {
            text.Append($"| {name} | - | - | not started (the cost ceiling of {Money(Options.MaxCostUsd ?? 0)} was reached) |\n");
        }

        foreach (var result in suite.Cases)
        {
            text.Append($"\n## {result.Case}\n\nScore {Number(result.Score)}, cost {Money(result.CostUsd)}.\n\n");
            foreach (var verdict in result.Verdicts)
            {
                text.Append($"- {(verdict.Passed ? "PASS" : "FAIL")} {verdict.Grader} (weight {Number(verdict.Weight)}): {verdict.Detail}\n");
            }

            text.Append("\nFinal message:\n\n");
            foreach (var line in result.LastMessage.ReplaceLineEndings("\n").Split('\n'))
            {
                text.Append("> ").Append(line).Append('\n');
            }
        }

        File.WriteAllText(Path.Combine(Options.OutputFolder, "report.md"), text.ToString());
        var json = new
        {
            plugin = Options.PluginFolder,
            started,
            totalCostUsd = suite.TotalCostUsd,
            passed = suite.ExitCode == 0,
            cases = suite.Cases,
            notStarted = suite.NotStarted,
        };
        File.WriteAllText(Path.Combine(Options.OutputFolder, "result.json"),
            JsonSerializer.Serialize(json, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }

    private static string Number(double value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Money(double value) => "$" + value.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Tail(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length > 400 ? "..." + trimmed[^400..] : trimmed;
    }

    private static void TryDelete(string folder)
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(folder, recursive: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // A run folder left in the temp folder does no harm.
        }
    }
}
