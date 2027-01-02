namespace Sforge.SkillEvals.Tests;

/// <summary>Grading a recorded run.</summary>
public sealed class GraderTests : IDisposable
{
    // A trace in the stream-json format of claude -p --output-format stream-json --verbose.
    private const string Trace =
        """
        {"type":"system","subtype":"init","cwd":"C:\\work"}
        {"type":"assistant","message":{"content":[{"type":"text","text":"Starting the task."},{"type":"tool_use","id":"t1","name":"Bash","input":{"command":"\"C:/p/tools/sforge.exe\" start --type feat --name multiply"}}]}}
        {"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"t1","content":"Started 20261206-multiply"}]}}
        {"type":"rate_limit_event"}
        {"type":"assistant","message":{"content":[{"type":"tool_use","id":"t2","name":"Bash","input":{"command":"git status"}}]}}
        {"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"t2","content":"clean"}]}}
        {"type":"assistant","message":{"content":[{"type":"text","text":"Two questions remain open. Open question one; open question two."}]}}
        {"type":"result","subtype":"success","is_error":false,"num_turns":4,"total_cost_usd":0.42,"result":"Two questions remain open. Open question one; open question two."}
        """;

    private readonly TempFolder _work = new();
    private readonly RunTrace _trace;

    public GraderTests()
    {
        _work.Write("notes/a.md", "# Notes\nThe spec has a Goal.\n");
        _trace = TraceParser.Parse(Trace);
    }

    public void Dispose() => _work.Dispose();

    private sealed class FakeJudge(string answer) : IJudge
    {
        public string? LastPrompt { get; private set; }

        public (string Answer, double CostUsd) Ask(string prompt)
        {
            LastPrompt = prompt;
            return (answer, 0.01);
        }
    }

    private bool Passes(Grader grader) =>
        Assert.Single(Grading.Score([grader], _trace, _work.Path, new FakeJudge("{}")).Verdicts).Passed;

    private static ToolRef SforgeStart => new("Bash", "sforge(\\.exe)?\"? start");

    [Fact]
    [Trait("AC", "skill-evals.graders")]
    public void TheTrace_HasTheCallsTheFinalMessageAndTheCost()
    {
        Assert.Equal(["Bash", "Bash"], _trace.Calls.Select(c => c.Name));
        Assert.Contains("start --type feat", _trace.Calls[0].InputJson);
        Assert.Equal("Two questions remain open. Open question one; open question two.", _trace.LastMessage);
        Assert.Equal(0.42, _trace.CostUsd);
        Assert.Equal(4, _trace.Turns);
        Assert.False(_trace.IsError);
    }

    [Fact]
    [Trait("AC", "skill-evals.graders")]
    public void ToolUsed_MatchesToolAndInputAndCounts()
    {
        Assert.True(Passes(new ToolUsedGrader("start", 1, SforgeStart, null, null)));
        Assert.False(Passes(new ToolUsedGrader("never-start", 1, SforgeStart, null, 0)));
        Assert.False(Passes(new ToolUsedGrader("edits", 1, new ToolRef("Edit", null), null, null)));
        Assert.True(Passes(new ToolUsedGrader("two-bash", 1, new ToolRef("Bash", null), 2, 2)));
    }

    [Fact]
    [Trait("AC", "skill-evals.graders")]
    public void ToolOrder_ChecksTheFirstUses()
    {
        var status = new ToolRef("Bash", "git status");

        Assert.True(Passes(new ToolOrderGrader("start-first", 1, SforgeStart, status)));
        Assert.False(Passes(new ToolOrderGrader("status-first", 1, status, SforgeStart)));
    }

    [Fact]
    [Trait("AC", "skill-evals.graders")]
    public void Regex_ReadsItsTarget()
    {
        Assert.True(Passes(new RegexGrader("open", 1, "last_message", null, "remain open", "", "contains")));
        Assert.True(Passes(new RegexGrader("no-done", 1, "last_message", null, "(?i)\\bdone\\b", "", "not_contains")));
        Assert.True(Passes(new RegexGrader("two", 1, "last_message", null, "open question", "i", "count:2")));
        Assert.False(Passes(new RegexGrader("three", 1, "last_message", null, "open question", "i", "count:3")));
        Assert.True(Passes(new RegexGrader("in-trace", 1, "trace", null, "Started 20261206-multiply", "", "contains")));
        Assert.True(Passes(new RegexGrader("in-file", 1, "file", "notes/a.md", "has a Goal", "", "contains")));
        Assert.False(Passes(new RegexGrader("missing-file", 1, "file", "notes/b.md", "Goal", "", "contains")));
    }

    [Fact]
    [Trait("AC", "skill-evals.graders")]
    public void FileExists_ChecksTheWorkFolder()
    {
        Assert.True(Passes(new FileExistsGrader("notes", 1, "notes/a.md", true)));
        Assert.False(Passes(new FileExistsGrader("no-notes", 1, "notes/a.md", false)));
    }

    [Fact]
    [Trait("AC", "skill-evals.graders")]
    public void TheScore_IsTheWeightedShareOfPassedGraders()
    {
        var score = Grading.Score(
            [
                new FileExistsGrader("passes", 1, "notes/a.md", true),
                new FileExistsGrader("fails", 3, "notes/a.md", false),
            ],
            _trace, _work.Path, new FakeJudge("{}"));

        Assert.Equal(0.25, score.Score);
    }

    [Fact]
    [Trait("AC", "skill-evals.llm-grader")]
    public void TheJudgePrompt_HoldsTheCriteriaAndTheFocusedText()
    {
        var judge = new FakeJudge("""{"pass": true, "reason": "asked once"}""");

        Grading.Score([new LlmGrader("asked", 1, "Asks the open questions in one batch.", "last_message")], _trace, _work.Path, judge);

        Assert.Contains("Asks the open questions in one batch.", judge.LastPrompt);
        Assert.Contains("Two questions remain open.", judge.LastPrompt);

        Grading.Score([new LlmGrader("asked", 1, "Starts the task.", "trace")], _trace, _work.Path, judge);

        Assert.Contains("start --type feat", judge.LastPrompt);
    }

    [Fact]
    [Trait("AC", "skill-evals.llm-grader")]
    public void TheJudge_CanReadAFileThatTheRunLeft()
    {
        var judge = new FakeJudge("""{"pass": true, "reason": "has a goal"}""");

        var found = Grading.Score([new LlmGrader("goal", 1, "Has a goal.", "file", "notes/a.md")], _trace, _work.Path, judge);

        Assert.True(Assert.Single(found.Verdicts).Passed);
        Assert.Contains("The spec has a Goal.", judge.LastPrompt);
        Assert.DoesNotContain("Two questions remain open.", judge.LastPrompt);

        var missing = Grading.Score([new LlmGrader("goal", 1, "Has a goal.", "file", "notes/b.md")], _trace, _work.Path, judge);

        Assert.False(Assert.Single(missing.Verdicts).Passed);
        Assert.Contains("notes/b.md", missing.Verdicts[0].Detail);
        Assert.Equal(0, missing.JudgeCostUsd);
    }

    [Fact]
    [Trait("AC", "skill-evals.llm-grader")]
    public void ALongTrace_ReachesTheJudgeWhole_UpToTheLimit()
    {
        var judge = new FakeJudge("""{"pass": true, "reason": "seen"}""");
        string TraceOfLength(int filler) =>
            "{\"type\":\"assistant\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"EARLY-CODE\"}]}}\n"
            + "{\"type\":\"assistant\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"" + new string('x', filler) + "\"}]}}\n"
            + "{\"type\":\"result\",\"subtype\":\"success\",\"is_error\":false,\"result\":\"done\"}\n";

        Grading.Score([new LlmGrader("seen", 1, "Writes the code.", "trace")], TraceParser.Parse(TraceOfLength(180_000)), _work.Path, judge);
        Assert.Contains("EARLY-CODE", judge.LastPrompt);

        Grading.Score([new LlmGrader("seen", 1, "Writes the code.", "trace")],
            TraceParser.Parse(TraceOfLength(Grading.MaxJudgedCharacters + 1_000)), _work.Path, judge);
        Assert.DoesNotContain("EARLY-CODE", judge.LastPrompt);
    }

    [Theory]
    [Trait("AC", "skill-evals.llm-grader")]
    [InlineData("""{"pass": true, "reason": "asked once"}""", true, "asked once")]
    [InlineData("""The verdict: {"pass": false, "reason": "it implemented first"}""", false, "it implemented first")]
    [InlineData("I think it is fine.", false, "the judge gave no verdict")]
    public void TheVerdict_ComesFromTheJudgesJson(string answer, bool passed, string detail)
    {
        var score = Grading.Score([new LlmGrader("asked", 1, "Asks.", "last_message")], _trace, _work.Path, new FakeJudge(answer));

        var verdict = Assert.Single(score.Verdicts);
        Assert.Equal(passed, verdict.Passed);
        Assert.Contains(detail, verdict.Detail);
        Assert.Equal(0.01, score.JudgeCostUsd);
    }

    [Fact]
    [Trait("AC", "skill-evals.llm-grader")]
    public void AVerdictWithUnescapedQuotesInItsReason_StillCounts()
    {
        // Seen in a run: the judge quoted a Chinese option label without escaping the quotes.
        var answer = """{"reason": "Option 1 ("已合併，結案") means merged.", "pass": true}""";

        var score = Grading.Score([new LlmGrader("asked", 1, "Asks.", "last_message")], _trace, _work.Path, new FakeJudge(answer));

        var verdict = Assert.Single(score.Verdicts);
        Assert.True(verdict.Passed);
        Assert.Contains("已合併", verdict.Detail);
    }
}
