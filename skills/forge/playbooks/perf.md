# Playbook: perf

**You own the number and what limits it.** A measured slowness, memory, timing, or power problem.
Read `principle-explain-the-number`.

## Spec

1. Run phase `start` (skip when resuming).
2. Measure the baseline on the real target (release build, the real device), several runs, with the spread.
   Name what limits the number from a profile or trace taken during a run.
3. Write Goal: the metric, the baseline with its spread, and the target value. The target value and the
   measurement method are class B: put them in Open.
4. Acceptance: one case per metric (`level` usually `agent`), with the exact measurement command and the
   threshold; plus cases that record the current behavior, so speed does not cost correctness.
5. Ask the Open questions in rounds (class B in the forge skill); move answers to Decisions.
6. Run phase `spec-gate`.

## Target

7. Run phase `target`. The measurement script is committed and fails the threshold now.

## Implement

8. One hypothesis at a time: change, measure, keep or revert. Each kept change is one commit with its
   before-and-after numbers.
9. Delegate to `sforge:implementer` when a change is large; measure yourself.
10. `sforge phase set verify`.

## Finish

11. Run phase `verify`. The verifier repeats the measurement independently.
12. Run phase `integrate`.
13. Run phase `pr`. Verification shows baseline, result, spread, run count, and the limiter.
14. After the developer merges: run phase `close`.

**Reply:** baseline, result, spread, run count, what limits the number now, and what did not help.
