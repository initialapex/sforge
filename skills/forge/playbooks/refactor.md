# Playbook: refactor

**You own "nothing observable changed".** A change of structure only.

## Spec

1. Run phase `start` (skip when resuming).
2. Read the code to be restructured and the features that use it.
3. Write Goal: the structural problem and the target structure. The target structure is architecture:
   put it in Open with options and your recommendation (class B).
4. Acceptance = current behavior. Record the observable behavior of every affected feature as cases
   (characterization). Add no new behavior; a needed behavior change becomes a separate task.
5. Read [reference/design-diagrams.md](../reference/design-diagrams.md) and draw the design into Design, before any
   question to the developer. It says which diagrams this task needs. Redraw them after every answer that changes the
   design. In a session that sforge-app did not start, the message with the questions shows every diagram as a `mermaid`
   block, above the question card.
6. Ask the Open questions in rounds (class B in the forge skill); move answers to Decisions.
7. Run phase `spec-gate`.

## Target

8. Run phase `target`. Characterization tests pass already (they describe current behavior); they still get
   tagged, committed with the target trailer, and locked. Note in the report that they were green at target time.

## Implement

9. Subtract first: delete dead code and redundant layers before reshaping (`principle-subtract-before-you-add`).
10. Delegate to `sforge:implementer` in small units, each ending with all locked tests green
    (`principle-sequence-verifiable-units`). Prefer a tool (codemod, script) for repeated edits (`principle-build-the-lever`).
11. Migrate internal callers and delete the old code in the same task
    (`principle-migrate-callers-then-delete-legacy-apis`); public interfaces keep a deprecation period.
12. `sforge phase set verify`.

## Finish

13. Run phase `verify`.
14. Run phase `integrate`.
15. Run phase `pr`.
16. After the developer merges: run phase `close`.

**Reply:** the structure before and after, what was deleted, and the evidence that behavior is unchanged.
