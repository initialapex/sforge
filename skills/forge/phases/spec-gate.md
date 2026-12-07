# Phase: spec gate

The last step of every spec phase (T2-4).

1. Run `sforge check spec --json` in the worktree. It checks that Goal is written, Open is empty, every
   acceptance case has an id `<feature>.<case>` and a level, and no case waits at `review: needed`.
2. Fix every problem it lists. Open questions go to the developer in rounds (class B).
3. If any case or decision met a low-confidence condition (see the req format), show the developer the
   spec summary (Goal, Decisions, Acceptance ids with levels) and wait until they say to start.
   Otherwise report the summary and continue without waiting (class C).
4. `sforge phase set target`.

Done when: `sforge check spec` passes and the phase is `target`.
