using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sforge.SkillEvals;

/// <summary>
/// Runs eval cases with headless Claude Code: a new workspace per run, the case's scaffold script in Git Bash,
/// then <c>claude -p --plugin-dir</c>, then the graders. Writes report.md, result.json, and the traces.
/// </summary>
public sealed partial class SuiteRunner(RunnerOptions options, IJudge judge)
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

    /// <summary>
    /// Grades the traces and kept work folders of an earlier run again (after a grader changed), without running
    /// the agent: only the llm graders cost money. Runs made without --keep-temp have no work folder to read.
    /// </summary>
    public SuiteResult Regrade(string earlierOutput, Action<string>? progress = null)
    {
        var earlier = JsonDocument.Parse(File.ReadAllText(Path.Combine(earlierOutput, "result.json"))).RootElement;
        var cases = CaseLoader.LoadAll(Options.EvalsFolder, Options.CaseGlob).ToDictionary(c => c.Name);
        Directory.CreateDirectory(Path.Combine(Options.OutputFolder, "traces"));
        var results = new List<CaseResult>();
        var total = 0.0;
        foreach (var previous in earlier.GetProperty("cases").EnumerateArray())
        {
            var name = previous.GetProperty("case").GetString()!;
            var tracePath = Path.Combine(earlierOutput, "traces", name + ".jsonl");
            if (!cases.TryGetValue(name, out var evalCase) || !File.Exists(tracePath))
            {
                continue;
            }

            var work = previous.GetProperty("workFolder").GetString()!;
            var output = File.ReadAllText(tracePath);
            File.WriteAllText(Path.Combine(Options.OutputFolder, "traces", name + ".jsonl"), output);
            var trace = TraceParser.Parse(output);
            var score = Grading.Score(evalCase.Graders, trace, work, Judge);
            var error = previous.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;
            var result = new CaseResult(name, score.Score, trace.CostUsd + score.JudgeCostUsd, score.Verdicts, trace.LastMessage, error, work);
            // The agent run was paid for earlier; this pass costs only the judge.
            total += score.JudgeCostUsd;
            results.Add(result);
            progress?.Invoke($"{name}: score {Number(result.Score)} (regraded)");
        }

        var suite = new SuiteResult(results, [], total);
        WriteReport(suite, DateTimeOffset.Now);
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
            var (start, cwdProblem) = StartFolder(work, evalCase.WorkingFolder);
            if (start is null)
            {
                return new CaseResult(evalCase.Name, 0, 0, [], string.Empty, cwdProblem, work);
            }

            var (prompt, promptProblem) = Prompt(evalCase.Prompt, work);
            if (prompt is null)
            {
                return new CaseResult(evalCase.Name, 0, 0, [], string.Empty, promptProblem, work);
            }

            var permissionLog = Path.Combine(runFolder, "permissions.jsonl");
            var appLog = Path.Combine(runFolder, "start-task.jsonl");
            var mcpConfig = WriteMcpConfig(evalCase, runFolder, permissionLog, appLog);
            var claude = Processes.Run(Options.Claude.Program, ClaudeArguments(evalCase, mcpConfig), start, claudeEnvironment, prompt,
                TimeSpan.FromSeconds(evalCase.TimeoutSeconds));
            File.WriteAllText(Path.Combine(Options.OutputFolder, "traces", traceName + ".jsonl"), claude.Output);
            if (File.Exists(permissionLog))
            {
                File.Copy(permissionLog, Path.Combine(Options.OutputFolder, "traces", traceName + ".permissions.jsonl"), overwrite: true);
            }

            if (File.Exists(appLog))
            {
                File.Copy(appLog, Path.Combine(Options.OutputFolder, "traces", traceName + ".start-task.jsonl"), overwrite: true);
            }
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

    /// <summary>
    /// The prompt with its run-time values: <c>{plugin}</c> is the plugin folder with forward slashes (as meet run
    /// writes the sforge path), <c>{file:&lt;path&gt;}</c> the trimmed content of a file the scaffold wrote under
    /// the work folder (a thread id carries the date and time).
    /// </summary>
    private (string? Prompt, string? Problem) Prompt(string prompt, string work)
    {
        string? missing = null;
        var resolved = FilePlaceholder().Replace(prompt, m =>
        {
            var path = Path.GetFullPath(Path.Combine(work, m.Groups[1].Value));
            if (File.Exists(path))
            {
                return File.ReadAllText(path).Trim();
            }

            missing ??= m.Value;
            return m.Value;
        });
        return missing is not null
            ? (null, $"the prompt's {missing} names no file that the scaffold wrote")
            : (resolved.Replace("{plugin}", Options.PluginFolder.Replace('\\', '/'), StringComparison.Ordinal), null);
    }

    [GeneratedRegex(@"\{file:([^}]+)\}")]
    private static partial Regex FilePlaceholder();

    /// <summary>
    /// The folder claude starts in: the work folder, or execution.cwd under it. A segment of cwd may hold one
    /// <c>*</c> (a task worktree's name carries the date); after the scaffold it must match exactly one folder.
    /// </summary>
    internal static (string? Folder, string? Problem) StartFolder(string work, string? cwd)
    {
        if (cwd is null)
        {
            return (work, null);
        }

        var folders = new List<string> { work };
        foreach (var segment in cwd.Split(['/', '\\'],StringSplitOptions.RemoveEmptyEntries))
        {
            folders = segment.Contains('*', StringComparison.Ordinal)
                ? folders.SelectMany(f => Directory.Exists(f) ? Directory.GetDirectories(f, segment) : []).ToList()
                : folders.Select(f => Path.Combine(f, segment)).ToList();
        }

        folders = folders.Where(Directory.Exists).Select(Path.GetFullPath).ToList();
        return folders.Count == 1
            ? (folders[0], null)
            : (null, folders.Count == 0
                ? $"execution.cwd {cwd} matches no folder after the scaffold"
                : $"execution.cwd {cwd} matches {folders.Count} folders: " + string.Join(", ", folders.Select(f => Path.GetRelativePath(work, f))));
    }

    /// <summary>
    /// Writes an MCP config that starts this runner as the case's servers: the permission tool (with its settings) for
    /// execution.answers or deny, the sforge-app stand-in for execution.app_tool. Both go in the run folder (outside the
    /// work folder, so the agent does not see them). Returns the config's path; null when the case needs no server.
    /// </summary>
    private static string? WriteMcpConfig(EvalCase evalCase, string runFolder, string permissionLog, string appLog)
    {
        var servers = new Dictionary<string, object>();
        if (evalCase.Permissions is { } permissions)
        {
            var settingsPath = Path.Combine(runFolder, "permission-settings.json");
            File.WriteAllText(settingsPath, JsonSerializer.Serialize(permissions));
            servers[PermissionTool.ServerName] = Server([PermissionTool.Command, "--settings", settingsPath, "--log", permissionLog]);
        }

        if (evalCase.AppTool is { } reply)
        {
            servers[AppTool.ServerName] = Server([AppTool.Command, "--reply", reply, "--log", appLog]);
        }

        if (servers.Count == 0)
        {
            return null;
        }

        var configPath = Path.Combine(runFolder, "mcp-config.json");
        File.WriteAllText(configPath, JsonSerializer.Serialize(new { mcpServers = servers }));
        return configPath;

        static object Server(IEnumerable<string> runnerArguments)
        {
            var program = Environment.ProcessPath!;
            var arguments = new List<string>();
            // Under "dotnet test" or "dotnet <dll>" the process is the dotnet host; it needs the runner's assembly.
            if (Path.GetFileNameWithoutExtension(program).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            {
                arguments.Add(typeof(PermissionTool).Assembly.Location);
            }

            arguments.AddRange(runnerArguments);
            return new { command = program, args = arguments };
        }
    }

    private List<string> ClaudeArguments(EvalCase evalCase, string? mcpConfig)
    {
        var arguments = new List<string>(Options.Claude.PrefixArguments)
        {
            "-p", "--output-format", "stream-json", "--verbose",
            "--plugin-dir", Options.PluginFolder,
            "--max-turns", evalCase.MaxTurns.ToString(CultureInfo.InvariantCulture),
            "--permission-mode", "acceptEdits",
            // Leave out the user's settings: they enable the developer's installed plugins, whose skills would
            // compete with the plugin under test.
            "--setting-sources", "project,local",
        };
        if (evalCase.AllowedTools.Count > 0)
        {
            arguments.AddRange(["--allowedTools", string.Join(",", evalCase.AllowedTools)]);
        }

        if (evalCase.Model is not null)
        {
            arguments.AddRange(["--model", evalCase.Model]);
        }

        if (evalCase.Agent is not null)
        {
            arguments.AddRange(["--agent", evalCase.Agent]);
        }

        if (evalCase.AppendSystemPrompt is not null)
        {
            arguments.AddRange(["--append-system-prompt", evalCase.AppendSystemPrompt]);
        }

        if (mcpConfig is not null)
        {
            arguments.AddRange(["--mcp-config", mcpConfig]);
        }

        if (evalCase.Permissions is not null)
        {
            arguments.AddRange(["--permission-prompt-tool", PermissionTool.ToolName]);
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
