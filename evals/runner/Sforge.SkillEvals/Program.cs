using System.Globalization;
using System.Text;
using System.Text.Json;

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
        Internal: "permission-server --settings <json> --log <file>" is the permission tool that claude starts for a
        case with execution.answers or execution.deny. "app-server --reply started|refused --log <file>" is the
        sforge-app start_task stand-in for a case with execution.app_tool.
        Exit codes: 0 every case scored 1, 1 otherwise, 64 usage error.
        """;

    public static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == PermissionTool.Command)
        {
            return PermissionServer(args[1..]);
        }

        if (args.Length > 0 && args[0] == AppTool.Command)
        {
            return AppServer(args[1..]);
        }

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

    /// <summary><c>permission-server --settings &lt;json&gt; --log &lt;file&gt;</c>: the permission tool that claude starts over MCP.</summary>
    private static int PermissionServer(string[] args)
    {
        string? settingsPath = null;
        string? logPath = null;
        for (var i = 0; i + 1 < args.Length; i += 2)
        {
            switch (args[i])
            {
                case "--settings":
                    settingsPath = args[i + 1];
                    break;
                case "--log":
                    logPath = args[i + 1];
                    break;
                default:
                    break;
            }
        }

        if (settingsPath is null || logPath is null)
        {
            Console.Error.WriteLine($"Usage: Sforge.SkillEvals {PermissionTool.Command} --settings <json file> --log <file>");
            return 64;
        }

        var settings = JsonSerializer.Deserialize<PermissionSettings>(File.ReadAllText(settingsPath))
                       ?? throw new InvalidOperationException($"{settingsPath} holds no permission settings");
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        using var input = new StreamReader(Console.OpenStandardInput(), utf8);
        using var output = new StreamWriter(Console.OpenStandardOutput(), utf8);
        PermissionTool.Serve(input, output, settings, logPath);
        return 0;
    }

    /// <summary><c>app-server --reply started|refused --log &lt;file&gt;</c>: the sforge-app start_task stand-in that claude starts over MCP.</summary>
    private static int AppServer(string[] args)
    {
        var reply = args.Length == 4 && args[0] == "--reply" && args[2] == "--log" && AppTool.Replies.Contains(args[1]) ? args[1] : null;
        if (reply is null)
        {
            Console.Error.WriteLine($"Usage: Sforge.SkillEvals {AppTool.Command} --reply {string.Join("|", AppTool.Replies)} --log <file>");
            return 64;
        }

        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        using var input = new StreamReader(Console.OpenStandardInput(), utf8);
        using var output = new StreamWriter(Console.OpenStandardOutput(), utf8);
        AppTool.Serve(input, output, reply, args[3]);
        return 0;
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
