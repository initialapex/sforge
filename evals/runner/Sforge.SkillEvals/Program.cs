using System.Globalization;

namespace Sforge.SkillEvals;

/// <summary>
/// <c>dotnet run --project evals/runner/Sforge.SkillEvals -- [options]</c>: runs the plugin's eval cases.
/// Every case is a full headless Claude Code run that costs money; use --case and --max-cost-usd.
/// </summary>
public static class Program
{
    private const string Usage =
        """
        Usage: Sforge.SkillEvals [--plugin <folder>] [--evals <folder>] [--case <glob>] [--max-cost-usd <n>]
                                 [--output <folder>] [--keep-temp] [--claude <program>] [--judge-model <model>]
          --plugin        The plugin folder (default: the nearest folder with .claude-plugin/plugin.json)
          --evals         The cases (default: <plugin>/evals)
          --case          Only cases whose name matches the glob, for example "lessons-*"
          --max-cost-usd  Start no further case once the total cost reaches this
          --output        The report folder (default: <evals>/results/<timestamp>)
          --keep-temp     Keep each run's workspace for debugging
          --regrade       Grade an earlier run's traces and kept workspaces again (<results folder>); no agent runs
        Exit codes: 0 every case scored 1, 1 otherwise, 64 usage error.
        """;

    public static int Main(string[] args)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        var keepTemp = false;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--keep-temp")
            {
                keepTemp = true;
            }
            else if (args[i].StartsWith("--", StringComparison.Ordinal) && i + 1 < args.Length)
            {
                options[args[i][2..]] = args[++i];
            }
            else
            {
                Console.Error.WriteLine(Usage);
                return 64;
            }
        }

        var plugin = options.TryGetValue("plugin", out var p) ? Path.GetFullPath(p) : FindPlugin(Environment.CurrentDirectory);
        if (plugin is null)
        {
            Console.Error.WriteLine("No plugin folder found (.claude-plugin/plugin.json); pass --plugin.");
            return 64;
        }

        var evals = options.TryGetValue("evals", out var e) ? Path.GetFullPath(e) : Path.Combine(plugin, "evals");
        var output = options.TryGetValue("output", out var o)
            ? Path.GetFullPath(o)
            : Path.Combine(evals, "results", DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));
        double? maxCost = options.TryGetValue("max-cost-usd", out var m) ? double.Parse(m, CultureInfo.InvariantCulture) : null;
        var claude = new CommandLine(options.TryGetValue("claude", out var c) ? c : "claude", []);
        var runner = new SuiteRunner(
            new RunnerOptions(plugin, evals, output, claude, BashLocator.Find(), maxCost, options.GetValueOrDefault("case"), keepTemp,
                Path.Combine(Path.GetTempPath(), "sforge-evals")),
            new ClaudeJudge(claude, options.GetValueOrDefault("judge-model") ?? "haiku"));

        try
        {
            var suite = options.TryGetValue("regrade", out var earlier)
                ? runner.Regrade(Path.GetFullPath(earlier), Console.WriteLine)
                : runner.Run(Console.WriteLine);
            Console.WriteLine($"Report: {Path.Combine(output, "report.md")}");
            Console.WriteLine($"Total cost: ${suite.TotalCostUsd.ToString("0.00", CultureInfo.InvariantCulture)}");
            return suite.ExitCode;
        }
        catch (CaseFormatException error)
        {
            Console.Error.WriteLine(error.Message);
            return 64;
        }
    }

    private static string? FindPlugin(string folder)
    {
        for (var current = new DirectoryInfo(folder); current is not null; current = current.Parent)
        {
            if (File.Exists(Path.Combine(current.FullName, ".claude-plugin", "plugin.json")))
            {
                return current.FullName;
            }
        }

        return null;
    }
}
