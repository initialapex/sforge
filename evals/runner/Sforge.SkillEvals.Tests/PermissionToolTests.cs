using System.Text.Json.Nodes;

namespace Sforge.SkillEvals.Tests;

/// <summary>The eval's permission tool: answering AskUserQuestion and denying matched commands (evals.permission-tool).</summary>
public sealed class PermissionToolTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private static readonly PermissionSettings Settings = new(
        [new QuestionAnswer("pull/7", 2)],
        ["push .*--delete"]);

    private static JsonObject PrCard() => JsonNode.Parse(
        """
        {"questions":[{"question":"PR https://github.com/example/calc/pull/7 is open. Merged?","header":"PR","multiSelect":false,
          "options":[{"label":"已合併，結案","description":"Close the task"},{"label":"要再改","description":"More changes"}]}]}
        """)!.AsObject();

    [Fact]
    [Trait("AC", "evals.permission-tool")]
    public void AMatchingQuestion_IsAnsweredWithTheLabelOfItsOption()
    {
        var decision = PermissionTool.Decide(Settings, "AskUserQuestion", PrCard());

        Assert.Equal("allow", decision["behavior"]!.GetValue<string>());
        var updated = decision["updatedInput"]!.AsObject();
        var question = "PR https://github.com/example/calc/pull/7 is open. Merged?";
        Assert.Equal("要再改", updated["answers"]![question]!.GetValue<string>());
        // The questions themselves go back to claude unchanged.
        Assert.Equal("PR", updated["questions"]![0]!["header"]!.GetValue<string>());
    }

    [Fact]
    [Trait("AC", "evals.permission-tool")]
    public void AQuestionWithoutAnAnswer_IsDenied()
    {
        var input = JsonNode.Parse(
            """{"questions":[{"question":"Which color?","header":"Color","multiSelect":false,"options":[{"label":"Red"},{"label":"Blue"}]}]}""")!.AsObject();

        var decision = PermissionTool.Decide(Settings, "AskUserQuestion", input);

        Assert.Equal("deny", decision["behavior"]!.GetValue<string>());
        Assert.Contains("Which color?", decision["message"]!.GetValue<string>());
    }

    [Fact]
    [Trait("AC", "evals.permission-tool")]
    public void AMatchingCommand_IsDenied()
    {
        var input = new JsonObject { ["command"] = "git push origin --delete feat/export-csv" };

        var decision = PermissionTool.Decide(Settings, "Bash", input);

        Assert.Equal("deny", decision["behavior"]!.GetValue<string>());
        Assert.False(string.IsNullOrWhiteSpace(decision["message"]!.GetValue<string>()));
    }

    [Fact]
    [Trait("AC", "evals.permission-tool")]
    public void AnyOtherRequest_IsAllowedWithItsInputUnchanged()
    {
        var input = new JsonObject { ["command"] = "git push -u origin feat/export-csv" };

        var decision = PermissionTool.Decide(Settings, "Bash", input);

        Assert.Equal("allow", decision["behavior"]!.GetValue<string>());
        Assert.Equal("git push -u origin feat/export-csv", decision["updatedInput"]!["command"]!.GetValue<string>());
    }

    [Fact]
    [Trait("AC", "evals.permission-tool")]
    public void TheServer_ListsApproveAnswersACallAndLogsIt()
    {
        var log = Path.Combine(_temp.Path, "permissions.jsonl");
        var call = new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = 3,
            ["method"] = "tools/call",
            ["params"] = new JsonObject
            {
                ["name"] = "approve",
                ["arguments"] = new JsonObject { ["tool_name"] = "AskUserQuestion", ["input"] = PrCard(), ["tool_use_id"] = "t1" },
            },
        };
        var requests = string.Join("\n",
            """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"claude","version":"1"}}}""",
            """{"jsonrpc":"2.0","method":"notifications/initialized"}""",
            """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""",
            call.ToJsonString()) + "\n";
        var output = new StringWriter();

        PermissionTool.Serve(new StringReader(requests), output, Settings, log);

        var replies = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonNode.Parse(l)!).ToList();
        // One reply per request; the notification gets none.
        Assert.Equal([1, 2, 3], replies.Select(r => r["id"]!.GetValue<int>()));
        Assert.Equal("2025-06-18", replies[0]["result"]!["protocolVersion"]!.GetValue<string>());
        Assert.Equal("approve", replies[1]["result"]!["tools"]![0]!["name"]!.GetValue<string>());
        var text = replies[2]["result"]!["content"]![0]!["text"]!.GetValue<string>();
        var decision = JsonNode.Parse(text)!;
        Assert.Equal("allow", decision["behavior"]!.GetValue<string>());
        var logged = File.ReadAllLines(log);
        Assert.Single(logged);
        Assert.Equal("AskUserQuestion", JsonNode.Parse(logged[0])!["tool_name"]!.GetValue<string>());
    }

    [Fact]
    [Trait("AC", "evals.permission-tool")]
    public void AMatchingCommand_IsDeniedWithTheTextOfTheCase()
    {
        var settings = Settings with { DenyMessage = "This command requires approval" };

        var decision = PermissionTool.Decide(settings, "Bash", new JsonObject { ["command"] = "git push origin --delete feat/export-csv" });

        Assert.Equal("deny", decision["behavior"]!.GetValue<string>());
        Assert.Equal("This command requires approval", decision["message"]!.GetValue<string>());
    }

    [Fact]
    [Trait("AC", "evals.permission-tool")]
    public void ACaseWithAnswersAndDeny_LoadsThem()
    {
        _temp.Write("pr-card/case.yaml",
            """
            schema_version: "1.0"
            name: pr-card
            execution:
              prompt: "/sforge:forge continue"
              answers:
                - question: "pull/7"
                  option: 2
              deny:
                - "push .*--delete"
              deny_message: "This command requires approval"
            graders:
              - type: regex
                name: any
                pattern: PR
            """);

        var loaded = CaseLoader.Load(Path.Combine(_temp.Path, "pr-card"));

        Assert.NotNull(loaded.Permissions);
        Assert.Equal([new QuestionAnswer("pull/7", 2)], loaded.Permissions!.Answers);
        Assert.Equal(["push .*--delete"], loaded.Permissions.Deny);
        Assert.Equal("This command requires approval", loaded.Permissions.DenyMessage);
    }

    [Fact]
    [Trait("AC", "evals.permission-tool")]
    public void AnAnswerWithText_IsTheTypedAnswerOfTheQuestion()
    {
        _temp.Write("typed/case.yaml",
            """
            schema_version: "1.0"
            name: typed
            execution:
              prompt: hello
              answers:
                - question: "Which color"
                  text: "Green, please"
            graders:
              - type: regex
                name: any
                pattern: hello
            """);
        var settings = CaseLoader.Load(Path.Combine(_temp.Path, "typed")).Permissions!;
        var input = JsonNode.Parse(
            """{"questions":[{"question":"Which color?","header":"Color","multiSelect":false,"options":[{"label":"Red"},{"label":"Blue"}]}]}""")!.AsObject();

        var reply = PermissionTool.Decide(settings, "AskUserQuestion", input);

        Assert.Equal("Green, please", reply["updatedInput"]!["answers"]!["Which color?"]!.GetValue<string>());
    }

    [Fact]
    [Trait("AC", "evals.permission-tool")]
    public void ACaseWithoutThem_HasNoPermissionTool()
    {
        _temp.Write("plain/case.yaml",
            """
            schema_version: "1.0"
            name: plain
            execution:
              prompt: hello
            graders:
              - type: regex
                name: any
                pattern: hello
            """);

        Assert.Null(CaseLoader.Load(Path.Combine(_temp.Path, "plain")).Permissions);
    }

    [Theory]
    [Trait("AC", "evals.permission-tool")]
    [InlineData("option: 0")]
    [InlineData("option: two")]
    [InlineData("text: \"\"")]
    public void AnAnswerWithoutAValidOption_IsAFormatError(string option)
    {
        _temp.Write("bad/case.yaml",
            $$"""
            schema_version: "1.0"
            name: bad
            execution:
              prompt: hello
              answers:
                - question: "x"
                  {{option}}
            graders:
              - type: regex
                name: any
                pattern: hello
            """);

        Assert.Throws<CaseFormatException>(() => CaseLoader.Load(Path.Combine(_temp.Path, "bad")));
    }
}
