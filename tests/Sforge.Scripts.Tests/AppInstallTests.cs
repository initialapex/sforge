namespace Sforge.Scripts.Tests;

/// <summary>tools\Install-SforgeApp.ps1: installs, updates and removes the sforge app for the current user.</summary>
public sealed class AppInstallTests : IDisposable
{
    private readonly AppTestKit _kit = new();

    public void Dispose() => _kit.Dispose();

    [Fact]
    [Trait("AC", "app-install.fresh")]
    public void test_app_install_fresh_InstallsTheVersionAndAStartMenuShortcut()
    {
        var zip = _kit.PinBuilt(AppTestKit.Version);

        var result = _kit.InstallApp("-SourcePath", zip);

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.True(File.Exists(_kit.ExeOf(AppTestKit.Version)), result.Output);
        Assert.True(File.Exists(Path.Combine(_kit.VersionsRoot, AppTestKit.Version, "web", "index.html")), result.Output);
        Assert.True(AppTestKit.SamePath(_kit.ExeOf(AppTestKit.Version), _kit.ShortcutTarget()), result.Output);
        Assert.Contains(AppTestKit.Version, result.Output);
        Assert.Contains("WebView2", result.Output);
    }

    [Fact]
    [Trait("AC", "app-install.hash-mismatch")]
    public void test_app_install_hash_mismatch_InstallsNothing()
    {
        var zip = _kit.MakeZip(AppTestKit.Version);
        var wrong = new string('0', 64);
        _kit.Pin(AppTestKit.Version, wrong);

        var result = _kit.InstallApp("-SourcePath", zip);

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains(AppTestKit.Sha256(zip), result.Output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(wrong, result.Output, StringComparison.OrdinalIgnoreCase);
        Assert.False(Directory.Exists(Path.Combine(_kit.VersionsRoot, AppTestKit.Version)), result.Output);
        Assert.False(File.Exists(_kit.Shortcut), result.Output);
    }

    [Fact]
    [Trait("AC", "app-install.idempotent")]
    public void test_app_install_idempotent_SecondRunChangesNothingAndRestoresTheShortcut()
    {
        var zip = _kit.PinBuilt(AppTestKit.Version);
        Assert.True(_kit.InstallApp("-SourcePath", zip).ExitCode == 0);
        var marker = Path.Combine(_kit.VersionsRoot, AppTestKit.Version, "marker.txt");
        File.WriteAllText(marker, "kept");
        var written = File.GetLastWriteTimeUtc(_kit.ExeOf(AppTestKit.Version));

        var again = _kit.InstallApp("-SourcePath", zip);

        Assert.True(again.ExitCode == 0, again.Output);
        Assert.Contains("already installed", again.Output, StringComparison.OrdinalIgnoreCase);
        Assert.True(File.Exists(marker), again.Output);
        Assert.Equal(written, File.GetLastWriteTimeUtc(_kit.ExeOf(AppTestKit.Version)));
        Assert.True(AppTestKit.SamePath(_kit.ExeOf(AppTestKit.Version), _kit.ShortcutTarget()), again.Output);

        File.Delete(_kit.Shortcut);
        var restore = _kit.InstallApp("-SourcePath", zip);

        Assert.True(restore.ExitCode == 0, restore.Output);
        Assert.True(AppTestKit.SamePath(_kit.ExeOf(AppTestKit.Version), _kit.ShortcutTarget()), restore.Output);
    }

    [Fact]
    [Trait("AC", "app-install.upgrade")]
    public void test_app_install_upgrade_MovesTheShortcutAndRemovesTheOldVersionWhenItCan()
    {
        var older = _kit.PinBuilt(AppTestKit.OtherVersion);
        Assert.True(_kit.InstallApp("-SourcePath", older).ExitCode == 0);
        var newer = _kit.PinBuilt(AppTestKit.Version);

        var upgrade = _kit.InstallApp("-SourcePath", newer);

        Assert.True(upgrade.ExitCode == 0, upgrade.Output);
        Assert.True(File.Exists(_kit.ExeOf(AppTestKit.Version)), upgrade.Output);
        Assert.True(AppTestKit.SamePath(_kit.ExeOf(AppTestKit.Version), _kit.ShortcutTarget()), upgrade.Output);
        Assert.False(Directory.Exists(Path.Combine(_kit.VersionsRoot, AppTestKit.OtherVersion)), upgrade.Output);

        // Back to the other version while a file of the installed one is held open.
        var back = _kit.PinBuilt(AppTestKit.OtherVersion);
        RunResult held;
        using (File.Open(_kit.ExeOf(AppTestKit.Version), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            held = _kit.InstallApp("-SourcePath", back);
        }

        Assert.True(held.ExitCode == 0, held.Output);
        Assert.True(AppTestKit.SamePath(_kit.ExeOf(AppTestKit.OtherVersion), _kit.ShortcutTarget()), held.Output);
        Assert.True(Directory.Exists(Path.Combine(_kit.VersionsRoot, AppTestKit.Version)), held.Output);
        Assert.Contains("could not be removed", held.Output, StringComparison.OrdinalIgnoreCase);

        var later = _kit.InstallApp("-SourcePath", back);

        Assert.True(later.ExitCode == 0, later.Output);
        Assert.False(Directory.Exists(Path.Combine(_kit.VersionsRoot, AppTestKit.Version)), later.Output);
    }

    [Fact]
    [Trait("AC", "app-install.download")]
    public void test_app_install_download_DownloadsVerifiesAndInstalls()
    {
        _kit.PinBuilt(AppTestKit.Version);

        var result = _kit.InstallApp();

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.True(File.Exists(_kit.ExeOf(AppTestKit.Version)), result.Output);
        Assert.True(AppTestKit.SamePath(_kit.ExeOf(AppTestKit.Version), _kit.ShortcutTarget()), result.Output);
    }

    [Fact]
    [Trait("AC", "app-install.download")]
    public void test_app_install_download_WrongHashInstallsNothing()
    {
        _kit.MakeZip(AppTestKit.Version);
        _kit.Pin(AppTestKit.Version, new string('0', 64));

        var result = _kit.InstallApp();

        Assert.NotEqual(0, result.ExitCode);
        Assert.False(Directory.Exists(Path.Combine(_kit.VersionsRoot, AppTestKit.Version)), result.Output);
        Assert.False(File.Exists(_kit.Shortcut), result.Output);
    }

    [Fact]
    [Trait("AC", "app-install.uninstall")]
    public void test_app_install_uninstall_RemovesVersionsAndShortcutAndKeepsTheData()
    {
        Assert.True(_kit.InstallApp("-SourcePath", _kit.PinBuilt(AppTestKit.OtherVersion)).ExitCode == 0);
        var second = _kit.PinBuilt(AppTestKit.Version);
        Assert.True(_kit.InstallApp("-SourcePath", second).ExitCode == 0);
        Directory.CreateDirectory(Path.Combine(_kit.VersionsRoot, AppTestKit.OtherVersion));
        var webview = Path.Combine(_kit.DataRoot, "webview2", "Local State");
        var recording = Path.Combine(_kit.DataRoot, "recordings", "2026-12-16.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(webview)!);
        Directory.CreateDirectory(Path.GetDirectoryName(recording)!);
        File.WriteAllText(webview, "{}");
        File.WriteAllText(recording, "{}");

        var result = _kit.InstallApp("-Uninstall");

        Assert.True(result.ExitCode == 0, result.Output);
        Assert.False(Directory.Exists(_kit.VersionsRoot), result.Output);
        Assert.False(File.Exists(_kit.Shortcut), result.Output);
        Assert.True(File.Exists(webview), result.Output);
        Assert.True(File.Exists(recording), result.Output);
        Assert.Contains(_kit.DataRoot, result.Output, StringComparison.OrdinalIgnoreCase);
    }
}
