# Phase: verify

Verification is done by a fresh `sforge:verifier` subagent that did not write the code (T0-5, T4-7).

1. Brief the verifier: the worktree path, the req file, the commit to verify (`git rev-parse HEAD`), and
   the case ids. It runs the tests of every `auto` case, drives every `agent` case with the project's verify skill,
   and captures evidence into `.sforge/evidence/<case id>/`. A FAIL does not end the run: the verifier finishes every
   case and reports all problems at once. It stops early only when the program does not build or start.
   A round runs only the tests tagged with its case ids, with a filter. Never ask for the full tests in the brief,
   unless a case's own steps do: they run in the [pr phase](pr.md#full-tests).
   After a verification of an earlier commit, this is a [later round](#later-rounds): the test lead's plan replaces the
   case ids in the brief.
   For a WPF app, the verifier keeps the red frame that `sforge ui launch` shows (no `--no-banner`): it tells
   people not to touch the mouse and keyboard. The verifier runs `sforge ui close` as soon as the cases are
   driven, so the frame goes away.
   The verifier records each result: `sforge verify record <case id> <PASS|PASS+NOTES|FAIL|INCONCLUSIVE>
   --by verifier --evidence .sforge/evidence/<case id> [--note '...']`. The result covers the current HEAD
   only. A result you record yourself leaves out `--by`; sforge records it as `session`.
   Name the developer's language in the brief: every `--note` is written in it, because the app shows the notes.
   Test names, commands, and paths stay as they are.
   When Decisions names an accepted mockup, the brief names its file and the ui-ux skill's folder, and the verifier
   compares the running screens with it (below).
2. For every `manual` case, ask the developer with an AskUserQuestion card; only the developer can pass a manual case.
   - Run `sforge verify list` first: the developer may have recorded the case in sforge-app. A result by
     `developer` at HEAD counts: do not ask that case and do not record it again. The note of a FAIL is the reason.
     In a later round, wait for the verifier first: a pass that it carried counts too, so you ask only the others.
   - One question per case, with everything needed to do the check: why only a person can judge it (`why-manual`),
     the steps, the expected result, what is easiest to misjudge (`watch-for`), and what you observe at the same
     time (a serial log, a log file). The last line asks whether it passed.
   - When the case needs a WPF app open, you open it before you ask: run `sforge ui close` if the automatic run's
     app is still open, then `sforge ui launch <exe> --no-banner`, because the developer must use the mouse and
     keyboard. Do this also when the project's verify skill does not name the option. After any answer, run
     `sforge ui close`.
   - Options: passed, not passed, cannot test now (labels in the developer's language, such as 通過, 沒通過,
     現在沒辦法測). The description of the second says to write what went wrong under 其他 (Other). No pros and cons.
   - After the answer, run `sforge verify list` again, and record what is not there yet with `--by developer`. A
     typed answer that says what went wrong is a FAIL with that text as its note. Not passed without a text: ask
     what went wrong with one more card. Cannot test now: record nothing, the case stays open.
3. Read the verifier's table and the evidence yourself; you own the result.
4. FAIL: go back to implementation with a fresh implementer and the verifier's report.
   One fix round takes every problem of the report, not only the first one. Then run a later round.
   INCONCLUSIVE: fix the environment or the tool, then verify the case again.

## Later rounds

Any commit after a verification needs a later round: a fix, a merge of the base branch, a change after the PR opened.
It verifies the affected cases again and carries the pass of the others to HEAD.

- **The test lead decides the scope, not you.** Start a fresh `sforge:test-lead` for every later round. Its brief holds
  the worktree path, the req file, the commit to verify, the implementer's impact report word for word (or that there is
  none), and whether the PR is open. It writes the plan `.sforge/evidence/test-plan/<short sha>.md`: the cases to verify
  again, the cases to carry, and with an open PR whether the full tests are needed.
- **Give the verifier the plan's path, and do not rewrite the plan.** Your brief may add a case to verify again, never
  remove one.
- **The diff of a case** is `git diff --submodule=diff <commit> HEAD` from the commit where the case was really verified.
  `sforge verify list --json` gives it: `latest.carried.verifiedCommit`, or `latest.commit` when `latest.carried` is null.
- **Affected** means that the diff touches code, a style, a resource, or data that the case's screen or steps reach,
  directly or through something shared: a service, a theme, a base class, a common control, a build setting, a package
  version.
  A case whose own text or accepted mockup changed is affected too; `.sforge/` is not in the diff.
- **Always verified again:** every `auto` case, a case whose last result is not PASS or PASS+NOTES, and a case of
  which you are not sure. "Probably not affected" is not sure.
- **The verifier checks the plan** against the same diff before it carries anything, without repeating the test lead's
  search for usages. It may verify a case that the plan carries, never the other way, and says why in its report.
- **The verifier carries, never you:** `sforge verify carry <case id> --from <full sha> --reason '...' --by verifier
  --commit <full sha of HEAD>`. `--from` is the commit where the case was really verified, also after an earlier
  carry, and the reason covers the whole diff from there to HEAD, in the developer's language. When the command
  refuses, the case is verified again; when it says that HEAD moved, the verifier stops and reports it.
- **The sweep is repeated only when the look can have changed:** the diff touches a layout, a style, a resource, a
  text, or data that the case's screen shows, or you are not sure. Otherwise the verifier drives the steps of an
  affected case once, in the default window, and its note says that the earlier sweep still holds and why. A case that
  has no earlier pass is always swept.
- **`manual` cases follow the same rule:** an unaffected one keeps the developer's pass; an affected one is asked
  again (step 2).

## Sweep the screens

A layout that is right in one window size, language, or theme can be broken in another. For each `agent` case that
shows a screen, check every state that the case reaches in all these combinations, in one run
(a later round may leave the sweep out, see [Later rounds](#later-rounds)):

- Take the combinations, and how to switch each, from the `Sweep` section of the project's verify skill. Without that
  section, use the states of the accepted mockup, the smallest and the default window size, and every language and
  theme that the program offers: each language in both sizes, and each further theme in one size.
  The smallest size is the minimum that the program sets (`MinWidth`, `MinHeight`) or the size that the mockup is drawn
  at. With neither, check the default size only: never shrink a window to the limit of Windows, and a missing minimum
  is no problem of the case.
  Search the startup code, the launch options, the settings, and the resource files for them before you conclude that
  there is only one: the default in the XAML does not show the others.
- `sforge ui` cannot resize a window. When the verify skill does not say how, set the size of the window that this run
  started from a script.
- Capture first, judge after: take the pictures of all cases and combinations in one go, run `sforge ui close`, then
  read them one by one. Name each file after its state and combination, such as `error-min-de-dark.png`.
- Look for what is cut off, overlaps, is not translated, or cannot be read on its background.
- A problem in any combination fails the case. Its note names every problem, each with its combination.
- A combination that could not be reached was not checked: without another problem the case is INCONCLUSIVE, and the
  note names it.

## Compare the screen with the accepted mockup

For each `agent` case that shows a screen of the accepted mockup, in the state the case reaches:

- Render the mockup with `scripts/MockupCheck.ps1 render` of the ui-ux skill, and capture the program with
  `sforge ui screenshot` and `sforge ui tree`. Put both pictures into the case's evidence.
- Compare them side by side by the table below. Sample data is not text to compare. A note or a FAIL names the control
  by its data-id and the theme entry.
- A verifier that cannot see images compares `elements.txt` and the ids, order, and texts of the tree, reads the
  XAML for the areas and for the brush, font, and style of each control, and starts the note with "compared without
  looking at the pictures" in the developer's language. Never report a look that did not happen.

| Difference | Result |
|------------|--------|
| A control or a state is missing or extra; an area is somewhere else; controls stand in another order; a text differs | FAIL |
| A color or the font does not come from the theme entry that the mockup's `:root` names as its source (also a control that kept the toolkit's or the system's look) | FAIL |
| Spacing, size, or font size differs a little; HTML and the program draw the same thing differently | PASS+NOTES: say what differs |
| The developer agreed to the change after accepting the mockup (it is in Decisions) | No difference |

Not a PASS:
- "It compiles" or "the unit tests pass" for a bug whose reproduction must pass.
- The implementer's own report.
- INCONCLUSIVE, or a check on the wrong surface (host tests where the device was required).
- One entry point verified as if all were.
- A `manual` case that the developer has not confirmed.
- A result from before the last commit: it needs a later round, which verifies the case again or carries its pass.

Done when: every case is PASS or PASS+NOTES for the current commit (a carried pass counts).
Then `sforge phase set integrate`.
