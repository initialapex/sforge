using System.Text.Json.Nodes;

namespace Sforge.SkillEvals.Tests;

/// <summary>The sforge-app start_task stand-in that dispatch cases run with (evals.app-tool).</summary>
public sealed class AppToolTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private static JsonObject Arguments(string? repository, string? request) => new()
    {
        ["repository"] = repository,
        ["request"] = request,
    };

    [Fact]
    [Trait("AC", "evals.app-tool")]
    public void Started_AnswersWithTheRepositoryAndAConversation()
    {
        var answer = AppTool.Decide("started", Arguments("sforge-cli", "Add a dispatch command"), 2);

        Assert.True(answer["started"]!.GetValue<bool>());
        Assert.Equal("sforge-cli", answer["repository"]!.GetValue<string>());
        Assert.Equal("eval-2", answer["conversation"]!.GetValue<string>());
    }

    [Fact]
    [Trait("AC", "evals.app-tool")]
    public void Refused_AnswersWithAReason()
    {
        var answer = AppTool.Decide("refused", Arguments("sforge-cli", "Add a dispatch command"), 1);

        Assert.False(answer["started"]!.GetValue<bool>());
        Assert.False(string.IsNullOrWhiteSpace(answer["reason"]!.GetValue<string>()));
    }

    [Theory]
    [Trait("AC", "evals.app-tool")]
    [InlineData(null, "Add a dispatch command")]
    [InlineData("sforge-cli", "")]
    public void ACallWithoutARepositoryOrARequest_IsRefused(string? repository, string? request)
    {
        var answer = AppTool.Decide("started", Arguments(repository, request), 1);

        Assert.False(answer["started"]!.GetValue<bool>());
    }

    [Fact]
    [Trait("AC", "evals.app-tool")]
    public void Serve_ListsStartTaskAndLogsEachCall()
    {
        var log = Path.Combine(_temp.Path, "start-task.jsonl");
        var requests = string.Join("\n",
            """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18"}}""",
            """{"jsonrpc":"2.0","method":"notifications/initialized"}""",
            """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""",
            """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"start_task","arguments":{"repository":"sforge-app","request":"修正派生 task"}}}""");
        var output = new StringWriter();

        AppTool.Serve(new StringReader(requests), output, "started", log);

        var replies = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonNode.Parse(l)!).ToList();
        Assert.Equal(3, replies.Count);
        Assert.Equal("sforge_app", replies[0]["result"]!["serverInfo"]!["name"]!.GetValue<string>());
        Assert.Equal("start_task", replies[1]["result"]!["tools"]![0]!["name"]!.GetValue<string>());
        var text = replies[2]["result"]!["content"]![0]!["text"]!.GetValue<string>();
        Assert.True(JsonNode.Parse(text)!["started"]!.GetValue<bool>());
        var logged = JsonNode.Parse(File.ReadAllLines(log).Single())!;
        Assert.Equal("修正派生 task", logged["request"]!.GetValue<string>());
    }
}
