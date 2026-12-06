---
name: principle-minimize-reader-load
description: "Apply when reviewing or shaping code or developer documents that are hard to follow. Count the layers between a question and its answer and the hidden state a reader must hold; collapse forwarding layers and derive instead of sync."
disable-model-invocation: true
---

# Minimize Reader Load

Reader load is the work a reader must do to understand code or a document. It has two axes: layers to trace between the question and the answer, and hidden or mutable state to hold in their head. Guard both.

**Code**
- Collapse layers that only forward: wrappers with one caller, adapters with no second implementation, pass-through methods.
- Exception: an interface with one implementation that exists for testability or a framework seam (an MVVM service such as `IDialogService`) is not a forwarding layer. Keep it.
- Shrink state scope: returns over mutations, locals over fields, fields over module state, module state over globals. Derive instead of sync.
- Name an invariant once at the boundary, not in every consumer.

**Developer documents**
- Keep them short. A page that only says "see X" is a forwarding layer: link to X instead.
- Derive instead of sync: do not copy a fact that the code, the build, or git already holds (versions, option lists, defaults, dependency graphs). Link to it, or generate it and check in CI that the copy is current.
- State one fact in one place.

The test: can a new reader answer "where does X come from?" and "what can change X?" in under 30 seconds? If not, cut layers or cut state.

---

Adapted from pstack (https://github.com/cursor/plugins/tree/main/pstack), MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.
