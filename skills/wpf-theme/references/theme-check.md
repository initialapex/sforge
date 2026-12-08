# Theme check: the rules a machine checks

Four review-checklist items are exact enough for a test, and they are the ones that spread when nobody
catches them. The template
[../templates/theme-check/XamlThemeRulesTests.cs](../templates/theme-check/XamlThemeRulesTests.cs) reads
the project's `.xaml` files as XML and fails on:

| Rule | Fails on |
|------|----------|
| MD-T2 | A window, page, or control (any XAML whose root is not `Application` or `ResourceDictionary`) that merges a `BundledTheme`, a `CustomColorTheme`, or a dictionary from `MaterialDesignThemes.Wpf;component/Themes/` or `MaterialDesignColors;component/Themes/` |
| MD-T3 | A color literal in a window, page, or control: `#RGB`, `#ARGB`, `#RRGGBB`, `#AARRGGBB`, `sc#...`, or a named color (`Red`, `White`, ...) on `Background`, `Foreground`, `Fill`, `Stroke`, `Color`, a property ending in `Brush`, `Color`, `Background`, or `Foreground` (attached ones too, such as `HintAssist.Foreground`), a `Setter` of one of them, or the content of a `<Color>` or `<SolidColorBrush>` element. `Transparent` passes |
| MD-T4 | `{StaticResource X}` or `<StaticResource ResourceKey="X"/>` where X is a theme brush: `MaterialDesign.Brush.*` or a 4.x theme brush. Checked in every file, `App.xaml` and style dictionaries too |
| MD-C6 | When `ToolkitMajorVersion` is 5 or more: a 4.x brush key (`PrimaryHueMidBrush`, `MaterialDesignPaper`, ...), a `...Accent...` style, `ShadowAssist.ShadowDepth`, or `MaterialDesignTheme.Defaults.xaml`, anywhere in an attribute value or name. The line gives the 5.x name |

Colors defined in `App.xaml` or in a resource dictionary file pass MD-T3: that is the one place where
colors belong ([theming.md](theming.md#theme-brushes)). A color in a window's own `Resources` fails, because
the next window will copy it.

The test reads text, not the running application: it does not see colors set in code-behind (MD-T5), a
style that copies a toolkit template (MD-C2), or a dictionary merged from code. Reviews still use
[review-checklist.md](review-checklist.md); a passing test lets the review skip MD-T2, MD-T3, MD-T4, and the
names part of MD-C6.

## When to add it

- Env A and B with MaterialDesignThemes. A project without the toolkit can use it for MD-T3 alone (the
  other rules find nothing there); propose it there only when the developer asks about hard-coded colors.
  Env C (Visual Studio 2012) keeps the review checklist; do not port the test to it.
- An env A/B MaterialDesignThemes project with no `XamlThemeRulesTests` (search the test projects): propose
  it in one line when a task changes XAML, and once per project. Adding it is the developer's decision,
  because it can fail on old screens.
- On a yes, or when the developer asks for such a check in their own words: in a sforge project
  (`.sforge.json` exists) the change goes through a `/sforge:forge` task of type `chore` named
  `wpf-theme-check`; otherwise edit the repository directly.

## Add it

1. **Test project.** Use the existing unit test project of the WPF application. None: create one as the
   `testing` skill says (xUnit), next to the others. The test reads files, so it needs no reference to
   the application.
2. **Copy** the template into it unchanged except:
   - the namespace;
   - `XamlFolders`: the folders with the application's `.xaml` files, relative to the folder of the
     `.sln` (or `.slnx`) file;
   - `ToolkitMajorVersion`: the major version of the `MaterialDesignThemes` package the project
     references (4 turns MD-C6 off);
   - in an MSTest or NUnit project, the test attributes and the final assert (`[TestClass]`/`[TestMethod]`
     with `Assert.IsTrue(report.Count == 0, ...)`; NUnit `[Test]` with `Assert.That(report, Is.Empty, ...)`).
   It is C# 7.3 and uses only `System.Xml.Linq`, so .NET Framework projects compile it with no package.
   Leave the rules alone.
3. **Run it** with the project's test command (`dotnet test --filter FullyQualifiedName~XamlThemeRulesTests`,
   or the project's own) and read the result. Each violation is one line, the file relative to the
   solution folder, then the rule, then the line numbers:
   `src/Monitor/Views/MainWindow.xaml: MD-T3 Background="#FAFAFA" [line 14, 22]`.
4. **Report every violation** to the developer as the test printed it, with the fix:
   - MD-T2: delete the window's own theme dictionary; `App.xaml` already has one
     ([setup.md](setup.md#appxaml)). A dark area inside a light window uses `ThemeAssist.Theme`
     ([theming.md](theming.md)).
   - MD-T3: a theme brush (`MaterialDesign.Brush.*`), or a named brush defined once in
     `Themes/AppStyles.xaml` ([theming.md](theming.md#theme-brushes)).
   - MD-T4: `DynamicResource`.
   - MD-C6: the 5.x name the line gives ([setup.md](setup.md#projects-on-materialdesignthemes-4x)).

   The developer decides per violation:
   - **fix it**: in this task when it is small, otherwise in its own task; or
   - **allow it**: add the line without its `[line ...]` part to `Allowed`, with the reason. The test fails
     when an allowed line no longer occurs, so the list only shrinks.

   Until the developer has decided, leave the test failing and say so. Never make it pass on your own by
   allowing a line, narrowing `XamlFolders`, changing the rules, or skipping the test; and never rewrite a
   View to satisfy it without saying which lines changed and why.
5. **Prove it catches a violation.** Add `Background="#FF0000"` to one element of one window, run the test,
   see it fail with MD-T3 on that file and line, and remove the attribute again (not committed). A rule
   test that was never seen failing proves nothing.

## Acceptance cases of the `wpf-theme-check` chore

Each run, never claimed from reading files:

- with the planted `Background="#FF0000"`, the test fails and names that file, `MD-T3`, and the line;
- without it, and with every existing violation fixed or allowed with a reason, the test passes in the
  project's normal test run;
- no package was added for the test.

## When the test fails later

A new failure is a real violation in a change: fix the XAML the way the line says. Adding a line to
`Allowed` needs the developer's agreement and a reason, like any exception to a rule.
