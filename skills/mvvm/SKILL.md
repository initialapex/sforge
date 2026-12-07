---
name: mvvm
description: 'Design, write, refactor, and review WPF desktop code with the MVVM pattern - ViewModels, commands, bindings, DI, navigation, messaging, validation, dialogs, and an architecture test that fails when a ViewModel uses UI types, blocks on a task, or has async void - using CommunityToolkit.Mvvm on modern .NET and .NET Framework 4.7.2/4.8, or a hand-written minimal base on old toolchains such as Visual Studio 2012. Use this whenever the work touches a WPF / XAML desktop project (a .csproj with UseWPF, or .xaml windows and user controls), even if the user does not say "MVVM": adding a window, page, dialog, confirmation, or feature; moving logic out of code-behind; wiring services; making a ViewModel testable; keeping UI code out of ViewModels; or reviewing WPF code. Not for web front ends, WinUI, MAUI, or Avalonia, and not for visual styling or themes.'
---

# WPF MVVM

Write and review WPF code so that Views stay thin, ViewModels hold presentation logic
and can be unit tested without a window, and Models and services hold the business
logic. The same shape is used on every toolchain; only the base library changes.

## Step 1: Find the environment

Read the project's `.csproj` and `.sln` before writing code, because the environment
decides which base types, language features, and DI style are available. Details,
signals, edge cases, and how to build when this machine lacks the toolchain are in
[references/environments.md](references/environments.md).

| Env | Signals | MVVM base | DI | C# |
|-----|---------|-----------|----|----|
| **A** modern .NET | SDK-style csproj, `<TargetFramework>net8.0-windows</TargetFramework>` or later, `<UseWPF>true</UseWPF>` | CommunityToolkit.Mvvm 8.x with source generators | Generic Host (`Microsoft.Extensions.Hosting`) | latest |
| **B** .NET Framework on a current toolchain | `<TargetFrameworkVersion>v4.7.2</TargetFrameworkVersion>` or v4.8 (or an SDK-style csproj targeting `net472`/`net48`), solution saved by Visual Studio 2022 | CommunityToolkit.Mvvm 8.x; source generators need `<LangVersion>` 8.0 or later | Manual composition root in `App.OnStartup` | as set in the csproj |
| **C** old toolchain | Solution saved by Visual Studio 2012 (`VisualStudioVersion = 11.0...` or `# Visual Studio 2012`), `.NET Framework 4.5` | Hand-written minimal base from [templates/legacy/](templates/legacy/) | Manual composition root in `App.OnStartup` | 5 |

If the signals disagree or are missing (for example a v4.5 project in a Visual Studio
2022 solution), ask the developer which toolchain builds it. Do not raise a project's
target framework, language version, or package format without asking: other machines
or build servers may depend on them. That holds also when this machine cannot build the
project as it is.

## Step 2: Pick the mode

- **Design / implement**: the developer asks for a feature, window, dialog, service, or
  a refactor. Follow the core rules below and read the topic reference before writing
  that kind of code. New or changed ViewModel behavior gets ViewModel tests (the
  `testing` skill: hand-written fakes, xUnit in env A/B, the built-in MSTest in env C).
- **Review**: the developer asks to review or check WPF code, or a task's changes
  include WPF code. Go through
  [references/review-checklist.md](references/review-checklist.md) and report each
  finding with `file:line`, the rule it breaks, and the fix.
- **Existing code-behind project**: most older projects keep their logic in
  `*.xaml.cs`. Read [references/migration.md](references/migration.md): new code goes
  in MVVM, old code moves only when a change touches it.
- **Architecture test**: the developer wants UI code, blocking waits, or `async void`
  kept out of ViewModels by a test, or an env A/B project has none yet (then propose
  it). Read [references/architecture-test.md](references/architecture-test.md) and copy
  [templates/arch-test/ViewModelRulesTests.cs](templates/arch-test/ViewModelRulesTests.cs).

## What MVVM buys

Each core rule below protects one or more of these. When a rule has to be broken, say
so in the answer, with the reason and which of these the code loses. When a developer
asks why a rule exists, answer with the row, not with "it is the pattern".

| Benefit | What it means in practice | Rules |
|---------|---------------------------|-------|
| The View changes without touching logic | A new layout, a theme, a DialogHost instead of a MessageBox: only XAML or a View-layer service changes | 1, 3 |
| One ViewModel, several Views | The same ViewModel shown as a page or a dialog; navigation works by ViewModel type | 1, 9 |
| State lives in one place | Enabled state, validation errors, and the busy state stay consistent on every control bound to them | 3, 5 |
| The UI stays responsive and errors are seen | Long work and exception handling have one fixed place, so the window does not freeze or fail silently | 6 |
| Easier to split work and review | XAML and logic change separately; empty code-behind tells a reviewer where the logic is; services are swapped in one composition root | 2, 4, 7 |
| The program can be driven by tools | UI tests and `sforge ui` operate it through bound state and AutomationIds | 3, 10 |
| Behavior is tested without a window | ViewModel tests need no window, dispatcher, or device | 8 |

## Core rules

When a rule has to be broken, say so and why in the answer (see the table above).

1. **The ViewModel knows nothing about the View.** No `System.Windows.Controls`,
   `Window`, `MessageBox`, `Dispatcher`, `Visibility`, `Brush`, or element names in a
   ViewModel. Anything that needs the UI goes through an interface (`IDialogService`,
   `INavigationService`) implemented in the View layer. A ViewModel may reference
   `System.Windows.Input.ICommand` and `System.ComponentModel` types, which are not UI.
2. **Code-behind holds only view concerns.** `InitializeComponent`, focus, animation,
   drag visuals, and forwarding an event that has no command to a ViewModel command.
   No business logic, no service calls, no data access.
3. **Bind, don't push.** The View reads state through bindings and acts through
   commands. Code-behind does not set control values from data.
4. **Dependencies come in through the constructor.** ViewModels and services receive
   their interfaces in the constructor; they never call `new` on a service or reach a
   static locator. The composition root (Generic Host or `App.OnStartup`) is the only
   place that creates services.
5. **Commands own their enabled state.** Use `CanExecute` (or `[RelayCommand(CanExecute
   = ...)]`) instead of binding `IsEnabled` separately, and notify the command when the
   condition changes.
6. **Async work does not block or swallow.** Long work runs in an async command, the
   UI shows its running state, it can be cancelled when it can take long, and its
   exceptions are caught and shown. Never `.Result` or `.Wait()` on the UI thread.
7. **Messaging is for loosely related ViewModels only.** A parent talks to its child
   directly; the messenger is for ViewModels that do not know each other.
8. **Every ViewModel can be created in a unit test.** If a test would need a window or
   a real device, the dependency is missing an interface.
9. **Name by role.** `XxxView` (UserControl) / `XxxWindow` (Window) pairs with
   `XxxViewModel`; services are `IXxxService` / `XxxService`; messages end in `Message`.
10. **Every control a user operates has an `AutomationId`**
    (`AutomationProperties.AutomationId="SaveButton"`), so UI tests and `sforge ui` find
    it. `sforge check automation-id` lists the controls a change left without one.

In env A/B, the architecture test enforces rules 1 and 6, `Application.Current`, and
`async void`; the review covers the rest.

## Topic references

Read the one that matches the code you are about to write. Each has the pattern for
env A/B and env C.

| Topic | Reference |
|-------|-----------|
| Folder layout, naming, projects in the solution | [references/project-structure.md](references/project-structure.md) |
| ViewModel base, observable properties, commands | [references/viewmodels.md](references/viewmodels.md) |
| Composition root, DI, ViewModel lifetimes | [references/dependency-injection.md](references/dependency-injection.md) |
| Navigation (ViewModel-first) | [references/navigation.md](references/navigation.md) |
| Messenger between ViewModels | [references/messenger.md](references/messenger.md) |
| Validation (`INotifyDataErrorInfo`) | [references/validation.md](references/validation.md) |
| Async commands, cancellation, progress, errors | [references/async-commands.md](references/async-commands.md) |
| Dialogs and message boxes | [references/dialogs.md](references/dialogs.md) |
| ViewModel unit tests, fakes, UI tests | The `testing` skill |
| Architecture test of the ViewModel rules | [references/architecture-test.md](references/architecture-test.md) |
| Moving code-behind into ViewModels | [references/migration.md](references/migration.md) |
| Review checklist | [references/review-checklist.md](references/review-checklist.md) |

## Boundaries

- Styling, themes, colors, typography, and control templates belong to the `wpf-theme`
  skill when it is installed; this skill only cares that styling stays in XAML resources
  and out of ViewModels.
- Screen layout, task flows, and UI wording belong to the `ui-ux` skill when it is
  installed.
- General object-oriented design (class responsibilities, patterns in the Model layer)
  belongs to the `ood` skill when it is installed.
- How tests are written, tagged with acceptance case ids, and run belongs to the
  `testing` skill; this skill makes the ViewModel testable.
- Comments in generated code are in English, whatever language the conversation uses.
