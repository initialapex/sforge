namespace Sforge.SkillEvals.Tests;

/// <summary>Reading claude plugin eval cases (the supported subset).</summary>
public sealed class CaseFileTests : IDisposable
{
    private readonly TempFolder _evals = new();

    public void Dispose() => _evals.Dispose();

    private const string FullCase =
        """
        schema_version: "1.0"
        name: forge-asks-open
        tags: [forge]
        context:
          scaffold_script: scaffold.sh
        execution:
          prompt: "/sforge:forge Add a Multiply method"
          max_turns: 30
          timeout_seconds: 600
          model: sonnet
          allowed_tools: [Bash, Read, Edit, Skill]
          env:
            EVAL_MODE: "1"
          append_system_prompt: "You are evaluated."
        graders:
          - type: tool_used
            name: started
            tool: Bash
            input_match: "sforge(\\.exe)?\"? start"
          - type: llm
            name: asked
            criteria: "Asks the open questions in one batch."
            weight: 2
        """;

    [Fact]
    [Trait("AC", "skill-evals.case-format")]
    public void ACase_LoadsWithItsFieldsAndDefaults()
    {
        _evals.Write("forge-asks-open/case.yaml", FullCase);

        var loaded = CaseLoader.Load(Path.Combine(_evals.Path, "forge-asks-open"));

        Assert.Equal("forge-asks-open", loaded.Name);
        Assert.Equal(["forge"], loaded.Tags);
        Assert.Equal(1, loaded.Runs);
        Assert.Equal(Path.Combine(_evals.Path, "forge-asks-open", "scaffold.sh"), loaded.ScaffoldScript);
        Assert.Equal("/sforge:forge Add a Multiply method", loaded.Prompt);
        Assert.Equal(30, loaded.MaxTurns);
        Assert.Equal(600, loaded.TimeoutSeconds);
        Assert.Equal("sonnet", loaded.Model);
        Assert.Equal(["Bash", "Read", "Edit", "Skill"], loaded.AllowedTools);
        Assert.Equal("1", loaded.Env["EVAL_MODE"]);
        Assert.Equal("You are evaluated.", loaded.AppendSystemPrompt);
        var used = Assert.IsType<ToolUsedGrader>(loaded.Graders[0]);
        Assert.Equal(new ToolRef("Bash", "sforge(\\.exe)?\"? start"), used.Tool);
        Assert.Equal(1, used.Weight);
        var llm = Assert.IsType<LlmGrader>(loaded.Graders[1]);
        Assert.Equal(2, llm.Weight);
        Assert.Equal("last_message", llm.Focus);
    }

    [Fact]
    [Trait("AC", "skill-evals.case-format")]
    public void TheDefaults_ApplyToAMinimalCase()
    {
        _evals.Write("minimal/case.yaml",
            """
            schema_version: "1.0"
            name: minimal
            execution:
              prompt: hello
            graders:
              - type: regex
                name: says-hello
                pattern: hello
            """);

        var loaded = CaseLoader.Load(Path.Combine(_evals.Path, "minimal"));

        Assert.Equal(1, loaded.Runs);
        Assert.Equal(10, loaded.MaxTurns);
        Assert.Equal(300, loaded.TimeoutSeconds);
        Assert.Null(loaded.ScaffoldScript);
        Assert.Empty(loaded.AllowedTools);
        var regex = Assert.IsType<RegexGrader>(Assert.Single(loaded.Graders));
        Assert.Equal("last_message", regex.Target);
        Assert.Equal("contains", regex.Match);
    }

    [Fact]
    [Trait("AC", "skill-evals.case-format")]
    public void ThePrompt_CanComeFromPromptMd()
    {
        _evals.Write("from-file/case.yaml",
            """
            schema_version: "1.0"
            name: from-file
            graders:
              - type: regex
                name: any
                pattern: .
            """);
        _evals.Write("from-file/prompt.md", "Release a new version.\n");

        Assert.Equal("Release a new version.", CaseLoader.Load(Path.Combine(_evals.Path, "from-file")).Prompt);
    }

    [Theory]
    [Trait("AC", "skill-evals.case-format")]
    [InlineData("trace", "trace", null)]
    [InlineData("{ source: file, path: task/.sforge/req.md }", "file", "task/.sforge/req.md")]
    public void AnLlmGrader_ReadsItsFocus(string yaml, string focus, string? path)
    {
        WriteLlmCase(yaml);

        var llm = Assert.IsType<LlmGrader>(Assert.Single(CaseLoader.Load(Path.Combine(_evals.Path, "judged")).Graders));

        Assert.Equal((focus, path), (llm.Focus, llm.FilePath));
    }

    [Theory]
    [Trait("AC", "skill-evals.case-format")]
    [InlineData("mock_calls")]
    [InlineData("{ source: file }")]
    public void AnLlmGrader_WithAnUnknownFocus_IsAnError(string yaml)
    {
        WriteLlmCase(yaml);

        var error = Assert.Throws<CaseFormatException>(() => CaseLoader.Load(Path.Combine(_evals.Path, "judged")));

        Assert.Contains("focus", error.Message);
    }

    private void WriteLlmCase(string focus) => _evals.Write("judged/case.yaml",
        $"schema_version: \"1.0\"\nname: judged\nexecution:\n  prompt: x\ngraders:\n  - type: llm\n    name: a\n    criteria: x\n    focus: {focus}\n");

    [Fact]
    [Trait("AC", "evals.agent-and-cwd")]
    public void ACase_CanRunAsAnAgentInAFolderOfTheWorkspace()
    {
        _evals.Write("role/case.yaml",
            """
            schema_version: "1.0"
            name: role
            execution:
              prompt: "New messages for you"
              agent: sforge:ui-ux
              cwd: repo/.claude/worktrees/task
            graders:
              - type: regex
                name: a
                pattern: x
            """);

        var evalCase = CaseLoader.Load(Path.Combine(_evals.Path, "role"));

        Assert.Equal("sforge:ui-ux", evalCase.Agent);
        Assert.Equal("repo/.claude/worktrees/task", evalCase.WorkingFolder);
    }

    [Theory]
    [Trait("AC", "evals.agent-and-cwd")]
    [InlineData("../x")]
    [InlineData("repo/../../x")]
    [InlineData("C:/x")]
    public void AWorkingFolderOutsideTheWorkspace_IsAnError(string cwd)
    {
        _evals.Write("outside/case.yaml",
            $"schema_version: \"1.0\"\nname: outside\nexecution:\n  prompt: x\n  cwd: \"{cwd}\"\ngraders:\n  - type: regex\n    name: a\n    pattern: x\n");

        var error = Assert.Throws<CaseFormatException>(() => CaseLoader.Load(Path.Combine(_evals.Path, "outside")));

        Assert.Contains("execution.cwd", error.Message);
    }

    [Theory]
    [Trait("AC", "skill-evals.case-format")]
    [InlineData("name: broken\nexecution:\n  prompt: x\ngraders:\n  - type: regex\n    name: a\n    pattern: x\n", "schema_version")]
    [InlineData("schema_version: \"1.0\"\nname: broken\nexecution:\n  prompt: x\ngraders:\n  - type: baseline\n    name: a\n    criteria: x\n", "baseline")]
    [InlineData("schema_version: \"1.0\"\nname: broken\nexecution:\n  prompt: x\n  artifact_publish: true\ngraders:\n  - type: regex\n    name: a\n    pattern: x\n", "artifact_publish")]
    [InlineData("schema_version: \"1.0\"\nname: broken\nexecution:\n  prompt: x\ngraders:\n  - type: regex\n    name: a\n    pattern: x\n    target: mock_calls\n", "mock_calls")]
    public void AnUnsupportedCase_IsAnErrorNamingTheCaseAndTheField(string yaml, string field)
    {
        _evals.Write("broken/case.yaml", yaml);

        var error = Assert.Throws<CaseFormatException>(() => CaseLoader.Load(Path.Combine(_evals.Path, "broken")));

        Assert.Contains("broken", error.Message);
        Assert.Contains(field, error.Message);
    }

    [Fact]
    [Trait("AC", "skill-evals.case-format")]
    public void LoadAll_FindsCaseFoldersAndFiltersByName()
    {
        _evals.Write("forge-asks-open/case.yaml", FullCase);
        _evals.Write("lessons-review/case.yaml", FullCase.Replace("forge-asks-open", "lessons-review"));
        _evals.Write("results/2026/report.md", "not a case");

        Assert.Equal(["forge-asks-open", "lessons-review"], CaseLoader.LoadAll(_evals.Path, null).Select(c => c.Name));
        Assert.Equal(["lessons-review"], CaseLoader.LoadAll(_evals.Path, "lessons-*").Select(c => c.Name));
    }
}
