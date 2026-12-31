# Phase: integrate

1. Merge the newest base branch into the task branch (`git fetch`, then `git merge <remote>/<base>`).
   Resolve conflicts; a conflict in a locked test is a stop-and-ask. The merged branch builds before you go on.
2. Move this task's acceptance cases into the project's feature map (the verify skill's `features/`):
   new cases are added, changed behavior updates the existing entry. Write current behavior, not wishes.
3. Update other current-state documents that the change made wrong. Keep them short; derive instead of copy.
4. Make sure every decision that matters is in a commit message or ready for the PR's `## Why` (K-01).
5. Review the corrections of this task: `sforge lessons list --task <id>`. For each kind marked repeated,
   propose a structural fix to the developer as `/sforge:lessons` (Review) says; lessons about sforge itself
   wait for the export.
6. Commit.
7. If HEAD moved since the verification, run one later round ([verify.md](verify.md#later-rounds)). It covers the merge
   and the commits of this phase together. A fix that it needs is committed and gets its own round. The full tests wait
   for the pr phase.
   Then `sforge phase set pr`.

Done when: the branch contains the newest base, the feature map is updated, and every case is PASS or PASS+NOTES for the
current commit.
