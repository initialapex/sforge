---
name: setup
description: "Deploy sforge into the current git repository: create .sforge.json, add the .gitignore entries for task worktrees and workshop files, install the git hooks, and record where this machine's sforge executable is. Use when the developer asks to set up, install, enable, or initialize sforge in a repository, when another sforge skill reports that sforge is not set up, or when a new clone of a sforge repository needs its hooks on this machine."
---

# Set up sforge in a repository

The sforge executable is `tools/sforge.exe` in the plugin folder, two levels above this skill's
folder. Call it by its absolute path. Every step below is safe to run again.

## Steps

1. Run setup from the repository the developer named (default: the current folder):

   ```
   "<plugin>/tools/sforge.exe" setup --json
   ```

2. Read `exitCode` from the JSON output:

   | exitCode | Meaning | What to do |
   |----------|---------|------------|
   | 0 | Done | Report `data.actions` and every item of `data.warnings` |
   | 3 | Needs the developer | Explain `message` and ask. Run again with `--replace-hooks-path` only after the developer agrees to replace the existing hooks folder |
   | 1 | Error | Report `message`; do not retry with other options |

3. When `data.warnings` says the base branch does not exist, tell the developer that tasks cannot
   start until it exists, and ask how to create it. Do not create it yourself.

4. Setup changes `.sforge.json`, `.gitignore`, and `.githooks/` in the working tree and leaves them
   uncommitted. List these files and ask the developer how they should reach the base branch.

## What setup does

- `.sforge.json`: the repository settings (base branch, main branch, remote, platform, languages).
  Created once; an existing file is never overwritten.
- `.gitignore`: ignores `/.claude/worktrees/` and `.sforge/`.
- `.githooks/`: hook scripts that call the sforge executable. `core.hooksPath` in the local git
  config points at this folder by its absolute path, so task worktrees use it too.
- `sforge.exe` in the local git config: where this machine's executable is. Each clone runs setup
  once, because local git config is not shared.
