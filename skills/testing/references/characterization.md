# Characterization tests: record before you change

Code without tests has no written contract; its current behavior is the contract users rely on. Before
changing it, record that behavior in tests that pass, so the change shows exactly which behavior it alters
and nothing else moves by accident.

## Steps

1. **Find the surface.** The public functions, methods, or commands that the change touches, and what users of
   them can observe: return values, output text, files written, errors, events.
2. **Write tests that describe what the code does now**, including the odd parts. Cover:
   - the normal values the users rely on, taken from real callers, sample data, or the spec;
   - the boundaries: zero, empty, one below and one at each threshold, the largest value;
   - error cases and invalid input: what is returned or thrown today;
   - the values the requested change is about.
   Here, and only here, the expected value comes from running the code: these tests record behavior, they do
   not judge it. Name them for the behavior (`Parse_AcceptsTrailingSpaces`), not `Test1`.
3. **Run them: all must pass before you touch the code.** A failing characterization test is wrong about the
   current behavior; fix the test, never the code, at this step. If behavior looks like a bug, keep the test
   as it is, mark it with a comment (`// Current behavior; looks wrong: ...`), and tell the developer.
4. **Make the change.**
5. **Run them again.** Update only the expectations the requested change is meant to alter, and say which
   ones and why. Any other test that now fails is an unintended change: fix the code, not the test.
6. Keep the tests. They now protect the behavior they recorded.

## When the code resists tests

- A hidden dependency (a static call to the clock, the file system, a device, a singleton): introduce the
  smallest seam that lets a test replace it, such as a constructor parameter with the current behavior as
  the default, or an interface over the static call. Change nothing else before the tests pass.
- Behavior only visible on screen or on a device: describe it at the nearest layer a test can reach
  (the ViewModel, the function that builds the frame), and leave the rest to the verify skill.
- Too big to cover: cover the part the change touches and say what stays uncovered.

## In a sforge task

A `refactor` task's acceptance cases are the current behavior: its tests are characterization tests,
tagged with the case ids, and `sforge target` expects them to pass at target time. In a `feat` or `fix` task,
characterization tests for code you are about to change come before the target commit too; tag them only
when they prove one of the task's cases.

## Checklist

- The tests were green before the first edit of the code under change.
- After the change, the only expectations that changed are the ones the request asked to change.
- Odd current behavior found on the way was reported, not silently kept or silently fixed.
