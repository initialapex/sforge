using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Sforge.Scripts.Tests;

/// <summary>
/// The examples of skills/forge/reference/decision-format.md, read the way sforge-app reads a question. Each example
/// is a fenced block whose info string names its kind and language: <c>markdown zh-TW</c> (an Open entry) or
/// <c>json zh-TW</c> (an AskUserQuestion input), and the same with <c>en</c>.
/// </summary>
public sealed class DecisionFormatTests
{
    [Theory]
    [Trait("AC", "decision-format.example-parses")]
    [InlineData("zh-TW")]
    [InlineData("en")]
    public void OpenExample_IsReadByTheCli(string language)
    {
        var entry = ReadOpen(Example("markdown", language));
        var fields = entry["fields"]!.AsObject();
        var options = entry["options"]!.AsArray();

        Assert.All(new[] { "cause", "tradeoffs", "if-wrong", "recommend", "why" },
            name => Assert.False(string.IsNullOrWhiteSpace((string?)fields[name]), $"{name} is missing"));
        Assert.True(options.Count >= 2);
        Assert.InRange(int.Parse((string)fields["recommend"]!), 1, options.Count);

        var lines = ((string)fields["tradeoffs"]!).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(options.Count, lines.Length);
        for (var i = 0; i < lines.Length; i++)
        {
            Assert.StartsWith($"{i + 1}. ", lines[i], StringComparison.Ordinal);
            var text = Read(lines[i][$"{i + 1}. ".Length..], language);
            AssertItems(text.Pros, language);
            AssertItems(text.Cons, language);
            Assert.Null(text.Recommended);
        }
    }

    [Theory]
    [Trait("AC", "decision-format.example-parses")]
    [InlineData("zh-TW")]
    [InlineData("en")]
    public void AskExample_HasACauseThenTheQuestionAndRecommendsTheFirstOption(string language)
    {
        var ask = JsonNode.Parse(Example("json", language))!["questions"]!.AsArray().Single()!;
        var question = ((string)ask["question"]!).Split('\n');
        var options = ask["options"]!.AsArray();

        Assert.Equal(2, question.Length);
        Assert.EndsWith(language == "en" ? "?" : "？", question[1], StringComparison.Ordinal);
        Assert.True(options.Count >= 2);
        for (var i = 0; i < options.Count; i++)
        {
            var description = (string)options[i]!["description"]!;
            // Claude Code's terminal shows a line break in a description as a broken character.
            Assert.DoesNotContain('\n', description);
            var text = Read(description, language);
            AssertItems(text.Pros, language);
            AssertItems(text.Cons, language);
            Assert.Equal(i == 0, text.Recommended is not null);
        }
    }

    private static void AssertItems(IReadOnlyList<string> items, string language)
    {
        Assert.InRange(items.Count, 1, 2);
        // length-limits: 30 characters, twice that in English.
        Assert.All(items, item => Assert.InRange(item.Length, 1, language == "en" ? 60 : 30));
    }

    // "優點：a；b。缺點：c。建議：d。" or "Pros: a; b. Cons: c. Recommended: d."
    private static (IReadOnlyList<string> Pros, IReadOnlyList<string> Cons, string? Recommended) Read(string text, string language)
    {
        var pattern = language == "en"
            ? @"^Pros: (?<pros>[^.]+)\. Cons: (?<cons>[^.]+)\.(?: Recommended: (?<why>.+)\.)?$"
            : "^優點：(?<pros>[^。]+)。缺點：(?<cons>[^。]+)。(?:建議：(?<why>.+)。)?$";
        var match = Regex.Match(text, pattern);
        Assert.True(match.Success, "Not in the format: " + text);
        var separator = language == "en" ? ';' : '；';
        string[] Items(string group) => match.Groups[group].Value.Split(separator, StringSplitOptions.TrimEntries);
        return (Items("pros"), Items("cons"), match.Groups["why"].Success ? match.Groups["why"].Value : null);
    }

    private static string Example(string kind, string language)
    {
        var path = Path.Combine(Paths.PluginRoot, "skills", "forge", "reference", "decision-format.md");
        Assert.True(File.Exists(path), "decision-format.md does not exist yet");
        var text = File.ReadAllText(path).ReplaceLineEndings("\n");
        var block = Regex.Match(text, $@"^```{kind} {language}\n(?<body>.*?)^```$", RegexOptions.Multiline | RegexOptions.Singleline);
        Assert.True(block.Success, $"decision-format.md has no block ```{kind} {language}");
        return block.Groups["body"].Value;
    }

    /// <summary>The entry as <c>sforge req show --json</c> of a real workshop returns it.</summary>
    private static JsonNode ReadOpen(string entry)
    {
        var root = Path.Combine(Path.GetTempPath(), "sforge-df-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(Path.Combine(root, ".sforge"));
        try
        {
            Git(root, "init", "-q");
            File.WriteAllText(Path.Combine(root, ".sforge", "req.md"),
                "---\nsforge-req: 1\nid: 20261223-example\ntitle: \"Example\"\ntype: feat\nphase: spec\nbranch: feat/example\nbase: develop\ncreated: 2026-12-23T09:00:00+08:00\n---\n\n## Goal\n\nExample.\n\n## Open\n\n"
                + entry);
            var result = Run.Tool(CliPath(), root, ["req", "show", "--json"]);
            Assert.True(result.ExitCode == 0, "sforge req show failed: " + result.Output);
            return JsonNode.Parse(result.Output)!["data"]!["open"]!.AsArray().Single()!;
        }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(root, recursive: true);
        }
    }

    // The plugin's own CLI, else the one that sforge setup recorded in this repository's git config.
    private static string CliPath()
    {
        var own = Path.Combine(Paths.PluginRoot, "tools", "sforge.exe");
        return File.Exists(own) ? own : Git(Paths.PluginRoot, "config", "--get", "sforge.exe").Trim();
    }

    private static string Git(string folder, params string[] arguments)
    {
        var start = new ProcessStartInfo(Paths.Tool("git"), arguments)
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
        };
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, "git " + string.Join(' ', arguments) + " failed");
        return output;
    }
}
