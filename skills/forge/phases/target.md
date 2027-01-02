# Phase: target

Set the target before the arrow (P-02, P-04). Read `principle-target-before-arrow` and
`principle-test-behavior-not-implementation` first.

1. Create the interfaces and types that Decisions and Design name, with stub bodies
   (`throw new NotImplementedException()` in C#, a stub that returns an error code in C), so the tests compile.
2. For every `auto` case, write at least one test and tag it with the case id. The tags:
   xUnit `[Trait("AC", "<id>")]`, MSTest `[TestCategory("<id>")]`, NUnit `[Property("AC", "<id>")]`,
   C test names containing the id, such as `test_device_list_reconnect_refresh`.
   Derive every expected value from the acceptance case, never from code. The `testing` skill has the
   details per framework, fakes, UI tests, and host-side C tests.
3. For every `agent` case, check that the project's verify skill (`.claude/skills/verify-<app>/`) can drive it.
   If the project has no verify skill yet, tell the developer and offer `/sforge:verify-setup` first.
4. Run `sforge target --json`. It checks that every `auto` case has a tagged test, runs each case's tests
   (`dotnet test --filter`, or `testCommand` from `.sforge.json` for C), and requires each to fail **for the
   expected reason**: not a build error, not "no test ran", not already passing (a `refactor` expects its
   characterization tests to pass instead). Logs go to `.sforge/evidence/target/`. Read each log and confirm
   the failure is the one the case describes.
5. When everything is right, `sforge target` commits all changes with the trailers `Sforge-Target: <task id>`
   and one `Sforge-Case: <id>` per case, and sets the phase to `implement`. On an error, fix what it lists and
   run it again.

From now on the tagged tests, their helpers (methods, fields, and fake types of the test code that they use),
and their test data files are locked; `sforge lock list` shows them. Hooks ask before an edit changes one,
and the commit-msg hook rejects a commit that changes one. To change a locked item: stop, explain whether the
test is wrong or the requirement changed, and get the developer's agreement. Record the reason in Decisions,
and commit the change with the trailer `Sforge-Unlock: <Type.Member or file>; <reason>`.

Done when: every `auto` case has a failing tagged test committed with the target trailer.
