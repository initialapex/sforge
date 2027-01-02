# Playbook: fix

**You own the root cause and the evidence.** A defect in existing behavior. Read `principle-fix-root-causes`.

## Spec

1. Run phase `start` (skip when resuming).
2. **Reproduce it yourself** on the matching surface (the program, the device, the CLI) with the project's
   verify skill or a script. Ask the developer to reproduce only with a stated reason why you cannot, and only
   after going as far as you can. If it does not reproduce, tighten the conditions or add instrumentation.
3. Write Goal: the wrong behavior, the expected behavior, and the reproduction steps.
4. The reproduction becomes the first acceptance case. Record the current behavior of the surrounding
   feature as cases too, so the fix cannot break it unseen.
5. Behavior changes that users will notice beyond the fix itself are class B: put them in Open.
6. Read [reference/design-diagrams.md](../reference/design-diagrams.md) and draw the design into Design, before any
   question to the developer. It says which diagrams this task needs. Redraw them after every answer that changes the
   design. In a session that sforge-app did not start, the message with the questions shows every diagram as a `mermaid`
   block, above the question card.
7. Ask the Open questions in rounds (class B in the forge skill); move answers to Decisions.
8. Run phase `spec-gate`.

## Target

9. Run phase `target`. The reproduction test must fail before the fix, for the reason the report describes.

## Implement

10. Find the cause by elimination: list the hypotheses, gather runtime evidence, rule them out one at a time.
    Do not guess; instrument and read the real state. Confirm the surviving mechanism before planning the fix.
11. A fix that crosses a function or module boundary: agree the shape first (class B when an interface changes).
12. Delegate the fix to `sforge:implementer`. Every shipped line traces to evidence; a "might help" change is a
    hypothesis, not a fix. Revert what a refuted hypothesis motivated.
13. Fix the pattern: search for the same fault elsewhere and list what you found.
14. The commit order shows the failing reproduction before the fix. `sforge phase set verify`.

## Finish

15. Run phase `verify`. The original reproduction now passes on the same surface.
16. Run phase `integrate`.
17. Run phase `pr`.
18. After the developer merges: run phase `close`.

**Reply:** what was broken, the root cause, the fix, the failing-then-passing evidence, and other places
with the same fault.
