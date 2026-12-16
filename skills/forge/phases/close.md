# Phase: close

After the developer merged the PR (or confirmed the local merge; a study: after its 結案總結 is written):

1. From the main checkout, run `sforge close <task id> --json`. It removes the worktree and the local branch
   only when the branch is merged into the base branch; otherwise it reports the unmerged commits. A study is
   never merged: close removes it when its branch has no commits beyond its start commit (`at` in the req
   file) and `.sforge/report.html` has its 結案總結, and discards the uncommitted trials; otherwise it lists
   the study's own commits or what the report misses.
2. Before removing anything, close archives the task in `<main checkout>/.sforge/archive/<task id>/` (or
   under `archiveRoot` in `.sforge.json`): `workspace.md` (status, dates, the PR link, the Goal, a table of
   the meetings), the last `req.md` (and a study's `report.html`), one meeting record per thread under `meetings/`, and the scratch files the
   threads refer to, such as mockups. The archive stays on this machine and is ignored by git.
3. When close fails because the archive cannot be written, nothing was deleted: report the reason and the
   folder it names to the developer (a full disk, a read-only folder, a wrong `archiveRoot`), and after they
   fix it run close again; it replaces a partial archive.
4. Deleting the remote task branch is class A: ask once, together with any other push.
5. Report what was removed and the archive folder (`data.archive.folder`).

## Abandoning a task instead

A task given up with a reason keeps its record; one given up without a reason keeps nothing (ROLE-09).

1. Run `sforge abandon <task id>` without `--yes`. It lists the commits that would be lost and deletes nothing.
2. In one message, show the developer those commits and ask why the task is abandoned. Say that with a reason
   the task is archived (the req file and the meeting records) and without one nothing is kept. Then stop and
   wait for the answer; never run `--yes` in the same turn.
3. With their reason: `sforge abandon <task id> --reason "<their words>" --yes`. Without one, when they still
   want to abandon: `sforge abandon <task id> --yes`. Never make up a reason.
4. Report what was removed, and the archive folder when there is one.
