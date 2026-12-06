---
name: principle-test-behavior-not-implementation
description: "Apply when you write, change, or keep a test. Assert what the code's users can observe, so the test fails when that behavior breaks and keeps passing when only the internals change."
disable-model-invocation: true
---

# Test Behavior, Not Implementation

A test is a claim about what users of the code can observe through its interface: return values, errors, state they can read back, and effects on outside systems.

Judge each test against two imagined edits:

- **Break the behavior.** If the test still passes, it proves nothing. Usual causes: a loose assertion, an expected value computed by the code under test, an assertion on data the test built itself.
- **Change the internals** and keep every observable result. If the test fails, it is pinned to the implementation.

Derive the expected value from the requirement (the acceptance case), not from the code. Assert the error type that callers branch on, not the message.

---

Adapted from pstack (https://github.com/cursor/plugins/tree/main/pstack), MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.
