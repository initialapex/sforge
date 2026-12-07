# Playbook: refactor

**You own "nothing observable changed".** A change of structure only.

## Spec

1. Run phase `start` (skip when resuming).
2. Read the code to be restructured and the features that use it.
3. Write Goal: the structural problem and the target structure. The target structure is architecture:
   put it in Open with options and your recommendation (class B).
4. Acceptance = current behavior. Record the observable behavior of every affected feature as cases
   (characterization). Add no new behavior; a needed behavior change becomes a separate task.
5. Ask the Open questions in rounds (class B in the forge skill); move answers to Decisions.
6. Run phase `spec-gate`.

## Target

7. Run phase `target`. Characterization tests pass already (they describe current behavior); they still get
   tagged, committed with the target trailer, and locked. Note in the report that they were green at target time.

## Implement

8. Subtract first: delete dead code and redundant layers before reshaping (`principle-subtract-before-you-add`).
9. Delegate to `sforge:implementer` in small units, each ending with all locked tests green
   (`principle-sequence-verifiable-units`). Prefer a tool (codemod, script) for repeated edits (`principle-build-the-lever`).
10. Migrate internal callers and delete the old code in the same task
    (`principle-migrate-callers-then-delete-legacy-apis`); public interfaces keep a deprecation period.
11. `sforge phase set verify`.

## Finish

12. Run phase `verify`.
13. Run phase `integrate`.
14. Run phase `pr`.
15. After the developer merges: run phase `close`.

**Reply:** the structure before and after, what was deleted, and the evidence that behavior is unchanged.
