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
   That is the form for the Bash tool; in the PowerShell tool it is `& "<plugin>\tools\Install-SforgeCli.ps1"`. When
   the host refuses one form, try the other once, unless the refusal says that the developer declined or that a rule or a hook
   forbids it. Refused in both: report the exact refusal text and stop.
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
   - The base branch does not exist: no setup workshop was created; ask how to create the branch, then run
     setup again.
   - The platform is unknown: `sforge setup` asks only a `glab` on PATH. When there is none and
     `<plugin>/tools/glab.exe` exists (the offline package), run it with `auth status`; if it lists the
     remote's host, the platform is `gitlab`. Otherwise ask whether the remote is GitHub, GitLab, or
     neither. Set `platform` in `.sforge.json` inside the setup workshop (amend its commit).

5. Developer language: when the setup workshop was created and its `.sforge.json` has no
   `"developerLanguage"`, ask the developer which language sforge should use with them (class B; offer the
   language they write in). Set it as a BCP 47 tag such as `zh-TW` or `en` in `.sforge.json` inside the
   setup workshop (amend its commit). The SessionStart hook then adds the language rule to every session.
6. When `data.setupWorkshop.created` is true, the shared files are committed on `chore/sforge-setup` in the
   setup workshop (`data.setupWorkshop.worktree`). Send them through a merge request, never a direct commit:
   push the branch (class C) and open the PR or MR against the base branch (class C), with `gh pr create` or
   `glab mr create` by platform (`glab` from PATH, otherwise `<plugin>/tools/glab.exe`); with no remote, ask the developer to confirm a local `--no-ff` merge (class A).
   Title `chore: set up sforge`; the body says what the two files do.
7. Tell the developer: tasks can start right away (sforge reads the settings from the setup workshop until
   the merge); after the merge, `sforge close <setup task id>` removes the setup workshop.
8. Version source (`data.versioning`): when `propose` is `git-version`, the repository builds with the
   listed `toolchains` but nothing carries its version. Offer (class B) a `chore` task that takes the version
   from git tags with `/sforge:git-version`; start it only after the developer agrees. When `source` is
   `git-version`, report any script state other than `current` the way that skill's update table says.
9. Package (`data.versioning.package`): when `propose` is `release-package`, the repository builds with
   msbuild or esp-idf but has neither a package script nor `packageCommand`. Offer (class B) a `chore` task
   with `/sforge:release-package`; start it only after the developer agrees. A tracked script in a project that
   builds, without a `packageCommand` that builds first, stops a release: offer the same skill. Report a copied
   script whose state is not `current` the way that skill's update table says.

## What setup does

- This machine, at once: the git hook scripts in `<git dir>/sforge-hooks` (shared by every worktree, never
  committed), `core.hooksPath` pointing there, `sforge.exe` (where this machine's executable is), and
  `/.claude/worktrees/` in `.git/info/exclude`. Each clone runs setup once, because local git config is not
  shared.
- The repository, through the `chore/sforge-setup` workshop and its merge request:
  - `.sforge.json`: base branch, main branch, remote, platform, languages, and an optional `testCommand`;
    the developer language (`"developerLanguage"`) is added by step 5.
    The platform comes from the remote: github.com is GitHub; a host named like gitlab, or one that `glab`
    is logged in to, is GitLab.
  - `.gitignore`: ignores `/.claude/worktrees/` and `.sforge/` (task worktrees and the local workshop and
    scratch files).
- When `.sforge.json` is already on the base branch, setup only updates this machine.
