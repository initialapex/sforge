# Playbook: feat

**You own the design and the evidence.** New or changed behavior that users can see.

## Spec

1. Run phase `start` (skip when resuming).
2. Read the code that the feature touches and the feature map of the affected features; check the git
   history for why things are the way they are. Do not ask what the repository answers.
3. Restate the goal in your own words in Goal.
4. List the class B points in Open, each with options, your recommendation, and the reason: scope,
   user-visible behavior, framework, architecture, data flow, interfaces, boundaries. For each of the five
   axes (GUI, behavior and flow, architecture and data, non-functional needs, acceptance) write an entry or
   decide it is not affected. Write them in the decision format ([decision-format.md](../reference/decision-format.md)). A point whose options depend on another open point gets
   `after: <slug>` of that point.
5. Settle "how" questions that a run can answer with 2-3 prototypes in `.sforge/scratch/`
   (`principle-exhaust-the-design-space`). GUI layouts are HTML mockups whose elements carry `data-id`
   values; those values become the WPF `AutomationId`s. A new or changed screen is designed by `ui-ux` in
   the meeting room ([reference/meeting.md](../reference/meeting.md)), not by you, and every version stops for
   the developer ([reference/review-stops.md](../reference/review-stops.md)). Implementation choices: decide and record them.
   Choices that change architecture or data flow: add them to Open with the evidence.
6. Read [reference/design-diagrams.md](../reference/design-diagrams.md) and draw the design into Design, before any
   question to the developer. It says which diagrams this task needs. Redraw them after every answer that changes the
   design. In a session that sforge-app did not start, the message with the questions shows every diagram as a `mermaid`
   block, above the question card.
7. Ask the developer the Open questions in rounds (class B in the forge skill): each round asks every
   question without a pending `after:`. Move each answer to Decisions (`by: developer`), then ask the
   questions that waited for it.
8. Write the acceptance cases. For an existing feature, first record its current behavior as cases, then
   add the new ones. Mark every case and decision that meets a low-confidence condition and is not marked yet
   `review: needed`, with the condition in `review-why`.
9. Run phase `spec-gate`.

## Target

10. Run phase `target`.

## Implement

11. Decide whether to split the work (W-10). Interfaces, scope, and boundaries between parts are class B;
    agree them with the developer. Shared files (project files, solution, resources, DI registration) are
    changed first by you, before any split.
12. Delegate to `sforge:implementer` with the case ids, the files, the named data shapes, and the done check.
    Parallel parts run in separate worktrees (Agent tool with worktree isolation) and are merged back one at
    a time, running the checks after each merge.
13. Small commits, each ending green (`principle-sequence-verifiable-units`). The build, the analyzers, and
    the tests of every `auto` case pass; no locked test changed without agreement.
14. `sforge phase set verify`.

## Finish

15. Run phase `verify`.
16. Run phase `integrate`.
17. Run phase `pr`.
18. After the developer merges: run phase `close`.

**Reply:** what you built, the decisions and who made them, the principles that changed a decision,
the verification table, and what waits for the developer.
