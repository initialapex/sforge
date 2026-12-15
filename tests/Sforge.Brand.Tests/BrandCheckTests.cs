using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Sforge.Brand.Tests;

/// <summary>
/// The generator's --check: the committed masters pass, and the masters of each earlier shape that failed verification
/// fail with the defect that verification found.
/// </summary>
public sealed class BrandCheckTests
{
    [Fact]
    [Trait("AC", "brand-check.current-passes")]
    public void CurrentMasters_Pass()
    {
        var run = Generator.Check(null);

        Assert.True(run.ExitCode == 0, run.Output);
        Assert.DoesNotContain("FAIL ", run.Output);
        Assert.Contains("clean", run.Output);
    }

    [Theory]
    [Trait("AC", "brand-check.cut-hairline")]
    [InlineData("3704800")]
    [InlineData("b858f0d")]
    public void Fixture_FailsWithHairlineAtACut(string commit)
    {
        var run = Generator.Check(Generator.Fixture(commit));

        Assert.True(run.ExitCode == 1, run.Output);
        Assert.Contains(Generator.Findings(run.Output), f => Regex.IsMatch(f.Defect, "^background at the (cap|bottom) cut$"));
    }

    [Fact]
    [Trait("AC", "brand-check.ember-outside")]
    public void Fixture_FailsWithEmberOutsideTheHeat()
    {
        var run = Generator.Check(Generator.Fixture("b6a5e88"));

        Assert.True(run.ExitCode == 1, run.Output);
        var outside = Generator.Findings(run.Output).Where(f => f.Defect == "ember outside the hot end and cap").ToList();
        Assert.NotEmpty(outside);
        // The regions ended on the lines where the rings touch: y = 28 and y = 36. A pixel centre lies at most half a
        // pixel from the line, which is 2 grid units at 16 px.
        Assert.Contains(outside, f => Math.Abs(f.GridY - 28) <= 2.5 || Math.Abs(f.GridY - 36) <= 2.5);
    }

    [Fact]
    [Trait("AC", "brand-check.ember-fringe")]
    public void Fixture_FailsWithEmberLosingColour()
    {
        var run = Generator.Check(Generator.Fixture("818d154"));

        Assert.True(run.ExitCode == 1, run.Output);
        Assert.Contains(Generator.Findings(run.Output), f => f.Defect == "ember loses colour");
    }
}

/// <summary>One FAIL line of the check: the render, its size, the pixel, the grid point and the defect.</summary>
internal sealed record Finding(string Render, int Size, int X, int Y, double GridX, double GridY, string Defect);

/// <summary>Runs the brand generator built next to the tests.</summary>
internal static class Generator
{
    static readonly string RepoRoot = FindRepoRoot();

    public static string Fixture(string commit) => Path.Combine(RepoRoot, "assets", "brand", "generator", "fixtures", commit);

    public static (int ExitCode, string Output) Check(string? svgDir)
    {
        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = RepoRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        psi.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "BrandGen.dll"));
        psi.ArgumentList.Add("--check");
        if (svgDir != null) psi.ArgumentList.Add(svgDir);
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("dotnet did not start.");
        var stderr = p.StandardError.ReadToEndAsync();
        var stdout = p.StandardOutput.ReadToEnd();
        if (!p.WaitForExit(600_000)) { p.Kill(true); throw new TimeoutException("The generator's check did not finish in 10 minutes."); }
        return (p.ExitCode, stdout + stderr.Result);
    }

    static readonly Regex Line = new(
        @"^FAIL (?<render>\S+) (?<size>\d+) px: pixel \((?<x>\d+), (?<y>\d+)\) = grid \((?<gx>-?[\d.]+), (?<gy>-?[\d.]+)\): (?<defect>[^:]+):",
        RegexOptions.Multiline);

    public static List<Finding> Findings(string output) => Line.Matches(output).Select(m => new Finding(
        m.Groups["render"].Value, int.Parse(m.Groups["size"].Value), int.Parse(m.Groups["x"].Value), int.Parse(m.Groups["y"].Value),
        double.Parse(m.Groups["gx"].Value, CultureInfo.InvariantCulture), double.Parse(m.Groups["gy"].Value, CultureInfo.InvariantCulture),
        m.Groups["defect"].Value)).ToList();

    static string FindRepoRoot()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "assets", "brand", "source"))) return d.FullName;
        throw new DirectoryNotFoundException("assets/brand/source was not found above " + AppContext.BaseDirectory);
    }
}

/// <summary>The rule that the check enforces is registered in the repository's rule table.</summary>
public sealed class RuleTableTests
{
    [Fact]
    [Trait("AC", "brand-check.rule-registered")]
    public void RulesTable_NamesTheRenderCheck()
    {
        var agents = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Generator.Fixture("x"))!, "..", "..", "..", "AGENTS.md"));
        var rules = agents[agents.IndexOf("## Rules", StringComparison.Ordinal)..];

        Assert.Contains(rules.Split('\n'), row => row.StartsWith('|') && row.Contains("BrandCheckTests") && row.Contains("--check"));
    }
}
