using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace Sforge.Scripts.Tests;

/// <summary>ReviewStop.ps1: the review stops the lead writes for sforge-app and the answers it reads back.</summary>
public sealed class ReviewStopTests
{
    private const string V2 = ".sforge/scratch/programs-v2.html";
    private const string V3 = ".sforge/scratch/settings-v3.html";
    private const string Summary = "要解決什麼：卡片上就能做決定";

    [Fact]
    [Trait("AC", "review-stop.mockup")]
    public void Mockup_WritesTheStopTheAppReads()
    {
        using var task = new TaskFolder();
        task.Mockup(V2);
        const string summary = "篩選列移到清單上方；按鈕叫 \"停止\"\n第二行：<空白> & 載入失敗";
        var before = DateTimeOffset.Now.AddSeconds(-2);

        task.Ok("mockup", "-Ref", V2, "-Summary", summary);

        var stop = Assert.Single(task.Stops());
        Assert.Equal("mockup-v2", (string?)stop["id"]);
        Assert.Equal("mockup", (string?)stop["kind"]);
        Assert.Equal(2, (int?)stop["version"]);
        Assert.Equal(V2, (string?)stop["ref"]);
        Assert.Equal(summary, (string?)stop["summary"]);
        Assert.Matches(@"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(\.\d+)?[+-]\d\d:\d\d$", (string?)stop["requestedAt"]);
        Assert.InRange(RequestedAt(stop), before, DateTimeOffset.Now.AddSeconds(2));
        Assert.Equal((byte)'{', File.ReadAllBytes(task.StopsPath)[0]);
    }

    [Fact]
    [Trait("AC", "review-stop.mockup")]
    public void Mockup_WritesTheRefWithForwardSlashes()
    {
        using var task = new TaskFolder();
        task.Mockup(V2);

        task.Ok("mockup", "-Ref", V2.Replace('/', '\\'), "-Summary", Summary);

        Assert.Equal(V2, (string?)Assert.Single(task.Stops())["ref"]);
    }

    [Fact]
    [Trait("AC", "review-stop.mockup")]
    public void Mockup_KeepsTheEarlierVersionsAndUpdatesAnUnansweredOne()
    {
        using var task = new TaskFolder();
        task.Mockup(V2);
        task.Mockup(V3);
        task.Ok("mockup", "-Ref", V2, "-Summary", "first");
        var first = task.Stops()[0].ToJsonString();

        task.Ok("mockup", "-Ref", V3, "-Summary", "second");

        Assert.Equal(["mockup-v2", "mockup-v3"], task.StopIds());
        Assert.Equal(first, task.Stops()[0].ToJsonString());
        Assert.Equal("second", (string?)task.Stops()[1]["summary"]);

        task.Ok("mockup", "-Ref", V3, "-Summary", "later");

        Assert.Equal(["mockup-v2", "mockup-v3"], task.StopIds());
        Assert.Equal("later", (string?)task.Stops()[1]["summary"]);
    }

    [Theory]
    [Trait("AC", "review-stop.mockup-refused")]
    [InlineData(".sforge/scratch/missing-v4.html", "missing-v4.html")]
    [InlineData(".sforge/scratch/programs.html", "-v<n>")]
    [InlineData(V2, "v3")]
    [InlineData(V3, "answer")]
    public void Mockup_RefusesWhatTheAppWouldNotShow(string reference, string reason)
    {
        using var task = new TaskFolder();
        task.Mockup(V2);
        task.Mockup(V3);
        task.Mockup(".sforge/scratch/programs.html");
        task.WriteStops(MockupStop(3, V3));
        task.WriteAnswers("""{ "stopId": "mockup-v3", "state": "feedback", "sketch": 1 }""");
        var before = File.ReadAllBytes(task.StopsPath);

        var result = task.Run("mockup", "-Ref", reference, "-Summary", Summary);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains(reason, result.Output, StringComparison.Ordinal);
        Assert.Equal(before, File.ReadAllBytes(task.StopsPath));
    }

    [Fact]
    [Trait("AC", "review-stop.mockup-theme-gate")]
    public void Mockup_WithoutTheProjectsThemeIsRefusedUntilItNamesItsSources()
    {
        using var task = new TaskFolder();
        task.WriteStops(MockupStop(1, V2.Replace("v2", "v1")));
        var before = File.ReadAllBytes(task.StopsPath);
        task.Mockup(V2, MockupProject.Themed.Replace("--font: Bahnschrift;", "--font: \"Segoe UI\", system-ui, sans-serif;", StringComparison.Ordinal));

        var result = task.Run("mockup", "-Ref", V2, "-Summary", Summary);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("--font", result.Output, StringComparison.Ordinal);
        Assert.Equal(before, File.ReadAllBytes(task.StopsPath));

        task.Mockup(V2);
        task.Ok("mockup", "-Ref", V2, "-Summary", Summary);

        Assert.Equal(["mockup-v1", "mockup-v2"], task.StopIds());
    }

    [Fact]
    [Trait("AC", "review-stop.mockup-refused")]
    public void Stop_OutsideATaskIsRefused()
    {
        using var task = new TaskFolder();
        File.Delete(Path.Combine(task.Root, ".sforge", "req.md"));

        var result = task.Run("spec-final", "-Summary", Summary);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("req.md", result.Output, StringComparison.Ordinal);
        Assert.False(File.Exists(task.StopsPath));
    }

    [Fact]
    [Trait("AC", "review-stop.mockup-refused")]
    public void Stop_NeverOverwritesAFileItCannotRead()
    {
        using var task = new TaskFolder();
        File.WriteAllText(task.StopsPath, "{ \"stops\": [");

        var result = task.Run("spec-final", "-Summary", Summary);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("review-stop.json", result.Output, StringComparison.Ordinal);
        Assert.Equal("{ \"stops\": [", File.ReadAllText(task.StopsPath));
    }

    [Fact]
    [Trait("AC", "review-stop.spec-round")]
    public void SpecFinal_CountsItsRoundsByTheAnswers()
    {
        using var task = new TaskFolder();

        task.Ok("spec-final", "-Summary", Summary);
        task.Ok("spec-final", "-Summary", Summary);

        var first = Assert.Single(task.Stops());
        Assert.Equal("spec-final", (string?)first["id"]);
        Assert.Equal("spec-final", (string?)first["kind"]);
        Assert.Equal(1, (int?)first["round"]);

        task.WriteAnswers("""{ "stopId": "spec-final", "state": "reviewed", "round": 1 }""");
        task.Ok("spec-final", "-Summary", Summary);

        Assert.Equal([1, 2], task.Stops().Select(s => (int?)s["round"]));
        Assert.True(RequestedAt(task.Stops()[1]) >= RequestedAt(task.Stops()[0]));
    }

    [Fact]
    [Trait("AC", "review-stop.spec-round")]
    public void SpecFinal_NeverReturnsToAnAnsweredRoundAfterClear()
    {
        using var task = new TaskFolder();
        task.Ok("spec-final", "-Summary", Summary);
        task.WriteAnswers("""{ "stopId": "spec-final", "state": "reviewed", "round": 1 }""");
        task.Ok("spec-final", "-Summary", Summary);
        task.Ok("clear", "-Kind", "spec");

        task.Ok("spec-final", "-Summary", Summary);

        Assert.Equal(2, (int?)Assert.Single(task.Stops())["round"]);
    }

    [Fact]
    [Trait("AC", "review-stop.spec-round")]
    public void SpecMid_CountsFromItsOwnFirstRound()
    {
        using var task = new TaskFolder();
        task.WriteStops(SpecStop("spec-final", 1, "2026-12-19T10:00:00+08:00"));
        task.WriteAnswers("""{ "stopId": "spec-final", "state": "reviewed", "round": 1 }""");

        task.Ok("spec-mid", "-Summary", Summary);

        var mid = task.Stops()[^1];
        Assert.Equal("spec-mid", (string?)mid["id"]);
        Assert.Equal("spec-mid", (string?)mid["kind"]);
        Assert.Equal(1, (int?)mid["round"]);
    }

    [Fact]
    [Trait("AC", "review-stop.show")]
    public void Show_GivesTheNewestStopsWithTheirAnswers()
    {
        using var task = new TaskFolder();
        task.WriteStops(
            MockupStop(1, ".sforge/scratch/programs-v1.html"),
            MockupStop(2, V2),
            SpecStop("spec-mid", 1, "2026-12-19T10:00:00+08:00"),
            SpecStop("spec-final", 1, "2026-12-19T11:00:00+08:00"));
        task.WriteAnswers(
            """{ "stopId": "mockup-v1", "state": "accepted" }""",
            """{ "stopId": "mockup-v2", "state": "feedback", "sketch": 3 }""",
            """{ "stopId": "spec-final", "state": "approved", "round": 1 }""",
            """{ "stopId": "spec-final", "state": "rejected", "round": 1 }""");

        var shown = task.Show();

        Assert.Equal("mockup-v2", (string?)shown["mockup"]!["id"]);
        Assert.Equal("feedback", (string?)shown["mockup"]!["state"]);
        Assert.Equal(".sforge/sketches/sketch-3.png", (string?)shown["mockup"]!["sketch"]!["png"]);
        Assert.Equal(".sforge/sketches/sketch-3.json", (string?)shown["mockup"]!["sketch"]!["json"]);
        Assert.Equal("spec-final", (string?)shown["spec"]!["id"]);
        Assert.Equal("approved", (string?)shown["spec"]!["state"]);
    }

    [Fact]
    [Trait("AC", "review-stop.show")]
    public void Show_WaitsWithoutAnAnswerOfTheSameRound()
    {
        using var task = new TaskFolder();
        task.WriteStops(
            SpecStop("spec-final", 1, "2026-12-19T10:00:00+08:00"),
            SpecStop("spec-final", 2, "2026-12-19T11:00:00+08:00"));

        Assert.Equal("waiting", (string?)task.Show()["spec"]!["state"]);

        task.WriteAnswers("""{ "stopId": "spec-final", "state": "reviewed", "round": 1 }""");
        var spec = task.Show()["spec"]!;
        Assert.Equal(2, (int?)spec["round"]);
        Assert.Equal("waiting", (string?)spec["state"]);
    }

    [Fact]
    [Trait("AC", "review-stop.show")]
    public void Show_WithoutStopsIsEmpty()
    {
        using var task = new TaskFolder();

        var shown = task.Show();

        Assert.True(shown.ContainsKey("mockup") && shown["mockup"] is null);
        Assert.True(shown.ContainsKey("spec") && shown["spec"] is null);
    }

    [Fact]
    [Trait("AC", "review-stop.show")]
    public void Show_SaysWhenTheAnswersCannotBeRead()
    {
        using var task = new TaskFolder();
        task.WriteStops(SpecStop("spec-final", 1, "2026-12-19T10:00:00+08:00"));
        File.WriteAllText(task.AnswersPath, "{ \"answers\": [");

        var result = task.Run("show");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("review-stop-answers.json", result.Output, StringComparison.Ordinal);
        Assert.Contains("ask the developer", result.Output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("AC", "review-stop.clear")]
    public void Clear_WithdrawsTheStopsAndLeavesTheAnswers()
    {
        using var task = new TaskFolder();
        task.WriteStops(
            MockupStop(1, ".sforge/scratch/programs-v1.html"),
            MockupStop(2, V2),
            MockupStop(3, V3),
            SpecStop("spec-final", 1, "2026-12-19T10:00:00+08:00"),
            SpecStop("spec-final", 2, "2026-12-19T11:00:00+08:00"));
        task.WriteAnswers(
            """{ "stopId": "mockup-v1", "state": "feedback", "sketch": 1 }""",
            """{ "stopId": "spec-final", "state": "reviewed", "round": 1 }""");
        var answers = File.ReadAllBytes(task.AnswersPath);

        task.Ok("clear", "-Kind", "mockup");

        Assert.Equal(["mockup-v1", "spec-final", "spec-final"], task.StopIds());

        task.Ok("clear", "-Kind", "spec");

        Assert.Equal(["mockup-v1"], task.StopIds());
        Assert.Null(task.Show()["spec"]);
        Assert.Equal(answers, File.ReadAllBytes(task.AnswersPath));
    }

    [Theory]
    [InlineData("mockup", "accepted")]
    [InlineData("spec", "approved")]
    [Trait("AC", "review-stop.clear")]
    public void Clear_AfterAnAnswerInTheApp_KeepsTheStops(string kind, string state)
    {
        using var task = new TaskFolder();
        task.WriteStops(MockupStop(1, V2.Replace("v2", "v1")), MockupStop(2, V2), SpecStop("spec-final", 1, "2026-12-19T10:00:00+08:00"));
        task.WriteAnswers(
            """{ "stopId": "mockup-v2", "state": "accepted" }""",
            """{ "stopId": "spec-final", "state": "approved", "round": 1 }""");

        task.Ok("clear", "-Kind", kind);

        Assert.Equal(["mockup-v1", "mockup-v2", "spec-final"], task.StopIds());
        Assert.Equal(state, (string)task.Show()[kind]!["state"]!);
    }

    [Theory]
    [Trait("AC", "review-stop.spec-summary")]
    [InlineData("spec-final")]
    [InlineData("spec-mid")]
    public void SpecStop_KeepsItsSummaryWordForWord(string kind)
    {
        using var task = new TaskFolder();
        const string summary = "要解決什麼：只看卡片就能決定\n和上一輪差在哪：加了 \"摘要\" & <上限>\n最沒把握：備註的語言";

        task.Ok(kind, "-Summary", summary);

        Assert.Equal(summary, (string?)Assert.Single(task.Stops())["summary"]);

        task.Ok(kind, "-Summary", "換一段摘要");

        var stop = Assert.Single(task.Stops());
        Assert.Equal(1, (int?)stop["round"]);
        Assert.Equal("換一段摘要", (string?)stop["summary"]);
    }

    [Theory]
    [Trait("AC", "review-stop.summary-limit")]
    [InlineData("spec-final")]
    [InlineData("spec-mid")]
    [InlineData("mockup")]
    public void Stop_NeedsASummaryOfAtMostFiveLines(string kind)
    {
        using var task = new TaskFolder();
        task.Mockup(V2);
        task.WriteStops(MockupStop(1, V2.Replace("v2", "v1")));
        var before = File.ReadAllBytes(task.StopsPath);
        string[] stop = kind == "mockup" ? [kind, "-Ref", V2] : [kind];

        foreach (var (summary, reason) in new (string[], string)[]
        {
            ([], "-Summary"),
            (["-Summary", "  "], "-Summary"),
            (["-Summary", "1\n2\n3\n4\n5\n6"], "5"),
        })
        {
            var result = task.Run([.. stop, .. summary]);

            Assert.Equal(1, result.ExitCode);
            Assert.Contains(reason, result.Output, StringComparison.Ordinal);
            Assert.Single(result.Output.Trim().Split('\n'));
            Assert.Equal(before, File.ReadAllBytes(task.StopsPath));
        }

        task.Ok([.. stop, "-Summary", "1\n2\n3\n4\n5"]);

        Assert.Equal("1\n2\n3\n4\n5", (string?)task.Stops()[^1]["summary"]);
    }

    private static DateTimeOffset RequestedAt(JsonObject stop) =>
        DateTimeOffset.Parse((string)stop["requestedAt"]!, CultureInfo.InvariantCulture);

    private static string MockupStop(int version, string reference) =>
        $$"""{ "id": "mockup-v{{version}}", "kind": "mockup", "version": {{version}}, "ref": "{{reference}}", "requestedAt": "2026-12-19T09:0{{version}}:00+08:00" }""";

    private static string SpecStop(string kind, int round, string requestedAt) =>
        $$"""{ "id": "{{kind}}", "kind": "{{kind}}", "round": {{round}}, "requestedAt": "{{requestedAt}}" }""";

    /// <summary>A temporary folder that looks like a task's worktree: <c>.sforge/req.md</c> and the files of the stops.</summary>
    private sealed class TaskFolder : IDisposable
    {
        public TaskFolder()
        {
            Root = Path.Combine(Path.GetTempPath(), "sforge-rs-" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(Path.Combine(Root, ".sforge", "scratch"));
            File.WriteAllText(Path.Combine(Root, ".sforge", "req.md"), "---\nsforge-req: 1\n---\n");
        }

        public string Root { get; }

        public string StopsPath => Path.Combine(Root, ".sforge", "review-stop.json");

        public string AnswersPath => Path.Combine(Root, ".sforge", "review-stop-answers.json");

        /// <summary>A mockup whose theme values name their source, or one with <paramref name="html"/>.</summary>
        public void Mockup(string reference, string? html = null)
        {
            MockupProject.WriteTheme(Root);
            File.WriteAllText(Path.Combine(Root, reference), html ?? MockupProject.Themed);
        }

        public void WriteStops(params string[] stops) =>
            File.WriteAllText(StopsPath, $$"""{ "stops": [ {{string.Join(", ", stops)}} ] }""");

        public void WriteAnswers(params string[] answers) =>
            File.WriteAllText(AnswersPath, $$"""{ "answers": [ {{string.Join(", ", answers)}} ] }""");

        public IReadOnlyList<JsonObject> Stops() =>
            [.. JsonNode.Parse(File.ReadAllText(StopsPath, Encoding.UTF8))!["stops"]!.AsArray().Select(s => s!.AsObject())];

        public IEnumerable<string?> StopIds() => Stops().Select(s => (string?)s["id"]);

        public RunResult Run(params string[] arguments) =>
            Sforge.Scripts.Tests.Run.Tool("powershell.exe", Root,
                ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", ScriptPath, .. arguments]);

        public RunResult Ok(params string[] arguments)
        {
            var result = Run(arguments);
            Assert.True(result.ExitCode == 0, "ReviewStop.ps1 failed: " + result.Output);
            return result;
        }

        public JsonObject Show() => JsonNode.Parse(Ok("show").Output)!.AsObject();

        public void Dispose() => Directory.Delete(Root, recursive: true);

        private static string ScriptPath => Path.Combine(Paths.PluginRoot, "skills", "forge", "scripts", "ReviewStop.ps1");
    }
}
