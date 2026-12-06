---
name: principle-guard-the-context-window
description: "Apply when context is filling up: large outputs, long files, repeated reads, fan-out planning. Route bulk to subagents; keep summaries in the main thread, not raw payloads."
disable-model-invocation: true
---

# Guard the Context Window

Context overflow degrades reasoning and halts progress.

- Send bulk reading and long outputs to subagents; keep their summaries in the main thread.
- Give delegates file paths, not pasted content.
- Size phases and cap scope: limit files per phase.
- A long task continues in a new session from the req file rather than in an overfull one (T0-4a).

---

Adapted from pstack (https://github.com/cursor/plugins/tree/main/pstack), MIT License, Copyright (c) 2026 Lauren Tan. See THIRD_PARTY_NOTICES.md.
