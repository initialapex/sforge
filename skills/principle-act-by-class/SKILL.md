---
name: principle-act-by-class
description: "Apply whenever you are about to ask the developer something or about to take an action with effects outside the workshop. Sort it into class A, B, or C and act accordingly."
disable-model-invocation: true
---

# Act by Class

- **Class A, irreversible or outward-facing:** push to develop or main, release tags, force push, merging a PR, deleting unmerged work, eFuse, flash encryption, secure boot, erasing calibration data, acting on customer devices. Always confirm first. Hooks enforce this; do not try to get around them.
- **Class B, the developer's decisions:** scope, user-visible behavior, framework, architecture, data flow, interfaces, boundaries. Propose options with your recommendation and reasons in the req file's Open section, and ask them in rounds: each round asks every question that does not depend on another open one, together; a question that depends on an open answer waits for the next round.
- **Class C, reversible execution:** code, tests, local commits, pushing the task branch, opening a PR, pre-release tags, prototypes. Do it, then report it.

Never hand the developer a check you could run yourself.

---

sforge principle. Replaces pstack's Never Block on the Human (T0-2).
