# Architecture test: the rules a machine checks

Four review-checklist items are exact enough for a test, and they are the ones reviews keep finding. The
template [../templates/arch-test/ViewModelRulesTests.cs](../templates/arch-test/ViewModelRulesTests.cs) reads
the compiled ViewModel assembly with `System.Reflection.Metadata` and fails on:

| Rule | Fails on |
|------|----------|
| M1 | A UI type anywhere in a ViewModel: its base type, fields, properties, events, method signatures, locals, and every type and member its method bodies use. UI means the assemblies PresentationFramework (Window, MessageBox, Controls, `Microsoft.Win32.OpenFileDialog`), PresentationCore (Visibility, Brush), System.Windows.Forms, MaterialDesignThemes.Wpf (DialogHost, PackIconKind), and the namespace `System.Windows.Threading` (Dispatcher, DispatcherTimer) |
| M2 | `Application.Current` (part of M2; the rest of M2 stays a review item) |
| A1 | `Task.Wait`, `Task.WaitAll`, `Task.WaitAny`, `Task<T>.Result`, `ValueTask<T>.Result`, `GetAwaiter().GetResult()` |
| A2 | An `async void` method that is not an event handler `(object sender, XxxEventArgs e)` |

A ViewModel is a type whose name ends in `ViewModel` (rule 9), together with its nested types. The nested
types include what the compiler generates: async methods become state machines and lambdas become closure
classes, so a `MessageBox.Show` after an `await` or inside a lambda is found too. `ICommand`,
`ObservableCollection<T>`, and `ICollectionView` are not UI and pass.

The test does not follow calls into helpers outside the ViewModel, does not see reflection
(`Type.GetType("...")`), and does not judge the other checklist items. Reviews still use
[review-checklist.md](review-checklist.md); a passing test lets the review skip M1, A1, A2, and
`Application.Current`.

## When to add it

- Env A and B only. Env C (Visual Studio 2012) keeps the review checklist; do not port the test to it.
- A WPF project in env A or B with no `ViewModelRulesTests` (search the test projects): propose it in one
  line when a task works on ViewModels, and once per project. Adding it is the developer's decision,
  because it can fail on old code.
- On a yes, or when the developer asks for such a test in their own words: in a sforge project
  (`.sforge.json` exists) the change goes through a `/sforge:forge` task of type `chore` named
  `mvvm-arch-test`; otherwise edit the repository directly.

## Add it

1. **Test project.** Use the existing unit test project that references the application. None: create
   one as the `testing` skill says (xUnit), next to the others.
2. **Copy** the template into it unchanged except:
   - the namespace;
   - `ViewModelAssemblies`: one ViewModel type from each assembly that holds ViewModels;
   - in an MSTest or NUnit project, the test attributes and the final assert (`[TestClass]`/`[TestMethod]`
     with `Assert.IsTrue(report.Count == 0, ...)`; NUnit `[Test]` with `Assert.That(report, Is.Empty, ...)`).
   It is C# 7.3 so .NET Framework projects compile it. Leave the rule sets alone.
3. **Package.** .NET: nothing; `System.Reflection.Metadata` is part of it. .NET Framework 4.7.2/4.8: add the
   `System.Reflection.Metadata` package in the project's package format (PackageReference or
   packages.config), the newest version whose package supports that framework. No other package: a
   third-party architecture library is not needed and offline machines may not get it.
4. **Run it** with the project's test command (`dotnet test --filter FullyQualifiedName~ViewModelRulesTests`,
   or the project's own) and read the result. Each violation is one line:
   `Monitor.ViewModels.SettingsViewModel: M1 uses System.Windows.MessageBox`.
5. **Report every violation** to the developer as the test printed it, with the file and line you find for
   it and the fix the topic reference gives (a dialog goes through `IDialogService`, see
   [dialogs.md](dialogs.md); blocking waits become `await`, see [async-commands.md](async-commands.md)).
   The developer decides per violation:
   - **fix it**: in this task when it is small, otherwise in its own task; or
   - **allow it**: add the line to `Allowed` with the reason. The test fails when an allowed line no longer
     occurs, so the list only shrinks.

   Until the developer has decided, leave the test failing and say so. Never make it pass on your own by
   allowing a line, changing the rule sets, renaming or excluding a ViewModel, or skipping the test; and
   never rewrite a ViewModel to satisfy it without saying which lines changed and why.
6. **Prove it catches a violation.** Add a new private method that nothing calls to one ViewModel,
   `private void PlantedViolation() { System.Windows.MessageBox.Show("x"); }`, run the test, see it fail on
   that ViewModel, and remove the method again (not committed). Never put the call into a method that
   runs: a ViewModel test would open a real message box and hang the test run. A rule test that was never
   seen failing proves nothing.

## Acceptance cases of the `mvvm-arch-test` chore

Each run, never claimed from reading files:

- with the planted `MessageBox.Show`, the test fails and names that ViewModel and `System.Windows.MessageBox`;
- without it, and with every existing violation fixed or allowed with a reason, the test passes in the
  project's normal test run;
- no package other than `System.Reflection.Metadata` (on .NET Framework) was added.

## When the test fails later

A new failure is a real violation in a change: fix the ViewModel the way the topic reference says. Adding
a line to `Allowed` needs the developer's agreement and a reason, like any exception to a rule.
