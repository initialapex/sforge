namespace Sforge.Scripts.Tests;

/// <summary>
/// The offline package's Install.ps1, run against a fake <c>claude</c> command that keeps its registered marketplaces in
/// a file, with a profile and a local app data folder of its own.
/// </summary>
public sealed class OfflineInstallTests : IDisposable
{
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

    private readonly string _root = Path.Combine(Path.GetTempPath(), "sforge-offline-" + Guid.NewGuid().ToString("N")[..8]);

    public OfflineInstallTests()
    {
        Directory.CreateDirectory(Profile);
        Directory.CreateDirectory(Local);
        Directory.CreateDirectory(FakeBin);
        File.WriteAllText(Path.Combine(FakeBin, "claude.ps1"), FakeClaude);

        // The package: Install.ps1 next to a sforge folder with the plugin manifest and a sforge.exe that prints a version.
        Directory.CreateDirectory(PackageRoot);
        File.Copy(Path.Combine(Paths.PluginRoot, "scripts", "offline", "Install.ps1"), Path.Combine(PackageRoot, "Install.ps1"));
        WritePlugin(Package);
    }

    private string Profile => Path.Combine(_root, "profile");

    private string Local => Path.Combine(_root, "local");

    private string FakeBin => Path.Combine(_root, "bin");

    private string PackageRoot => Path.Combine(_root, "package");

    private string Package => Path.Combine(PackageRoot, "sforge");

    private string State => Path.Combine(_root, "marketplaces.txt");

    private string NewDefault => Path.Combine(Profile, ".sforge", "marketplace");

    private string OldDefault => Path.Combine(Local, "sforge", "marketplace");

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }

    private static void WritePlugin(string folder)
    {
        Directory.CreateDirectory(Path.Combine(folder, ".claude-plugin"));
        File.WriteAllText(Path.Combine(folder, ".claude-plugin", "plugin.json"), """{"name":"sforge","version":"0.0.0"}""");
        File.WriteAllText(Path.Combine(folder, ".claude-plugin", "marketplace.json"), """{"name":"sforge","plugins":[{"name":"sforge","source":"./"}]}""");
        Directory.CreateDirectory(Path.Combine(folder, "tools"));
        StubExe.CopyTo(Path.Combine(folder, "tools", "sforge.exe"));
    }

    private RunResult Install(params string[] arguments) =>
        Run.Tool("powershell.exe", _root,
            ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(PackageRoot, "Install.ps1"), .. arguments],
            new Dictionary<string, string>
            {
                ["USERPROFILE"] = Profile,
                ["LOCALAPPDATA"] = Local,
                ["FAKE_CLAUDE_STATE"] = State,
                ["PATH"] = FakeBin + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH"),
            });

    private List<string> Registered() =>
        File.Exists(State) ? File.ReadAllLines(State).Where(l => l.Length > 0).ToList() : [];

    [Fact]
    [Trait("AC", "offline.default-destination")]
    public void test_offline_default_destination_InstallsUnderTheProfileFolder()
    {
        var result = Install();

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Equal("sforge|directory|" + NewDefault, Assert.Single(Registered()));
        Assert.True(File.Exists(Path.Combine(NewDefault, ".claude-plugin", "plugin.json")), result.Output);
        Assert.False(Directory.Exists(OldDefault));
    }

    [Fact]
    [Trait("AC", "offline.move-legacy")]
    public void test_offline_move_legacy_MovesAnInstallAtTheOldDefaultWithoutAsking()
    {
        WritePlugin(OldDefault);
        File.WriteAllLines(State, ["sforge|directory|" + OldDefault]);

        var result = Install();

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Equal("sforge|directory|" + NewDefault, Assert.Single(Registered()));
        Assert.Contains("plugin marketplace remove sforge", File.ReadAllText(State + ".log"));
        Assert.True(File.Exists(Path.Combine(NewDefault, ".claude-plugin", "plugin.json")), result.Output);
        Assert.False(Directory.Exists(OldDefault), result.Output);
    }

    [Fact]
    [Trait("AC", "offline.move-legacy")]
    public void test_offline_move_legacy_UninstallRemovesAnInstallAtTheOldDefault()
    {
        WritePlugin(OldDefault);
        File.WriteAllLines(State, ["sforge|directory|" + OldDefault]);

        var result = Install("-Uninstall");

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Empty(Registered());
        Assert.False(Directory.Exists(OldDefault), result.Output);
    }

    /// <summary>A console program that prints a version, built once with Windows PowerShell's Add-Type.</summary>
    private static class StubExe
    {
        private static readonly Lazy<string> Built = new(Build);

        public static void CopyTo(string path) => File.Copy(Built.Value, path, true);

        private static string Build()
        {
            var folder = Path.Combine(Path.GetTempPath(), "sforge-offline-stub-" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(folder);
            var source = Path.Combine(folder, "stub.cs");
            File.WriteAllText(source, """public static class P { public static void Main() { System.Console.WriteLine("0.0.0-test"); } }""");
            var exe = Path.Combine(folder, "sforge.exe");
            var result = Run.Tool("powershell.exe", folder,
                ["-NoProfile", "-NonInteractive", "-Command", $"Add-Type -Path '{source}' -OutputType ConsoleApplication -OutputAssembly '{exe}'"]);
            return File.Exists(exe) ? exe : throw new InvalidOperationException("Cannot build the stub sforge.exe: " + result.Output);
        }
    }
}
