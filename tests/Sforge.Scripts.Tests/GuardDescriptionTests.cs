using System.Text.Json.Nodes;

namespace Sforge.Scripts.Tests;

/// <summary>
/// The guard hook without a CLI judges the command of a call, not its description, which Claude Code sends with most
/// calls and which runs nothing.
/// </summary>
public sealed class GuardDescriptionTests
{
    [Theory]
    [InlineData("git status", "Check the state before the \"git push\"")]
    [InlineData("ls", "List the git hooks that a push runs")]
    [InlineData("git branch --list \"feat/20261220-docs\"", "Look for the branch")]
    [Trait("AC", "guard-fallback.others-run")]
    public void ADescriptionThatNamesARiskyCommand_DoesNotAsk(string command, string description) =>
        Assert.Equal("", Answer(new JsonObject { ["command"] = command, ["description"] = description }));

    [Fact]
    [Trait("AC", "guard-fallback.asks")]
    public void ARiskyCommandBehindADescription_Asks()
    {
        var answer = Answer(new JsonObject
        {
            ["description"] = "Says \"hi\", then more",
            ["command"] = "echo \"description\":\"x\" && git push",
        });

        Assert.Equal("ask", (string?)JsonNode.Parse(answer)!["hookSpecificOutput"]!["permissionDecision"]);
    }

    private static string Answer(JsonObject toolInput)
    {
        var hooks = JsonNode.Parse(File.ReadAllText(Path.Combine(Paths.PluginRoot, "hooks", "hooks.json")))!["hooks"]!;
        var guard = Assert.Single(hooks["PreToolUse"]!.AsArray(), h => (string?)h!["matcher"] == "Bash|PowerShell")!;
        var environment = new Dictionary<string, string>
        {
            ["HOOK_CALL"] = new JsonObject { ["tool_name"] = "Bash", ["tool_input"] = toolInput }.ToJsonString(),
            ["HOOK_COMMAND"] = (string)guard["hooks"]![0]!["command"]!,
            ["CLAUDE_PLUGIN_ROOT"] = Path.Combine(Path.GetTempPath(), "sforge-no-plugin-here"),
        };

        // git runs an alias that starts with "!" in its own shell, so no search for Git Bash is needed.
        var result = Run.Tool(
            "git",
            Path.GetTempPath(),
            ["-c", "alias.guard-call=!printf '%s' \"$HOOK_CALL\" | bash -c \"$HOOK_COMMAND\" 2> /dev/null; :", "guard-call"],
            environment);
        Assert.Equal(0, result.ExitCode);
        return result.Output.Trim();
    }
}
