using System.Text.RegularExpressions;

namespace Sforge.Scripts.Tests;

/// <summary>The report template of a study (skills/forge/templates/study-report.html).</summary>
public sealed class StudyTemplateTests
{
    private static string Template() =>
        File.ReadAllText(Path.Combine(Paths.PluginRoot, "skills", "forge", "templates", "study-report.html"));

    private static string WithoutComments(string html) =>
        Regex.Replace(html, "<!--.*?-->", string.Empty, RegexOptions.Singleline);

    [Fact]
    [Trait("AC", "study.template-offline")]
    public void test_study_template_offline_HasNoScriptAndNoNetworkReference()
    {
        var html = Template();

        Assert.DoesNotMatch(new Regex(@"<script\b", RegexOptions.IgnoreCase), html);
        // src or href to http(s) or a protocol-relative URL.
        Assert.DoesNotMatch(new Regex(@"\b(src|href)\s*=\s*[""']?\s*(https?:)?//", RegexOptions.IgnoreCase), html);
        Assert.DoesNotMatch(new Regex(@"@import\b", RegexOptions.IgnoreCase), html);
        Assert.DoesNotMatch(new Regex(@"url\(\s*[""']?\s*(https?:)?//", RegexOptions.IgnoreCase), html);
    }

    [Theory]
    [Trait("AC", "study.template-offline")]
    [InlineData("data-summary")]
    [InlineData("data-finding")]
    [InlineData("data-severity")]
    [InlineData("data-evidence")]
    [InlineData("data-qa")]
    [InlineData("data-close-summary")]
    [InlineData("data-report-kind")]
    public void test_study_template_offline_HoldsTheMark(string mark)
    {
        // A mark only inside an HTML comment does not count: the CLI ignores comments.
        Assert.Matches(new Regex($@"<[a-zA-Z][^>]*\s{Regex.Escape(mark)}(\s|=|>|/)"), WithoutComments(Template()));
    }

    [Fact]
    [Trait("AC", "study.template-offline")]
    public void test_study_template_offline_HasADarkColorSchemeBlock()
    {
        Assert.Matches(new Regex(@"@media[^{]*prefers-color-scheme\s*:\s*dark", RegexOptions.IgnoreCase), Template());
    }

    [Theory]
    [Trait("AC", "study.template-offline")]
    [InlineData("data-summary")]
    [InlineData("data-close-summary")]
    public void test_study_template_offline_LeavesTheGatedSectionEmpty(string mark)
    {
        // sforge check report and sforge close count the section as written once it holds any text,
        // so the unfilled template must leave it empty (examples go into HTML comments).
        var html = WithoutComments(Template());
        // The lookahead keeps the '>' of a mark that is the last attribute inside the start tag match.
        var open = new Regex($@"<([a-zA-Z][a-zA-Z0-9]*)[^>]*\s{Regex.Escape(mark)}(?=[\s=>/])[^>]*>").Match(html);
        Assert.True(open.Success, $"no element with {mark}");

        var inner = InnerHtml(html, open.Groups[1].Value, open.Index + open.Length);
        var text = Regex.Replace(inner, "<[^>]*>", string.Empty).Trim();
        Assert.True(text.Length == 0, $"the {mark} element of the template holds text: \"{text}\"");
    }

    // The content of the element whose start tag ends at contentStart, up to its matching end tag.
    private static string InnerHtml(string html, string tag, int contentStart)
    {
        var tags = new Regex($@"<(/?){tag}\b[^>]*>", RegexOptions.IgnoreCase);
        var depth = 1;
        for (var m = tags.Match(html, contentStart); m.Success; m = m.NextMatch())
        {
            depth += m.Groups[1].Value.Length == 0 ? 1 : -1;
            if (depth == 0)
            {
                return html[contentStart..m.Index];
            }
        }

        throw new InvalidOperationException($"<{tag}> at {contentStart} is not closed");
    }
}
