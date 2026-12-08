---
name: principle-exhaust-the-design-space
description: "Apply when facing a novel UI interaction or architectural decision with no precedent in the codebase. Build 2-3 competing prototypes and compare them side by side before committing."
disable-model-invocation: true
---

# Exhaust the Design Space

Never take the first design. Build two or three throwaway prototypes in the workshop's scratch folder, run them, and compare them with evidence (screenshots, numbers, behavior). Prototypes are not committed.

- An implementation choice: pick from the evidence and record it for the PR's Tradeoffs.
- A choice that changes architecture or data flow: put it in Open with the evidence; the developer decides.
- For GUI work, the prototype is an HTML mockup.
- On hardware where prototypes are expensive, compare on the host or in a simulator first.

---

Adapted from pstack (https://github.com/cursor/plugins/tree/main/pstack), MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.
