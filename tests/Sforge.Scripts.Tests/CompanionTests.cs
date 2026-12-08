using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sforge.Scripts.Tests;

/// <summary>The companion plugins in .claude-plugin/marketplace.json: third-party skills linked at a pinned commit.</summary>
public sealed class CompanionTests
{
    // The decided companions: plugin name -> (upstream repository, skill folders in its skills folder).
    private static readonly Dictionary<string, (string Repo, string[] Skills)> Expected = new()
    {
        ["sforge-skill-dev"] = ("anthropics/skills", ["./skill-creator"]),
        ["sforge-web"] = ("anthropics/skills", ["./frontend-design", "./webapp-testing"]),
        ["sforge-ui"] = ("ibelick/skills", ["./extract-taste", "./baseline-ui", "./fixing-accessibility"]),
    };

    // A git-subdir source names its repository by URL: https://github.com/<owner>/<name>.git.
    private static string RepoOf(JsonElement source)
    {
        var match = Regex.Match(source.GetProperty("url").GetString() ?? "", @"^https://github\.com/([^/]+/[^/]+)\.git$");
        Assert.True(match.Success, $"not a GitHub repository URL: {source.GetProperty("url")}");
        return match.Groups[1].Value;
    }

    private static readonly Dictionary<string, string> LicenseOfRepo = new()
    {
        ["anthropics/skills"] = "Apache License 2.0",
        ["ibelick/skills"] = "MIT License",
    };

    private static JsonElement Plugins()
    {
        var json = File.ReadAllText(Path.Combine(Paths.PluginRoot, ".claude-plugin", "marketplace.json"));
        return JsonDocument.Parse(json).RootElement.GetProperty("plugins");
    }

    private static string Text(string relativePath) => File.ReadAllText(Path.Combine(Paths.PluginRoot, relativePath));

    [Fact]
    [Trait("AC", "companions.marketplace-pins")]
    public void test_companions_marketplace_pins_EachCompanionLinksItsSkillsAtAPinnedCommit()
    {
        var plugins = Plugins().EnumerateArray().ToList();
        var names = plugins.Select(p => p.GetProperty("name").GetString()).Where(n => n != "sforge").Order(StringComparer.Ordinal);
        Assert.Equal(Expected.Keys.Order(StringComparer.Ordinal), names);

        foreach (var (name, (repo, skills)) in Expected)
        {
            var plugin = plugins.Single(p => p.GetProperty("name").GetString() == name);
            Assert.False(plugin.GetProperty("strict").GetBoolean(), $"{name}: strict must be false");

            var source = plugin.GetProperty("source");
            // git-subdir rooted at the skills folder: a github source would also load every other upstream skill.
            Assert.Equal("git-subdir", source.GetProperty("source").GetString());
            Assert.Equal(repo, RepoOf(source));
            Assert.Equal("skills", source.GetProperty("path").GetString());
            Assert.Matches("^[0-9a-f]{40}$", source.GetProperty("sha").GetString());

            Assert.Equal(skills, plugin.GetProperty("skills").EnumerateArray().Select(s => s.GetString()));
        }
    }

    [Fact]
    [Trait("AC", "companions.marketplace-pins")]
    public void test_companions_marketplace_pins_TheNoticesNameEachSourceWithTheSameCommitAndLicense()
    {
        var notices = Text("THIRD_PARTY_NOTICES.md");
        var shaOfRepo = Plugins().EnumerateArray()
            .Where(p => p.GetProperty("source").ValueKind == JsonValueKind.Object)
            .GroupBy(p => RepoOf(p.GetProperty("source")))
            .ToDictionary(g => g.Key, g => g.Select(p => p.GetProperty("source").GetProperty("sha").GetString()).Distinct().Single());

        Assert.Equal(LicenseOfRepo.Keys.Order(StringComparer.Ordinal), shaOfRepo.Keys.Order(StringComparer.Ordinal));
        foreach (var (repo, sha) in shaOfRepo)
        {
            // The section of this repository: from its heading to the next heading of the same level.
            var section = Regex.Match(notices, $@"^## {Regex.Escape(repo)}\b.*?(?=^## |\z)", RegexOptions.Multiline | RegexOptions.Singleline);
            Assert.True(section.Success, $"THIRD_PARTY_NOTICES.md has no '## {repo}' section");
            Assert.Contains(sha!, section.Value, StringComparison.Ordinal);
            Assert.Contains(LicenseOfRepo[repo], section.Value, StringComparison.Ordinal);
        }
    }

    [Fact]
    [Trait("AC", "companions.marketplace-pins")]
    public void test_companions_marketplace_pins_OurSkillsPointWebFrontEndsToTheCompanions()
    {
        Assert.Contains("sforge-web:frontend-design", Text(Path.Combine("skills", "ui-ux", "SKILL.md")), StringComparison.Ordinal);
        Assert.Contains("sforge-web:webapp-testing", Text(Path.Combine("skills", "testing", "SKILL.md")), StringComparison.Ordinal);
    }
}
