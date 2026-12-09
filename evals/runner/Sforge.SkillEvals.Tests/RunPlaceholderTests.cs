using System.Text.Json;

namespace Sforge.SkillEvals.Tests;

/// <summary>Values a case knows only at run time: the plugin folder in the prompt, a worktree name in cwd.</summary>
public sealed class RunPlaceholderTests : IDisposable
{
    // Records its working folder and stdin in the run folder (above work/), then prints a trace.
    private const string FakeClaude =
        """
        $record = [ordered]@{
            cwd = (Get-Location).Path
            stdin = [Console]::In.ReadToEnd()
        }
        $record | ConvertTo-Json | Set-Content -Path (Join-Path $env:EVAL_RUN_FOLDER 'claude-call.json') -Encoding UTF8
        '{"type":"result","subtype":"success","is_error":false,"num_turns":1,"total_cost_usd":0.1,"result":"Posted."}'
        """;

    private readonly TempFolder _temp = new();
    private readonly string _plugin;

    public RunPlaceholderTests()
    {
        _plugin = Path.Combine(_temp.Path, "plugin");
        _temp.Write("plugin/.claude-plugin/plugin.json", """{"name":"sforge"}""");
        _temp.Write("fake-claude.ps1", FakeClaude);
    }

    public void Dispose() => _temp.Dispose();

    private sealed class NoJudge : IJudge
    {
        public (string Answer, double CostUsd) Ask(string prompt) => throw new InvalidOperationException("no llm grader here");
    }

    private const string WakeSentence = "New messages for you in thread t: run {plugin}/tools/sforge.exe thread read t --new";

    /// <summary>One case "role" whose scaffold makes <paramref name="folders"/> and that starts in <paramref name="cwd"/>.</summary>
    private CaseResult Run(string cwd, params string[] folders) => RunWith(cwd, WakeSentence, string.Empty, folders);

    /// <summary>As above, with its own prompt and more scaffold lines.</summary>
    private CaseResult RunWith(string cwd, string prompt, string scaffold, params string[] folders)
    {
        var runs = Path.Combine(_temp.Path, "runs");
        _temp.Write("plugin/evals/role/scaffold.sh",
            "#!/bin/sh\n" + string.Join("\n", folders.Select(f => $"mkdir -p {f}")) + "\n" + scaffold);
        _temp.Write("plugin/evals/role/case.yaml",
            $$"""
            schema_version: "1.0"
            name: role
            context:
              scaffold_script: scaffold.sh
            execution:
              prompt: "{{prompt}}"
              agent: sforge:ui-ux
              cwd: "{{cwd}}"
              env:
                EVAL_RUN_FOLDER: "{{runs.Replace('\\', '/')}}"
            graders:
              - type: regex
                name: posted
                target: trace
                pattern: "Posted"
            """);
        Directory.CreateDirectory(runs);
        var runner = new SuiteRunner(
            new RunnerOptions(_plugin, Path.Combine(_plugin, "evals"), Path.Combine(_temp.Path, "results"),
                new CommandLine("powershell.exe", ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(_temp.Path, "fake-claude.ps1")]),
                BashLocator.Find(), null, null, KeepTemp: true, runs),
            new NoJudge());
        return runner.Run().Cases.Single();
    }

    private string CallFile => Path.Combine(_temp.Path, "runs", "claude-call.json");

    [Fact]
    [Trait("AC", "evals.prompt-plugin-and-cwd-pattern")]
    public void TheCwdPattern_AndThePluginPlaceholder_AreResolvedAtRunTime()
    {
        var result = Run("repo/*-task", "repo/20261209-task", "repo/other");

        Assert.Null(result.Error);
        var call = JsonDocument.Parse(File.ReadAllText(CallFile)).RootElement;
        Assert.Equal(Path.GetFullPath(Path.Combine(result.WorkFolder, "repo", "20261209-task")),
            Path.GetFullPath(call.GetProperty("cwd").GetString()!));
        var prompt = call.GetProperty("stdin").GetString()!;
        Assert.Contains($"run {_plugin.Replace('\\', '/')}/tools/sforge.exe thread read t --new", prompt);
        Assert.DoesNotContain("{plugin}", prompt);
    }

    [Fact]
    [Trait("AC", "evals.prompt-plugin-and-cwd-pattern")]
    public void ACwdPattern_ThatMatchesNoFolder_FailsTheCaseWithoutClaude()
    {
        var result = Run("repo/*-task", "repo/other");

        Assert.Contains("execution.cwd", result.Error);
        Assert.False(File.Exists(CallFile));
        Assert.Equal(0, result.Score);
    }

    [Fact]
    [Trait("AC", "evals.prompt-plugin-and-cwd-pattern")]
    public void ACwdPattern_ThatMatchesSeveralFolders_FailsTheCaseNamingThem()
    {
        var result = Run("repo/*-task", "repo/a-task", "repo/b-task");

        Assert.Contains("execution.cwd", result.Error);
        Assert.Contains("a-task", result.Error);
        Assert.Contains("b-task", result.Error);
        Assert.False(File.Exists(CallFile));
        Assert.Equal(0, result.Score);
    }

    [Fact]
    [Trait("AC", "evals.prompt-plugin-and-cwd-pattern")]
    public void AFilePlaceholder_TakesWhatTheScaffoldWrote()
    {
        var result = RunWith("repo", "New messages for you in thread {file:thread.txt}: run it", "printf '20261209-1345-layout\\n' > thread.txt\n", "repo");

        Assert.Null(result.Error);
        var prompt = JsonDocument.Parse(File.ReadAllText(CallFile)).RootElement.GetProperty("stdin").GetString()!;
        Assert.Contains("New messages for you in thread 20261209-1345-layout: run it", prompt);
    }

    [Fact]
    [Trait("AC", "evals.prompt-plugin-and-cwd-pattern")]
    public void AFilePlaceholder_WithoutTheFile_FailsTheCaseWithoutClaude()
    {
        var result = RunWith("repo", "thread {file:thread.txt}", string.Empty, "repo");

        Assert.Contains("{file:thread.txt}", result.Error);
        Assert.False(File.Exists(CallFile));
    }
}
