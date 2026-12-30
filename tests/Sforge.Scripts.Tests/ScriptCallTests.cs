using System.Text.RegularExpressions;

namespace Sforge.Scripts.Tests;

/// <summary>
/// A host can refuse a plugin script in one shell tool and run it in the other, so the instructions that start one with
/// <c>powershell -File</c> (the Bash tool) also show the call operator (the PowerShell tool).
/// </summary>
public sealed class ScriptCallTests
{
    [Fact]
    [Trait("AC", "plugin-scripts.both-forms")]
    public void EveryPluginScript_HasTheFormOfBothShellTools()
    {
        var calls = Directory.GetFiles(Path.Combine(Paths.PluginRoot, "skills"), "*.md", SearchOption.AllDirectories)
            .SelectMany(file =>
            {
                var text = File.ReadAllText(file);
                // "<plugin>/..." and "<this skill's folder>/...": the scripts that the plugin ships, not a project's copy.
                return Regex.Matches(text, @"powershell [^\r\n]*-File ""<(plugin|this skill's folder)>[^""\r\n]*?(?<script>[\w-]+\.ps1)""")
                    .Select(m => (File: Path.GetRelativePath(Paths.PluginRoot, file), Script: m.Groups["script"].Value, Text: text));
            })
            .Distinct()
            .ToList();

        Assert.NotEmpty(calls);
        Assert.All(calls, call => Assert.True(
            Regex.IsMatch(call.Text, $@"& ""<[^>\r\n]+>[^""\r\n]*{Regex.Escape(call.Script)}"""),
            $"{call.File} starts {call.Script} only with powershell -File"));
    }
}
