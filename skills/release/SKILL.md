---
name: release
description: "Release a version of the repository with Git Flow: recommend the next version from the merges since the last release, tag alpha or beta pre-releases on develop, open release/vX.Y.Z with the version set and the CHANGELOG written, tag release candidates, verify and package the release commit, then finish it (merge into main, tag, merge back into develop, push) after one confirmation. Also finishes a hotfix. Use when the developer asks to release, publish, ship, or cut a version, a pre-release, an alpha, beta, or release candidate, asks what the next version should be, or a hotfix task reaches its release step."
argument-hint: "[plan | alpha | beta | start X.Y.Z | rc | finish]"
---

# Release

The plugin folder is two levels above this skill's folder. The sforge CLI is `<plugin>/tools/sforge.exe`;
call it by its absolute path. Every command takes `--json`.

| Step | Command | Class |
|------|---------|-------|
| Recommend the version | `sforge release plan [--pre alpha\|beta\|rc]` | C |
| Pre-release on develop | `sforge release tag alpha\|beta`, then `git push <remote> <tag>` | C |
| Open the release | `sforge release start --version X.Y.Z` | C, after the developer chose the version (B) |
| Package the release commit | `sforge release package` | C |
| Release candidate | `sforge release tag rc` in the release, then push the tag | C |
| Finish (release or hotfix) | `sforge release finish`, then `--yes`, both inside the release worktree | **A** |
| Publish the packages on the platform | `gh release create` or `glab release create`, after the card | **A** |
| Close the workshop, always last | `sforge close <id>` from the main checkout | C |

## 1. Choose the version (B)

Run `sforge release plan`. It lists the merges since the last release tag, recommends a version (breaking
change: major, a feature: minor, otherwise patch), and drafts the CHANGELOG section. Show the recommendation
and its reason; the developer decides the version. Do not start the release without that answer.

A repository whose `.sforge.json` sets `"preReleases": false` releases only final versions: the pre-release
commands exit 1. When the developer asks there for an alpha, beta, or release candidate (for example a build to
test), say so and recommend the next final version instead (the smallest change bumps the patch).

Before starting, check for open feature workshops (`sforge list`): name the ones that look meant for this
release, and let the developer decide whether to wait for them.

## 2. Open the release

`sforge release start --version X.Y.Z` creates `release/vX.Y.Z` from develop in its own worktree, sets
`"version"` in every file of `versionFiles` in `.sforge.json` (for example `.claude-plugin/plugin.json`), and
commits the CHANGELOG section derived from the merges. Work in that worktree from here on.

- Polish the CHANGELOG wording if needed (the facts come from the merge commits; keep them).
- If a file carries the version and is not in `versionFiles`, tell the developer and offer to add it to
  `.sforge.json` on develop (a `chore` task), so the next release sets it too.
- Report every line under `Warnings:` in the output (from `sforge version check`): a version with no source,
  or generator scripts that are older or changed, and a project that ships binaries with no package script, or
  a package script that is older or changed. They never block the release; offer the `chore` task that
  `/sforge:git-version` or `/sforge:release-package` describes, after the finish (section 5).
- A project that takes its version from git tags (`git-version`) needs no `versionFiles`: the tag that finish
  creates is the version, and pre-release tags (`vX.Y.Z-beta4`, `-rc1`) are versions too.
- On the release branch, only fixes that block the release, each as its own commit with the reason.

## 3. Verify and package the release commit

1. Build from the release commit exactly as the project ships it (the verify skill's Launch section, the
   README, or the project's packaging script). Never ship a build of uncommitted files.
2. Run every existing case of the feature map with the project's verify skill
   (`.claude/skills/verify-<app>/`): auto cases by their tests, agent cases by driving the program, manual
   cases listed for the developer. A release adds no new cases; it checks that the map is still true (T4-8).
3. Run `sforge release package` on the release commit. It runs `packageCommand` from `.sforge.json`, or the
   tracked `New-ReleasePackage.ps1`; refuses uncommitted changes; checks that every `Package:` line names a
   zip that carries `-v<version>`; and prints each zip with its SHA256. With neither, the release has no
   package: say so. A refusal is a release blocker like a failing case.
4. A failing case is a release blocker: fix it on the release branch, or stop and report.

Optionally tag a release candidate (`sforge release tag rc`) and push the tag for testers.

## 4. Finish (A, one confirmation)

1. Run `sforge release finish` inside the release worktree, never from the main checkout: from there `--yes`
   removes the workshop at once, while the developer still has questions to answer. It checks the worktree is
   clean and the CHANGELOG has the version's section, then lists every action: the merge into main, the tag,
   the merge back into develop, the push, and the cleanup.
2. Show that list to the developer together with the verification evidence. It names the packages of the
   release commit with their SHA256; they must be the ones section 3 printed.
   The list names the cleanup, but inside the worktree it waits: say that the workshop closes last (section 5).
3. Run `sforge release finish --yes`, still inside the release worktree: it keeps the workshop and prints the
   `sforge close <id>` for section 5. Do not run that yet. The guard hook asks the developer once; that answer
   is the confirmation. Never work around a refusal.
4. A merge that stops (conflict, a checkout with uncommitted changes) pushes nothing. Fix the cause and run
   `finish --yes` again; merges and the tag already done are kept.

## 5. Publish, then close

The workshop stays open until nothing waits for the developer: closing it takes the task out of the app's list,
so a question asked afterwards belongs to no task.

1. When the release has packages and `platform` in `.sforge.json` is `github` or `gitlab`, ask with one
   AskUserQuestion card whether to publish them: a platform release for the tag, with the CHANGELOG section as
   notes and the zips attached. The question names each zip with its SHA256, and the option not to publish says
   that closing deletes the zips that lie in the worktree. Never ask it in text; read
   [decision-format.md](../forge/reference/decision-format.md) before the first card.
2. Yes: publish, check that the release page has every zip, and report its link. No: publish nothing. Any other
   answer is a question or a request: handle it, then ask the card again.
3. Settle everything else that waits, also with cards: every question or proposal you would otherwise put in the
   final reply (a gap you noticed; the `chore` tasks for the warnings of section 2; a failed step), and other work
   the developer asked for in this release. A `chore` is settled by the answer: it runs in its own workshop.
4. Only then close: leave the worktree (ExitWorktree `keep`, or move the shell to the main checkout in a command
   of its own) and run `sforge close <id>` from the main checkout. It archives the workshop again with
   `status: released` in `<main checkout>/.sforge/archive/<id>/` (or under `archiveRoot`) and removes the
   worktree and the branch. If the archive cannot be written, close deletes nothing and names the reason: report
   it, and run close again after the fix.

## Hotfix

A hotfix is a `/sforge:forge` task of type `hotfix` (`hotfix/vX.Y.Z` from the newest release tag). When its
playbook reaches the release step, it comes here for sections 3 (on the released configuration), 4, and 5. The
hotfix writes its own CHANGELOG section for `vX.Y.Z`; finish refuses without it.

## Reply

The version and why, what was verified and the evidence, the package and its hash, the actions done, and whether
the packages were published (the link) or not. It comes after the close, so it asks and offers nothing: what you
would ask there belongs in a card of section 5 step 3.
