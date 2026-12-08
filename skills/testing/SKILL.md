---
name: testing
description: "Write, structure, and review automated tests in C# and C: tests written before the code that carry the acceptance case ids (xUnit Trait, MSTest TestCategory, NUnit Property, C test names), stubs so they compile and the check that they fail for the right reason, characterization tests that record current behavior before untested code is changed, hand-written fakes, ViewModel tests, FlaUI UI tests for WPF, and host-side C unit tests built with the project's own toolchain. Use this whenever you write or change tests, are asked to write tests first or show that they fail, are about to change code that has no tests, add a unit test to firmware, or review tests, even if the user does not say \"testing\". Not for driving the running program to verify a feature (that is the project's verify skill), and not for choosing what to accept (the acceptance cases come from the spec)."
---

# Testing

Tests are the executable form of the acceptance cases. They prove behavior that a user of the code can
observe, they fail when that behavior breaks, and they keep passing when only the internals change.

## Step 1: Find what the project already has

Read before writing: the test projects or test folders, their framework, the fakes and helpers that exist,
how the tests are built and run (`.sforge.json` `testCommand`, a `Makefile`, CI files, the README), and the
spec or req file with the acceptance cases. Add to what exists; never start a second framework or a second
build for tests next to an existing one.

| Situation | Framework |
|-----------|-----------|
| The project has tests | Its framework, its folder layout, its naming |
| New C# test project, modern .NET or .NET Framework 4.7.2/4.8 | xUnit |
| New C# test project, Visual Studio 2012 toolchain | The built-in MSTest (`Microsoft.VisualStudio.QualityTools.UnitTestFramework`) |
| C (firmware) | The project's host test setup; none yet: ask the developer (see [references/c-host-tests.md](references/c-host-tests.md)) |

Do not raise a project's target framework, language version, or package format to get a newer test library.

## Step 2: Pick the job

| Job | Read |
|-----|------|
| Tests for acceptance cases, written before the code | [references/case-ids.md](references/case-ids.md), then the rules below |
| Changing code that has no tests | [references/characterization.md](references/characterization.md) first |
| ViewModel, service, and other C# unit tests; fakes | [references/csharp-tests.md](references/csharp-tests.md) |
| WPF UI tests that click through real windows | [references/ui-tests.md](references/ui-tests.md) |
| Unit tests for firmware C code on the PC | [references/c-host-tests.md](references/c-host-tests.md) |
| Reviewing tests | The rules below, then the checklist at the end of each reference |

## Rules for tests written before the code

1. **One acceptance case, one or more tests, each tagged with the case id.** The tag is how the case, the test,
   the feature map, and the PR find each other: xUnit `[Trait("AC", "<id>")]`, MSTest `[TestCategory("<id>")]`,
   NUnit `[Property("AC", "<id>")]`, C: the id in the test function name with `.` and `-` turned into `_`.
   Details and how each is run alone: [references/case-ids.md](references/case-ids.md).
2. **Expected values come from the acceptance case**, never from running the code or reading it. A number
   the case does not give is a question for the developer, not a value to copy from the output.
3. **Compile against stubs.** Add the types and members the case needs with bodies that do nothing useful:
   `throw new NotImplementedException()` in C#, a function that returns an error code in C. Do not
   implement the behavior while writing its tests.
4. **Run them and read the failures: the red check.** Every new test must fail at run time for the reason the
   case describes: an assertion that shows the old or missing behavior, or the stub's
   `NotImplementedException`. These are not a red check: a build error, "no test matched the filter", a
   crash in the test's own setup, a test that passes already. Fix the test until each failure is the
   expected one, and say so in the report: test, failure, why it is the expected one.
5. **A test that passes before the change** describes behavior that already exists. Keep it as a
   characterization test if it protects the change, and say that it was green from the start.
6. **Observable behavior only.** Assert return values, state readable through the public interface, raised
   events and property changes, errors that callers branch on (the type, not the message), and calls on
   fakes that stand for the outside world. Do not assert private fields, call order inside the unit, or
   log text.
7. **One behavior per test**, named for it: `Export_SkipsDisabledChannels`,
   `test_ring_buffer_put_fails_when_full`. Arrange, act, assert; no logic or loops that compute the expected
   value.
8. **Fast and independent.** No sleeps (inject a clock), no shared state between tests, no dependence on
   test order, no network, no real devices, no files outside a temporary folder the test creates.

In a sforge task, `sforge target` runs each case's tests, checks that they fail for the expected reason, and
commits and locks them; after that a locked test changes only with the developer's agreement.

## Boundaries

- Which behavior to accept is decided in the spec; this skill writes and runs the tests for it.
- Driving the real program (a WPF app through `sforge ui`, a device through `sforge serial`) to verify an
  `agent` acceptance case belongs to the project's verify skill (`/sforge:verify-setup` creates it).
  UI tests here are code in the test project that CI or a developer runs.
- Testing a web front end in a browser (Playwright) follows `sforge-web:webapp-testing` when the
  `sforge-web` companion plugin is installed.
- Platform details for firmware (ESP-IDF, Zephyr, STM32, FX2/FX3) belong to the firmware C skill (`fw-c`)
  when it is installed; MVVM structure that makes a ViewModel testable belongs to the `mvvm` skill.
- Comments in test code are in English, whatever language the conversation uses.
