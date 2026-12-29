using System.Text.RegularExpressions;

namespace Sforge.Scripts.Tests;

/// <summary>MockupCheck.ps1 (theme values with a source, rendering) and the mockup template it belongs to.</summary>
public sealed partial class MockupCheckTests
{
    [Theory]
    [Trait("AC", "mockup-theme.check-refuses")]
    [InlineData("--radius: 10px; /* source: src/Themes/Styles.xaml ButtonAssist.CornerRadius */", "", "--radius")]
    [InlineData("/* source: src/Themes/Palette.xaml Oven.Brush.Primary */", "", "--accent")]
    [InlineData("source: src/Themes/Palette.xaml Oven.Brush.Primary", "source: TEMPLATE", "--accent")]
    [InlineData("source: src/Themes/Palette.xaml Oven.Brush.Primary", "source: src/Themes/Colors.xaml Oven.Brush.Primary", "--accent")]
    [InlineData("source: src/Themes/Palette.xaml Oven.Brush.Primary", "source: src/Themes/Palette.xaml Oven.Brush.Brand", "--accent")]
    [InlineData("source: src/Themes/Palette.xaml Oven.Brush.Primary", "source: src/Themes/Palette.xaml", "--accent")]
    [InlineData("--font: Bahnschrift;", "--font: \"Segoe UI\", system-ui, sans-serif;", "--font")]
    [InlineData("source: default - the theme sets no error background", "source: default", "--error-bg")]
    public void Check_RefusesAThemeValueWithoutARealSource(string text, string replacement, string token)
    {
        using var project = new MockupProject();
        var mockup = MockupProject.Themed.Replace(text, replacement, StringComparison.Ordinal);
        Assert.NotEqual(MockupProject.Themed, mockup);
        project.Write(MockupProject.Reference, mockup);

        var result = project.Check("check", "-Ref", MockupProject.Reference);

        Assert.Equal(1, result.ExitCode);
        Assert.Matches(Regex.Escape(token) + @"(?![\w-])", result.Output);
    }

    [Fact]
    [Trait("AC", "mockup-theme.check-refuses")]
    public void Check_RefusesTheTemplateAsItIs()
    {
        using var project = new MockupProject();
        project.Write(MockupProject.Reference, File.ReadAllText(TemplatePath));

        var result = project.Check("check", "-Ref", MockupProject.Reference);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("--accent", result.Output, StringComparison.Ordinal);
        Assert.Contains("--font", result.Output, StringComparison.Ordinal);
    }

    [Theory]
    [Trait("AC", "mockup-theme.check-accepts")]
    [InlineData("", "")]
    [InlineData("--font: Bahnschrift; /* source: src/Themes/Styles.xaml Oven.Font */", "--font: \"Segoe UI\"; /* source: src/Themes/Office.xaml Office.Font */")]
    [InlineData("--font: Bahnschrift; /* source: src/Themes/Styles.xaml Oven.Font */", "--font: \"Segoe UI\"; /* source: default - the theme sets no font */")]
    [InlineData("source: src/Themes/Palette.xaml Oven.Brush.Primary", "source: developer")]
    [InlineData("--accent: #7A3E1D;", "--accent: #7a3e1d;")]
    public void Check_AcceptsValuesWithTheirSource(string text, string replacement)
    {
        using var project = new MockupProject();
        project.Write(MockupProject.Reference, text.Length == 0
            ? MockupProject.Themed
            : MockupProject.Themed.Replace(text, replacement, StringComparison.Ordinal));

        var result = project.Check("check", "-Ref", MockupProject.Reference);

        Assert.True(result.ExitCode == 0, result.Output);
    }

    [Fact]
    public void Check_FindsTheSourcesOfAMockupOutsideTheRepository()
    {
        using var project = new MockupProject();
        using var elsewhere = new MockupProject();
        elsewhere.Write("orders-mockup-a.html", MockupProject.Themed);
        Directory.Delete(Path.Combine(elsewhere.Root, "src"), recursive: true);

        var result = project.Check("check", "-Ref", Path.Combine(elsewhere.Root, "orders-mockup-a.html"));

        Assert.True(result.ExitCode == 0, result.Output);
    }

    [Fact]
    [Trait("AC", "mockup-template.controls")]
    public void Template_StylesTheControlsFromTheThemeValuesOnly()
    {
        var html = File.ReadAllText(TemplatePath);
        var style = StylePattern().Match(html).Groups[1].Value;
        var rules = RulePattern().Matches(CommentPattern().Replace(style, string.Empty))
            .Select(m => (Selector: m.Groups[1].Value.Trim(), Body: m.Groups[2].Value))
            .Where(r => !ChromePattern().IsMatch(r.Selector))
            .ToList();

        foreach (var control in new[] { "button.ui", "input.ui", "select.ui", "checkbox", "table.grid" })
        {
            Assert.Contains(rules, r => r.Selector.Contains(control, StringComparison.Ordinal) && r.Body.Contains("var(--", StringComparison.Ordinal));
        }

        // The browser's own look of a combo box and a check box is not the program's.
        Assert.Contains(rules, r => r.Selector.Contains("select.ui", StringComparison.Ordinal) && AppearancePattern().IsMatch(r.Body));
        Assert.Contains(rules, r => r.Selector.Contains("checkbox", StringComparison.Ordinal) && AppearancePattern().IsMatch(r.Body));
        Assert.Contains(rules, r => r.Body.Contains("var(--control-height)", StringComparison.Ordinal));
        Assert.Contains(rules, r => r.Body.Contains("var(--radius)", StringComparison.Ordinal));
        Assert.All(rules, r => Assert.DoesNotMatch(LiteralPattern(), r.Body));
    }

    [Fact]
    [Trait("AC", "mockup-template.controls")]
    public void Template_LoadsNothing()
    {
        var html = File.ReadAllText(TemplatePath);

        Assert.DoesNotMatch(@"(?i)<link\b|<script[^>]+\bsrc=|@import|https?://|url\(", html);
        Assert.Contains("--control-height", html, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("AC", "mockup-render.png-and-text")]
    public void Render_WritesAPictureAndATableForEveryState()
    {
        using var project = new MockupProject();
        project.Write(MockupProject.Reference, MockupProject.Themed);

        var result = project.Check("render", "-Ref", MockupProject.Reference);

        Assert.True(result.ExitCode == 0, result.Output);
        var folder = Path.Combine(project.Root, ".sforge", "scratch", "programs-v1-render");
        foreach (var state in new[] { "normal", "empty" })
        {
            var png = File.ReadAllBytes(Path.Combine(folder, state + ".png"));
            Assert.Equal([0x89, 0x50, 0x4E, 0x47], png[..4]);
        }

        // One block per state: "[state]", then a line per visible data-id with tab-separated columns.
        var blocks = File.ReadAllText(Path.Combine(folder, "elements.txt")).ReplaceLineEndings("\n").Split('[', StringSplitOptions.RemoveEmptyEntries);
        var normal = Assert.Single(blocks, b => b.StartsWith("normal]", StringComparison.Ordinal));
        var empty = Assert.Single(blocks, b => b.StartsWith("empty]", StringComparison.Ordinal));
        var start = Assert.Single(normal.Split('\n'), l => l.StartsWith("StartButton\t", StringComparison.Ordinal)).Split('\t');
        Assert.Equal(["StartButton", "20,30", "120x44", "#fff8f0", "#7a3e1d", "Bahnschrift", "15px"], start);
        Assert.DoesNotContain("EmptyText", normal, StringComparison.Ordinal);
        Assert.Contains("EmptyText\t", empty, StringComparison.Ordinal);
        Assert.DoesNotContain("StartButton", empty, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("AC", "mockup-render.png-and-text")]
    public void Render_WithoutABrowserSaysThatNothingWasRendered()
    {
        using var project = new MockupProject();
        project.Write(MockupProject.Reference, MockupProject.Themed);

        var result = project.Check("render", "-Ref", MockupProject.Reference, "-Browser", Path.Combine(project.Root, "missing", "msedge.exe"));

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("not rendered", result.Output, StringComparison.OrdinalIgnoreCase);
        Assert.False(Directory.Exists(Path.Combine(project.Root, ".sforge", "scratch", "programs-v1-render")));
    }

    private static string TemplatePath => Path.Combine(Paths.PluginRoot, "skills", "ui-ux", "templates", "mockup.html");

    [GeneratedRegex(@"<style>(.*?)</style>", RegexOptions.Singleline)]
    private static partial Regex StylePattern();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex CommentPattern();

    [GeneratedRegex(@"([^{}]+)\{([^{}]*)\}")]
    private static partial Regex RulePattern();

    /// <summary>What is not part of the UI: the tokens, the page, the mockup bar, the notes, and the window's frame.</summary>
    [GeneratedRegex(@"^(:root|body|\[data-mockup\]|\.mockup-bar|\.notes|\.window)")]
    private static partial Regex ChromePattern();

    [GeneratedRegex(@"(?<![\w-])appearance:\s*none")]
    private static partial Regex AppearancePattern();

    /// <summary>A color, a font name, or a corner radius written into a rule instead of a theme value.</summary>
    [GeneratedRegex(@"(?i)#[0-9a-f]{3,8}\b|\brgba?\(|\bhsla?\(|font-family:(?!\s*(var\(|inherit))|border-radius:(?!\s*(var\(|calc\(|0|50%))")]
    private static partial Regex LiteralPattern();
}

/// <summary>A temporary task worktree with a custom WPF theme and a mockup that takes its values from it.</summary>
internal sealed class MockupProject : IDisposable
{
    public const string Reference = ".sforge/scratch/programs-v1.html";

    public const string Themed = """
        <!DOCTYPE html>
        <html><head><meta charset="utf-8"><style>
          :root {
            --fg: #2B1A10; /* source: src/Themes/Palette.xaml Oven.Brush.Text */
            --muted: #6B5444; /* source: src/Themes/Palette.xaml Oven.Brush.TextMuted */
            --line: #D9C3A5; /* source: src/Themes/Palette.xaml Oven.Brush.Line */
            --bg: #FBF3E7; /* source: src/Themes/Palette.xaml Oven.Brush.Window */
            --bg-alt: #F2E4CF; /* source: src/Themes/Palette.xaml Oven.Brush.Surface */
            --accent: #7A3E1D; /* source: src/Themes/Palette.xaml Oven.Brush.Primary */
            --on-accent: #FFF8F0; /* source: src/Themes/Palette.xaml Oven.Brush.OnPrimary */
            --error: #A3162A; /* source: src/Themes/Palette.xaml Oven.Brush.Error */
            --error-bg: #F7E1E4; /* source: default - the theme sets no error background */
            --font: Bahnschrift; /* source: src/Themes/Styles.xaml Oven.Font */
            --font-size: 15px; /* source: src/Themes/Styles.xaml FontSize */
            --radius: 10px; /* source: src/Themes/Styles.xaml ButtonAssist.CornerRadius */
            --control-height: 44px; /* source: src/Themes/Styles.xaml Height */
            --s1: 4px; --s2: 8px;
          }
          [hidden] { display: none !important; }
          body { margin: 0; font: var(--font-size) var(--font); color: var(--fg); background: var(--bg); }
          button { position: absolute; left: 20px; top: 30px; width: 120px; height: var(--control-height); box-sizing: border-box;
                   border: 0; font: inherit; color: var(--on-accent); background: var(--accent); }
        </style></head>
        <body data-state-list="normal empty">
          <div data-mockup id="state-buttons" style="position: absolute; top: 200px"></div>
          <button data-id="StartButton" data-states="normal">Start</button>
          <p data-id="EmptyText" data-states="empty">No programs.</p>
          <script>
            (function () {
              var holder = document.getElementById('state-buttons');
              function show(state) {
                document.querySelectorAll('[data-states]').forEach(function (el) {
                  el.hidden = el.getAttribute('data-states').split(' ').indexOf(state) < 0;
                });
              }
              document.body.getAttribute('data-state-list').split(' ').forEach(function (state) {
                var b = document.createElement('span');
                b.textContent = state;
                b.addEventListener('click', function () { show(state); });
                holder.appendChild(b);
              });
              show('normal');
            })();
          </script>
        </body></html>
        """;

    public MockupProject()
    {
        Root = Path.Combine(Path.GetTempPath(), "sforge-mc-" + Guid.NewGuid().ToString("N")[..8]);
        Write(".sforge/req.md", "---\nsforge-req: 1\n---\n");
        WriteTheme(Root);
    }

    public string Root { get; }

    /// <summary>The theme files that <see cref="Themed"/> names, under <paramref name="root"/>.</summary>
    public static void WriteTheme(string root)
    {
        var folder = Path.Combine(root, "src", "Themes");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "Palette.xaml"), """
            <ResourceDictionary>
                <SolidColorBrush x:Key="Oven.Brush.Primary" Color="#7A3E1D" />
                <SolidColorBrush x:Key="Oven.Brush.OnPrimary" Color="#FFF8F0" />
                <SolidColorBrush x:Key="Oven.Brush.Window" Color="#FBF3E7" />
                <SolidColorBrush x:Key="Oven.Brush.Surface" Color="#F2E4CF" />
                <SolidColorBrush x:Key="Oven.Brush.Text" Color="#2B1A10" />
                <SolidColorBrush x:Key="Oven.Brush.TextMuted" Color="#6B5444" />
                <SolidColorBrush x:Key="Oven.Brush.Line" Color="#D9C3A5" />
                <SolidColorBrush x:Key="Oven.Brush.Error" Color="#A3162A" />
            </ResourceDictionary>
            """);
        File.WriteAllText(Path.Combine(folder, "Styles.xaml"), """
            <ResourceDictionary>
                <FontFamily x:Key="Oven.Font">Bahnschrift</FontFamily>
                <Style TargetType="Button">
                    <Setter Property="FontSize" Value="15" />
                    <Setter Property="Height" Value="44" />
                    <Setter Property="materialDesign:ButtonAssist.CornerRadius" Value="10" />
                </Style>
            </ResourceDictionary>
            """);
        File.WriteAllText(Path.Combine(folder, "Office.xaml"), """<FontFamily x:Key="Office.Font">Segoe UI</FontFamily>""");
    }

    public void Write(string relativePath, string text)
    {
        var path = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    public RunResult Check(params string[] arguments) =>
        Run.Tool("powershell.exe", Root,
            ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File",
             Path.Combine(Paths.PluginRoot, "skills", "ui-ux", "scripts", "MockupCheck.ps1"), .. arguments]);

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
