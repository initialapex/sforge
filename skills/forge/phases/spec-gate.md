# Phase: spec gate

The last step of every spec phase (T2-4).

1. Try every decision that rests on how an outside program behaves with the smallest run that shows it.
   Outside programs are Claude Code plugins, hooks, or settings; git; gh or glab; a compiler, SDK, or
   installer. Run it in a throwaway folder, repository, or `CLAUDE_CONFIG_DIR`, or in `.sforge/scratch/`. Write the command and what it showed
   into the decision's `evidence`; documentation and memory are not evidence for such a decision. When the
   run contradicts a decision the developer made, put the point back in Open with the run as evidence
   (class B); change an implementation choice of yours and record it.
2. Run `sforge check spec --json` in the worktree. It checks that Goal is written, Open is empty, every
   acceptance case has an id `<feature>.<case>` and a level, and no case waits at `review: needed`.
3. Fix every problem it lists. Open questions go to the developer in rounds (class B).
4. If any case or decision met a low-confidence condition (see the req format), show the developer the
   spec summary (Goal, Decisions, Acceptance ids with levels) and wait until they say to start.
   Otherwise report the summary and continue without waiting (class C).
5. `sforge phase set target`.

Done when: every decision that rests on an outside program's behavior has its trial run as evidence,
`sforge check spec` passes, and the phase is `target`.
