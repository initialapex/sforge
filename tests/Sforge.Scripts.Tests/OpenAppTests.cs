namespace Sforge.Scripts.Tests;

/// <summary>
/// tools\Open-SforgeApp.ps1, the script behind /sforge:app: opens the repository's main checkout in the pinned app,
/// installing it first when the plugin came from GitHub, never downloading when it came from the offline package.
/// </summary>
public sealed class OpenAppTests : IDisposable
{
    private readonly AppTestKit _kit = new();
    private readonly TempRepo _repo = new(withScripts: false);

    public OpenAppTests()
    {
        _repo.Commit("first");
        _repo.Git("worktree", "add", "-q", Worktree, "-b", "feat/x");
    }

    private string Worktree => Path.Combine(_kit.Root, "wt");

    public void Dispose()
    {
        _repo.Dispose();
        _kit.Dispose();
    }

    private string? RepoArgument(string[] arguments)
    {
        var index = Array.IndexOf(arguments, "--repo");
        return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
    }

    private void InstallPinned(string version)
    {
        var zip = _kit.PinBuilt(version);
        var install = _kit.InstallApp("-SourcePath", zip);
        Assert.True(install.ExitCode == 0, install.Output);
    }

    [Fact]
    [Trait("AC", "app-skill.open")]
    public void test_app_skill_open_StartsTheAppOnTheMainCheckoutFromAWorktree()
    {
        InstallPinned(AppTestKit.Version);
        _kit.RegisterMarketplace("git", string.Empty);

        var result = _kit.OpenApp(Worktree);

        Assert.True(result.ExitCode == 0, result.Output);
        var repo = RepoArgument(_kit.StartedArguments());
        Assert.True(repo is not null && AppTestKit.SamePath(_repo.Root, repo), result.Output + " started with: " + repo);
    }

    [Fact]
    [Trait("AC", "app-skill.online-install")]
    public void test_app_skill_online_install_InstallsThePinnedVersionThenStartsIt()
    {
        _kit.PinBuilt(AppTestKit.Version);
        _kit.RegisterMarketplace("git", string.Empty);

        var result = _kit.OpenApp(_repo.Root);

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.True(File.Exists(_kit.ExeOf(AppTestKit.Version)), result.Output);
        var repo = RepoArgument(_kit.StartedArguments());
        Assert.True(repo is not null && AppTestKit.SamePath(_repo.Root, repo), result.Output);
    }

    [Fact]
    [Trait("AC", "app-skill.offline-mismatch")]
    public void test_app_skill_offline_mismatch_StartsTheInstalledVersionWithoutDownloading()
    {
        InstallPinned(AppTestKit.OtherVersion);
        _kit.PinBuilt(AppTestKit.Version);
        _kit.RegisterMarketplace("directory", Path.Combine(_kit.Profile, ".sforge", "marketplace"));

        var result = _kit.OpenApp(_repo.Root);

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.False(Directory.Exists(Path.Combine(_kit.VersionsRoot, AppTestKit.Version)), result.Output);
        var repo = RepoArgument(_kit.StartedArguments());
        Assert.True(repo is not null && AppTestKit.SamePath(_repo.Root, repo), result.Output);
        Assert.Contains(AppTestKit.Version, result.Output);
        Assert.Contains("Install.ps1", result.Output);
    }

    [Fact]
    [Trait("AC", "app-skill.offline-mismatch")]
    public void test_app_skill_offline_mismatch_WithNothingInstalledStartsNothing()
    {
        _kit.PinBuilt(AppTestKit.Version);
        _kit.RegisterMarketplace("directory", Path.Combine(_kit.Profile, ".sforge", "marketplace"));

        var result = _kit.OpenApp(_repo.Root);

        Assert.NotEqual(0, result.ExitCode);
        Assert.False(Directory.Exists(_kit.VersionsRoot), result.Output);
        Assert.Empty(_kit.StartedArguments());
        Assert.Contains("Install.ps1", result.Output);
    }
}
