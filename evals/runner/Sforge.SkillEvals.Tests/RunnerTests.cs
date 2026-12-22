using System.Text.Json;

namespace Sforge.SkillEvals.Tests;

/// <summary>Running cases with a fake claude that records how it was called.</summary>
public sealed class RunnerTests : IDisposable
{
    // Records its arguments, environment, working folder, and stdin next to the work folder, then prints a trace.
    private const string FakeClaude =
        """
        $record = [ordered]@{
            args = $args
            cwd = (Get-Location).Path
            lessons = $env:SFORGE_LESSONS_DIR
            caseEnv = $env:EVAL_MODE
            stdin = [Console]::In.ReadToEnd()
        }
        $record | ConvertTo-Json -Depth 3 | Set-Content -Path (Join-Path (Split-Path -Parent (Get-Location).Path) 'claude-call.json') -Encoding UTF8
        '{"type":"assistant","message":{"content":[{"type":"tool_use","id":"t1","name":"Bash","input":{"command":"sforge start"}}]}}'
        '{"type":"result","subtype":"success","is_error":false,"num_turns":2,"total_cost_usd":0.6,"result":"Asked two open questions."}'
        """;

    private const string Scaffold =
        """
        #!/bin/sh
        { echo "pwd=$(pwd)"; echo "plugin=$SFORGE_EVAL_PLUGIN"; } > scaffold.txt
        """;

    private readonly TempFolder _temp = new();
    private readonly string _plugin;
    private readonly string _evals;
    private readonly string _output;

    public RunnerTests()
    {
        _plugin = Path.Combine(_temp.Path, "plugin");
        _evals = Path.Combine(_plugin, "evals");
        _output = Path.Combine(_temp.Path, "results");
        _temp.Write("plugin/.claude-plugin/plugin.json", """{"name":"sforge"}""");
        _temp.Write("fake-claude.ps1", FakeClaude);
        foreach (var name in new[] { "alpha", "beta" })
        {
            _temp.Write($"plugin/evals/{name}/scaffold.sh", Scaffold);
            _temp.Write($"plugin/evals/{name}/case.yaml",
                $$"""
                schema_version: "1.0"
                name: {{name}}
                context:
                  scaffold_script: scaffold.sh
                execution:
                  prompt: "/sforge:forge Add a Multiply method"
                  max_turns: 25
                  model: sonnet
                  allowed_tools: [Bash, Read]
                  env:
                    EVAL_MODE: "{{name}}"
                graders:
                  - type: tool_used
                    name: started
                    tool: Bash
                    input_match: "sforge start"
                  - type: file_exists
                    name: scaffolded
                    path: scaffold.txt
                """);
        }
    }

    public void Dispose() => _temp.Dispose();

    private sealed class NoJudge : IJudge
    {
        public (string Answer, double CostUsd) Ask(string prompt) => throw new InvalidOperationException("no llm grader here");
    }

    private SuiteRunner Runner(double? maxCost = null) => new(
        new RunnerOptions(_plugin, _evals, _output,
            new CommandLine("powershell.exe", ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(_temp.Path, "fake-claude.ps1")]),
            BashLocator.Find(), maxCost, null, KeepTemp: true, Path.Combine(_temp.Path, "runs")),
        new NoJudge());

    private static JsonElement Call(CaseResult result) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(result.WorkFolder)!, "claude-call.json"))).RootElement;

    [Fact]
    [Trait("AC", "skill-evals.run-isolation")]
    public void EachCase_RunsInItsOwnScaffoldedWorkspace()
    {
        var suite = Runner().Run();

        Assert.Equal(["alpha", "beta"], suite.Cases.Select(c => c.Case));
        Assert.NotEqual(suite.Cases[0].WorkFolder, suite.Cases[1].WorkFolder);
        foreach (var result in suite.Cases)
        {
            Assert.Equal(1.0, result.Score);
            var scaffold = File.ReadAllText(Path.Combine(result.WorkFolder, "scaffold.txt"));
            Assert.Contains("plugin=" + _plugin, scaffold.Replace('/', '\\'));
            Assert.Equal(Path.GetFullPath(result.WorkFolder), Path.GetFullPath(Call(result).GetProperty("cwd").GetString()!));
        }
    }

    [Fact]
    [Trait("AC", "evals.agent-and-cwd")]
    public void ARoleCase_RunsClaudeAsItsAgentInItsFolder()
    {
        _temp.Write("plugin/evals/gamma/scaffold.sh", "#!/bin/sh\nmkdir -p repo/sub\n");
        _temp.Write("plugin/evals/gamma/case.yaml",
            """
            schema_version: "1.0"
            name: gamma
            context:
              scaffold_script: scaffold.sh
            execution:
              prompt: "New messages for you"
              agent: sforge:ui-ux
              cwd: repo/sub
            graders:
              - type: file_exists
                name: folder
                path: repo/sub
            """);

        var result = Runner().Run().Cases.Single(c => c.Case == "gamma");

        // The fake claude writes its record next to its working folder: in repo/.
        var call = JsonDocument.Parse(File.ReadAllText(Path.Combine(result.WorkFolder, "repo", "claude-call.json"))).RootElement;
        var args = call.GetProperty("args").EnumerateArray().Select(a => a.GetString()!).ToList();
        Assert.Equal("sforge:ui-ux", args[args.IndexOf("--agent") + 1]);
        Assert.Equal(Path.GetFullPath(Path.Combine(result.WorkFolder, "repo", "sub")), Path.GetFullPath(call.GetProperty("cwd").GetString()!));
        Assert.Equal(1.0, result.Score);
    }

    [Fact]
    [Trait("AC", "evals.permission-tool")]
    public void ACaseWithAnswers_RunsClaudeWithThePermissionTool()
    {
        _temp.Write("plugin/evals/delta/case.yaml",
            """
            schema_version: "1.0"
            name: delta
            execution:
              prompt: "/sforge:forge continue"
              answers:
                - question: "pull/7"
                  option: 2
              deny:
                - "push .*--delete"
            graders:
              - type: tool_used
                name: started
                tool: Bash
            """);

        var suite = Runner().Run();
        var args = Call(suite.Cases.Single(c => c.Case == "delta")).GetProperty("args").EnumerateArray().Select(a => a.GetString()!).ToList();

        Assert.Equal(PermissionTool.ToolName, args[args.IndexOf("--permission-prompt-tool") + 1]);
        var config = JsonDocument.Parse(File.ReadAllText(args[args.IndexOf("--mcp-config") + 1])).RootElement;
        var server = config.GetProperty("mcpServers").GetProperty(PermissionTool.ServerName);
        var serverArgs = server.GetProperty("args").EnumerateArray().Select(a => a.GetString()!).ToList();
        Assert.True(File.Exists(server.GetProperty("command").GetString()));
        Assert.Contains(PermissionTool.Command, serverArgs);
        // A case without answers or deny runs as before.
        var plain = Call(suite.Cases.Single(c => c.Case == "alpha")).GetProperty("args").EnumerateArray().Select(a => a.GetString()!).ToList();
        Assert.DoesNotContain("--permission-prompt-tool", plain);
        Assert.DoesNotContain("--mcp-config", plain);
    }

    [Fact]
    [Trait("AC", "evals.app-tool")]
    public void ACaseWithAppTool_RunsClaudeWithTheStartTaskStandIn()
    {
        _temp.Write("plugin/evals/gamma/case.yaml",
            """
            schema_version: "1.0"
            name: gamma
            execution:
              prompt: "/sforge:forge change both repositories"
              app_tool: refused
            graders:
              - type: tool_used
                name: started
                tool: Bash
            """);

        var suite = Runner().Run();
        var args = Call(suite.Cases.Single(c => c.Case == "gamma")).GetProperty("args").EnumerateArray().Select(a => a.GetString()!).ToList();

        var config = JsonDocument.Parse(File.ReadAllText(args[args.IndexOf("--mcp-config") + 1])).RootElement;
        var server = config.GetProperty("mcpServers").GetProperty(AppTool.ServerName);
        var serverArgs = server.GetProperty("args").EnumerateArray().Select(a => a.GetString()!).ToList();
        Assert.Contains(AppTool.Command, serverArgs);
        Assert.Equal("refused", serverArgs[serverArgs.IndexOf("--reply") + 1]);
        // Without answers or deny there is no permission tool.
        Assert.False(config.GetProperty("mcpServers").TryGetProperty(PermissionTool.ServerName, out _));
        Assert.DoesNotContain("--permission-prompt-tool", args);
    }

    [Fact]
    [Trait("AC", "skill-evals.no-user-plugins")]
    public void Claude_LoadsNoUserSettings()
    {
        var args = Call(Runner().Run().Cases[0]).GetProperty("args").EnumerateArray().Select(a => a.GetString()!).ToList();

        // User settings enable the developer's installed plugins; project and local settings stay.
        Assert.Equal("project,local", args[args.IndexOf("--setting-sources") + 1]);
    }

    [Fact]
    [Trait("AC", "skill-evals.run-isolation")]
    public void Claude_GetsThePluginTheLimitsTheToolsAndAnIsolatedLessonsStore()
    {
        var result = Runner().Run().Cases[0];
        var call = Call(result);
        var args = call.GetProperty("args").EnumerateArray().Select(a => a.GetString()!).ToList();

        Assert.Contains("-p", args);
        Assert.Equal(_plugin, args[args.IndexOf("--plugin-dir") + 1]);
        Assert.Equal("25", args[args.IndexOf("--max-turns") + 1]);
        Assert.Equal("sonnet", args[args.IndexOf("--model") + 1]);
        Assert.Equal("stream-json", args[args.IndexOf("--output-format") + 1]);
        Assert.Contains("Bash", args[args.IndexOf("--allowedTools") + 1]);
        Assert.Contains("Read", args[args.IndexOf("--allowedTools") + 1]);
        Assert.Equal("alpha", call.GetProperty("caseEnv").GetString());
        Assert.Contains("/sforge:forge Add a Multiply method", call.GetProperty("stdin").GetString());
        var lessons = Path.GetFullPath(call.GetProperty("lessons").GetString()!);
        Assert.StartsWith(Path.GetFullPath(Path.GetDirectoryName(result.WorkFolder)!), lessons);
    }

    [Fact]
    [Trait("AC", "skill-evals.run-isolation")]
    public void TheCostCeiling_StopsLaterCases()
    {
        var suite = Runner(maxCost: 0.5).Run();

        Assert.Equal(["alpha"], suite.Cases.Select(c => c.Case));
        Assert.Equal(["beta"], suite.NotStarted);
        Assert.Equal(0.6, suite.TotalCostUsd, 3);
        Assert.Equal(1, suite.ExitCode);
        Assert.Contains("not started", File.ReadAllText(Path.Combine(_output, "report.md")));
    }

    [Fact]
    [Trait("AC", "skill-evals.run-isolation")]
    public void TheReport_ListsScoresCostsVerdictsAndAnswers()
    {
        _temp.Write("plugin/evals/beta/case.yaml",
            File.ReadAllText(Path.Combine(_evals, "beta", "case.yaml")).Replace("path: scaffold.txt", "path: missing.txt"));

        var suite = Runner().Run();

        Assert.Equal(1, suite.ExitCode);
        Assert.Equal(0.5, suite.Cases[1].Score);
        var report = File.ReadAllText(Path.Combine(_output, "report.md"));
        Assert.Contains("alpha", report);
        Assert.Contains("1.00", report);
        Assert.Contains("0.50", report);
        Assert.Contains("scaffolded", report);
        Assert.Contains("Asked two open questions.", report);
        Assert.Contains("$1.20", report);
        var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(_output, "result.json"))).RootElement;
        Assert.Equal(2, json.GetProperty("cases").GetArrayLength());
        Assert.True(File.Exists(Path.Combine(_output, "traces", "alpha.jsonl")));
    }
}
