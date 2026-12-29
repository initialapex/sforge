# Phase: close

After the developer merged the PR (or confirmed the local merge; a study: after its 結案總結 is written), close the task.
Closing is the last step. While a question to the developer has no answer, work they asked for in this task is not
done, or you still have something to ask or propose, keep the workshop open and settle that first, with a card. A
follow-up task is settled by the answer: it runs in its own workshop
(a study lists its proposals in the 結案總結, without a card). The report after the close asks nothing. Then:

1. Leave the worktree first: Windows cannot remove a folder that a process stands in. A session that entered
   it with EnterWorktree runs ExitWorktree (`keep`). A shell moved into it (`cd`, `Set-Location`) moves to the
   main checkout in a command of its own, because the shell tools start each command where the last one ended.
   Then, in the next command, from the main checkout, run `sforge close <task id> --json`. It removes the worktree and the local branch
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
4. When the task branch still exists on the remote (`git ls-remote --exit-code <remote> refs/heads/<branch>`),
   delete it (`git push <remote> --delete <branch>`) without asking first: it is class A, and sforge's guard
   hook asks the developer, showing the command. Declined: the branch stays; report it and try no other way.
5. Report what was removed and the archive folder (`data.archive.folder`).

## Abandoning a task instead

A task given up with a reason keeps its record; one given up without a reason keeps nothing (ROLE-09).

1. Run `sforge abandon <task id>` without `--yes`. It lists the commits that would be lost and deletes nothing.
2. Ask why the task is abandoned with one AskUserQuestion call
   ([decision-format.md](../reference/decision-format.md); no pros and cons). The question first names those commits and
   says that with a reason the task is archived (the req file and the meeting records), that without one nothing is
   kept, and that a reason is typed under 其他 (Other). After a line break, its last line asks only why the task is
   abandoned. Options: abandon without a reason, and do not abandon.
   Never run `--yes` before the answer.
3. With their reason: `sforge abandon <task id> --reason '<their words>' --yes`. Without one, when they still
   want to abandon: `sforge abandon <task id> --yes`. Never make up a reason.
4. Report what was removed, and the archive folder when there is one.
