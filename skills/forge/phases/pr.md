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
     and when it points elsewhere, ask the developer with AskUserQuestion. Push that branch to the submodule's remote (class C). Reuse
     an open or merged PR or MR from that branch (`gh pr list --head <branch> --state all --json url,state`,
     `glab mr list --source-branch <branch> --all`); a closed one does not count. Otherwise open one by the
     submodule's `platform`, against `target`:
     - `github`: `gh pr create --base <target> --head <branch> --title "<title>" --body "<body>"`
     - `gitlab`: `glab mr create --source-branch <branch> --target-branch <target> --title "<title>" --description "<body>" --yes`
       (`glab` as in step 6).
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
   - The commit moved HEAD: run a later round ([verify.md](verify.md#later-rounds)) before step 3.
   - Name the submodule PRs in the root body's What changed (step 5).
3. Run the full tests and wait for them to pass ([Full tests](#full-tests)). Never skip them: this step is n/a only when
   the repository has no tests.
4. Run `sforge check pr` and fix what it lists. It checks: every case PASS at HEAD (a carried pass counts; after
   any later commit, run a [later round](verify.md#later-rounds) first), `manual` cases confirmed by the developer,
   locked tests unchanged, Open empty, and every changed submodule pointer on its target branch.
5. Bring the diagrams of Design up to date, then run `sforge pr body`: it drafts `.sforge/pr-body.md` with Why and
   Verification, and lists the screenshots to attach. Up to date means that you compared every diagram with the code:
   `class` and `after` with HEAD, `before` with the base branch. Correct in `.sforge/req.md` every name, call, and
   dependency that differs, and every mark: `<<new>>` stands only on a type that the base branch does not have,
   `<<changed>>` only on one that the diff touches. Then fill the marked sections (What changed, Tradeoffs, Blast
   Radius); delete the empty ones.
6. Push the task branch (class C) and open the PR or MR (class C), by `platform` in `.sforge.json`:
   - `github`: `gh pr create --base <base> --title "<title>" --body-file .sforge/pr-body.md --attach <file>...`
   - `gitlab`: upload each screenshot first with the GitLab uploads API
     (`glab api --method POST projects/:id/uploads --form file=@<file>`), put the returned Markdown into the
     body where the case lists its evidence, then
     `glab mr create --source-branch <branch> --target-branch <base> --title "<title>" --description "$(cat .sforge/pr-body.md)" --yes`.
     glab finds the self-hosted server from the remote. Run `glab` when it is on PATH, otherwise
     `tools/glab.exe` in the plugin folder (the offline package ships it); neither: tell the developer and stop.
   - `none`: the merge is local and class A. Ask with one AskUserQuestion call: header `Merge`, a question
     whose first line says why you ask and whose last line names the task branch and `<base>`
     ([decision-format.md](../reference/decision-format.md); no pros and cons), option 1 merging it into `<base>`, option 2 not now (labels in the
     developer's language). On option 1, merge with `--no-ff`; the body goes into the merge commit message. On
     option 2, merge nothing and stop. A gap that speaks against the merge belongs on the card,
     before the question and as a fact: the card merges what is there now, so it promises no work before the merge.
     The report after it only says that the task waits and that `/sforge:forge` in this workshop goes on with it; it
     offers no choice and names no words to reply with.
   Title: `type(scope): subject` (the `writing` skill says how to word the title and each section). Body, in
   this order, leaving out empty sections:
   - `## Why`: the problem and the developer's decisions with their reasons.
   - `## What changed`: behavior, not a file list. Then every diagram of Design as a `mermaid` block under its title,
     with its `why`; not the entries of `kind: none`.
   - `## Tradeoffs`: rejected alternatives a reviewer would ask about, with prototype results.
   - `## Blast Radius`: other features this could affect.
   - `## Verification`: one line per case (id, level, result, evidence), the [full tests](#full-tests),
     the failing-test commit and the fix commit, the verifier, and any locked test changed after the target
     with its reason. Long logs go in `<details>`.
7. Report the PR link, then ask with one AskUserQuestion call (the PR card). The developer reviews and merges
   on the platform's page; you never merge (class A).
   - Header exactly `PR` (GitHub) or `MR` (GitLab), and the PR or MR link in the question: the sforge app
     finds the card by both, shows the link, and answers the card when it sees the merge.
   - The question starts with a line that says why you ask (the checks passed, only the developer merges). The link
     stands in its last line, with the question itself. No pros, cons, or recommendation
     ([decision-format.md](../reference/decision-format.md)).
   - Option 1 means merged, close the task; option 2 means more changes (labels in the developer's language,
     such as 已合併，結案 and 要再改). The description of option 2 says that the change can be typed under 其他
     (Other) and sent in one go.
   - On option 1, read the state (`gh pr view <url> --json state`, `glab mr view <iid> --output json`): merged,
     run phase `close`; not merged, say so and ask the card again.
   - An answer that is neither label is the change request itself: start on it, and do not ask again what to change.
   - On option 2 without a text, ask what to change with one more AskUserQuestion card, never in text: option 1
     handles the comments on the PR or MR, option 2 fixes the failing CI checks, and anything else is typed under
     其他 (Other).
8. When the developer asks for a change, or to handle review comments or CI failures: judge each on its merits, and
   fix or answer it. Do not merge. When you committed something, go on in this order:
   - Run a later round ([verify.md](verify.md#later-rounds)), then `sforge check pr`. The test lead's plan also says
     whether the full tests are needed.
   - Read the PR's current description, and copy the text that only it holds, such as the developer's edits,
     into `.sforge/pr-body.md`. Then run `sforge pr body` again: it writes Why and Verification new and keeps the other
     filled sections. Put back what you had added to those two, and bring the diagrams of Design
     (step 5) and What changed up to date. For the full tests, Verification says that they are running at the new commit,
     or, when the plan says not needed, the plan's reason and the commit where they last ran.
   - Push, then update the description, so its Verification section shows the new results. `github`:
     `gh pr edit <url> --body-file .sforge/pr-body.md --attach <file>...`, with the screenshots again, because the
     new body drops the attached ones. `gitlab`: put the image links back into the body (step 6), then
     `glab mr update <iid> --description "$(cat .sforge/pr-body.md)"`.
   - When the plan says needed, run the [full tests](#full-tests) now, after the push, at the last commit only: a newer
     change stops a run that is still going. Put the result into the description.
   - Ask the PR card again (step 7), but not while the full tests run, nor with a failure that the
     developer has not accepted.

## Full tests

Every test project of the repository, without a filter, at HEAD with everything committed. Run them yourself, in the
background, with the output in `.sforge/evidence/full-tests/<short sha>.log`; a rerun gets its own file. Passed means
exit code 0 and no failure in any project.

- **The Verification section shows** the command, the commit, and the passed, failed, and skipped tests of each project.
- **A failure before the PR opened:** open no PR. A fresh implementer fixes it. This and every other commit before the
  PR opens needs a later round, then the full tests again.
- **A failure after the PR opened:** first write it into the description, and tell the developer not to merge yet. Then
  fix it as a change of step 8.
- **Never ignore a failure that looks unrelated to the task.** Collect evidence, such as the same failure at the base
  commit, and ask the developer with AskUserQuestion ([decision-format.md](../reference/decision-format.md)). Open no
  PR before the answer. A failure that the developer accepts stands in the PR with the reason.
- **When a rerun at the same commit passes,** both results go into the PR.

Done when: every changed submodule's PR or MR is merged, the root points at the merged commits, and the root PR
is open with the full Verification section for its last commit, including the full tests or why they were not needed.
