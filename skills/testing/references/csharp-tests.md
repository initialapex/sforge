# C# unit tests: test projects, fakes, ViewModels

## Test project

| Environment | Project | Packages |
|-------------|---------|----------|
| A: modern .NET (`net8.0-windows` or later) | SDK-style test project, same target framework; `<UseWPF>true</UseWPF>` only if a test needs WPF types | `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio` |
| B: .NET Framework 4.7.2/4.8 on a current Visual Studio | SDK-style test project targeting the same `net472`/`net48` | the same xUnit packages (xUnit 2.x supports .NET Framework 4.7.2) |
| C: Visual Studio 2012 | "Unit Test Project" template | built-in `Microsoft.VisualStudio.QualityTools.UnitTestFramework` (MSTest) |

When the project already has MSTest or NUnit tests, keep that framework for new tests. Layout mirrors the
code under test: `MyApp.Tests/ViewModels/RecipeEditorViewModelTests.cs`, `MyApp.Tests/Fakes/FakeRecipeService.cs`.
The test project references the projects under test, never the other way round, and never needs
`InternalsVisibleTo` to test behavior.

## Fakes, not mocking libraries

Each interface that leads outside the unit (a service, a device, the clock, dialogs, navigation) gets one
small hand-written fake, shared by all tests. A fake returns what the test set up and records what it was
asked to do. It compiles on every toolchain (C# 5 for environment C), and reads clearly in a review.

```csharp
// C# 5 compatible, so the same fake works in every environment.
public sealed class FakeRecipeService : IRecipeService
{
    private readonly List<Recipe> _saved = new List<Recipe>();

    public FakeRecipeService()
    {
        RecipesToLoad = new List<Recipe>();
    }

    public List<Recipe> RecipesToLoad { get; set; }
    public Exception LoadException { get; set; }

    public IList<Recipe> Saved
    {
        get { return _saved; }
    }

    public Task<IList<Recipe>> LoadAllAsync(CancellationToken token)
    {
        if (LoadException != null)
        {
            TaskCompletionSource<IList<Recipe>> failed = new TaskCompletionSource<IList<Recipe>>();
            failed.SetException(LoadException);
            return failed.Task;
        }

        return Task.FromResult<IList<Recipe>>(RecipesToLoad);
    }

    public Task SaveAsync(Recipe recipe)
    {
        _saved.Add(recipe);
        return Task.FromResult(0);
    }
}
```

- To test "still running" states, give the fake a `TaskCompletionSource` that the test completes when it wants.
- Time: inject a clock interface (`IClock`, or `TimeProvider` on .NET 8+) and give tests a fake whose time
  they set. Never sleep in a test.
- If a fake is hard to write, the interface is too big; say so instead of writing a large fake.
- The messenger of CommunityToolkit.Mvvm needs no fake: pass a new `WeakReferenceMessenger()` per test.

## ViewModel tests

Every ViewModel can be created in a test without a window, a dispatcher, or a device. If it cannot, it is
missing an interface (see the `mvvm` skill when it is installed).

```csharp
public class RecipeEditorViewModelTests
{
    private readonly FakeRecipeService _recipes = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly RecipeEditorViewModel _viewModel;

    public RecipeEditorViewModelTests()
    {
        _viewModel = new RecipeEditorViewModel(_recipes, _dialogs, new WeakReferenceMessenger());
    }

    [Fact]
    [Trait("AC", "recipe-editor.save-needs-name")]
    public void SaveCommand_IsDisabled_WhenNameIsEmpty()
    {
        _viewModel.Name = "";

        Assert.False(_viewModel.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void Name_RaisesPropertyChanged_AndRefreshesSaveCommand()
    {
        var changed = new List<string?>();
        var canExecuteChanged = false;
        _viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        _viewModel.SaveCommand.CanExecuteChanged += (_, _) => canExecuteChanged = true;

        _viewModel.Name = "Bread";

        Assert.Contains("Name", changed);
        Assert.True(canExecuteChanged);
    }

    [Fact]
    public async Task LoadCommand_ShowsError_WhenServiceFails()
    {
        _recipes.LoadException = new IOException("disk not ready");

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Contains("disk not ready", _dialogs.Errors);
    }
}
```

In MSTest (environment C or an MSTest project) the same tests use `[TestClass]`, `[TestMethod]`,
`[TestInitialize]`, `Assert.IsFalse`, and `CollectionAssert.Contains`; write them in C# 5 there (no `new()`,
no discards, no `?`).

What to cover in a ViewModel:

- **Commands**: `CanExecute` in each relevant state; what `ExecuteAsync` changes and which service calls it
  makes; error and cancellation paths. Tests await `ExecuteAsync(null)`; they never call `Execute` and sleep.
- **Notifications**: dependent properties and command refreshes fire when a source property changes.
- **Validation**: `HasErrors` and `GetErrors("Name")` for valid and invalid input; save blocked while invalid.
- **Navigation and dialogs**: through fakes of the navigation and dialog services (delete does nothing when
  the confirmation is declined).
- **Messages**: the ViewModel reacts to a message sent on the test's messenger and sends the expected one.

## Checklist

- Names follow `Member_ExpectedResult_WhenCondition` or the project's existing style.
- No test touches the file system outside a temporary folder it creates, a device, `Application.Current`,
  or a `Window`.
- Fakes are hand-written, one per interface, in the test project.
- `async` tests await; none blocks with `.Result` or `.Wait()`.
