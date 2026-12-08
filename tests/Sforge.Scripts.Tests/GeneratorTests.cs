using System.Text;
using System.Text.RegularExpressions;

namespace Sforge.Scripts.Tests;

/// <summary>Update-GitVersion.ps1: the version it computes from the tags and the files it writes.</summary>
public sealed class GeneratorTests
{
    [Fact]
    [Trait("AC", "generator.version-states")]
    public void Version_FollowsTheTagsAndTheWorkingTree()
    {
        using var repo = new TempRepo();
        repo.Commit("first");
        Assert.Equal("0.1.0-unknown", repo.Version());

        repo.Tag("v1.2.3");
        Assert.Equal("1.2.3", repo.Version());

        repo.Write("untracked.txt", "new\n");
        Assert.Equal("1.2.3", repo.Version());

        repo.Write("file.txt", "edited\n");
        Assert.Equal("1.2.3-dirty", repo.Version());

        repo.Commit();
        var head = repo.Commit();
        Assert.Equal($"1.2.3-2-g{head[..7]}", repo.Version());
    }

    [Fact]
    [Trait("AC", "generator.version-states")]
    public void Version_TakesTheHighestTagNotTheNearest()
    {
        using var repo = new TempRepo();
        repo.Commit();
        repo.Tag("v1.3.0-alpha1");
        repo.Commit();
        repo.Tag("v1.3.0-beta2");
        repo.Commit();
        repo.Tag("v1.3.0-rc1");
        var head = repo.Commit();
        repo.Tag("v1.2.9");

        Assert.Equal($"1.3.0-rc1-1-g{head[..7]}", repo.Version());
    }

    [Fact]
    [Trait("AC", "generator.version-states")]
    public void Version_IgnoresTagsOfOtherForms()
    {
        using var repo = new TempRepo();
        repo.Commit();
        repo.Tag("1.4.0");
        repo.Tag("v1.4");

        Assert.Equal("0.1.0-unknown", repo.Version());
    }

    [Fact]
    [Trait("AC", "generator.dot-form-tags")]
    public void Version_CountsDotFormPreReleaseTags()
    {
        using var repo = new TempRepo();
        repo.Commit();
        repo.Tag("v0.1.0-alpha.2");
        Assert.Equal("0.1.0-alpha.2", repo.Version());

        repo.Commit();
        repo.Tag("v0.1.0-alpha3");
        Assert.Equal("0.1.0-alpha3", repo.Version());
    }

    [Fact]
    [Trait("AC", "generator.dot-form-tags")]
    public void Version_ComparesTheTwoFormsByNumber()
    {
        using var repo = new TempRepo();
        repo.Commit();
        repo.Tag("v0.1.0-alpha3");
        var head = repo.Commit();
        repo.Tag("v0.1.0-alpha.2");

        Assert.Equal($"0.1.0-alpha3-1-g{head[..7]}", repo.Version());
    }

    [Fact]
    [Trait("AC", "generator.txt-output")]
    public void Txt_IsThePlainVersionWrittenOnlyWhenItChanges()
    {
        using var repo = new TempRepo();
        repo.Commit();
        repo.Tag("v1.2.3");

        var first = repo.Generator("-OutputPath", "out/version.txt");
        Assert.True(first.ExitCode == 0, first.Output);
        Assert.EndsWith("(written)", first.Output.Trim());
        var path = Path.Combine(repo.Root, "out", "version.txt");
        Assert.Equal(Encoding.ASCII.GetBytes("1.2.3\n"), File.ReadAllBytes(path));

        var written = File.GetLastWriteTimeUtc(path);
        Thread.Sleep(50);
        var second = repo.Generator("-OutputPath", "out/version.txt");
        Assert.True(second.ExitCode == 0, second.Output);
        Assert.EndsWith("(unchanged)", second.Output.Trim());
        Assert.Equal(written, File.GetLastWriteTimeUtc(path));
    }

    [Fact]
    [Trait("AC", "generator.txt-output")]
    public void Txt_AndHeader_InOneCallCarryTheSameVersion()
    {
        using var repo = new TempRepo();
        repo.Commit();
        repo.Tag("v1.2.3");

        var result = repo.Generator("-OutputPath", "a.txt,b.h");
        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Equal("1.2.3\n", repo.Read("a.txt"));
        Assert.Contains("#define VERSION_STRING \"1.2.3\"", repo.Read("b.h"), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("AC", "generator.header-output")]
    public void Header_HasTheMacrosWithThePrefix()
    {
        using var repo = new TempRepo();
        repo.Commit();
        repo.Tag("v1.2.3");
        var head = repo.Commit();

        var result = repo.Generator("-OutputPath", "version.h", "-Prefix", "APP_");
        Assert.True(result.ExitCode == 0, result.Output);
        var header = repo.Read("version.h");
        Assert.Contains("#define APP_VERSION_MAJOR 1", header, StringComparison.Ordinal);
        Assert.Contains("#define APP_VERSION_MINOR 2", header, StringComparison.Ordinal);
        Assert.Contains("#define APP_VERSION_PATCH 3", header, StringComparison.Ordinal);
        Assert.Contains("#define APP_VERSION_BUILD 0", header, StringComparison.Ordinal);
        Assert.Contains($"#define APP_VERSION_STRING \"1.2.3-1-g{head[..7]}\"", header, StringComparison.Ordinal);
        Assert.Contains("#define APP_VERSION_NUMERIC_STRING \"1.2.3.0\"", header, StringComparison.Ordinal);
        Assert.Matches(new Regex(@"#ifndef (\w+)\s+#define \1"), header);
    }

    [Fact]
    [Trait("AC", "generator.header-output")]
    public void CSharp_HasTheAssemblyAttributes()
    {
        using var repo = new TempRepo();
        repo.Commit();
        repo.Tag("v1.2.3");
        var head = repo.Commit();

        var result = repo.Generator("-OutputPath", "GitVersion.g.cs");
        Assert.True(result.ExitCode == 0, result.Output);
        var code = repo.Read("GitVersion.g.cs");
        Assert.Contains("AssemblyVersion(\"1.2.3.0\")", code, StringComparison.Ordinal);
        Assert.Contains("AssemblyFileVersion(\"1.2.3.0\")", code, StringComparison.Ordinal);
        Assert.Contains($"AssemblyInformationalVersion(\"1.2.3-1-g{head[..7]}\")", code, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("AC", "generator.header-output")]
    public void UnsupportedType_FailsAndNamesTheSupportedTypes()
    {
        using var repo = new TempRepo();
        repo.Commit();

        var result = repo.Generator("-OutputPath", "version.ini");
        Assert.Equal(1, result.ExitCode);
        Assert.Contains(".cs, .h, .hpp, .txt", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("AC", "generator.version-lines")]
    public void EveryBundledScript_CarriesItsVersionLine()
    {
        foreach (var name in Paths.ScriptNames)
        {
            var path = Path.Combine(Paths.ScriptsFolder, name);
            Assert.True(File.Exists(path), "Missing bundled script: " + path);
            Assert.Contains($"sforge-script: {name} 1.2.0", File.ReadAllText(path), StringComparison.Ordinal);
        }
    }
}
