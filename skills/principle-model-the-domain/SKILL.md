---
name: principle-model-the-domain
description: "Apply when writing stateful logic, or when code branches a lot or repeats a shape assumption across files."
disable-model-invocation: true
---

# Model the Domain

Encode the domain in a data structure instead of scattering it across conditionals. The right structure makes invalid states unrepresentable and deletes branches.

Reach for a state machine instead of scattered booleans or phase checks, a typed model instead of loose parameters, a table or registry instead of branching spread across files, and the collection that matches the access pattern.

Do not force it. Keep boring code when the shape is clear, local, and unlikely to grow.

The sign that you skipped this: a feature that grows an if/else chain by one more branch, or a second boolean that must stay in sync with the first. For how to write the patterns, see the `ood` knowledge skill.

---

Adapted from pstack (https://github.com/cursor/plugins/tree/main/pstack), MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.
