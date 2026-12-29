using System.Text.RegularExpressions;

namespace Sforge.Scripts.Tests;

/// <summary>sforge copies the numbered items of a phase file into a task's Progress, where every step id is unique.</summary>
public sealed partial class PhaseStepsTests
{
    /// <summary>All but close, whose steps sforge does not copy: it holds a second list for abandoning a task.</summary>
    public static TheoryData<string> Phases =>
        [.. Directory.GetFiles(Path.Combine(Paths.PluginRoot, "skills", "forge", "phases"), "*.md")
            .Select(f => Path.GetFileName(f)).Where(f => f != "close.md")];

    [Theory]
    [MemberData(nameof(Phases))]
    public void APhase_NumbersItsStepsOnce(string file)
    {
        var text = File.ReadAllText(Path.Combine(Paths.PluginRoot, "skills", "forge", "phases", file));

        var numbers = StepPattern().Matches(text).Select(m => m.Groups[1].Value).ToList();

        Assert.Equal(numbers.Distinct(), numbers);
    }

    [GeneratedRegex(@"^(\d+)\. ", RegexOptions.Multiline)]
    private static partial Regex StepPattern();
}
