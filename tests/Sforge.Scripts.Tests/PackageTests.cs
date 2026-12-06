namespace Sforge.Scripts.Tests;

/// <summary>The release package script (skills/release-package/scripts/New-ReleasePackage.ps1) against temporary repositories.</summary>
public sealed class PackageTests
{
    private const string OnePlatform = """
        @{
            Name  = 'App'
            Files = @(
                @{ From = 'App\bin\x64\Release\*.exe'; To = '' }
                @{ From = 'App\bin\x64\Release\*.dll'; To = '' }
                @{ From = 'config'; To = 'config' }
            )
        }

        """;

    private const string TwoPlatforms = """
        @{
            Name      = 'App'
            Platforms = @('x86', 'x64')
            Files     = @(
                @{ From = 'App\bin\{Platform}\Release\*.exe'; To = '' }
                @{ From = 'App\bin\{Platform}\Release\*.dll'; To = 'lib' }
            )
        }

        """;

    [Fact]
    [Trait("AC", "package.from-tag")]
    public void FromTag_WritesTheListedFilesIntoDist()
    {
        using var repo = new PackageRepo();
        repo.Config(OnePlatform);
        repo.Repo.Tag("v1.2.0");

        var run = repo.Package();

        Assert.True(run.ExitCode == 0, run.Output);
        var zip = Assert.Single(PackageRepo.Packages(run));
        PackagePaths.SamePath(Path.Combine(repo.Dist, "App-v1.2.0.zip"), zip);
        Assert.Equal(["App.exe", "Lib.dll", "config/app.json", "config/sub/more.json"], PackageRepo.Entries(zip));
        Assert.Equal(string.Empty, repo.Repo.Git("status", "--porcelain"));
    }

    [Fact]
    [Trait("AC", "package.from-tag")]
    public void FromTag_PutsAFileMatchedTwiceInOnce_AndASecondRunReplacesTheZip()
    {
        using var repo = new PackageRepo();
        repo.Config("""
            @{ Name = 'App'; Files = @( @{ From = 'App\bin\x64\Release\App.exe'; To = '' }, @{ From = 'App\bin\x64\Release\*.exe'; To = '' } ) }

            """);
        repo.Repo.Tag("v1.2.0");

        var first = repo.Package();
        Assert.True(first.ExitCode == 0, first.Output);
        var zip = Assert.Single(PackageRepo.Packages(first));
        Assert.Equal(["App.exe"], PackageRepo.Entries(zip));

        var second = repo.Package();
        Assert.True(second.ExitCode == 0, second.Output);
        Assert.Equal(["App.exe"], PackageRepo.Entries(Assert.Single(PackageRepo.Packages(second))));
    }

    [Fact]
    [Trait("AC", "package.version-order")]
    public void Version_HighestTagOnHead_ThenVersionParameter()
    {
        using var repo = new PackageRepo();
        repo.Config(OnePlatform);
        repo.Repo.Tag("v1.2.0-rc1");
        repo.Repo.Tag("v1.2.0");
        var output = Path.Combine(repo.Root, "out");

        var byTag = repo.Package("-OutputDirectory", output);
        Assert.True(byTag.ExitCode == 0, byTag.Output);
        PackagePaths.SamePath(Path.Combine(output, "App-v1.2.0.zip"), Assert.Single(PackageRepo.Packages(byTag)));

        var byParameter = repo.Package("-OutputDirectory", output, "-Version", "v1.3.0-beta2");
        Assert.True(byParameter.ExitCode == 0, byParameter.Output);
        PackagePaths.SamePath(Path.Combine(output, "App-v1.3.0-beta2.zip"), Assert.Single(PackageRepo.Packages(byParameter)));

        var invalid = repo.Package("-OutputDirectory", output, "-Version", "1.2");
        Assert.NotEqual(0, invalid.ExitCode);
    }

    [Fact]
    [Trait("AC", "package.version-order")]
    public void Version_AfterATag_TheGeneratorNextToItGivesTheVersion()
    {
        using var repo = new PackageRepo(withGenerator: true);
        repo.Config(OnePlatform);
        repo.Repo.Tag("v1.2.0");
        var head = repo.Repo.Commit("after the tag");

        var run = repo.Package();

        Assert.True(run.ExitCode == 0, run.Output);
        PackagePaths.SamePath(Path.Combine(repo.Dist, $"App-v1.2.0-1-g{head[..7]}.zip"), Assert.Single(PackageRepo.Packages(run)));
    }

    [Fact]
    [Trait("AC", "package.version-order")]
    public void Version_NoTagAndNoGenerator_Fails()
    {
        using var repo = new PackageRepo();
        repo.Config(OnePlatform);
        repo.Repo.Tag("v1.2.0");
        repo.Repo.Commit("after the tag");

        var run = repo.Package();

        Assert.NotEqual(0, run.ExitCode);
        Assert.Contains("no version tag", run.Output, StringComparison.Ordinal);
        Assert.False(Directory.Exists(repo.Dist) && Directory.EnumerateFiles(repo.Dist).Any(), "a zip was written");
    }

    [Theory]
    [Trait("AC", "package.dot-form-tags")]
    [InlineData("v1.2.0-alpha.2", "App-v1.2.0-alpha.2.zip")]
    [InlineData("v1.2.0-alpha3", "App-v1.2.0-alpha3.zip")]
    public void PreReleaseTags_InBothForms_NameTheZip(string tag, string expected)
    {
        using var repo = new PackageRepo();
        repo.Config(OnePlatform);
        repo.Repo.Tag(tag);

        var run = repo.Package();

        Assert.True(run.ExitCode == 0, run.Output);
        PackagePaths.SamePath(Path.Combine(repo.Dist, expected), Assert.Single(PackageRepo.Packages(run)));
    }

    [Fact]
    [Trait("AC", "package.platforms")]
    public void Platforms_OneZipEach_WithThatPlatformsFiles()
    {
        using var repo = new PackageRepo();
        repo.Config(TwoPlatforms);
        repo.Repo.Tag("v1.2.0");

        var run = repo.Package();

        Assert.True(run.ExitCode == 0, run.Output);
        var zips = PackageRepo.Packages(run);
        Assert.Equal(2, zips.Count);
        PackagePaths.SamePath(Path.Combine(repo.Dist, "App-v1.2.0-x86.zip"), zips[0]);
        PackagePaths.SamePath(Path.Combine(repo.Dist, "App-v1.2.0-x64.zip"), zips[1]);
        Assert.Equal(["App.exe", "lib/Lib.dll"], PackageRepo.Entries(zips[0]));
        Assert.Equal("exe x86\n", PackageRepo.EntryText(zips[0], "App.exe").Replace("\r\n", "\n", StringComparison.Ordinal));
        Assert.Equal("exe x64\n", PackageRepo.EntryText(zips[1], "App.exe").Replace("\r\n", "\n", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("AC", "package.platforms")]
    public void Platforms_OneListed_NoSuffix()
    {
        using var repo = new PackageRepo();
        repo.Config(TwoPlatforms.Replace("@('x86', 'x64')", "@('x64')", StringComparison.Ordinal));
        repo.Repo.Tag("v1.2.0");

        var run = repo.Package();

        Assert.True(run.ExitCode == 0, run.Output);
        PackagePaths.SamePath(Path.Combine(repo.Dist, "App-v1.2.0.zip"), Assert.Single(PackageRepo.Packages(run)));
    }

    [Fact]
    [Trait("AC", "package.refusals")]
    public void Refuses_UncommittedChangesInTrackedFiles_ButNotUntrackedFiles()
    {
        using var repo = new PackageRepo();
        repo.Config(OnePlatform);
        repo.Repo.Tag("v1.2.0");

        repo.Repo.Write("new.txt", "x\n");
        var untracked = repo.Package();
        Assert.True(untracked.ExitCode == 0, untracked.Output);
        File.Delete(Path.Combine(repo.Root, "new.txt"));
        Directory.Delete(repo.Dist, recursive: true);

        repo.Repo.Write("config/app.json", "{ \"changed\": true }\n");
        var dirty = repo.Package();
        Assert.NotEqual(0, dirty.ExitCode);
        Assert.False(Directory.Exists(repo.Dist), "a zip was written");
    }

    [Fact]
    [Trait("AC", "package.refusals")]
    public void Refuses_APlatformThatWasNotBuilt_AndWritesNoZipOfTheRun()
    {
        using var repo = new PackageRepo();
        repo.Config(TwoPlatforms);
        repo.Repo.Tag("v1.2.0");
        Directory.Delete(Path.Combine(repo.Root, "App", "bin", "x86"), recursive: true);

        var run = repo.Package();

        Assert.NotEqual(0, run.ExitCode);
        Assert.False(Directory.Exists(repo.Dist) && Directory.EnumerateFiles(repo.Dist).Any(), "a zip was written");
    }

    [Theory]
    [Trait("AC", "package.refusals")]
    [InlineData("@{ Name = 'App'; Files = @( @{ From = 'App\\bin\\{Config}\\*.exe'; To = '' } ) }")]
    [InlineData("@{ Name = 'App'; Files = @( @{ From = 'App\\bin\\{Platform}\\Release\\*.exe'; To = '' } ) }")]
    [InlineData("@{ Name = 'App'; Files = @( @{ From = 'App\\bin\\x64\\Release\\App.exe'; To = '' }, @{ From = 'App\\bin\\x86\\Release\\App.exe'; To = '' } ) }")]
    [InlineData("@{ Name = 'My App'; Files = @( @{ From = 'App\\bin\\x64\\Release\\*.exe'; To = '' } ) }")]
    [InlineData("@{ Name = 'App'; Files = @() }")]
    [InlineData("@{ Name = (Get-Date).ToString('yyyy'); Files = @( @{ From = 'App\\bin\\x64\\Release\\*.exe'; To = '' } ) }")]
    [InlineData("'App'")]
    public void Refuses_AnInvalidConfiguration(string psd1)
    {
        using var repo = new PackageRepo();
        repo.Config(psd1 + "\n");
        repo.Repo.Tag("v1.2.0");

        var run = repo.Package();

        Assert.NotEqual(0, run.ExitCode);
        Assert.False(Directory.Exists(repo.Dist) && Directory.EnumerateFiles(repo.Dist).Any(), "a zip was written");
    }

    [Fact]
    [Trait("AC", "package.version-line")]
    public void BundledScript_CarriesItsVersionLine_AndNamesItsConfiguration()
    {
        var text = File.ReadAllText(PackagePaths.Script);

        Assert.Matches(@"(?m)^# sforge-script: New-ReleasePackage\.ps1 1\.2\.0\r?$", text);
        Assert.Contains("package.psd1", text, StringComparison.Ordinal);
    }
}
