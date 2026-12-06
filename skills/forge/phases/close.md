# Phase: close

After the developer merged the PR (or confirmed the local merge):

1. From the main checkout, run `sforge close <task id> --json`. It removes the worktree and the local branch
   only when the branch is merged into the base branch; otherwise it reports the unmerged commits.
2. Deleting the remote task branch is class A: ask once, together with any other push.
3. Report what was removed.

Abandoning a task instead: `sforge abandon <task id>` lists the commits that would be lost; show them to
the developer, and only after they agree run it again with `--yes`.
