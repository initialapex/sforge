# Phase: start

Run from the main checkout (or any folder of the repository).

1. Start the workshop:
   ```
   sforge start --type <type> --name <name> --title "<one-line title>" --json
   ```
   A hotfix also needs `--version X.Y.Z`, the version it will release. A study that reviews a branch, a
   commit, or a PR head also gets `--at <ref>`: its worktree starts at that state.
   A task the developer opens from a tracker issue (they name the issue, or the sforge app's prompt says
   `--issue N`) gets `--issue <N>`: without `--title` the issue's title is the title, and the req file records
   `issue: <url>`, so `sforge pr body` writes `Closes #N` and `sforge close` closes the issue. Without
   `--issue` the task links no issue; never pick one yourself.
2. On exit code 1, report the message and stop. A branch with the same name means the task may already
   exist: offer to resume it instead (`sforge list`).
3. Switch this session into the new worktree (`data.worktree`) with the EnterWorktree tool, passing the
   path. The session now works only inside that worktree.
4. Check that Progress holds the playbook steps (`data.progress` is true); otherwise run
   `sforge progress init` inside the worktree.
5. Write Goal in the req file (`data.req`): the developer's request in your own words, one or two sentences.
   For a task linked to an issue, read it first with `sforge issue show <N>`.

Done when: the session is inside the new worktree, Progress holds the playbook, and the req file has a Goal.
