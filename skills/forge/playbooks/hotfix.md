# Playbook: hotfix

**You own a minimal fix of a released version.** Starts from the newest release tag on main, not from develop.
Read `principle-fix-root-causes`.

## Spec

1. Run phase `start` with `--type hotfix --version X.Y.Z` (the version this hotfix releases: the next patch
   number after the current release). Skip when resuming.
2. **Reproduce it yourself** on the released build or device. Ask the developer to reproduce only with a
   stated reason why you cannot.
3. Write Goal: the wrong behavior, the expected behavior, the reproduction steps, and the released version.
4. The reproduction becomes the first acceptance case; record the current behavior around it as cases too.
   Keep the scope to the defect: everything else waits for develop.
5. Read [reference/design-diagrams.md](../reference/design-diagrams.md) and draw the design into Design, before any
   question to the developer. It says which diagrams this task needs. Redraw them after every answer that changes the
   design. In a session that sforge-app did not start, the message with the questions shows every diagram as a `mermaid`
   block, above the question card.
6. Ask the Open questions in rounds (class B in the forge skill); move answers to Decisions.
7. Run phase `spec-gate`.

## Target

8. Run phase `target`. The reproduction test fails before the fix, for the reason the report describes.

## Implement

9. Find the cause by elimination with runtime evidence; confirm the mechanism before the fix.
10. Delegate the smallest fix that the evidence justifies to `sforge:implementer`.
11. The commit order shows the failing reproduction before the fix. `sforge phase set verify`.

## Finish

12. Run phase `verify` on the released configuration.
13. Phase `integrate`: n/a for the develop merge: a hotfix never takes develop. Still update the feature map
    entries the fix changed, and commit. `sforge phase set pr`.
14. Add the `vX.Y.Z` section to the CHANGELOG (the fix, in the user's words) and commit it. When the
    developer releases with `/sforge:release`, run the full tests now ([pr.md](../phases/pr.md#full-tests)) and release
    only after they passed; phase `pr` is then n/a. Otherwise run phase `pr` against main.
15. Releasing the hotfix (merge into main, tag `vX.Y.Z`, package the tag, merge main back into develop, push)
    is class A: hand it to `/sforge:release` (its sections 3 to 5). It lists every action, asks once, and
    then settles the publishing and every other question.
16. The close that ends section 5 of `/sforge:release` is phase `close` of this task
    (`sforge close <task id>` from the main checkout); do not run it twice.

**Reply:** what was broken, the root cause, the fix, the failing-then-passing evidence, the version, and the
release actions done.
