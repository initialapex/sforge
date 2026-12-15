# Phase: pr

1. Open the submodule PRs first. Run `sforge pr submodules --json`: it lists every direct submodule whose pointer
   the task changed, with `path`, `commit`, `url`, `platform`, `target` (the branch the commit must be on), and
   `problem`. When none is listed, or every `problem` is null, set this step and the next n/a and go on. Run every
   git, gh, and glab command of a submodule inside its folder (`git -C <path>`, or `cd <path>` for gh and glab),
   so it acts on the submodule's repository; its remote is the one whose URL is `url` (`git -C <path> remote -v`).
   For each listed submodule, by its `problem`:
   - null: the pointer is already on its target branch; nothing to do.
   - not checked out: run `git submodule update --init <path>`, then run the command again.
   - mixed GitHub/GitLab: tell the developer that sforge does not support a submodule on another platform than
     the root (they open that PR and update the pointer by hand), and stop.
   - no target branch: tell the developer to set `baseBranch` in the submodule's `.sforge.json` or give its
     remote a default branch, and stop.
   - not on its target branch: the commit needs a branch in the submodule other than the target. Use the
     submodule's current branch when its tip is the commit; otherwise the task branch's name: reuse it when it
     already points at the commit, create it when it does not exist (`git -C <path> branch <task branch> <commit>`),
     and when it points elsewhere, ask the developer. Push that branch to the submodule's remote (class C). Reuse
     an open or merged PR or MR from that branch (`gh pr list --head <branch> --state all --json url,state`,
     `glab mr list --source-branch <branch> --all`); a closed one does not count. Otherwise open one by the
     submodule's `platform`, against `target`:
     - `github`: `gh pr create --base <target> --head <branch> --title "<title>" --body "<body>"`
     - `gitlab`: `glab mr create --source-branch <branch> --target-branch <target> --title "<title>" --description "<body>" --yes`
       (`glab` as in step 5).
     - `none`: tell the developer to merge `<branch>` into `<target>` of that repository by hand.
     Title: the submodule's own change as `type(scope): subject`; body: its Why and What changed, and the root
     task it belongs to.
   List each submodule that needed a PR or MR with its link (or the hand merge) and target branch, and stop. The
   developer reviews and merges them (class A); you never merge them.
2. When the developer says the submodule PRs are merged, point the root at the merged commits:
   - The merged commit is the one the platform reports, because a squash merge makes a new commit: `github`:
     `gh pr view <url> --json state,mergeCommit`; `gitlab`: `glab mr view <iid> --output json` (the iid is the
     number at the end of the MR link), its `merge_commit_sha`, else `squash_commit_sha`. Not merged yet: say
     which, and stop again. Platform `none`, or merged without a reported commit: use the tip of
     `<remote>/<target>` after a fetch, and tell the developer.
   - For each submodule: `git -C <path> fetch <remote> <target>`, `git -C <path> checkout --detach <commit>`, and
     `git add <path>`. Commit the pointers together:
     `chore(submodules): point <path> at the merged <short commit>`, with the PR or MR links in the body.
   - Run `sforge pr submodules` again: no submodule has a problem.
   - The commit moved HEAD, and every case result covers one HEAD: run phase `verify` again at the new HEAD
     before step 3.
   - Name the submodule PRs in the root body's What changed (step 4).
3. Run `sforge check pr`: every case PASS at HEAD (re-record cases after any later commit), `manual` cases
   confirmed by the developer, locked tests unchanged, Open empty, and every changed submodule pointer on its
   target branch. Fix what it lists.
4. Run `sforge pr body`: it drafts `.sforge/pr-body.md` with Why and Verification, and lists the screenshots
   to attach. Fill the marked sections (What changed, Tradeoffs, Blast Radius); delete the empty ones.
5. Push the task branch (class C) and open the PR or MR (class C), by `platform` in `.sforge.json`:
   - `github`: `gh pr create --base <base> --title "<title>" --body-file .sforge/pr-body.md --attach <file>...`
   - `gitlab`: upload each screenshot first with the GitLab uploads API
     (`glab api --method POST projects/:id/uploads --form file=@<file>`), put the returned Markdown into the
     body where the case lists its evidence, then
     `glab mr create --source-branch <branch> --target-branch <base> --title "<title>" --description "$(cat .sforge/pr-body.md)" --yes`.
     glab finds the self-hosted server from the remote. Run `glab` when it is on PATH, otherwise
     `tools/glab.exe` in the plugin folder (the offline package ships it); neither: tell the developer and stop.
   - `none`: prepare a local `--no-ff` merge and ask the developer to confirm it (class A); the body goes
     into the merge commit message.
   Title: `type(scope): subject` (the `writing` skill says how to word the title and each section). Body, in
   this order, leaving out empty sections:
   - `## Why`: the problem and the developer's decisions with their reasons.
   - `## What changed`: behavior, not a file list.
   - `## Tradeoffs`: rejected alternatives a reviewer would ask about, with prototype results.
   - `## Blast Radius`: other features this could affect.
   - `## Verification`: one line per case (id, level, result, evidence), the test command and counts,
     the failing-test commit and the fix commit, the verifier, and any locked test changed after the target
     with its reason. Long logs go in `<details>`.
6. Report the PR link. The developer reviews and merges it; you never merge (class A).
7. When the developer asks you to handle review comments or CI failures: judge each on its merits, fix or
   answer it, verify again, and push. Do not merge.

Done when: every changed submodule's PR or MR is merged, the root points at the merged commits, and the root PR
is open with the full Verification section.
