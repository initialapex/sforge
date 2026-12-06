---
name: principle-explain-the-number
description: "Apply before you measure, and before you trust, report, or act on a number you measured: a speedup, a regression, a throughput, a latency, a timing, a current draw. Find what limits it and rule out that it measured something else."
disable-model-invocation: true
---

# Explain the Number

- **Write the decision before you run.** Name the result that would change it, and the noise floor.
- **Ask "why not double?"** Name the resource or code path that bounds the result, from a profile, a trace, or counters taken during a run. A guess from reading the code is not a limiter.
- **List what else the number could be measuring** (errors, skipped or cached work, code that never ran, a debug build, noise) and rule out each one with evidence.
- **Keep the run count, the spread, and the limiter with the number.**

---

Adapted from pstack (https://github.com/cursor/plugins/tree/main/pstack), MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.
