# Analyzers: the checklist items the compiler checks

Three review-checklist items are exact enough for a compiler rule, and the .NET SDK already ships the rules.
Turned on in `.editorconfig`, they report at build time, in the IDE and in CI, with no package:

| Rule | Checklist | Reports | Severity |
|------|-----------|---------|----------|
| CA2200 | OOD-E3 | `throw ex;` inside a `catch`, which resets the stack trace | error |
| CA1031 | OOD-E2 | `catch (Exception)` or a bare `catch` that does not rethrow | error |
| CA1852 | OOD-S3 | An internal class that nothing derives from and is not `sealed` | warning |

A `catch (Exception)` that ends in `throw;` passes CA1031. CA1852 judges internal types only: a public
class meant for other assemblies stays a review item. CA1852 is a warning, because a new class is often
unsealed while it is being written; reviews and CI warnings catch the rest.

The rules do not judge the other checklist items. Reviews still use [review-checklist.md](review-checklist.md);
they skip OOD-E2, OOD-E3, and OOD-S3 for internal classes and check only that no suppression was added
without a reason.

## When to add it

- SDK-style projects only (`<Project Sdk="Microsoft.NET.Sdk">`, WPF projects included): env A, and env B
  projects in the SDK format. An old-format csproj (env B with `packages.config`, env C)
  would need the analyzer package; keep the review checklist there and do not add a package.
- A project that has none of the three rules set in its `.editorconfig`: propose it in one line when a task
  writes or reviews C# classes, once per project. Adding it is the developer's decision, because it can
  report on old code.
- On a yes, or when the developer asks for these checks in their own words: in a sforge project
  (`.sforge.json` exists) the change goes through a `/sforge:forge` task of type `chore` named
  `ood-analyzers`; otherwise edit the repository directly.

## Add it

1. **`.editorconfig`** at the solution root. Add the lines to its `[*.cs]` section; with no file, create it
   with `root = true` and this section:

```ini
[*.cs]
# Object-oriented design rules (the ood skill, references/analyzers.md)
dotnet_diagnostic.CA2200.severity = error
dotnet_diagnostic.CA1031.severity = error
dotnet_diagnostic.CA1852.severity = warning
dotnet_code_quality.CA1852.ignore_internalsvisibleto = true
```

   `ignore_internalsvisibleto` keeps CA1852 working in an assembly that opens its internals to the test
   project; without it the rule reports nothing there.
2. **Targets before .NET 5** (`net472`, `net48`): the SDK does not run its analyzers for them by default.
   Add `<EnableNETAnalyzers>true</EnableNETAnalyzers>` to the `PropertyGroup` of each project, or once in
   `Directory.Build.props` when the solution has one. .NET 5 and later need nothing.
3. **Build** with the project's build command and list every CA2200, CA1031, and CA1852 report. Each one
   names the file and line: `Parser.cs(16,17): error CA2200: Re-throwing caught exception changes stack
   information`. The first build after the change fails on every existing CA2200 and CA1031 violation;
   that is the list to decide on.
4. **Report every violation** to the developer with the fix:
   - CA2200: `throw;` instead of `throw ex;`; when translating, pass the original as the inner exception.
   - CA1031: catch the specific exception the code can handle, or rethrow; a last-resort handler keeps its
     catch-all with a suppression.
   - CA1852: add `sealed`.

   The developer decides per violation:
   - **fix it**: in this task when it is small, otherwise in its own task; or
   - **suppress it** with the reason, right at the code:

```csharp
try
{
    return File.ReadAllText(path);
}
#pragma warning disable CA1031 // Last-resort fallback: a missing or locked file shows an empty editor
catch (Exception)
#pragma warning restore CA1031
{
    return string.Empty;
}
```

   Until the developer has decided, leave the build failing and say so. Never make it pass on your own by
   suppressing a line, lowering a severity, removing a rule, or turning off `EnableNETAnalyzers`.
5. **Prove it catches a violation.** Add a method that nothing calls to one class:
   `private static void PlantedViolation() { try { } catch (InvalidOperationException ex) { throw ex; } }`.
   Build, see CA2200 fail the build at that line, and remove the method again (not committed).

## Acceptance cases of the `ood-analyzers` chore

Each run, never claimed from reading files:

- with the planted `throw ex;`, the build fails with CA2200 at that line;
- without it, and with every existing violation fixed or suppressed with a reason, the build passes;
- the change touches only `.editorconfig` and, for targets before .NET 5, `EnableNETAnalyzers`; no package
  was added.

## When a rule reports later

A new report is a real violation in a change: fix it as step 4 says. A new suppression needs the
developer's agreement and a reason, like any exception to a rule.
