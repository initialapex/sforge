using System.Diagnostics;

namespace Sforge.Scripts.Tests;

/// <summary>GitVersion.cmake and GitVersion.targets in real CMake and MSBuild runs.</summary>
public sealed class BuildTests
{
    private const string CMakeLists = """
        cmake_minimum_required(VERSION 3.16)
        include(${CMAKE_CURRENT_LIST_DIR}/tools/GitVersion.cmake)
        git_version(OUTPUT version.txt main/version.h)
        project(demo NONE)

        """;

    private const string Ignored = "build/\nversion.txt\nmain/version.h\nversion.h\nbin/\nobj/\n";

    private static RunResult Configure(TempRepo repo)
    {
        var ninja = Paths.Tool("ninja");
        return Run.Tool(Paths.Tool("cmake"), repo.Root, ["-S", ".", "-B", "build", "-G", "Ninja", "-DCMAKE_MAKE_PROGRAM=" + ninja]);
    }

    private static RunResult BuildAgain(TempRepo repo) => Run.Tool(Paths.Tool("cmake"), repo.Root, ["--build", "build"]);

    private static TempRepo CMakeRepo(string cmakeLists, string tag)
    {
        var repo = new TempRepo();
        repo.Write("CMakeLists.txt", cmakeLists);
        repo.Write(".gitignore", Ignored);
        repo.Commit("cmake project");
        repo.Tag(tag);
        return repo;
    }

    [Fact]
    [Trait("AC", "cmake.writes-outputs")]
    public void Configure_WritesTheTextFileAndTheHeader()
    {
        using var repo = CMakeRepo(CMakeLists, "v2.0.0");

        var result = Configure(repo);
        Assert.True(result.ExitCode == 0, "configure failed");
        Assert.Equal("2.0.0\n", repo.Read("version.txt"));
        Assert.Contains("#define VERSION_STRING \"2.0.0\"", repo.Read("main/version.h"), StringComparison.Ordinal);
        Assert.Contains(result.Output.Split('\n'), line => line.StartsWith("-- ", StringComparison.Ordinal) && line.Contains("2.0.0", StringComparison.Ordinal));
        Assert.Equal(string.Empty, repo.Git("status", "--porcelain"));
    }

    [Fact]
    [Trait("AC", "cmake.writes-outputs")]
    public void Configure_PassesThePrefix()
    {
        using var repo = CMakeRepo(CMakeLists.Replace("git_version(OUTPUT version.txt main/version.h)", "git_version(OUTPUT version.h PREFIX FW_)", StringComparison.Ordinal), "v2.0.0");

        var result = Configure(repo);
        Assert.True(result.ExitCode == 0, "configure failed");
        Assert.Contains("#define FW_VERSION_STRING \"2.0.0\"", repo.Read("version.h"), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("AC", "cmake.reconfigure-on-git-change")]
    public void Build_RerunsConfigureWhenACommitOrTagArrives()
    {
        using var repo = CMakeRepo(CMakeLists, "v2.0.0");
        Assert.True(Configure(repo).ExitCode == 0, "configure failed");

        var head = repo.Commit("next");
        var afterCommit = BuildAgain(repo);
        Assert.True(afterCommit.ExitCode == 0, "build failed");
        Assert.Contains("Re-running CMake", afterCommit.Output, StringComparison.Ordinal);
        Assert.Equal($"2.0.0-1-g{head[..7]}\n", repo.Read("version.txt"));

        repo.Tag("v2.0.1");
        var afterTag = BuildAgain(repo);
        Assert.True(afterTag.ExitCode == 0, "build failed");
        Assert.Equal("2.0.1\n", repo.Read("version.txt"));
        Assert.Contains("#define VERSION_STRING \"2.0.1\"", repo.Read("main/version.h"), StringComparison.Ordinal);

        var unchanged = BuildAgain(repo);
        Assert.True(unchanged.ExitCode == 0, "build failed");
        Assert.DoesNotContain("Re-running CMake", unchanged.Output, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("AC", "msbuild.csharp-version")]
    public void CSharpProject_CarriesTheTagVersion()
    {
        using var repo = new TempRepo();
        repo.Write(".gitignore", Ignored);
        repo.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
              <Import Project="..\tools\GitVersion.targets" />
            </Project>

            """);
        repo.Write("App/Greeter.cs", "namespace App;\n\npublic static class Greeter\n{\n    public static string Hello() => \"hello\";\n}\n");
        repo.Commit("app");
        repo.Tag("v3.1.0");

        var build = Run.Tool("dotnet", repo.Root, ["build", "App", "-nologo", "--disable-build-servers"], new Dictionary<string, string> { ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1" });
        Assert.True(build.ExitCode == 0, "dotnet build of the sample failed");

        var info = FileVersionInfo.GetVersionInfo(Path.Combine(repo.Root, "App", "bin", "Debug", "net10.0", "App.dll"));
        Assert.Equal("3.1.0.0", info.FileVersion);
        Assert.Equal("3.1.0", info.ProductVersion);
        Assert.Equal(string.Empty, repo.Git("status", "--porcelain"));
    }
}
