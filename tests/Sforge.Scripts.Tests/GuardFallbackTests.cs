using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;

namespace Sforge.Scripts.Tests;

/// <summary>The guard hook of hooks/hooks.json while tools/sforge.exe cannot answer.</summary>
public sealed class GuardFallbackTests
{
    public static TheoryData<string> RiskyCommands =>
    [
        "git push",
        "git push origin --delete throwaway",
        "git -C \"C:\\work\\other repo\" push --force",
        "cd ../other && git push origin develop",
        "echo ready\ngit push origin v1.0.0",
        "git branch -D feat/old",
        "git branch --delete --force feat/old",
        "gh pr merge 12 --merge",
        "gh release create v1.0.0 app.zip",
        "gh repo delete owner/name --yes",
        "\"C:\\tools\\glab.exe\" mr merge 7",
        "C:/plugin/tools/sforge.exe release finish --yes",
        "sforge abandon 20261220-task --yes",
        "espefuse.py burn_efuse DIS_USB_JTAG",
        "idf.py efuse-burn-key secure_boot_v2 key.bin",
        "esptool.py --port COM3 erase_flash",
        "idf.py erase-flash",
        "idf.py encrypted-flash",
        "idf.py secure-generate-signing-key key.pem",
        "STM32_Programmer_CLI -c port=SWD -ob RDP=0xBB",
        "STM32_Programmer_CLI -c port=SWD -e all",
        "nrfjprog --recover",
        "west flash --erase",
    ];

    public static TheoryData<string> OrdinaryCommands =>
    [
        "ls -la",
        "git status --short",
        "git commit -m \"fix: keep the selection\"",
        "git branch --list",
        "git fetch origin",
        "gh pr view 12",
        "gh pr list --state open",
        "dotnet test -c Release",
        "echo \"the right report was enough to merge\"",
        "powershell -NoProfile -ExecutionPolicy Bypass -File \"C:\\Users\\dev\\.claude\\plugins\\cache\\sforge\\sforge\\0.6.0\\tools\\Install-SforgeCli.ps1\"",
    ];

    [Theory]
    [MemberData(nameof(RiskyCommands))]
    [Trait("AC", "guard-fallback.asks")]
    public void MissingCli_AsksBeforeARiskyCommand(string command)
    {
        using var plugin = new GuardHook();

        AssertAsks(plugin.Call(command));
    }

    // In the call's JSON a newline or a tab stands as \n or \t right before the next word. A doubled backslash in the hook's
    // command does not survive the start of bash.exe by a Windows program, which lost exactly these.
    [Theory]
    [InlineData("echo hi\ngh pr merge 3")]
    [InlineData("echo hi\r\n\tgh release create v1.0.0")]
    [InlineData("git branch\t-D feat/old")]
    [InlineData("git\tpush")]
    [Trait("AC", "guard-fallback.asks")]
    public void MissingCli_AsksWhenANewlineOrTabStandsBeforeTheWord(string command)
    {
        using var plugin = new GuardHook();

        AssertAsks(plugin.Call(command));
    }

    [Theory]
    [InlineData("Bash")]
    [InlineData("PowerShell")]
    [Trait("AC", "guard-fallback.asks")]
    public void FailingCli_AsksBeforeARiskyCommand(string tool)
    {
        using var plugin = new GuardHook("echo half an answer\nexit 1");

        AssertAsks(plugin.Call("git push origin develop", tool));
    }

    [Fact]
    [Trait("AC", "guard-fallback.asks")]
    public void HangingCli_AsksBeforeTheHookRunsOutOfTime()
    {
        using var plugin = new GuardHook("sleep 40");

        var answer = plugin.Call("git push origin develop");

        AssertAsks(answer);
        Assert.InRange(answer.Elapsed, TimeSpan.Zero, plugin.TimeLimit - TimeSpan.FromSeconds(2));
    }

    // The CLI hangs when its git does. The git that it started outlives it and keeps its output open.
    [Fact]
    [Trait("AC", "guard-fallback.asks")]
    public void HangingCliThatLeavesAProcessBehind_AsksBeforeTheHookRunsOutOfTime()
    {
        using var plugin = new GuardHook("cd /c/Windows\ncmd //c 'start /b ping -n 31 127.0.0.1'\nsleep 40");

        var answer = plugin.Call("git push origin develop");

        AssertAsks(answer);
        Assert.InRange(answer.Elapsed, TimeSpan.Zero, plugin.TimeLimit - TimeSpan.FromSeconds(2));
    }

    [Theory]
    [MemberData(nameof(OrdinaryCommands))]
    [Trait("AC", "guard-fallback.others-run")]
    public void MissingCli_LetsAnOrdinaryCommandRun(string command)
    {
        using var plugin = new GuardHook();

        AssertSilent(plugin.Call(command));
    }

    [Fact]
    [Trait("AC", "guard-fallback.others-run")]
    public void FailingCli_LetsAnOrdinaryCommandRun()
    {
        using var plugin = new GuardHook("echo half an answer\nexit 1");

        AssertSilent(plugin.Call("git status"));
    }

    [Fact]
    [Trait("AC", "guard-fallback.others-run")]
    public void MissingCli_JudgesTheCommandAndNotTheFolder()
    {
        using var plugin = new GuardHook();

        AssertSilent(plugin.Call("git status", cwd: "C:\\git\\push-release\\gh\\merge"));
    }

    // The two below passed before the fallback existed: they keep the normal path as it was.
    [Fact]
    public void AnsweringCli_GetsTheCallAndItsAnswerIsGivenUnchanged()
    {
        using var plugin = new GuardHook("printf '{\"cli\":'; cat; printf '}'");
        const string command = "git push origin \"C:\\new\\table\" 100% 分支\nsecond line";

        var answer = plugin.Call(command);

        Assert.Equal(0, answer.ExitCode);
        Assert.Equal(command, (string?)JsonNode.Parse(answer.Output)!["cli"]!["tool_input"]!["command"]);
    }

    [Fact]
    public void CliThatHasNoObjection_LetsTheCommandRun()
    {
        using var plugin = new GuardHook("cat > /dev/null");

        AssertSilent(plugin.Call("git push -u origin feat/new"));
    }

    private static void AssertAsks(HookAnswer answer)
    {
        Assert.Equal(0, answer.ExitCode);
        var output = JsonNode.Parse(answer.Output)!["hookSpecificOutput"]!;
        Assert.Equal("PreToolUse", (string?)output["hookEventName"]);
        Assert.Equal("ask", (string?)output["permissionDecision"]);
        Assert.Contains("/sforge:setup --cli", (string?)output["permissionDecisionReason"], StringComparison.Ordinal);
    }

    private static void AssertSilent(HookAnswer answer)
    {
        Assert.Equal("", answer.Output.Trim());
        Assert.Equal(0, answer.ExitCode);
    }
}

internal sealed record HookAnswer(int ExitCode, string Output, TimeSpan Elapsed);

/// <summary>
/// A plugin folder whose tools/sforge.exe is missing, or is a shell script that stands in for it. Runs the guard's
/// command of the real hooks.json the way Claude Code does on Windows: in Git Bash, with the call as JSON on stdin.
/// </summary>
internal sealed class GuardHook : IDisposable
{
    private readonly string _command;
    private readonly string _root = Path.Combine(Path.GetTempPath(), "sforge guard " + Guid.NewGuid().ToString("N")[..8]);

    public GuardHook(string? cliScript = null)
    {
        Directory.CreateDirectory(Path.Combine(_root, "tools"));
        if (cliScript is not null)
        {
            File.WriteAllText(Path.Combine(_root, "tools", "sforge.exe"), $"#!/bin/sh\n{cliScript}\n");
        }

        var hooks = JsonNode.Parse(File.ReadAllText(Path.Combine(Paths.PluginRoot, "hooks", "hooks.json")))!["hooks"]!;
        var guard = Assert.Single(hooks["PreToolUse"]!.AsArray(), h => (string?)h!["matcher"] == "Bash|PowerShell")!;
        var hook = Assert.Single(guard["hooks"]!.AsArray())!;
        _command = (string)hook["command"]!;
        TimeLimit = TimeSpan.FromSeconds((int)hook["timeout"]!);
    }

    public TimeSpan TimeLimit { get; }

    public HookAnswer Call(string command, string tool = "Bash", string cwd = "C:\\work\\project")
    {
        var input = new JsonObject
        {
            ["session_id"] = "7b6f7c1e-0000-4000-8000-000000000000",
            ["transcript_path"] = "C:\\Users\\dev\\.claude\\projects\\C--work-project\\session.jsonl",
            ["cwd"] = cwd,
            ["permission_mode"] = "auto",
            ["hook_event_name"] = "PreToolUse",
            ["tool_name"] = tool,
            ["tool_input"] = new JsonObject { ["command"] = command, ["description"] = "Runs a command" },
        };
        var info = new ProcessStartInfo(GitBash())
        {
            WorkingDirectory = _root,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        info.ArgumentList.Add("-c");
        info.ArgumentList.Add(_command);
        info.Environment["CLAUDE_PLUGIN_ROOT"] = _root;

        var clock = Stopwatch.StartNew();
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        try
        {
            process.StandardInput.Write(input.ToJsonString());
            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // A command that ends without reading its input closes the pipe first.
        }

        if (!process.WaitForExit(TimeSpan.FromSeconds(60)))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("The hook did not end in 60 seconds.");
        }

        Task.WaitAll(output, error);
        return new HookAnswer(process.ExitCode, output.Result, clock.Elapsed);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    // Not "bash" from PATH: that can be the one of WSL.
    private static string GitBash()
    {
        var execPath = Run.Tool("git", Paths.PluginRoot, ["--exec-path"]).Output.Trim();
        for (var folder = new DirectoryInfo(execPath); folder is not null; folder = folder.Parent)
        {
            var bash = Path.Combine(folder.FullName, "bin", "bash.exe");
            if (File.Exists(bash))
            {
                return bash;
            }
        }

        throw new FileNotFoundException("No Git Bash above " + execPath);
    }
}
