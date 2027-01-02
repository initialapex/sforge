using System.Text.RegularExpressions;

namespace Sforge.Scripts.Tests;

/// <summary>sforge copies a playbook's steps into a task's Progress, so the order of the steps is the order of the work.</summary>
public sealed partial class DesignDiagramsTests
{
    private const string Reference = "reference/design-diagrams.md";

    private static readonly string[] CodeTypes = ["feat", "fix", "hotfix", "perf", "refactor"];

    [Fact]
    [Trait("AC", "design-diagrams.playbook-step")]
    public void OnlyThePlaybooksThatChangeCode_DrawTheDiagrams_BeforeTheyAskTheDeveloper()
    {
        var forge = Path.Combine(Paths.PluginRoot, "skills", "forge");
        var playbooks = Directory.GetFiles(Path.Combine(forge, "playbooks"), "*.md")
            .ToDictionary(f => Path.GetFileNameWithoutExtension(f), f => File.ReadAllText(f).ReplaceLineEndings("\n"));

        var drawing = playbooks.Where(p => p.Value.Contains(Reference)).Select(p => p.Key).Order();
        var drawingFirst = playbooks.Where(p => DrawsBeforeAsking(p.Value)).Select(p => p.Key).Order();

        Assert.Equal(CodeTypes, drawing);
        Assert.Equal(CodeTypes, drawingFirst);
        Assert.True(File.Exists(Path.Combine(forge, "reference", "design-diagrams.md")), Reference);
    }

    private static bool DrawsBeforeAsking(string playbook)
    {
        var steps = StepStart().Split(SpecSection().Match(playbook).Value).Skip(1).ToList();
        var draw = steps.FindIndex(s => s.Contains(Reference));
        var ask = steps.FindIndex(s => AskStep().IsMatch(s));
        return draw >= 0 && draw < ask;
    }

    [GeneratedRegex(@"^## Spec\n.*?(?=^## )", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex SpecSection();

    [GeneratedRegex(@"^\d+\. ", RegexOptions.Multiline)]
    private static partial Regex StepStart();

    [GeneratedRegex(@"^Ask\s+(the\s+developer\s+)?the\s+Open\s+questions")]
    private static partial Regex AskStep();
}
