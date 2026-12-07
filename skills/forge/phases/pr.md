# Phase: pr

1. Run `sforge check pr`: every case PASS at HEAD (re-record cases after any later commit), `manual` cases
   confirmed by the developer, locked tests unchanged, Open empty. Fix what it lists.
2. Run `sforge pr body`: it drafts `.sforge/pr-body.md` with Why and Verification, and lists the screenshots
   to attach. Fill the marked sections (What changed, Tradeoffs, Blast Radius); delete the empty ones.
3. Push the task branch (class C) and open the PR or MR (class C), by `platform` in `.sforge.json`:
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
4. Report the PR link. The developer reviews and merges it; you never merge (class A).
5. When the developer asks you to handle review comments or CI failures: judge each on its merits, fix or
   answer it, verify again, and push. Do not merge.

Done when: the PR is open with the full Verification section.
