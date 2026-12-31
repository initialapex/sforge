---
name: release
description: "Release a version of the repository with Git Flow: recommend the next version from the merges since the last release, tag alpha or beta pre-releases on develop, open release/vX.Y.Z with the version set and the CHANGELOG written, tag release candidates, verify the release commit, then finish it (merge into main, tag, package the tag, merge main back into develop, push) after one confirmation. Also finishes a hotfix. Use when the developer asks to release, publish, ship, or cut a version, a pre-release, an alpha, beta, or release candidate, asks what the next version should be, or a hotfix task reaches its release step."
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
| Try the package (a trial, never published) | `sforge release package --version X.Y.Z` in a clean checkout (section 3) | C |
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

## 3. Verify the release commit

1. Build from the release commit exactly as the project ships it (the verify skill's Launch section, the
   README, or the project's packaging script). Never ship a build of uncommitted files.
2. Run every existing case of the feature map with the project's verify skill
   (`.claude/skills/verify-<app>/`): auto cases by their tests, agent cases by driving the program, manual
   cases listed for the developer. A release adds no new cases; it checks that the map is still true (T4-8).
3. Check that the project can be packaged from a **clean checkout**: finish packages the tag in a new checkout that
   holds no build output. It runs `packageCommand` from `.sforge.json`, else the tracked `New-ReleasePackage.ps1`;
   with neither, the release has no package: say so. `New-ReleasePackage.ps1` only zips, so a project that builds
   and has the script without a `packageCommand`, or a `packageCommand` that does not build, stops the finish. Set
   one that builds first ([package-script.md](../release-package/references/package-script.md)), as a commit of its
   own on the release branch.
   Then try it where no build output hides a missing build, as finish does: `git worktree add --detach
   .sforge/scratch/trial HEAD`; in that folder `git submodule update --init --recursive` when the project has
   submodules, then `sforge release package --version X.Y.Z`; at the end `git worktree remove --force
   .sforge/scratch/trial`. Its zips were made before the tag exists: never publish them or report them as the
   package. When the package command ran and failed only because its zip does not carry `-v<version>`, or because
   the package script found no version tag, the version comes from the tags: note it and go on. Any other failure
   is a release blocker like a failing case. The list of finish does not know this trial and says that none was made.
4. A failing case is a release blocker: fix it on the release branch, or stop and report.

Optionally tag a release candidate (`sforge release tag rc`) and push the tag for testers.

## 4. Finish (A, one confirmation)

1. Run `sforge release finish` inside the release worktree, never from the main checkout: from there `--yes`
   removes the workshop at once, while the developer still has questions to answer. It checks the worktree is
   clean and the CHANGELOG has the version's section, then lists every action in its order: the merge into main,
   the tag, the package of the tag, the merge of main back into develop, the push, and the cleanup. Develop gets
   main, not the release branch, so that it contains the tag and versions read from the tags are right there.
2. Show that list to the developer together with the verification evidence. The packages and their SHA256 do not
   exist yet: say that the finish makes them from the tag.
   The list names the cleanup, but inside the worktree it waits: say that the workshop closes last (section 5).
3. Run `sforge release finish --yes`, still inside the release worktree: it keeps the workshop and prints the
   `sforge close <id>` for section 5. Do not run that yet. The guard hook asks the developer once; that answer
   is the confirmation. Never work around a refusal.
4. Its output lists the packages of the tag with their SHA256. They lie in `.sforge/packages/vX.Y.Z/` of the main
   checkout and stay there after the close. These, and no others, are the packages of the release.
5. A step that fails before the push (a merge conflict, a checkout with uncommitted changes, the package) pushes
   nothing. Fix the cause, a fix of the release itself as a commit on its branch, and run `finish --yes` again: it
   keeps the merges already done and moves the local tag to the new commits. It never moves a pushed tag: when it
   refuses for that reason, release the next version. After a rejected push, merge the newer remote commits into
   the local branch and run it again.

## 5. Publish, then close

The workshop stays open until nothing waits for the developer: closing it takes the task out of the app's list,
so a question asked afterwards belongs to no task.

1. When the release has packages and `platform` in `.sforge.json` is `github` or `gitlab`, ask with one
   AskUserQuestion card whether to publish them: a platform release for the tag, with the CHANGELOG section as
   notes and the zips attached. The question names each zip of the finish output with its SHA256, and the option not to
   publish says that the zips stay in `.sforge/packages/vX.Y.Z/`. Never ask it in text; read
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

The version and why, what was verified and the evidence, the package of the tag and its hash, the actions done, and
whether the packages were published (the link) or not. It comes after the close, so it asks and offers nothing: what you
would ask there belongs in a card of section 5 step 3.
