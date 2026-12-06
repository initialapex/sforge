using System.IO.Compression;

namespace Sforge.Scripts.Tests;

/// <summary>A temporary repository with the bundled package script, fake Release output of two platforms, and a config folder.</summary>
internal sealed class PackageRepo : IDisposable
{
    public PackageRepo(bool withGenerator = false)
    {
        Repo = new TempRepo(withScripts: false);
        var tools = Path.Combine(Repo.Root, "tools");
        Directory.CreateDirectory(tools);
        File.Copy(PackagePaths.Script, Path.Combine(tools, PackagePaths.ScriptName));
        if (withGenerator)
        {
            File.Copy(Path.Combine(Paths.ScriptsFolder, "Update-GitVersion.ps1"), Path.Combine(tools, "Update-GitVersion.ps1"));
        }

        foreach (var platform in new[] { "x86", "x64" })
        {
            Repo.Write($"App/bin/{platform}/Release/App.exe", $"exe {platform}\n");
            Repo.Write($"App/bin/{platform}/Release/Lib.dll", $"dll {platform}\n");
            Repo.Write($"App/bin/{platform}/Release/App.pdb", $"pdb {platform}\n");
        }

        Repo.Write("config/app.json", "{}\n");
        Repo.Write("config/sub/more.json", "{}\n");
        Repo.Write(".gitignore", "bin/\ndist/\n");
    }

    public TempRepo Repo { get; }

    public string Root => Repo.Root;

    public string Dist => Path.Combine(Root, "dist");

    /// <summary>Writes tools/package.psd1 and commits everything.</summary>
    public void Config(string psd1, string message = "config")
    {
        Repo.Write("tools/package.psd1", psd1);
        Repo.Git("add", "-A");
        Repo.Git("commit", "-q", "-m", message);
    }

    public RunResult Package(params string[] arguments) =>
        Run.Tool("powershell.exe", Root, ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File",
            Path.Combine(Root, "tools", PackagePaths.ScriptName), .. arguments]);

    /// <summary>The full paths of the "Package: " lines of a run, in order.</summary>
    public static List<string> Packages(RunResult result) =>
        result.Output.Split('\n')
            .Select(l => l.TrimEnd('\r'))
            .Where(l => l.StartsWith("Package: ", StringComparison.Ordinal))
            .Select(l => Path.GetFullPath(l["Package: ".Length..]))
            .ToList();

    /// <summary>The entry names of a zip, sorted ordinally.</summary>
    public static List<string> Entries(string zip)
    {
        using var archive = ZipFile.OpenRead(zip);
        return archive.Entries.Select(e => e.FullName).Order(StringComparer.Ordinal).ToList();
    }

    public static string EntryText(string zip, string entry)
    {
        using var archive = ZipFile.OpenRead(zip);
        using var reader = new StreamReader(archive.GetEntry(entry)!.Open());
        return reader.ReadToEnd();
    }

    public void Dispose() => Repo.Dispose();
}

/// <summary>Where the plugin bundles the package script.</summary>
internal static class PackagePaths
{
    public const string ScriptName = "New-ReleasePackage.ps1";

    public static string ScriptsFolder => Path.Combine(Paths.PluginRoot, "skills", "release-package", "scripts");

    public static string Script
    {
        get
        {
            var path = Path.Combine(ScriptsFolder, ScriptName);
            if (!File.Exists(path))
            {
                throw new InvalidOperationException("The plugin does not bundle " + path);
            }

            return path;
        }
    }

    /// <summary>Compares paths the way Windows does.</summary>
    public static void SamePath(string expected, string actual) =>
        Assert.Equal(Path.GetFullPath(expected), Path.GetFullPath(actual), ignoreCase: true);
}
