using System.Diagnostics;
using System.Text;

namespace Sforge.Scripts.Tests;

/// <summary>
/// The diagrams that ReviewStop.ps1 prints at a spec stop, ready to paste into the message to the developer. Every run has
/// a console whose code page is 950, which has no character for some of the text and is not what the shell tools read.
/// </summary>
public sealed class ReviewStopDiagramsTests : IDisposable
{
    private const string ClassBlock =
        """
        ```mermaid
        classDiagram
            class 訂單服務 {
                <<changed>>
                +Place(order) bool
            }
            class IMailer {
                <<interface, new>>
            }
            訂單服務 --> IMailer : 寄信
        ```
        """;

    private const string BeforeBlock =
        """
        ```mermaid
        sequenceDiagram
            participant S as OrderService
            S->>S: Save(order)

            S-->>S: "50 %" & <b> 'x' $env:PATH `
        ```
        """;

    // The second character of the note is not in code page 950.
    private const string AfterBlock =
        """
        ```mermaid
        sequenceDiagram
            participant S as OrderService
            Note over S: 改动：扣款成功後才寄信，é ✓
            S->>S: Charge(amount)
        ```
        """;

    private const string Design =
        $"""
        ## Design

        ### order-classes
        - kind: class
        - title: 下單的類別
        - why: 只有 OrderService 會改。

        {ClassBlock}

        ### texts
        - kind: none
        - title: 沒有圖的項目
        - why: 只改文字。

        ### place-order-before
        - kind: sequence
        - flow: place-order
        - state: before
        - why: 信在扣款前寄出。

        {BeforeBlock}

        ### place-order-after
        - kind: sequence
        - title: 下單，修改後
        - flow: place-order
        - state: after

        {AfterBlock}

        """;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "sforge-rd-" + Guid.NewGuid().ToString("N")[..8]);

    public ReviewStopDiagramsTests() => Directory.CreateDirectory(Path.Combine(_root, ".sforge", "scratch"));

    public void Dispose() => Directory.Delete(_root, recursive: true);

    public static TheoryData<string, string> SpecStops => new()
    {
        { BashTool, "spec-final" },
        { BashTool, "spec-mid" },
        { PowerShellTool, "spec-final" },
        { PowerShellWithoutUtf8, "spec-final" },
    };

    // The two forms of review-stops.md. The PowerShell tool of Claude Code sets the console to UTF-8 before the command.
    private const string BashTool = "-File \"%REVIEW_STOP%\" %STOP%";
    private const string PowerShellTool = "-Command \"[Console]::OutputEncoding = [Text.Encoding]::UTF8; & $env:REVIEW_STOP %STOP%\"";
    private const string PowerShellWithoutUtf8 = "-Command \"& $env:REVIEW_STOP %STOP%\"";

    [Theory]
    [Trait("AC", "design-diagrams.review-in-chat")]
    [MemberData(nameof(SpecStops))]
    public void ASpecStop_PrintsEveryDiagramWithItsTitleAndWhy_Verbatim(string shell, string kind)
    {
        WriteReq(Design);

        var output = Stop(shell, $"{kind} -Summary short");

        var diagrams = output[output.IndexOf("**", StringComparison.Ordinal)..];
        Assert.Equal(
            $"""
            **下單的類別**
            只有 OrderService 會改。

            {ClassBlock}

            **place-order-before**
            信在扣款前寄出。

            {BeforeBlock}

            **下單，修改後**

            {AfterBlock}

            """.ReplaceLineEndings("\n"),
            diagrams);
    }

    [Fact]
    [Trait("AC", "design-diagrams.review-in-chat")]
    public void ASpecStop_LeavesTheCodePageOfTheConsole()
    {
        WriteReq(Design);

        var output = Stop(BashTool, "spec-final -Summary short", "chcp");

        Assert.EndsWith("950", output.TrimEnd().TrimEnd('.'), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("AC", "design-diagrams.review-in-chat")]
    public void ASpecStop_WithoutADesign_PrintsNoDiagrams()
    {
        WriteReq($"## Decisions\n\n{ClassBlock}\n");

        AssertNoDiagrams(Stop(BashTool, "spec-final -Summary short"));
    }

    [Fact]
    [Trait("AC", "design-diagrams.review-in-chat")]
    public void AMockupStop_PrintsNoDiagrams()
    {
        const string mockup = ".sforge/scratch/programs-v2.html";
        WriteReq(Design);
        MockupProject.WriteTheme(_root);
        File.WriteAllText(Path.Combine(_root, mockup), MockupProject.Themed);

        AssertNoDiagrams(Stop(BashTool, $"mockup -Ref {mockup} -Summary short"));
    }

    [Theory]
    [Trait("AC", "design-diagrams.flow-before-after")]
    [InlineData("Note over S: no receipt; returns false")]
    [InlineData("S->>S: 呼叫 C# 程式")]
    public void ASpecStop_WithASequenceDiagramThatMermaidCannotDraw_IsRefused(string line)
    {
        WriteReq($"## Design\n\n### flow\n- kind: sequence\n\n```mermaid\nsequenceDiagram\n    {line}\n```\n");
        var number = Array.FindIndex(File.ReadAllLines(Path.Combine(_root, ".sforge", "req.md")), text => text.Contains(line)) + 1;

        var (exitCode, output) = Run(BashTool, "spec-final -Summary short 2>&1", "rem");

        Assert.Equal(1, exitCode);
        Assert.Contains($"line {number} of .sforge/req.md", output, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(_root, ".sforge", "review-stop.json")));
    }

    [Fact]
    [Trait("AC", "design-diagrams.flow-before-after")]
    public void ASpecStop_AcceptsTheSameCharactersOutsideASequenceDiagram()
    {
        WriteReq("## Design\n\n### classes\n- kind: class\n- why: C# only; no flow changes.\n\n" +
            "```mermaid\nclassDiagram\n    class Order\n    note \"C# record\"\n```\n\n```csharp\nvar sequenceDiagram = 1; // #1\n```\n");

        Assert.Contains("Wrote the review stop", Stop(BashTool, "spec-final -Summary short"), StringComparison.Ordinal);
    }

    private static void AssertNoDiagrams(string output)
    {
        Assert.Contains("Wrote the review stop", output, StringComparison.Ordinal);
        Assert.DoesNotContain("diagram", output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("mermaid", output, StringComparison.OrdinalIgnoreCase);
    }

    private void WriteReq(string sections) =>
        File.WriteAllText(Path.Combine(_root, ".sforge", "req.md"), $"---\nsforge-req: 1\n---\n\n## Goal\n\n目標\n\n{sections}\n## Acceptance\n");

    /// <summary>What a shell tool reads: standard output as UTF-8, with its line ends normalized.</summary>
    private string Stop(string shell, string stop, string then = "rem")
    {
        var (exitCode, output) = Run(shell, stop, then);
        Assert.True(exitCode == 0, "ReviewStop.ps1 failed: " + output);
        return output;
    }

    private (int ExitCode, string Output) Run(string shell, string stop, string then)
    {
        // A batch file, because the code page belongs to the console that the script shares with its caller.
        var batch = Path.Combine(_root, "run.cmd");
        File.WriteAllText(batch,
            $"@echo off\r\nchcp 950 > nul\r\npowershell -NoProfile -NonInteractive -ExecutionPolicy Bypass {shell.Replace("%STOP%", stop, StringComparison.Ordinal)} || exit /b 1\r\n{then}\r\n");
        var info = new ProcessStartInfo("cmd.exe")
        {
            ArgumentList = { "/d", "/c", @".\run.cmd" },
            WorkingDirectory = _root,
            RedirectStandardOutput = true,
            StandardOutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),
            UseShellExecute = false,
            CreateNoWindow = true,
            Environment = { ["REVIEW_STOP"] = Path.Combine(Paths.PluginRoot, "skills", "forge", "scripts", "ReviewStop.ps1") },
        };
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output.ReplaceLineEndings("\n"));
    }
}
