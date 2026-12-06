namespace Sforge.Scripts.Tests;

/// <summary>The package script on the output of a real build.</summary>
public sealed class PackageBuildTests
{
    [Fact]
    [Trait("AC", "package.msbuild-build")]
    public void CSharpReleaseBuild_IsPackagedUnderTheTagVersion()
    {
        using var repo = new TempRepo();
        var tools = Path.Combine(repo.Root, "tools");
        File.Copy(PackagePaths.Script, Path.Combine(tools, PackagePaths.ScriptName));
        repo.Write(".gitignore", "bin/\nobj/\ndist/\n");
        repo.Write("App/App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
              <Import Project="..\tools\GitVersion.targets" />
            </Project>

            """);
        repo.Write("App/Greeter.cs", "namespace App;\n\npublic static class Greeter\n{\n    public static string Hello() => \"hello\";\n}\n");
        repo.Write("tools/package.psd1", """
            @{ Name = 'App'; Files = @( @{ From = 'App\bin\Release\net10.0\App.dll'; To = '' } ) }

            """);
        repo.Commit("app");
        repo.Tag("v2.0.0");

        var build = Run.Tool("dotnet", repo.Root, ["build", "App", "-c", "Release", "-nologo", "--disable-build-servers"],
            new Dictionary<string, string> { ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1" });
        Assert.True(build.ExitCode == 0, "dotnet build of the sample failed: " + build.Output);

        var run = Run.Tool("powershell.exe", repo.Root, ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File",
            Path.Combine(tools, PackagePaths.ScriptName)]);

        Assert.True(run.ExitCode == 0, run.Output);
        var zip = Assert.Single(PackageRepo.Packages(run));
        PackagePaths.SamePath(Path.Combine(repo.Root, "dist", "App-v2.0.0.zip"), zip);
        Assert.Equal(["App.dll"], PackageRepo.Entries(zip));
        Assert.Equal(string.Empty, repo.Git("status", "--porcelain"));
    }
}
