using System.IO.Compression;
using System.Text.Json;

namespace Sforge.Scripts.Tests;

/// <summary>
/// scripts/New-OfflinePackage.ps1 on the repository's HEAD. The companions come from GitHub at their pinned
/// commits, so these tests need network access to codeload.github.com.
/// </summary>
public sealed class OfflinePackageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "sforge-offline-package-" + Guid.NewGuid().ToString("N")[..8]);

    public OfflinePackageTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    [Trait("AC", "offline-package.top-level")]
    public void test_offline_package_top_level_HoldsOnlyThePluginTheAppAndTheInstallFiles()
    {
        using var zip = ZipFile.OpenRead(BuildPackage());

        var top = zip.Entries.Select(e => e.FullName.Split('/', '\\')[0]).Distinct().Order(StringComparer.Ordinal);

        Assert.Equal(["Install.ps1", "README.md", "VERSIONS.md", "app", "sforge"], top);
    }

    [Fact]
    [Trait("AC", "offline-package.top-level")]
    public void test_offline_package_top_level_KeepsEachCompanionSkillInThePluginFolder()
    {
        using var zip = ZipFile.OpenRead(BuildPackage());
        var entries = zip.Entries.Select(e => e.FullName.Replace('\\', '/')).ToHashSet(StringComparer.Ordinal);

        var json = File.ReadAllText(Path.Combine(Paths.PluginRoot, ".claude-plugin", "marketplace.json"));
        var companions = JsonDocument.Parse(json).RootElement.GetProperty("plugins").EnumerateArray()
            .Where(p => p.GetProperty("source").ValueKind == JsonValueKind.Object)
            .ToList();
        Assert.NotEmpty(companions);
        foreach (var plugin in companions)
        {
            var name = plugin.GetProperty("name").GetString();
            foreach (var skill in plugin.GetProperty("skills").EnumerateArray().Select(s => s.GetString()!.TrimStart('.', '/')))
            {
                Assert.Contains($"sforge/plugins/{name}/{skill}/SKILL.md", entries);
            }
        }
    }

    [Fact]
    [Trait("AC", "offline-package.forward-slashes")]
    public void test_offline_package_forward_slashes_NamesEveryEntryWithForwardSlashes()
    {
        using var zip = ZipFile.OpenRead(BuildPackage());

        // APPNOTE 4.4.17: the path separator in a zip entry name is '/'; a backslash breaks non-Windows extractors.
        var withBackslash = zip.Entries.Select(e => e.FullName).Where(n => n.Contains('\\')).ToList();

        Assert.NotEmpty(zip.Entries);
        Assert.True(withBackslash.Count == 0,
            $"{withBackslash.Count} of {zip.Entries.Count} entry names hold a backslash, for example: {string.Join(", ", withBackslash.Take(5))}");
    }

    // Runs the script with a stub CLI and glab and a one-file app zip; returns the zip it names.
    private string BuildPackage()
    {
        var stub = BuildStubExe();
        var app = Path.Combine(_root, "app.zip");
        using (var archive = ZipFile.Open(app, ZipArchiveMode.Create))
        {
            using var writer = new StreamWriter(archive.CreateEntry("sforge-app.exe").Open());
            writer.Write("stub");
        }

        var output = Path.Combine(_root, "out");
        var run = Run.Tool("powershell.exe", Paths.PluginRoot,
        [
            "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File",
            Path.Combine(Paths.PluginRoot, "scripts", "New-OfflinePackage.ps1"),
            "-CliPath", stub, "-AllowUnverifiedCli",
            "-GlabPath", stub, "-AllowUnverifiedGlab",
            "-AppPath", app, "-AllowUnverifiedApp",
            "-OutDir", output,
        ]);

        Assert.True(run.ExitCode == 0, run.Output);
        var line = run.Output.Split('\n').Select(l => l.Trim()).Single(l => l.StartsWith("Package: ", StringComparison.Ordinal));
        return line["Package: ".Length..];
    }

    // A console program that prints a version, built with Windows PowerShell's Add-Type.
    private string BuildStubExe()
    {
        var source = Path.Combine(_root, "stub.cs");
        File.WriteAllText(source, """public static class P { public static void Main() { System.Console.WriteLine("0.0.0-test"); } }""");
        var exe = Path.Combine(_root, "stub.exe");
        var result = Run.Tool("powershell.exe", _root,
            ["-NoProfile", "-NonInteractive", "-Command", $"Add-Type -Path '{source}' -OutputType ConsoleApplication -OutputAssembly '{exe}'"]);
        return File.Exists(exe) ? exe : throw new InvalidOperationException("Cannot build the stub exe: " + result.Output);
    }
}
