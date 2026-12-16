# Phase: start

Run from the main checkout (or any folder of the repository).

1. Start the workshop:
   ```
   sforge start --type <type> --name <name> --title "<one-line title>" --json
   ```
   A hotfix also needs `--version X.Y.Z`, the version it will release. A study that reviews a branch, a
   commit, or a PR head also gets `--at <ref>`: its worktree starts at that state.
2. On exit code 1, report the message and stop. A branch with the same name means the task may already
   exist: offer to resume it instead (`sforge list`).
3. Switch this session into the new worktree (`data.worktree`) with the EnterWorktree tool, passing the
   path. The session now works only inside that worktree.
4. Check that Progress holds the playbook steps (`data.progress` is true); otherwise run
   `sforge progress init` inside the worktree.
5. Write Goal in the req file (`data.req`): the developer's request in your own words, one or two sentences.

Done when: the session is inside the new worktree, Progress holds the playbook, and the req file has a Goal.
