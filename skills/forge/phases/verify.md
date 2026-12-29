# Phase: verify

Verification is done by a fresh `sforge:verifier` subagent that did not write the code (T0-5, T4-7).

1. Brief the verifier: the worktree path, the req file, the commit to verify (`git rev-parse HEAD`), and
   the case ids. It runs every `auto` test, drives every `agent` case with the project's verify skill,
   and captures evidence into `.sforge/evidence/<case id>/`.
   For a WPF app, the verifier keeps the red frame that `sforge ui launch` shows (no `--no-banner`): it tells
   people not to touch the mouse and keyboard. The verifier runs `sforge ui close` as soon as the cases are
   driven, so the frame goes away.
   The verifier records each result: `sforge verify record <case id> <PASS|PASS+NOTES|FAIL|INCONCLUSIVE>
   --by verifier --evidence .sforge/evidence/<case id> [--note '...']`. The result covers the current HEAD
   only. A result you record yourself leaves out `--by`; sforge records it as `session`.
   Name the developer's language in the brief: every `--note` is written in it, because the app shows the notes.
   Test names, commands, and paths stay as they are.
2. For every `manual` case, ask the developer with an AskUserQuestion card; only the developer can pass a manual case.
   - Run `sforge verify list` first: the developer may have recorded the case in sforge-app. A result by
     `developer` at HEAD counts: do not ask that case and do not record it again. The note of a FAIL is the reason.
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
   INCONCLUSIVE: fix the environment or the tool, then verify again.

Not a PASS:
- "It compiles" or "the unit tests pass" for a bug whose reproduction must pass.
- The implementer's own report.
- INCONCLUSIVE, or a check on the wrong surface (host tests where the device was required).
- One entry point verified as if all were.
- A `manual` case that the developer has not confirmed.
- Any commit after the verification: results cover only the commit they name.

Done when: every case is PASS or PASS+NOTES for the current commit. Then `sforge phase set integrate`.
