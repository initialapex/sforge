using System.IO.Compression;
using System.Security.Cryptography;

namespace Sforge.Scripts.Tests;

/// <summary>
/// A throwaway user for the app installer tests: a profile, a roaming app data folder (for the Start menu), a plugin
/// tools folder holding copies of the plugin's app scripts and a sforge-app.json, a fake <c>claude</c> on the PATH, and
/// fake app zips whose sforge-app.exe only writes its arguments to a log.
/// </summary>
internal sealed class AppTestKit : IDisposable
{
    public const string Version = "9.8.7-test";

    public const string OtherVersion = "9.8.6-test";

    // A stand-in for claude: "plugin marketplace list --json" prints the registered marketplaces, "add" and "remove"
    // change them (one "name|source|path" line each), anything else only succeeds.
    private const string FakeClaude = """
        $state = $env:FAKE_CLAUDE_STATE
        Add-Content -Path ($state + '.log') -Value ($args -join ' ')
        $lines = @(if (Test-Path $state) { Get-Content $state | Where-Object { $_ } })
        $command = ($args | Select-Object -First 3) -join ' '
        if ($command -eq 'plugin marketplace list') {
            $items = @($lines | ForEach-Object { $n, $s, $p = $_ -split '\|'; [pscustomobject]@{ name = $n; source = $s; path = $p } })
            ConvertTo-Json -InputObject $items -Compress
            exit 0
        }
        if ($command -eq 'plugin marketplace add') { $lines += 'sforge|directory|' + $args[3] }
        if ($command -eq 'plugin marketplace remove') { $name = $args[3]; $lines = @($lines | Where-Object { -not $_.StartsWith($name + '|') }) }
        Set-Content -Path $state -Value $lines
        exit 0
        """;

    public AppTestKit()
    {
        Directory.CreateDirectory(Profile);
        Directory.CreateDirectory(AppData);
        Directory.CreateDirectory(Local);
        Directory.CreateDirectory(FakeBin);
        Directory.CreateDirectory(Server);
        Directory.CreateDirectory(Tools);
        File.WriteAllText(Path.Combine(FakeBin, "claude.ps1"), FakeClaude);
        CopyAppScripts(Tools);
    }

    public string Root { get; } = Path.Combine(Path.GetTempPath(), "sforge-app-" + Guid.NewGuid().ToString("N")[..8]);

    public string Profile => Path.Combine(Root, "profile");

    public string AppData => Path.Combine(Root, "roaming");

    public string Local => Path.Combine(Root, "local");

    public string FakeBin => Path.Combine(Root, "bin");

    /// <summary>Where the "release assets" live; the manifest's url points here with a file: URL.</summary>
    public string Server => Path.Combine(Root, "server");

    /// <summary>The tools folder of a plugin: Install-SforgeApp.ps1, Open-SforgeApp.ps1 and sforge-app.json.</summary>
    public string Tools => Path.Combine(Root, "plugin", "tools");

    public string State => Path.Combine(Root, "marketplaces.txt");

    public string StubLog => Path.Combine(Root, "app-started.txt");

    public string DataRoot => Path.Combine(Profile, ".sforge", "app");

    public string VersionsRoot => Path.Combine(DataRoot, "versions");

    public string Shortcut => Path.Combine(AppData, "Microsoft", "Windows", "Start Menu", "Programs", "sforge.lnk");

    public string ExeOf(string version) => Path.Combine(VersionsRoot, version, "sforge-app.exe");

    public static void CopyAppScripts(string tools)
    {
        Directory.CreateDirectory(tools);
        foreach (var name in new[] { "Install-SforgeApp.ps1", "Open-SforgeApp.ps1" })
        {
            File.Copy(Path.Combine(Paths.PluginRoot, "tools", name), Path.Combine(tools, name), overwrite: true);
        }
    }

    /// <summary>Builds the release asset of a version in <see cref="Server"/>; returns its path.</summary>
    public string MakeZip(string version)
    {
        var content = Path.Combine(Root, "content-" + version);
        Directory.CreateDirectory(Path.Combine(content, "web"));
        StubApp.CopyTo(Path.Combine(content, "sforge-app.exe"));
        File.WriteAllText(Path.Combine(content, "web", "index.html"), "<!doctype html><title>" + version + "</title>");
        var zip = Path.Combine(Server, $"sforge-app-v{version}-win-x64.zip");
        if (File.Exists(zip))
        {
            File.Delete(zip);
        }

        ZipFile.CreateFromDirectory(content, zip);
        return zip;
    }

    /// <summary>Copies the stub program (it only logs its arguments) to a path, for example as a plugin's sforge.exe.</summary>
    public static void CopyStubTo(string path) => StubApp.CopyTo(path);

    public static string Sha256(string file) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));

    /// <summary>Writes tools\sforge-app.json pinning a version with a hash; the url is a file: URL into <see cref="Server"/>.</summary>
    public void Pin(string version, string sha256, string? tools = null)
    {
        var url = new Uri(Path.Combine(Server, "sforge-app-v{version}-win-x64.zip")).AbsoluteUri.Replace("%7Bversion%7D", "{version}", StringComparison.Ordinal);
        var json = $$"""{"version":"{{version}}","url":"{{url}}","sha256":"{{sha256}}"}""";
        File.WriteAllText(Path.Combine(tools ?? Tools, "sforge-app.json"), json);
    }

    /// <summary>Makes the asset of a version and pins it with its real hash; returns the zip path.</summary>
    public string PinBuilt(string version, string? tools = null)
    {
        var zip = MakeZip(version);
        Pin(version, Sha256(zip), tools);
        return zip;
    }

    public void RegisterMarketplace(string source, string path) => File.WriteAllLines(State, [$"sforge|{source}|{path}"]);

    public Dictionary<string, string> Environment() => new()
    {
        ["USERPROFILE"] = Profile,
        ["APPDATA"] = AppData,
        ["LOCALAPPDATA"] = Local,
        ["FAKE_CLAUDE_STATE"] = State,
        ["SFORGE_APP_STUB_LOG"] = StubLog,
        ["PATH"] = FakeBin + Path.PathSeparator + System.Environment.GetEnvironmentVariable("PATH"),
    };

    public RunResult Script(string script, string workingDirectory, params string[] arguments) =>
        Run.Tool("powershell.exe", workingDirectory,
            ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", script, .. arguments], Environment());

    public RunResult InstallApp(params string[] arguments) => Script(Path.Combine(Tools, "Install-SforgeApp.ps1"), Root, arguments);

    public RunResult OpenApp(string workingDirectory, params string[] arguments) =>
        Script(Path.Combine(Tools, "Open-SforgeApp.ps1"), workingDirectory, arguments);

    /// <summary>The target of a shortcut, read with WScript.Shell; empty when there is no shortcut.</summary>
    public string ShortcutTarget()
    {
        if (!File.Exists(Shortcut))
        {
            return string.Empty;
        }

        var result = Run.Tool("powershell.exe", Root,
            ["-NoProfile", "-NonInteractive", "-Command", $"(New-Object -ComObject WScript.Shell).CreateShortcut('{Shortcut}').TargetPath"]);
        return result.Output.Trim();
    }

    /// <summary>The arguments the stub app was started with, waiting up to 10 s for it to write them.</summary>
    public string[] StartedArguments()
    {
        for (var i = 0; i < 100 && !File.Exists(StubLog); i++)
        {
            Thread.Sleep(100);
        }

        Thread.Sleep(200);
        return File.Exists(StubLog) ? File.ReadAllLines(StubLog) : [];
    }

    public static bool SamePath(string a, string b) =>
        string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, true);
        }
        catch (IOException)
        {
            // The stub app may still run for a moment; the folder is in the temp folder.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>A window-less program that appends each argument as a line to %SFORGE_APP_STUB_LOG%.</summary>
    private static class StubApp
    {
        private static readonly Lazy<string> Built = new(Build);

        public static void CopyTo(string path) => File.Copy(Built.Value, path, true);

        private static string Build()
        {
            var folder = Path.Combine(Path.GetTempPath(), "sforge-app-stub-" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(folder);
            var source = Path.Combine(folder, "stub.cs");
            File.WriteAllText(source, """
                public static class P
                {
                    public static void Main(string[] args)
                    {
                        var log = System.Environment.GetEnvironmentVariable("SFORGE_APP_STUB_LOG");
                        if (!string.IsNullOrEmpty(log)) { System.IO.File.AppendAllLines(log, args); }
                    }
                }
                """);
            var exe = Path.Combine(folder, "sforge-app.exe");
            var result = Run.Tool("powershell.exe", folder,
                ["-NoProfile", "-NonInteractive", "-Command", $"Add-Type -Path '{source}' -OutputType WindowsApplication -OutputAssembly '{exe}'"]);
            return File.Exists(exe) ? exe : throw new InvalidOperationException("Cannot build the stub sforge-app.exe: " + result.Output);
        }
    }
}
