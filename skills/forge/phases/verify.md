# Phase: verify

Verification is done by a fresh `sforge:verifier` subagent that did not write the code (T0-5, T4-7).

1. Brief the verifier: the worktree path, the req file, the commit to verify (`git rev-parse HEAD`), and
   the case ids. It runs every `auto` test, drives every `agent` case with the project's verify skill,
   and captures evidence into `.sforge/evidence/<case id>/`.
   The verifier records each result: `sforge verify record <case id> <PASS|PASS+NOTES|FAIL|INCONCLUSIVE>
   --by verifier --evidence .sforge/evidence/<case id> [--note "..."]`. The result covers the current HEAD
   only. A result you record yourself leaves out `--by`; sforge records it as `session`.
2. For every `manual` case, give the developer the steps, the expected result, and what you observe at the
   same time (a serial log, a log file). After they confirm, record it with `--by developer`; only the
   developer can pass a manual case.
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
