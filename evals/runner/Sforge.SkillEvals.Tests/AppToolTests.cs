using System.Text.Json.Nodes;

namespace Sforge.SkillEvals.Tests;

/// <summary>The sforge-app open_task stand-in that dispatch cases run with (evals.app-tool).</summary>
public sealed class AppToolTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private static JsonObject Arguments(string? repository, string? request)
    {
        var arguments = new JsonObject { ["request"] = request };
        if (repository is not null)
        {
            arguments["repository"] = repository;
        }

        return arguments;
    }

    [Fact]
    [Trait("AC", "evals.app-tool")]
    public void Opened_AnswersWithTheSessionAndTheRepository()
    {
        var answer = AppTool.Decide("opened", Arguments("sforge-cli", "Add a dispatch command"), 2);

        Assert.True(answer["opened"]!.GetValue<bool>());
        Assert.Equal("sforge-cli", answer["repository"]!.GetValue<string>());
        Assert.Equal("eval-2", answer["session"]!.GetValue<string>());
    }

    [Fact]
    [Trait("AC", "evals.app-tool")]
    public void Opened_WithoutARepository_OpensInTheCallersOwn()
    {
        var answer = AppTool.Decide("opened", Arguments(null, "Add a dispatch command"), 1);

        Assert.True(answer["opened"]!.GetValue<bool>());
        Assert.False(string.IsNullOrWhiteSpace(answer["repository"]!.GetValue<string>()));
    }

    [Fact]
    [Trait("AC", "evals.app-tool")]
    public void Refused_AnswersWithAnError()
    {
        var answer = AppTool.Decide("refused", Arguments("sforge-cli", "Add a dispatch command"), 1);

        Assert.False(answer["opened"]!.GetValue<bool>());
        Assert.False(string.IsNullOrWhiteSpace(answer["error"]!.GetValue<string>()));
    }

    [Theory]
    [Trait("AC", "evals.app-tool")]
    [InlineData(null)]
    [InlineData("")]
    public void ACallWithoutARequest_IsRefused(string? request)
    {
        var answer = AppTool.Decide("opened", Arguments("sforge-cli", request), 1);

        Assert.False(answer["opened"]!.GetValue<bool>());
        Assert.False(string.IsNullOrWhiteSpace(answer["error"]!.GetValue<string>()));
    }

    [Fact]
    [Trait("AC", "evals.app-tool")]
    public void Serve_ListsOpenTaskAndLogsEachCall()
    {
        var log = Path.Combine(_temp.Path, "open-task.jsonl");
        var requests = string.Join("\n",
            """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18"}}""",
            """{"jsonrpc":"2.0","method":"notifications/initialized"}""",
            """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""",
            """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"open_task","arguments":{"repository":"sforge-app","request":"修正派生 task"}}}""");
        var output = new StringWriter();

        AppTool.Serve(new StringReader(requests), output, "opened", log);

        var replies = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonNode.Parse(l)!).ToList();
        Assert.Equal(3, replies.Count);
        Assert.Equal("sforge_app", replies[0]["result"]!["serverInfo"]!["name"]!.GetValue<string>());
        var tool = Assert.Single(replies[1]["result"]!["tools"]!.AsArray())!;
        Assert.Equal("open_task", tool["name"]!.GetValue<string>());
        Assert.Equal(["request"], tool["inputSchema"]!["required"]!.AsArray().Select(r => r!.GetValue<string>()));
        Assert.NotNull(tool["inputSchema"]!["properties"]!["repository"]);
        var text = replies[2]["result"]!["content"]![0]!["text"]!.GetValue<string>();
        Assert.True(JsonNode.Parse(text)!["opened"]!.GetValue<bool>());
        var logged = JsonNode.Parse(File.ReadAllLines(log).Single())!;
        Assert.Equal("修正派生 task", logged["request"]!.GetValue<string>());
    }
}
