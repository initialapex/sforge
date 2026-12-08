# WPF UI tests with FlaUI

The layers of WPF verification, bottom up: ViewModel tests (most behavior, fast, run everywhere) → UI tests
with xUnit and FlaUI (a few flows through real windows) → the agent driving the app with `sforge ui` through
the project's verify skill → a person. Put each check in the lowest layer that can prove it. A UI test is for
what only the real window shows: bindings, templates, focus, keyboard flow, dialogs opening, a window that
actually starts.

## Rules

- **Find controls by `AutomationId` only**, never by position, name text, or index. Every control a test
  touches needs an `AutomationId` in XAML (`AutomationProperties.AutomationId="SaveButton"`); add a missing
  one as part of the test. `sforge check automation-id` reports operable controls without one.
- **Start the app from a clean, isolated state**: its own temporary data folder (a command-line argument or
  environment variable the app reads), never the developer's settings. If the app has no such switch, adding
  one is a change to discuss with the developer.
- **Wait for conditions, not time**: `Retry.WhileNull` / `Retry.WhileFalse` with a timeout, never `Thread.Sleep`.
- **Assert what the user sees and what the data layer holds**: control values and states, plus the file or
  record the action wrote. Pixel comparison only when the developer asks for it.
- **Local only.** UI tests need a desktop session. Tag them `[Trait("Category", "UI")]` and run CI with
  `--filter "Category!=UI"`. Run them one at a time (a non-parallel collection).
- Close what the test started, also when it fails. Never kill processes by name.

## Example (xUnit, environments A and B)

The UI test project references `FlaUI.UIA3` and the app project, so the app's `.exe` lands in the test output.

```csharp
using System.Diagnostics;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Tools;
using FlaUI.UIA3;

[CollectionDefinition("UI", DisableParallelization = true)]
public sealed class UiCollection;

/// <summary>Starts the app on an empty data folder and closes it afterwards.</summary>
public sealed class RunningApp : IDisposable
{
    private readonly Application _app;

    public RunningApp()
    {
        DataFolder = Directory.CreateTempSubdirectory("myapp-ui-").FullName;
        var exe = Path.Combine(AppContext.BaseDirectory, "MyApp.exe");
        _app = Application.Launch(new ProcessStartInfo(exe, $"--data \"{DataFolder}\""));
        Automation = new UIA3Automation();
        MainWindow = _app.GetMainWindow(Automation, TimeSpan.FromSeconds(15))
                     ?? throw new InvalidOperationException("The main window did not open.");
    }

    public string DataFolder { get; }
    public UIA3Automation Automation { get; }
    public Window MainWindow { get; }

    public T Find<T>(string automationId, Func<AutomationElement, T> cast) =>
        cast(Retry.WhileNull(() => MainWindow.FindFirstDescendant(cf => cf.ByAutomationId(automationId)),
            TimeSpan.FromSeconds(5)).Result ?? throw new InvalidOperationException($"No control {automationId}."));

    public void Dispose()
    {
        _app.Close();
        _app.Dispose();
        Automation.Dispose();
        Directory.Delete(DataFolder, recursive: true);
    }
}

[Collection("UI")]
public class RecipeEditorUiTests
{
    [Fact]
    [Trait("Category", "UI")]
    [Trait("AC", "recipe-editor.save")]
    public void Save_WritesTheRecipe_AndListsIt()
    {
        using var app = new RunningApp();

        app.Find("RecipeName", e => e.AsTextBox()).Text = "Bread";
        app.Find("SaveButton", e => e.AsButton()).Invoke();

        var list = app.Find("RecipeList", e => e.AsListBox());
        Assert.True(Retry.WhileFalse(() => list.Items.Any(i => i.Text == "Bread"), TimeSpan.FromSeconds(5)).Result);
        Assert.True(File.Exists(Path.Combine(app.DataFolder, "recipes", "Bread.json")));
    }
}
```

## Checklist

- Every control the test touches is found by `AutomationId`.
- The app starts on its own data folder; the test removes it.
- No sleeps; every wait has a timeout and a clear failure.
- The test is tagged `Category=UI` and stays out of CI.
- The same check could not be made in a ViewModel test.
