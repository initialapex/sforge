# Phase: spec gate

The last step of every spec phase (T2-4).

1. Try every decision that rests on how an outside program behaves with the smallest run that shows it.
   Outside programs are Claude Code plugins, hooks, or settings; git; gh or glab; a compiler, SDK, or
   installer. Run it in a throwaway folder, repository, or `CLAUDE_CONFIG_DIR`, or in `.sforge/scratch/`. Write the command and what it showed
   into the decision's `evidence`; documentation and memory are not evidence for such a decision. When the
   run contradicts a decision the developer made, put the point back in Open with the run as evidence
   (class B); change an implementation choice of yours and record it.
2. Run `sforge check spec --json` in the worktree, with every case and decision that meets a low-confidence
   condition (see the req format) marked `review: needed` and its `review-why`. It checks that Goal is written, Open is empty, every
   acceptance case has an id `<feature>.<case>` and a level, and no case waits at `review: needed`.
3. Fix every problem it lists, except the cases at `review: needed`. Open questions go to the developer in
   rounds (class B); the cases wait for the next step.
4. Stop for the developer with a `spec-final` review stop ([reference/review-stops.md](../reference/review-stops.md)).
   It shows the whole spec; its approval is the go-ahead, so ask for no other.
   Exception: a `chore` or a `fix` in which you asked the developer nothing and no case or decision met a
   low-confidence condition gets no stop: this step is n/a and you go on without
   waiting (class C). The developer has not seen that spec, so your next message to them, at the latest the
   report that ends this turn, opens with it: Goal, the Decisions, and the Acceptance ids with their levels.
5. After the approval, set every `review: needed` of the cases and decisions to `done`.
   Run `sforge check spec` again: it must pass. It does not look at the `review` of decisions, so check those
   yourself. When the spec has to change after the approval, write the stop again.
6. `sforge phase set target`.

Done when: every decision that rests on an outside program's behavior has its trial run as evidence, the
developer approved the spec (or the exception applies), `sforge check spec` passes, no decision is at
`review: needed`, and the phase is `target`.
