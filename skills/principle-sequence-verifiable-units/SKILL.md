---
name: principle-sequence-verifiable-units
description: "Apply to multi-step work and to how you order commits and PRs. Break work into small units that each end in a verifiable state, check each before the next, and order delivery so the sequence proves itself."
disable-model-invocation: true
---

# Sequence Verifiable Units

Order work as small units that each end in a state you can check, and do not advance until the current one is green.

In a sweep, migration, or run of similar edits, each unit is a bracket: known-good state, one change, run the check, proceed.

Deliver in the order that proves the work: the failing test first, then the fix; the subtraction before the reshape; the baseline before the treatment. Each commit stands on its own.

---

Adapted from pstack (https://github.com/cursor/plugins/tree/main/pstack), MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.
