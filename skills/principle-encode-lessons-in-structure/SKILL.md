---
name: principle-encode-lessons-in-structure
description: "Apply when you catch yourself writing the same instruction a second time, or notice a recurring correction. Encode the rule as an architecture change, a type, an analyzer, a test, or a hook instead of more text."
disable-model-invocation: true
---

# Encode Lessons in Structure

If the fix is structural, use only the structural fix; the instruction is the symptom. Pick the highest level that works:

1. Architecture: make the wrong way impossible to reach.
2. Types: make the bad state impossible to write.
3. Analyzers and lints, with an error message that names what to use instead.
4. Tests.
5. Hooks for actions and process rules.
6. Text, last, and only for judgment calls.

Important rules need at least one layer that every tool and person passes: the server, CI or the build, or git hooks (T0-2c). Record each rule with what enforces it in the repository's rule table, and use /sforge:lessons to find repeated mistakes.

If the lesson needs judgment and cannot be encoded, make the instruction prominent and add an example of the failure.

---

Adapted from pstack (https://github.com/cursor/plugins/tree/main/pstack), MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.
