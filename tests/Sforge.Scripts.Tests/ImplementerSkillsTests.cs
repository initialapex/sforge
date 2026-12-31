using System.Text.RegularExpressions;

namespace Sforge.Scripts.Tests;

/// <summary>The implementer reads the domain skills that its definition names, so a renamed skill must not stay in it.</summary>
public sealed partial class ImplementerSkillsTests
{
    [Fact]
    [Trait("AC", "implementer.skill-names-exist")]
    public void TheImplementer_NamesEveryDomainSkill_AndOnlySkillsThatExist()
    {
        var text = File.ReadAllText(Path.Combine(Paths.PluginRoot, "agents", "implementer.md"));

        var named = SkillPattern().Matches(text).Select(m => m.Groups[1].Value).ToHashSet();

        Assert.Superset(new HashSet<string> { "mvvm", "wpf-theme", "fw-c", "ood", "testing", "writing" }, named);
        Assert.All(named, name => Assert.True(File.Exists(Path.Combine(Paths.PluginRoot, "skills", name, "SKILL.md")), name));
    }

    [GeneratedRegex("`sforge:([a-z-]+)`")]
    private static partial Regex SkillPattern();
}
