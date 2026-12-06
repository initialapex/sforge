# Phase: integrate

1. Merge the newest base branch into the task branch (`git fetch`, then `git merge <remote>/<base>`).
   Resolve conflicts; a conflict in a locked test is a stop-and-ask.
2. If the base branch brought changes: run all `auto` tests again, and re-run the `agent` cases of the
   features those changes touched. `manual` cases are repeated only when the changes touched them (T3-c).
3. Move this task's acceptance cases into the project's feature map (the verify skill's `features/`):
   new cases are added, changed behavior updates the existing entry. Write current behavior, not wishes.
4. Update other current-state documents that the change made wrong. Keep them short; derive instead of copy.
5. Make sure every decision that matters is in a commit message or ready for the PR's `## Why` (K-01).
6. Review the corrections of this task: `sforge lessons list --task <id>`. For each kind marked repeated,
   propose a structural fix to the developer as `/sforge:lessons` (Review) says; lessons about sforge itself
   wait for the export.
7. Commit. `sforge phase set pr`.

Done when: the branch contains the newest base, the feature map is updated, and the checks pass.
