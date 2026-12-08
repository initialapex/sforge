using System.Diagnostics;
using System.Text;

namespace Sforge.Scripts.Tests;

/// <summary>The exit code and the combined standard output and error of a process.</summary>
internal sealed record RunResult(int ExitCode, string Output);

/// <summary>Locations in the plugin repository and of the tools the tests start.</summary>
internal static class Paths
{
    public static string PluginRoot { get; } = FindPluginRoot();

    public static string ScriptsFolder => Path.Combine(PluginRoot, "skills", "git-version", "scripts");

    public static string[] ScriptNames { get; } = ["Update-GitVersion.ps1", "GitVersion.targets", "GitVersion.cmake"];

    private static string FindPluginRoot()
    {
        var dir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        while (!string.IsNullOrEmpty(dir))
        {
            if (File.Exists(Path.Combine(dir, ".claude-plugin", "plugin.json")))
            {
                return dir;
            }

            dir = Path.GetDirectoryName(dir);
        }

        throw new InvalidOperationException("The plugin root (.claude-plugin/plugin.json) is not above " + AppContext.BaseDirectory);
    }

    /// <summary>A tool from the PATH, or from the ESP-IDF tools folder (cmake, ninja), or a clear failure.</summary>
    public static string Tool(string name)
    {
        var exe = name + ".exe";
        foreach (var folder in (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator))
        {
            if (folder.Length > 0 && File.Exists(Path.Combine(folder, exe)))
            {
                return Path.Combine(folder, exe);
            }
        }

        var espressif = Environment.GetEnvironmentVariable("IDF_TOOLS_PATH") is { Length: > 0 } tools ? tools : @"C:\Espressif\tools";
        var root = Path.Combine(espressif, name);
        if (Directory.Exists(root))
        {
            var found = Directory.EnumerateFiles(root, exe, SearchOption.AllDirectories).OrderDescending(StringComparer.Ordinal).FirstOrDefault();
            if (found is not null)
            {
                return found;
            }
        }

        throw new InvalidOperationException($"{name} was not found on the PATH or under {root}; these tests need it.");
    }
}

/// <summary>Starts processes and collects their output.</summary>
internal static class Run
{
    public static RunResult Tool(string file, string workingDirectory, IEnumerable<string> arguments, IDictionary<string, string>? environment = null)
    {
        var info = new ProcessStartInfo(file)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        foreach (var (key, value) in environment ?? new Dictionary<string, string>())
        {
            info.Environment[key] = value;
        }

        using var process = Process.Start(info) ?? throw new InvalidOperationException("Cannot start " + file);
        var output = new StringBuilder();
        process.OutputDataReceived += (_, e) => { if (e.Data is not null) { lock (output) { output.AppendLine(e.Data); } } };
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) { lock (output) { output.AppendLine(e.Data); } } };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        if (!process.WaitForExit(TimeSpan.FromMinutes(10)))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"{file} did not finish in 10 minutes.");
        }

        process.WaitForExit();
        lock (output)
        {
            return new RunResult(process.ExitCode, output.ToString());
        }
    }
}

/// <summary>A temporary git repository with the bundled scripts copied into its tools folder.</summary>
internal sealed class TempRepo : IDisposable
{
    private int _commits;

    public TempRepo(bool withScripts = true)
    {
        Root = Path.Combine(Path.GetTempPath(), "sforge-gv-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(Root);
        Git("init", "-q", "-b", "main");
        Git("config", "user.name", "Test");
        Git("config", "user.email", "test@example.invalid");
        Git("config", "core.autocrlf", "false");
        if (withScripts)
        {
            CopyScripts();
        }
    }

    public string Root { get; }

    public string GeneratorPath => Path.Combine(Root, "tools", "Update-GitVersion.ps1");

    public void CopyScripts()
    {
        if (!Directory.Exists(Paths.ScriptsFolder))
        {
            throw new InvalidOperationException("The plugin has no bundled scripts folder: " + Paths.ScriptsFolder);
        }

        var tools = Path.Combine(Root, "tools");
        Directory.CreateDirectory(tools);
        foreach (var name in Paths.ScriptNames)
        {
            var source = Path.Combine(Paths.ScriptsFolder, name);
            if (!File.Exists(source))
            {
                throw new InvalidOperationException("The plugin does not bundle " + source);
            }

            File.Copy(source, Path.Combine(tools, name), overwrite: true);
        }
    }

    public string Git(params string[] arguments)
    {
        var result = Run.Tool("git", Root, arguments);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed: {result.Output}");
        }

        return result.Output.Trim();
    }

    public void Write(string relativePath, string text)
    {
        var path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    public string Read(string relativePath) => File.ReadAllText(Path.Combine(Root, relativePath));

    /// <summary>Commits everything plus a change of <c>file.txt</c>; returns the commit id.</summary>
    public string Commit(string message = "change")
    {
        _commits++;
        Write("file.txt", $"change {_commits}\n");
        Git("add", "-A");
        Git("commit", "-q", "-m", message);
        return Git("rev-parse", "HEAD");
    }

    public void Tag(string name) => Git("tag", name);

    public RunResult Generator(params string[] arguments) =>
        Run.Tool("powershell.exe", Root, ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", GeneratorPath, .. arguments]);

    /// <summary>The version the generator prints with -PrintOnly.</summary>
    public string Version()
    {
        var result = Generator("-PrintOnly");
        Assert.True(result.ExitCode == 0, "The generator failed: " + result.Output);
        return result.Output.Trim();
    }

    public void Dispose()
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
            // A process may still hold a file; the folder is in the temp folder.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
