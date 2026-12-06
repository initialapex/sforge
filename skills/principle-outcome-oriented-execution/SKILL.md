---
name: principle-outcome-oriented-execution
description: "Apply during planned rewrites and migrations with explicit phase boundaries. Converge on the target architecture; don't preserve smooth intermediate states with throwaway compatibility code, unless the intermediate state ships."
disable-model-invocation: true
---

# Outcome-Oriented Execution

Optimize for the intended, verifiable end state rather than preserving smooth intermediate states.

- Prioritize end-state integrity over transitional stability.
- Intermediate breakage is acceptable only when it is planned, scoped, reversible, and declared.
- Keep high-signal checks for actively touched areas while migrating; require full static and runtime verification at completion.

**Limit (sforge).** When an intermediate state is delivered to a customer or other users (a release in the middle of a migration, a public interface, a device in the field), it is not throwaway: keep it compatible, and decide the compatibility period with the developer (class B).

---

Adapted from pstack (https://github.com/cursor/plugins/tree/main/pstack), MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.
