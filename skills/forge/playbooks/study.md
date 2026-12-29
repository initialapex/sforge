# Playbook: study

**You own the answer and its evidence.** A code review, a code analysis, or an investigation: you plan the
steps yourself, commit nothing, and end in an HTML report instead of a PR.

## Start

1. Run phase `start` with `--type study` (skip when resuming). To review a branch, a commit, or a PR head,
   add `--at <ref>` (for a PR, its head branch): the worktree starts at that state.
2. Write Goal: the question the study answers, its kind (review, analysis, or investigation), the reviewed
   ref, and the scope (what is in, what is out). A scope question that the request leaves open is class B:
   put it in Open and ask it before you work. Everything else you decide.

## Plan

3. Phase `plan`: write your steps under the work step, one per piece of work (read, build, run, compare), with
   `sforge progress add "<step>"`. Do not wait for the developer to confirm them: `sforge phase set work`.

## Work

4. Phase `work`: work your steps in order through `sforge progress set <id> doing`, then `done` with
   a one-line `--note` (the Progress rule in the forge skill). Add a step whenever one turns out to be needed
   (`sforge progress add`, with `--after <id>` to place it); a step you drop is `na --note '<reason>'`, never
   removed. Write down each finding as you find it, outside Progress, with its evidence: a file and line, a
   command and its output, or a link. You may
   build, run, and try changes in the worktree, but commit nothing: close discards the trials. A code change
   the study shows is needed becomes a proposed task (feat, fix, refactor, ...) in the report.

## Report

5. Phase `report`: write `.sforge/report.html` from the template
   [templates/study-report.html](../templates/study-report.html). Read the template and write the filled-in
   copy with the Write tool (a shell copy out of the plugin folder is refused as an edit of a sensitive file),
   keeping its layout and its `data-*` marks. Fill in `data-report-kind`, the header, the summary (the first sentence is the
   conclusion), the overview table, one `data-finding` per finding with `data-severity` and its
   `data-evidence` blocks, the scope with the work steps (dropped ones with their reason), and what you did
   not look at. Mark the work step done, run `sforge check report`, and fix what it lists. Then
   `sforge phase set report`, mark this step done, and stop.

## Q&A

6. Answer the developer's questions about the report in this workspace's session, from the code and runs,
   with evidence. Add each one to the 問答 section as you answer it: `data-question="Q<n>"`, the question in
   the developer's words, the time, the answer, and evidence blocks for new evidence. When an answer shows
   a finding is wrong, correct it in place: `data-revised="Q<n>"` with the 已修正 mark linking the question,
   the old wording kept under 修正前的寫法, and the summary and the overview table updated. A question that
   needs new work gets a step (`sforge progress add`). `sforge check report` still passes afterwards.

## Close

7. When the developer says to close, write the 結案總結 and set the status to 已結案. The 結案總結 goes into
   the `data-close-summary` element with its three headings, 問答釐清了什麼, 改過的發現, and 建議的後續任務
   (無 under a heading with nothing; the follow-up tasks are proposals, you do not start them). Mark the Q&A step done. Then
   run phase `close` from the main checkout, which says how to leave the worktree first.

Not run in a study, each n/a: phase `spec-gate` (no acceptance cases; scope questions are settled in step 2),
phase `target` and phase `verify` (no change to lock or verify; `sforge check report` checks that every
finding has its evidence), phase `integrate` and phase `pr` (nothing is committed or merged).

**Reply:** with the report: the conclusion, the findings by severity, and the full path of
`.sforge/report.html`; after a question: the answer, its evidence, and what changed in the report; at close:
the 結案總結 and the archive folder.
