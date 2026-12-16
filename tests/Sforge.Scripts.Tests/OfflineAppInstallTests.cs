namespace Sforge.Scripts.Tests;

/// <summary>
/// The offline package's Install.ps1 with the app: a package folder holding Install.ps1, the plugin in sforge\ (with
/// the app scripts and sforge-app.json in its tools folder) and the pinned app zip in app\, run against a fake claude.
/// </summary>
public sealed class OfflineAppInstallTests : IDisposable
{
    private readonly AppTestKit _kit = new();

    public OfflineAppInstallTests()
    {
        Directory.CreateDirectory(Path.Combine(Plugin, ".claude-plugin"));
        File.WriteAllText(Path.Combine(Plugin, ".claude-plugin", "plugin.json"), """{"name":"sforge","version":"0.0.0"}""");
        File.WriteAllText(Path.Combine(Plugin, ".claude-plugin", "marketplace.json"), """{"name":"sforge","plugins":[{"name":"sforge","source":"./"}]}""");
        var tools = Path.Combine(Plugin, "tools");
        AppTestKit.CopyAppScripts(tools);
        AppTestKit.CopyStubTo(Path.Combine(tools, "sforge.exe"));
        File.Copy(Path.Combine(Paths.PluginRoot, "scripts", "offline", "Install.ps1"), Path.Combine(PackageRoot, "Install.ps1"));

        var zip = _kit.PinBuilt(AppTestKit.Version, tools);
        Directory.CreateDirectory(AppFolder);
        File.Copy(zip, Path.Combine(AppFolder, Path.GetFileName(zip)));
    }

    private string PackageRoot => Path.Combine(_kit.Root, "package");

    private string Plugin => Path.Combine(PackageRoot, "sforge");

    private string AppFolder => Path.Combine(PackageRoot, "app");

    private string Marketplace => Path.Combine(_kit.Profile, ".sforge", "marketplace");

    public void Dispose() => _kit.Dispose();

    private RunResult Install(params string[] arguments) => _kit.Script(Path.Combine(PackageRoot, "Install.ps1"), _kit.Root, arguments);

    [Fact]
    [Trait("AC", "offline.install-app")]
    public void test_offline_install_app_InstallsThePluginAndTheApp()
    {
        var result = Install();

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.True(File.Exists(Path.Combine(Marketplace, ".claude-plugin", "plugin.json")), result.Output);
        Assert.True(File.Exists(_kit.ExeOf(AppTestKit.Version)), result.Output);
        Assert.True(AppTestKit.SamePath(_kit.ExeOf(AppTestKit.Version), _kit.ShortcutTarget()), result.Output);
        Assert.Contains(AppTestKit.Version, result.Output);
    }

    [Fact]
    [Trait("AC", "offline.install-app")]
    public void test_offline_install_app_SkipAppInstallsOnlyThePlugin()
    {
        var result = Install("-SkipApp");

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.True(File.Exists(Path.Combine(Marketplace, ".claude-plugin", "plugin.json")), result.Output);
        Assert.False(Directory.Exists(_kit.VersionsRoot), result.Output);
        Assert.False(File.Exists(_kit.Shortcut), result.Output);
    }

    [Fact]
    [Trait("AC", "offline.install-app")]
    public void test_offline_install_app_PackageWithoutAppSaysSo()
    {
        Directory.Delete(AppFolder, true);

        var result = Install();

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.True(File.Exists(Path.Combine(Marketplace, ".claude-plugin", "plugin.json")), result.Output);
        Assert.False(Directory.Exists(_kit.VersionsRoot), result.Output);
        Assert.Contains("no app", result.Output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("AC", "offline.uninstall-app")]
    public void test_offline_uninstall_app_RemovesPluginAndAppAndKeepsTheData()
    {
        Assert.True(Install().ExitCode == 0);
        var recording = Path.Combine(_kit.DataRoot, "recordings", "2026-12-16.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(recording)!);
        File.WriteAllText(recording, "{}");

        var result = Install("-Uninstall");

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.False(File.Exists(_kit.State) && File.ReadAllLines(_kit.State).Any(l => l.Length > 0), result.Output);
        Assert.False(Directory.Exists(Marketplace), result.Output);
        Assert.False(Directory.Exists(_kit.VersionsRoot), result.Output);
        Assert.False(File.Exists(_kit.Shortcut), result.Output);
        Assert.True(File.Exists(recording), result.Output);
        Assert.Contains(_kit.DataRoot, result.Output, StringComparison.OrdinalIgnoreCase);
    }
}
