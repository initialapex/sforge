---
name: principle-target-before-arrow
description: "Apply before writing implementation code. The acceptance cases and their tests exist, fail for the expected reason, and are locked before the implementation starts."
disable-model-invocation: true
---

# Target Before Arrow

- Every acceptance case has a stable id `<feature>.<case>` and a level: auto, agent, or manual.
- Each auto case has at least one test tagged with its id. Create interfaces and stubs (`throw new NotImplementedException()`) first, so the tests compile and fail at run time for the expected reason.
- Commit the failing tests with the `Sforge-Target` trailer; from then on they are locked.
- A locked test changes only when the developer agrees, with the reason recorded in Decisions. Never weaken a test to make it pass.

---

sforge principle. (P-02, P-04).
