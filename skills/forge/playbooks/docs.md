# Playbook: docs

**You own a short, correct document.** Developer documentation only. Read `principle-minimize-reader-load`.

## Spec

1. Run phase `start` (skip when resuming).
2. Write Goal: who reads the document and what they must be able to do afterwards.
3. Check every fact against the code; prefer a link to a copy, and generated content to hand-written copies.
4. Acceptance: each statement that can be checked (a command that runs, a link that resolves, a value that
   matches the code) is a case, usually `agent`.
5. Ask the Open questions in rounds (class B in the forge skill); move answers to Decisions.
6. Run phase `spec-gate`.

## Target

7. Phase `target`: n/a: documentation has no locked tests (keep the step in the todo list, marked n/a).
   `sforge phase set implement`.

## Implement

8. Write or edit the document: short, one fact in one place, no "see X" pages.
9. `sforge phase set verify`.

## Finish

10. Run phase `verify`: run every command, open every link, compare every value.
11. Run phase `integrate`.
12. Run phase `pr`.
13. After the developer merges: run phase `close`.

**Reply:** what changed, what was removed, and the checks that were run.
