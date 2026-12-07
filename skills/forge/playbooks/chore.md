# Playbook: chore

**You own an unchanged product.** Build settings, dependencies, CI, tooling: no behavior that users see.

## Spec

1. Run phase `start` (skip when resuming).
2. Write Goal: what changes in the build or tooling, and why.
3. Dependency upgrades and new tools are class B when they change a framework or a runtime: put them in Open.
4. Acceptance: the build succeeds and every existing test passes; add a case for each tooling behavior that
   can be checked (a CI job runs, a script produces its file).
5. Ask the Open questions in rounds (class B in the forge skill); move answers to Decisions.
6. Run phase `spec-gate`.

## Target

7. Phase `target`: n/a: no new behavior to lock, unless a case needs a new test; then run phase `target`.
   When n/a, `sforge phase set implement`.

## Implement

8. Make the change in small commits; build and run all tests after each.
9. `sforge phase set verify`.

## Finish

10. Run phase `verify`.
11. Run phase `integrate`.
12. Run phase `pr`.
13. After the developer merges: run phase `close`.

**Reply:** what changed, versions before and after, and the build and test evidence.
