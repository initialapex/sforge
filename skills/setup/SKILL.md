---
name: setup
description: "Deploy sforge into the current git repository (create .sforge.json, the .gitignore entries for task worktrees and workshop files, and the git hooks), or, with --cli, only install or repair the sforge CLI executable. Use when the developer asks to set up, install, enable, or initialize sforge in a repository, when another sforge skill or the session context reports that sforge is not set up or that the sforge CLI is missing, or when a new clone of a sforge repository needs its hooks on this machine."
argument-hint: "[--cli]"
---

# Set up sforge

The plugin folder is two levels above this skill's folder. The sforge CLI is `<plugin>/tools/sforge.exe`;
call it by its absolute path.

## With `--cli`: only the CLI

Use this when the repository is already set up and only the executable is missing, outdated, or broken
(for example after a plugin update). Skip every repository step.

1. Run:
   ```
   powershell -NoProfile -ExecutionPolicy Bypass -File "<plugin>/tools/Install-SforgeCli.ps1"
   ```
   It reads `tools/sforge-cli.json`, keeps a matching executable, and otherwise downloads the release asset
   and checks its SHA256. With an offline package the executable is already there.
2. On an error, report it as it is. A missing hash means this plugin version has no published CLI yet:
   the developer can pass a local build with `-SourcePath <path to sforge.exe>`.
3. Report the installed version. Done.

## Without arguments: the repository

1. Install the CLI first (the `--cli` steps above).
2. Run setup from the repository the developer named (default: the current folder):
   ```
   "<plugin>/tools/sforge.exe" setup --json
   ```
3. Read `exitCode` from the JSON output:

   | exitCode | Meaning | What to do |
   |----------|---------|------------|
   | 0 | Done | Report `data.actions` and every item of `data.warnings` |
   | 3 | Needs the developer | Explain `message` and ask. Run again with `--replace-hooks-path` only after the developer agrees to replace the existing hooks folder |
   | 1 | Error | Report `message`; do not retry with other options |

4. Warnings that need the developer:
   - The base branch does not exist: tasks cannot start until it does; ask how to create it.
   - The platform is unknown: ask whether the remote is GitHub, GitLab, or neither, and set `platform` in
     `.sforge.json`.

5. Setup changes `.sforge.json`, `.gitignore`, and `.githooks/` in the working tree and leaves them
   uncommitted. List these files and ask the developer how they should reach the base branch.

## What setup does

- `.sforge.json`: the repository settings (base branch, main branch, remote, platform, languages, and an
  optional `testCommand`). Created once; an existing file is never overwritten. The platform comes from the
  remote: github.com is GitHub; a host named like gitlab, or one that `glab` is logged in to, is GitLab.
- `.gitignore`: ignores `/.claude/worktrees/` and `.sforge/`.
- `.githooks/`: hook scripts that call the sforge CLI. `core.hooksPath` in the local git config points at
  this folder by its absolute path, so task worktrees use it too.
- `sforge.exe` in the local git config: where this machine's executable is. Each clone runs setup once,
  because local git config is not shared.
